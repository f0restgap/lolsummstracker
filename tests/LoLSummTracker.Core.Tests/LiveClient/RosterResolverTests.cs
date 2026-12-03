using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Tests.LiveClient;

public sealed class RosterResolverTests
{
    [Fact]
    public void ResolvesOwnTeamFromTheActivePlayerIdentity()
    {
        var snapshot = Fixtures.Load("rift-10-player.json");

        var roster = RosterResolver.Resolve(snapshot);

        Assert.True(roster.IsResolved);
        Assert.Equal("ORDER", roster.OwnTeam);
        Assert.Equal(5, roster.Enemies.Count);
        Assert.DoesNotContain(roster.Enemies, p => p.Team == "ORDER");
        Assert.Contains(roster.Enemies, p => p.ChampionName == "Darius");
    }

    [Fact]
    public void ResolvesOwnTeamFromSummonerNameWhenRiotIdIsAbsent()
    {
        var snapshot = Fixtures.Load("riot-liveclientdata-sample.json");

        var roster = RosterResolver.Resolve(snapshot);

        Assert.Equal("ORDER", roster.OwnTeam);
        Assert.Empty(roster.Enemies);
    }

    [Fact]
    public void SpectatorPayloadWithNoActivePlayerResolvesToNothing()
    {
        var snapshot = Fixtures.Load("spectator-10-player.json");

        var roster = RosterResolver.Resolve(snapshot);

        Assert.False(roster.IsResolved);
        Assert.Empty(roster.Enemies);
        Assert.Null(roster.OwnTeam);
    }

    [Fact]
    public void EnemyTeamMayBeEitherSideOfTheRoster()
    {
        var snapshot = Fixtures.Load("rift-10-player.json") with
        {
            ActivePlayerRiotId = null,
            ActivePlayerSummonerName = null,
        };

        var activeChaos = snapshot with { ActivePlayerRiotId = "Enemy#EUW" };
        var chaosPlayer = new PlayerState("Darius", "TOP", "CHAOS", false, 9, Array.Empty<int>(),
            new RuneSelection(null, 8000, 8300), "SummonerFlash", "SummonerTeleport", null, "Enemy#EUW");

        var patched = activeChaos with
        {
            Players = snapshot.Players.Select(p => p.ChampionName == "Darius" ? chaosPlayer : p).ToList(),
        };

        var roster = RosterResolver.Resolve(patched);

        Assert.Equal("CHAOS", roster.OwnTeam);
        Assert.All(roster.Enemies, p => Assert.Equal("ORDER", p.Team));
        Assert.Equal(5, roster.Enemies.Count);
    }
}
