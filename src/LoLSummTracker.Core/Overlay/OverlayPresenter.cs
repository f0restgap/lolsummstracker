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

public enum ItemCellState
{
    /// <summary>A reserved column this enemy does not own; the cell is blank but keeps its width.</summary>
    Hidden,
    Idle,
    Running,
}

public sealed record ItemCellView(int ItemId, ItemCellState State, string TimeText)
{
    public bool IsRunning => State == ItemCellState.Running;

    public bool IsOwned => State != ItemCellState.Hidden;
}

public sealed record RoleQuestBadgeView(int IconItemId, bool Complete, bool Interactive);

/// <summary>
/// The level Teleport's cooldown uses. <see cref="Known"/> is false when neither the game nor a
/// manual level supplied one, so the badge can ask for it instead of showing a made-up number.
/// </summary>
public sealed record LevelBadgeView(int Level, bool Known);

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

    /// <summary>
    /// The level Teleport's cooldown uses, shown on the portrait of every enemy holding Teleport so
    /// the user can set it when the game does not report one.
    /// </summary>
    public LevelBadgeView? LevelBadge { get; init; }

    /// <summary>One tracked-item cell per reserved item, in catalog order.</summary>
    public IReadOnlyList<ItemCellView> Items { get; init; } = Array.Empty<ItemCellView>();
}

public sealed record OverlayView(
    IReadOnlyList<EnemyRowView> Rows,
    bool ShowRows,
    bool RuneCheckActive)
{
    /// <summary>Tracked item columns reserved for this match, in catalog order.</summary>
    public IReadOnlyList<int> TrackedItemIds { get; init; } = Array.Empty<int>();
}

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

        var trackedItemIds = TrackedItemIds(enemies, engine);
        var rows = enemies
            .Select(enemy => BuildRow(enemy, engine, gameTime, showUpTimes, trackedItemIds))
            .ToList();

        return new OverlayView(rows, true, !engine.IsRuneCheckComplete)
        {
            TrackedItemIds = trackedItemIds,
        };
    }

    /// <summary>
    /// The item columns the overlay should reserve: everything the engine has already reserved this
    /// match plus any tracked item the current roster owns. Catalog order keeps every row aligned.
    /// </summary>
    private static IReadOnlyList<int> TrackedItemIds(
        IReadOnlyList<PlayerState> enemies,
        CooldownEngine engine)
    {
        var reserved = new HashSet<int>(engine.ReservedItemIds);
        foreach (var enemy in enemies)
        {
            foreach (var itemId in enemy.ItemIds)
            {
                if (TrackedItemTable.IsTracked(itemId))
                {
                    reserved.Add(itemId);
                }
            }
        }

        return TrackedItemTable.ItemIds.Where(reserved.Contains).ToList();
    }

    private static EnemyRowView BuildRow(
        PlayerState enemy,
        CooldownEngine engine,
        double gameTime,
        bool showUpTimes,
        IReadOnlyList<int> trackedItemIds)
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
            LevelBadge = BuildLevelBadge(enemy, engine),
            Items = trackedItemIds
                .Select(itemId => BuildItemCell(enemy, itemId, engine, gameTime, showUpTimes))
                .ToList(),
        };
    }

    /// <summary>
    /// Only a Teleport the enemy holds scales with level; the quest's free Teleport is a flat
    /// 390 seconds, so its row needs no level control.
    /// </summary>
    private static LevelBadgeView? BuildLevelBadge(PlayerState enemy, CooldownEngine engine)
    {
        if (!enemy.HasTeleport)
        {
            return null;
        }

        var level = engine.LevelFor(enemy);
        return new LevelBadgeView(
            Math.Clamp(level, 1, TeleportCooldownRules.MaxChampionLevel),
            level > 0);
    }

    private static ItemCellView BuildItemCell(
        PlayerState enemy,
        int itemId,
        CooldownEngine engine,
        double gameTime,
        bool showUpTimes)
    {
        if (!enemy.ItemIds.Contains(itemId))
        {
            return new ItemCellView(itemId, ItemCellState.Hidden, string.Empty);
        }

        if (engine.TryGetRunningItem(enemy.Key, itemId, out var usage) && !usage.IsExpired(gameTime))
        {
            var seconds = showUpTimes ? usage.UpAtGameTime : usage.RemainingSeconds(gameTime);
            return new ItemCellView(itemId, ItemCellState.Running, FormatClock(seconds));
        }

        return new ItemCellView(itemId, ItemCellState.Idle, string.Empty);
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
