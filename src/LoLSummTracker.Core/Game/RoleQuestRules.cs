using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Game;

/// <summary>
/// Summoner's Rift role quest rewards that change summoner spell tracking. The live API does not
/// document a role-quest slot, so every reward is optional and has a per-match manual fallback.
/// </summary>
public static class RoleQuestRules
{
    public const int TopQuestItemId = 1221;
    public const int TopTeleportItemId = 1220;
    public const int BotQuestItemId = 1207;
    public const int MidUpgradedBootsItemId = 3171;

    public const int TopBadgeIconItemId = 1221;
    public const int BotBadgeIconItemId = 1207;
    public const int TopTeleportIconItemId = 1220;

    public const double TopTeleportBaseSeconds = 390;
    public const int TopTeleportReductionSeconds = 30;

    public static bool IsEnabled(string? gameMode, int mapNumber) =>
        mapNumber == GameModes.SummonersRiftMap
        && string.Equals(gameMode, GameModes.Classic, StringComparison.OrdinalIgnoreCase);

    public static bool IsTopQuestReported(PlayerState enemy) =>
        ContainsItem(enemy, TopQuestItemId) || ContainsItem(enemy, TopTeleportItemId);

    public static bool IsBotQuestReported(PlayerState enemy) =>
        ContainsItem(enemy, BotQuestItemId)
        || (enemy.RoleQuestItemId is int roleItemId && IsHasteBoots(roleItemId));

    public static bool IsHasteBoots(int itemId) => itemId is 3158 or MidUpgradedBootsItemId;

    public static bool RoleSlotHasHasteBoots(int? roleItemId) =>
        roleItemId is int itemId && IsHasteBoots(itemId);

    public static int? LastHasteBoots(PlayerState enemy)
    {
        var bestItemId = (int?)null;
        var bestHaste = 0;

        foreach (var itemId in enemy.ItemIds)
        {
            Consider(itemId);
        }

        if (enemy.RoleQuestItemId is int roleItemId)
        {
            Consider(roleItemId);
        }

        return bestItemId;

        void Consider(int itemId)
        {
            if (!IsHasteBoots(itemId) || !SummonerHasteRules.TryGetItemHaste(itemId, out var haste) || haste <= bestHaste)
            {
                return;
            }

            bestItemId = itemId;
            bestHaste = haste;
        }
    }

    /// <summary>
    /// The items that contribute summoner haste for this enemy, with the role slot and remembered
    /// Bot boots included once each.
    /// </summary>
    public static IReadOnlyList<int> EffectiveItemIds(
        PlayerState enemy,
        bool botQuestComplete,
        int? lastHasteBoots)
    {
        var itemIds = new List<int>(enemy.ItemIds.Count + 2);
        var seen = new HashSet<int>();

        foreach (var itemId in enemy.ItemIds)
        {
            if (itemId > 0 && seen.Add(itemId))
            {
                itemIds.Add(itemId);
            }
        }

        if (enemy.RoleQuestItemId is int roleItemId && roleItemId > 0 && seen.Add(roleItemId))
        {
            itemIds.Add(roleItemId);
        }

        if (botQuestComplete
            && !RoleSlotHasHasteBoots(enemy.RoleQuestItemId)
            && lastHasteBoots is int bootsItemId
            && seen.Add(bootsItemId))
        {
            itemIds.Add(bootsItemId);
        }

        return itemIds;
    }

    private static bool ContainsItem(PlayerState enemy, int itemId) =>
        enemy.RoleQuestItemId == itemId || enemy.ItemIds.Contains(itemId);
}
