namespace LoLSummTracker.Core.Game;

/// <summary>
/// Canonical summoner spell identities as reported by the game, plus the short tokens used when
/// composing a chat line.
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
    public const string Mark = "SummonerSnowball";
    public const string Clarity = "SummonerMana";

    private static readonly Dictionary<string, string> Tokens = new(StringComparer.Ordinal)
    {
        [Flash] = "f",
        [Ignite] = "i",
        [Exhaust] = "e",
        [Heal] = "h",
        [Cleanse] = "c",
        [Barrier] = "b",
        [Ghost] = "g",
        [Teleport] = "tp",
        [Smite] = "s",
        [Mark] = "m",
        [Clarity] = "cl",
    };

    /// <summary>
    /// Returns the chat token for a spell, or <c>null</c> when the spell is not one this tool knows
    /// how to name. Unmapped spells are omitted from composed text rather than written raw.
    /// </summary>
    public static string? Token(string? spellKey) =>
        spellKey is not null && Tokens.TryGetValue(spellKey, out var token) ? token : null;
}
