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
    /// <summary>An empty slot this enemy has no tracked item for; the cell is blank but keeps its width.</summary>
    Hidden,
    Idle,
    Running,
}

public sealed record ItemCellView(int? ItemId, ItemCellState State, string TimeText)
{
    public bool IsRunning => State == ItemCellState.Running;

    public bool IsOwned => ItemId is not null;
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
    /// <summary>Locale-independent Data Dragon asset key when the game reports one.</summary>
    public string? ChampionImageKey { get; init; }

    /// <summary>The Top quest's bonus Teleport, shown only when it qualifies.</summary>
    public CellView? Quest { get; init; }

    /// <summary>The compact Top or Bot role-quest badge shown on the portrait.</summary>
    public RoleQuestBadgeView? RoleQuestBadge { get; init; }

    /// <summary>
    /// The level Teleport's cooldown uses, shown on the portrait of every enemy holding Teleport so
    /// the user can set it when the game does not report one.
    /// </summary>
    public LevelBadgeView? LevelBadge { get; init; }

    /// <summary>
    /// The tracked items this enemy owns, packed into the reserved item slots in catalog order.
    /// The remaining slots are empty so the rune control stays aligned across rows.
    /// </summary>
    public IReadOnlyList<ItemCellView> Items { get; init; } = Array.Empty<ItemCellView>();
}

public sealed record OverlayView(
    IReadOnlyList<EnemyRowView> Rows,
    bool ShowRows,
    bool RuneCheckActive)
{
    /// <summary>Tracked-item slots reserved for this match.</summary>
    public int ItemSlotCount { get; init; }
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

        var itemSlotCount = ItemSlotCount(enemies, engine);
        var rows = enemies
            .Select(enemy => BuildRow(enemy, engine, gameTime, showUpTimes, itemSlotCount))
            .ToList();

        return new OverlayView(rows, true, !engine.IsRuneCheckComplete)
        {
            ItemSlotCount = itemSlotCount,
        };
    }

    /// <summary>
    /// The item slots the overlay should reserve: the engine's reserved capacity plus the most
    /// tracked items any current enemy holds. Different enemies sharing one slot each still need
    /// only one column; a summoner holding two tracked items needs two.
    /// </summary>
    private static int ItemSlotCount(
        IReadOnlyList<PlayerState> enemies,
        CooldownEngine engine)
    {
        var count = engine.ReservedItemSlots;
        foreach (var enemy in enemies)
        {
            var owned = enemy.ItemIds.Count(TrackedItemTable.IsTracked);
            if (owned > count)
            {
                count = owned;
            }
        }

        return count;
    }

    private static EnemyRowView BuildRow(
        PlayerState enemy,
        CooldownEngine engine,
        double gameTime,
        bool showUpTimes,
        int itemSlotCount)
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
            ChampionImageKey = enemy.ChampionImageKey,
            Quest = quest,
            RoleQuestBadge = badge,
            LevelBadge = BuildLevelBadge(enemy, engine),
            Items = BuildItemSlots(enemy, engine, gameTime, showUpTimes, itemSlotCount),
        };
    }

    /// <summary>
    /// Packs the tracked items the enemy owns into the leftmost slots and fills the rest with empty
    /// slots. Catalog order keeps a two-item row stable, and different enemies can show different
    /// items in the same shared column.
    /// </summary>
    private static IReadOnlyList<ItemCellView> BuildItemSlots(
        PlayerState enemy,
        CooldownEngine engine,
        double gameTime,
        bool showUpTimes,
        int itemSlotCount)
    {
        var ownedItemIds = TrackedItemTable.ItemIds
            .Where(enemy.ItemIds.Contains)
            .ToList();

        var items = new List<ItemCellView>(itemSlotCount);
        foreach (var itemId in ownedItemIds)
        {
            items.Add(BuildItemCell(enemy, itemId, engine, gameTime, showUpTimes));
        }

        while (items.Count < itemSlotCount)
        {
            items.Add(new ItemCellView(null, ItemCellState.Hidden, string.Empty));
        }

        return items;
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
