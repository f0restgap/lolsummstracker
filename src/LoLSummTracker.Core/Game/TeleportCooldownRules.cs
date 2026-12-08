namespace LoLSummTracker.Core.Game;

/// <summary>
/// Teleport's game-time and level-dependent cooldown. Teleport becomes Unleashed Teleport at 10:00.
/// </summary>
public static class TeleportCooldownRules
{
    public const double TransformationGameTime = 600;
    public const double BeforeTransformationSeconds = 300;
    public const double UnleashedMaxSeconds = 330;
    public const double UnleashedMinSeconds = 240;
    public const double PerLevelReductionSeconds = 10;
    public const int UnleashedLastLevel = 10;

    /// <summary>
    /// The highest level a champion can reach, used to bound a manual level. It is not the level at
    /// which Unleashed Teleport stops scaling: see <see cref="UnleashedLastLevel"/>.
    /// </summary>
    public const int MaxChampionLevel = 20;

    public static double UnleashedBase(int level)
    {
        var clampedLevel = Math.Clamp(level < 1 ? 1 : level, 1, UnleashedLastLevel);
        return Math.Max(
            UnleashedMinSeconds,
            UnleashedMaxSeconds - (PerLevelReductionSeconds * (clampedLevel - 1)));
    }

    public static double BaseAtCast(double gameTime, int level) =>
        gameTime < TransformationGameTime ? BeforeTransformationSeconds : UnleashedBase(level);

    /// <summary>
    /// Whether a Teleport cast at this game time is the Unleashed Teleport. Only that form is what
    /// the Top quest upgrades: a Teleport cast before 10:00 is the basic 300-second spell for every
    /// role, so the quest's upgrade never applies to it.
    /// </summary>
    public static bool IsUnleashed(string? spellKey, double castGameTime) =>
        string.Equals(spellKey, SummonerSpells.Teleport, StringComparison.Ordinal)
        && castGameTime >= TransformationGameTime;

    /// <summary>
    /// The Top quest's reward replaces the Unleashed Teleport's cooldown curve: 300 seconds at level
    /// 1 down to 210 seconds at level 10 and above, which is 30 seconds off the plain Unleashed base.
    /// It is a base-cooldown change, so summoner haste applies to the upgraded value, and it never
    /// touches the basic 300-second Teleport cast before 10:00.
    /// </summary>
    public static double ApplyTopQuestUpgrade(double baseSeconds, bool topQuestActive) =>
        topQuestActive
            ? Math.Max(0, baseSeconds - RoleQuestRules.TopTeleportReductionSeconds)
            : baseSeconds;
}
