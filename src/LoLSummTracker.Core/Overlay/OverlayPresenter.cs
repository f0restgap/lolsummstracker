using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Overlay;

public enum CellState
{
    Idle,
    Running,
    Unsupported,
}

public sealed record CellView(string? SpellKey, string TimeText, CellState State)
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
        MatchStatus status,
        bool showUpTimes = false)
    {
        if (status != MatchStatus.InMatch || enemies.Count == 0)
        {
            return new OverlayView(Array.Empty<EnemyRowView>(), false, false);
        }

        var rows = enemies
            .Select(enemy => new EnemyRowView(
                enemy.Key,
                enemy.ChampionName,
                BuildCell(enemy, SpellSlot.One, engine, gameTime, showUpTimes),
                BuildCell(enemy, SpellSlot.Two, engine, gameTime, showUpTimes),
                engine.IsRuneHasteMarked(enemy.Key)))
            .ToList();

        return new OverlayView(rows, true, !engine.IsRuneCheckComplete);
    }

    private static CellView BuildCell(
        PlayerState enemy,
        SpellSlot slot,
        CooldownEngine engine,
        double gameTime,
        bool showUpTimes)
    {
        var spellKey = enemy.SpellId(slot);

        if (engine.TryGetRunning(enemy.Key, slot, out var usage) && !usage.IsExpired(gameTime))
        {
            var seconds = showUpTimes ? usage.UpAtGameTime : usage.RemainingSeconds(gameTime);
            return new CellView(spellKey, FormatClock(seconds), CellState.Running);
        }

        if (!BaseCooldownTable.TryGet(spellKey, out _))
        {
            return new CellView(null, string.Empty, CellState.Unsupported);
        }

        return new CellView(spellKey, string.Empty, CellState.Idle);
    }

    public static string FormatClock(double seconds)
    {
        var total = (int)Math.Ceiling(Math.Max(0, seconds));
        return $"{total / 60}:{total % 60:00}";
    }
}
