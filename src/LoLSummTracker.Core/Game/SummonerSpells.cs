namespace LoLSummTracker.Core.Game;

/// <summary>
/// Canonical summoner spell identities as reported by the game.
/// </summary>
public static class SummonerSpells
{
    public const string Barrier = "SummonerBarrier";
    public const string Cleanse = "SummonerBoost";
    public const string Exhaust = "SummonerExhaust";
    public const string Flash = "SummonerFlash";
    public const string Ghost = "SummonerHaste";
    public const string Heal = "SummonerHeal";
    public const string Ignite = "SummonerDot";
    public const string Smite = "SummonerSmite";
    public const string Teleport = "SummonerTeleport";

    /// <summary>
    /// The Top role quest's bonus Teleport. It is not a Data Dragon spell; the overlay draws item 1220.
    /// </summary>
    public const string QuestTeleport = "SummonerTeleportQuest";
    public const string Mark = "SummonerSnowball";
    public const string Clarity = "SummonerMana";
}
