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

    /// <summary>When set, the cell draws this Data Dragon item icon instead of a spell icon.</summary>
    public int? ItemIconId { get; init; }
}

public sealed record RoleQuestBadgeView(int IconItemId, bool Complete, bool Interactive);

public sealed record EnemyRowView(
    string PlayerKey,
    string ChampionName,
    CellView One,
    CellView Two,
    bool RuneHasteMarked)
{
    /// <summary>The Top quest's bonus Teleport, shown only when it qualifies.</summary>
    public CellView? Quest { get; init; }

    /// <summary>The compact Top or Bot role-quest badge shown on the portrait.</summary>
    public RoleQuestBadgeView? RoleQuestBadge { get; init; }
}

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
            .Select(enemy => BuildRow(enemy, engine, gameTime, showUpTimes))
            .ToList();

        return new OverlayView(rows, true, !engine.IsRuneCheckComplete);
    }

    private static EnemyRowView BuildRow(
        PlayerState enemy,
        CooldownEngine engine,
        double gameTime,
        bool showUpTimes)
    {
        var roleQuestsVisible = engine.RoleQuestsEnabled && GamePositions.IsAssigned(enemy.Position);
        var quest = roleQuestsVisible && enemy.SpellId(SpellSlot.Three) is not null
            ? BuildCell(enemy, SpellSlot.Three, engine, gameTime, showUpTimes)
            : null;

        RoleQuestBadgeView? badge = null;
        if (roleQuestsVisible)
        {
            if (enemy.IsTop && enemy.HasTeleport)
            {
                badge = new RoleQuestBadgeView(
                    RoleQuestRules.TopBadgeIconItemId,
                    engine.IsTopQuestComplete(enemy),
                    !engine.IsTopQuestReported(enemy));
            }
            else if (enemy.IsBottom)
            {
                badge = new RoleQuestBadgeView(
                    RoleQuestRules.BotBadgeIconItemId,
                    engine.IsBotQuestComplete(enemy),
                    !engine.IsBotQuestReported(enemy));
            }
        }

        return new EnemyRowView(
            enemy.Key,
            enemy.ChampionName,
            BuildCell(enemy, SpellSlot.One, engine, gameTime, showUpTimes),
            BuildCell(enemy, SpellSlot.Two, engine, gameTime, showUpTimes),
            engine.IsRuneHasteMarked(enemy.Key))
        {
            Quest = quest,
            RoleQuestBadge = badge,
        };
    }

    private static CellView BuildCell(
        PlayerState enemy,
        SpellSlot slot,
        CooldownEngine engine,
        double gameTime,
        bool showUpTimes)
    {
        var spellKey = enemy.SpellId(slot);
        var itemIconId = string.Equals(spellKey, SummonerSpells.QuestTeleport, StringComparison.Ordinal)
            ? RoleQuestRules.TopTeleportIconItemId
            : (int?)null;

        if (engine.TryGetRunning(enemy.Key, slot, out var usage) && !usage.IsExpired(gameTime))
        {
            var seconds = showUpTimes ? usage.UpAtGameTime : usage.RemainingSeconds(gameTime);
            return new CellView(spellKey, FormatClock(seconds), CellState.Running)
            {
                ItemIconId = itemIconId,
            };
        }

        if (!BaseCooldownTable.TryGet(spellKey, out _))
        {
            return new CellView(null, string.Empty, CellState.Unsupported);
        }

        return new CellView(spellKey, string.Empty, CellState.Idle)
        {
            ItemIconId = itemIconId,
        };
    }

    public static string FormatClock(double seconds)
    {
        var total = (int)Math.Ceiling(Math.Max(0, seconds));
        return $"{total / 60}:{total % 60:00}";
    }
}
