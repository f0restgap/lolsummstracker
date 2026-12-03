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

    public static double UnleashedBase(int level)
    {
        var clampedLevel = Math.Clamp(level < 1 ? 1 : level, 1, UnleashedLastLevel);
        return Math.Max(
            UnleashedMinSeconds,
            UnleashedMaxSeconds - (PerLevelReductionSeconds * (clampedLevel - 1)));
    }

    public static double BaseAtCast(double gameTime, int level) =>
        gameTime < TransformationGameTime ? BeforeTransformationSeconds : UnleashedBase(level);

    public static double ApplyTopQuestReduction(double cooldownSeconds, bool topQuestActive) =>
        topQuestActive
            ? Math.Max(0, cooldownSeconds - RoleQuestRules.TopTeleportReductionSeconds)
            : cooldownSeconds;
}
