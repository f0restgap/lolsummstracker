namespace LoLSummTracker.Core.Game;

/// <summary>
/// Item haste, which is a separate stat from summoner spell haste.
/// </summary>
/// <remarks>
/// The live API does not report item haste, and no item in the current tracked catalog grants it.
/// Cosmic Insight is the only source in the supported game data: it grants +18 summoner spell haste
/// and +10 item haste, so the existing per-match rune mark supplies both. See design.md.
/// </remarks>
public static class ItemHasteRules
{
    public const int CosmicInsightItemHaste = 10;

    /// <summary>Item haste from the Cosmic Insight rune mark, or 0 when unmarked.</summary>
    public static int FromRuneMark(bool runeHasteMarked) =>
        runeHasteMarked ? CosmicInsightItemHaste : 0;

    /// <summary>
    /// Cooldown reduction from item haste is <c>base / (1 + haste/100)</c>; ability haste does not
    /// apply to item cooldowns.
    /// </summary>
    public static double EffectiveCooldown(double baseSeconds, int itemHaste) =>
        baseSeconds / (1 + (itemHaste / 100d));
}
