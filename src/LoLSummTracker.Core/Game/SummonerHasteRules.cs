using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Game;

/// <summary>
/// Summoner spell haste, as far as the game's local API allows it to be known.
/// </summary>
/// <remarks>
/// Item haste is read exactly from the enemy's items. Rune haste cannot be read: the API reports
/// only the keystone and the two trees for other players, never their minor runes. Cosmic Insight
/// is therefore inferred from the presence of the Inspiration tree, which can overstate haste for
/// enemies who took a different Inspiration minor. That error makes a timer run early rather than
/// late, which is the safer direction for this tool. See design.md.
/// </remarks>
public static class SummonerHasteRules
{
    public const int CosmicInsightHaste = 18;
    public const int InspirationTreeId = 8300;

    /// <summary>Summoner's Rift item ids that grant summoner spell haste.</summary>
    private static readonly Dictionary<int, int> ItemHaste = new()
    {
        [3158] = 10, // Ionian Boots of Lucidity
    };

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

    public static int FromRunes(RuneSelection runes) =>
        runes.PrimaryTreeId == InspirationTreeId || runes.SecondaryTreeId == InspirationTreeId
            ? CosmicInsightHaste
            : 0;

    public static int Total(PlayerState enemy) =>
        FromItems(enemy.ItemIds) + FromRunes(enemy.Runes);

    /// <summary>
    /// Cooldown reduction from haste is <c>base / (1 + haste/100)</c>; ability haste does not apply.
    /// </summary>
    public static double EffectiveCooldown(double baseSeconds, int haste) =>
        baseSeconds / (1 + (haste / 100d));
}
