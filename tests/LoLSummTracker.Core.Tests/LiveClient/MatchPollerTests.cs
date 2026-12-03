using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Tests.LiveClient;

public sealed class MatchPollerTests
{
    private static Task NoDelay(TimeSpan _, CancellationToken __) => Task.CompletedTask;

    [Fact]
    public void StartsIdleWhenNoMatchIsRunning()
    {
        var poller = new MatchPoller(new FakeMatchDataSource(null), delay: NoDelay);

        Assert.Equal(MatchStatus.Idle, poller.Status);
        Assert.Null(poller.Current);
    }

    [Fact]
    public async Task EntersMatchStateWhenARosterAppears()
    {
        var source = new FakeMatchDataSource(null);
        var poller = new MatchPoller(source, delay: NoDelay);

        await poller.PollOnceAsync();
        source.SetNext(Fixtures.Load("rift-10-player.json"));
        await poller.PollOnceAsync();

        Assert.Equal(MatchStatus.InMatch, poller.Status);
        Assert.Equal(10, poller.Current!.Players.Count);
    }

    [Fact]
    public async Task DropsBackToIdleWhenTheApiStopsResponding()
    {
        var source = new FakeMatchDataSource(Fixtures.Load("rift-10-player.json"));
        var poller = new MatchPoller(source, delay: NoDelay);

        await poller.PollOnceAsync();
        source.SetNext(null);
        await poller.PollOnceAsync();

        Assert.Equal(MatchStatus.Idle, poller.Status);
        Assert.Null(poller.Current);
    }

    [Fact]
    public async Task ReportsUnsupportedModeWithoutClaimingAMatch()
    {
        var urf = new MatchSnapshot("URF", 11, 42, Array.Empty<PlayerState>());
        var poller = new MatchPoller(new FakeMatchDataSource(urf), delay: NoDelay);

        await poller.PollOnceAsync();

        Assert.Equal(MatchStatus.UnsupportedMode, poller.Status);
    }

    [Fact]
    public async Task AramsAreTrackedBecauseTheirCooldownsAreKnown()
    {
        var aram = new MatchSnapshot("ARAM", 12, 42, Array.Empty<PlayerState>());
        var poller = new MatchPoller(new FakeMatchDataSource(aram), delay: NoDelay);

        await poller.PollOnceAsync();

        Assert.Equal(MatchStatus.InMatch, poller.Status);
    }

    [Fact]
    public async Task RaisesChangedOnlyWhenStatusOrSnapshotChanges()
    {
        var source = new FakeMatchDataSource(null);
        var poller = new MatchPoller(source, delay: NoDelay);
        var events = new List<MatchStatus>();
        poller.Changed += (_, e) => events.Add(e.Status);

        await poller.PollOnceAsync();
        await poller.PollOnceAsync();
        Assert.Empty(events);

        var inMatch = Fixtures.Load("rift-10-player.json");
        source.SetNext(inMatch);
        await poller.PollOnceAsync();
        await poller.PollOnceAsync();

        Assert.Equal(new[] { MatchStatus.InMatch }, events);
    }

    [Fact]
    public async Task RunLoopPollsRepeatedlyUntilCancelled()
    {
        var source = new FakeMatchDataSource(Fixtures.Load("rift-10-player.json"));
        var poller = new MatchPoller(source, TimeSpan.FromMilliseconds(1));
        using var cts = new CancellationTokenSource();

        var run = poller.RunAsync(cts.Token);
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (source.CallCount < 3 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.True(source.CallCount >= 3, $"expected at least 3 polls, saw {source.CallCount}");
    }
}

internal static class Fixtures
{
    public static MatchSnapshot Load(string name)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
        return LiveClientDataParser.TryParse(File.ReadAllText(path))
            ?? throw new InvalidOperationException($"Fixture '{name}' failed to parse.");
    }
}
