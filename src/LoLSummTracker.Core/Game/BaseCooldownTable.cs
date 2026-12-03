namespace LoLSummTracker.Core.Game;

/// <summary>
/// Base summoner spell cooldowns for Summoner's Rift.
/// </summary>
/// <remarks>
/// Values are taken from Riot's Data Dragon <c>summoner.json</c> for the patch recorded in
/// <see cref="GameVersion"/>; this table is game data, not behavior, and is refreshed each patch.
/// A spell absent from the table is intentionally left untrackable: a wrong timer is worse than
/// no timer.
/// </remarks>
public static class BaseCooldownTable
{
    public const string GameVersion = "16.23.1";

    private static readonly Dictionary<string, double> Classic = new(StringComparer.Ordinal)
    {
        [SummonerSpells.Barrier] = 180,
        [SummonerSpells.Cleanse] = 240,
        [SummonerSpells.Exhaust] = 240,
        [SummonerSpells.Flash] = 300,
        [SummonerSpells.Ghost] = 240,
        [SummonerSpells.Heal] = 240,
        [SummonerSpells.Ignite] = 180,
        [SummonerSpells.Smite] = 15,
        [SummonerSpells.Teleport] = 300,
        [SummonerSpells.QuestTeleport] = RoleQuestRules.TopTeleportBaseSeconds,

        // Howling Abyss only. Harmless to list globally because these spells are not selectable on
        // Summoner's Rift, and they let ARAM be supported without a second table.
        [SummonerSpells.Mark] = 80,
        [SummonerSpells.Clarity] = 240,
    };

    public static IReadOnlyDictionary<string, double> All => Classic;

    public static bool TryGet(string? spellKey, out double seconds)
    {
        seconds = 0;
        return spellKey is not null && Classic.TryGetValue(spellKey, out seconds);
    }
}
