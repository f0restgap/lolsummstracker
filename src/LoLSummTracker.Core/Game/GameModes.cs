namespace LoLSummTracker.Core.Game;

/// <summary>
/// Which game modes this build can track correctly.
/// </summary>
/// <remarks>
/// Support is a data question, not a code question: the game client reports spell identities only and
/// never a cooldown, so every value comes from <see cref="BaseCooldownTable"/>. A mode is supported
/// only when that table actually describes it.
/// <para>
/// Custom games, tournament games and Co-op vs AI all report <c>CLASSIC</c> on map 11, so they are
/// covered by the same entry as matchmade Summoner's Rift.
/// </para>
/// <para>
/// URF and Arena are deliberately excluded. URF applies a large mode modifier that Riot does not
/// publish, so the static values would overstate cooldowns several-fold. Arena's Flash is a
/// charge-per-round rather than a cooldown, so the tracking model does not apply at all.
/// </para>
/// </remarks>
public static class GameModes
{
    public const string Classic = "CLASSIC";
    public const string PracticeTool = "PRACTICETOOL";
    public const string Aram = "ARAM";

    public const int SummonersRiftMap = 11;
    public const int HowlingAbyssMap = 12;

    public static bool IsSupported(string? gameMode, int mapNumber)
    {
        if (gameMode is null)
        {
            return false;
        }

        if (mapNumber == SummonersRiftMap)
        {
            return string.Equals(gameMode, Classic, StringComparison.OrdinalIgnoreCase)
                || string.Equals(gameMode, PracticeTool, StringComparison.OrdinalIgnoreCase);
        }

        if (mapNumber == HowlingAbyssMap)
        {
            return string.Equals(gameMode, Aram, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    /// <summary>
    /// Human-readable reason for a mode being rejected, for diagnostics.
    /// </summary>
    public static string DescribeUnsupported(string? gameMode, int mapNumber)
    {
        var mode = gameMode ?? "(unknown)";

        return mode.ToUpperInvariant() switch
        {
            "URF" or "ARURF" => "URF reduces summoner cooldowns with modifiers Riot does not publish, so tracked timers would be wrong.",
            "CHERRY" => "Arena uses per-round charges instead of cooldowns.",
            "ULTBOOK" => "Ultimate Spellbook swaps spells mid-game, so slot identity is not stable.",
            _ => $"No cooldown data for mode {mode} on map {mapNumber}.",
        };
    }
}
