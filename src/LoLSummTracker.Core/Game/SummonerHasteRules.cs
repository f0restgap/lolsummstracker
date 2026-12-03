using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Game;

/// <summary>
/// Summoner spell haste, as far as the game's local API allows it to be known.
/// </summary>
/// <remarks>
/// Item haste is read exactly from the enemy's items. Rune haste cannot be read: the API reports
/// only the keystone and the two trees for other players, never their minor runes. It is therefore
/// applied only when the user marks an enemy during the per-match rune check. See design.md.
/// </remarks>
public static class SummonerHasteRules
{
    public const int RuneHaste = 18;

    /// <summary>Summoner's Rift item ids that grant summoner spell haste.</summary>
    private static readonly Dictionary<int, int> ItemHaste = new()
    {
        [3158] = 10, // Ionian Boots of Lucidity
        [RoleQuestRules.MidUpgradedBootsItemId] = 20, // Crimson Lucidity
    };

    public static bool TryGetItemHaste(int itemId, out int haste) => ItemHaste.TryGetValue(itemId, out haste);

    public static int FromItems(IEnumerable<int> itemIds)
    {
        var total = 0;
        foreach (var itemId in itemIds)
        {
            if (ItemHaste.TryGetValue(itemId, out var haste))
            {
                total += haste;
            }
        }

        return total;
    }

    public static int Total(PlayerState enemy, bool runeHasteMarked) =>
        Total(enemy.ItemIds, runeHasteMarked);

    public static int Total(IEnumerable<int> itemIds, bool runeHasteMarked) =>
        FromItems(itemIds) + (runeHasteMarked ? RuneHaste : 0);

    /// <summary>
    /// Cooldown reduction from haste is <c>base / (1 + haste/100)</c>; ability haste does not apply.
    /// </summary>
    public static double EffectiveCooldown(double baseSeconds, int haste) =>
        baseSeconds / (1 + (haste / 100d));
}
