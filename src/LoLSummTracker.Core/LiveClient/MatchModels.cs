using LoLSummTracker.Core.Game;

namespace LoLSummTracker.Core.LiveClient;

public enum SpellSlot
{
    One = 0,
    Two = 1,
    Three = 2,
}

public sealed record RuneSelection(int? KeystoneId, int? PrimaryTreeId, int? SecondaryTreeId);

public sealed record PlayerState(
    string ChampionName,
    string Position,
    string Team,
    bool IsDead,
    int Level,
    IReadOnlyList<int> ItemIds,
    RuneSelection Runes,
    string? SpellOneId,
    string? SpellTwoId,
    string? SummonerName,
    string? RiotId)
{
    /// <summary>
    /// Stable identity for tracking, preferring the player's own unique id.
    /// </summary>
    /// <remarks>
    /// Champion name is <em>not</em> unique: custom games and mirror modes routinely field two of the
    /// same champion on one team, and keying by `Team:Champion` crashed the overlay with a duplicate
    /// dictionary key. The parser assigns <see cref="KeyOverride"/> when even the reported names
    /// collide.
    /// </remarks>
    public string Key =>
        KeyOverride
        ?? (string.IsNullOrEmpty(RiotId)
            ? (string.IsNullOrEmpty(SummonerName) ? $"{Team}:{ChampionName}" : $"{Team}:{SummonerName}")
            : RiotId!);

    /// <summary>Unique key assigned by the parser when the natural identity is not unique.</summary>
    public string? KeyOverride { get; init; }

    /// <summary>
    /// Locale-independent Data Dragon asset key derived from <c>rawChampionName</c>, used to load the
    /// portrait when <see cref="ChampionName"/> is localized.
    /// </summary>
    public string? ChampionImageKey { get; init; }

    /// <summary>
    /// An item the game reports outside the normal inventory, when a role quest moves or grants one.
    /// </summary>
    public int? RoleQuestItemId { get; init; }

    public bool HasTeleport =>
        string.Equals(SpellOneId, SummonerSpells.Teleport, StringComparison.Ordinal)
        || string.Equals(SpellTwoId, SummonerSpells.Teleport, StringComparison.Ordinal);

    public bool IsTop => GamePositions.IsTop(Position);

    public bool IsBottom => GamePositions.IsBottom(Position);

    /// <summary>
    /// The Top quest's bonus Teleport is available only to a Top player who did not take Teleport.
    /// </summary>
    public string? RoleQuestSpellId => IsTop && !HasTeleport ? SummonerSpells.QuestTeleport : null;

    public string? SpellId(SpellSlot slot) => slot switch
    {
        SpellSlot.One => SpellOneId,
        SpellSlot.Two => SpellTwoId,
        SpellSlot.Three => RoleQuestSpellId,
        _ => null,
    };

    public string DisplayName => RiotId ?? SummonerName ?? ChampionName;
}

public sealed record MatchSnapshot(
    string GameMode,
    int MapNumber,
    double GameTime,
    IReadOnlyList<PlayerState> Players)
{
    public string? ActivePlayerRiotId { get; init; }

    public string? ActivePlayerSummonerName { get; init; }

    public static MatchSnapshot Empty { get; } = new(string.Empty, 0, 0, Array.Empty<PlayerState>());

    /// <summary>
    /// v1 supports modes whose cooldowns this build actually knows; see <see cref="GameModes"/>.
    /// </summary>
    public bool IsSupportedMode => GameModes.IsSupported(GameMode, MapNumber);
}
