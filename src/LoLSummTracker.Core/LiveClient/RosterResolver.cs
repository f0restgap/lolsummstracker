namespace LoLSummTracker.Core.LiveClient;

public sealed record MatchRoster(string? OwnTeam, IReadOnlyList<PlayerState> Enemies)
{
    public static MatchRoster Empty { get; } = new(null, Array.Empty<PlayerState>());

    public bool IsResolved => OwnTeam is not null;
}

/// <summary>
/// Splits the ten players into "us" and "the enemy team". The own team is resolved by matching the
/// active player's identity against the roster, because team labels (ORDER/CHAOS) are arbitrary.
/// </summary>
public static class RosterResolver
{
    public static MatchRoster Resolve(MatchSnapshot snapshot)
    {
        var ownTeam = FindOwnTeam(snapshot);
        if (ownTeam is null)
        {
            return MatchRoster.Empty;
        }

        var enemies = snapshot.Players
            .Where(p => !string.Equals(p.Team, ownTeam, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return new MatchRoster(ownTeam, enemies);
    }

    public static string? FindOwnTeam(MatchSnapshot snapshot)
    {
        var active = snapshot.Players.FirstOrDefault(p => MatchesActivePlayer(snapshot, p));
        return active?.Team;
    }

    private static bool MatchesActivePlayer(MatchSnapshot snapshot, PlayerState player)
    {
        if (!string.IsNullOrEmpty(snapshot.ActivePlayerRiotId)
            && !string.IsNullOrEmpty(player.RiotId)
            && string.Equals(snapshot.ActivePlayerRiotId, player.RiotId, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Pre-migration and bot matches can omit riotId; summoner name is the fallback.
        return !string.IsNullOrEmpty(snapshot.ActivePlayerSummonerName)
            && !string.IsNullOrEmpty(player.SummonerName)
            && string.Equals(snapshot.ActivePlayerSummonerName, player.SummonerName, StringComparison.OrdinalIgnoreCase);
    }
}
