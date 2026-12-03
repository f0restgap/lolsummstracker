using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Overlay;

public enum CellState
{
    Idle,
    Running,
    Unsupported,
}

public sealed record CellView(string Token, string TimeText, CellState State)
{
    public bool IsRunning => State == CellState.Running;
}

public sealed record EnemyRowView(
    string PlayerKey,
    string ChampionName,
    CellView One,
    CellView Two,
    bool RuneHasteMarked);

public sealed record OverlayView(
    IReadOnlyList<EnemyRowView> Rows,
    bool ShowRows,
    bool RuneCheckActive);

/// <summary>
/// Turns engine state into exactly what the overlay shows, so the rendering rules are verifiable
/// without a window.
/// </summary>
public static class OverlayPresenter
{
    public static OverlayView Build(
        IReadOnlyList<PlayerState> enemies,
        CooldownEngine engine,
        double gameTime,
        MatchStatus status)
    {
        if (status != MatchStatus.InMatch || enemies.Count == 0)
        {
            return new OverlayView(Array.Empty<EnemyRowView>(), false, false);
        }

        var rows = enemies
            .Select(enemy => new EnemyRowView(
                enemy.Key,
                enemy.ChampionName,
                BuildCell(enemy, SpellSlot.One, engine, gameTime),
                BuildCell(enemy, SpellSlot.Two, engine, gameTime),
                engine.IsRuneHasteMarked(enemy.Key)))
            .ToList();

        return new OverlayView(rows, true, !engine.IsRuneCheckComplete);
    }

    private static CellView BuildCell(PlayerState enemy, SpellSlot slot, CooldownEngine engine, double gameTime)
    {
        var spellKey = enemy.SpellId(slot);
        var token = SummonerSpells.Token(spellKey);

        if (engine.TryGetRunning(enemy.Key, slot, out var usage) && !usage.IsExpired(gameTime))
        {
            return new CellView(
                token?.ToUpperInvariant() ?? "?",
                FormatRemaining(usage.RemainingSeconds(gameTime)),
                CellState.Running);
        }

        if (token is null)
        {
            return new CellView("?", string.Empty, CellState.Unsupported);
        }

        return new CellView(token.ToUpperInvariant(), string.Empty, CellState.Idle);
    }

    public static string FormatRemaining(double seconds)
    {
        var total = (int)Math.Ceiling(Math.Max(0, seconds));
        return $"{total / 60}:{total % 60:00}";
    }
}
