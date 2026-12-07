using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Tests.LiveClient;

public sealed class MockMatchDataSourceTests
{
    [Fact]
    public async Task ReturnsASupportedRiftSnapshotWithFiveResolvableEnemies()
    {
        var source = new MockMatchDataSource(elapsedSeconds: () => 0);

        var snapshot = await source.GetSnapshotAsync();
        var roster = RosterResolver.Resolve(snapshot!);

        Assert.True(snapshot!.IsSupportedMode);
        Assert.Equal(10, snapshot.Players.Count);
        Assert.Equal(5, roster.Enemies.Count);
        Assert.DoesNotContain(roster.Enemies, e => e.Team == "ORDER");
    }

    [Fact]
    public async Task EveryEnemySpellIsTrackableSoNoCellShowsUnsupported()
    {
        var source = new MockMatchDataSource(elapsedSeconds: () => 0);
        var roster = RosterResolver.Resolve((await source.GetSnapshotAsync())!);

        foreach (var enemy in roster.Enemies)
        {
            Assert.True(BaseCooldownTable.TryGet(enemy.SpellOneId, out _), $"{enemy.ChampionName} slot one");
            Assert.True(BaseCooldownTable.TryGet(enemy.SpellTwoId, out _), $"{enemy.ChampionName} slot two");
        }
    }

    [Fact]
    public async Task EnemiesCoverItemHasteAndNoHaste()
    {
        var source = new MockMatchDataSource(elapsedSeconds: () => 0);
        var roster = RosterResolver.Resolve((await source.GetSnapshotAsync())!);

        // Rune haste is a manual per-match mark, so unmarked mock enemies show only item haste.
        var haste = roster.Enemies.Select(enemy => SummonerHasteRules.Total(enemy, runeHasteMarked: false)).ToList();

        Assert.Contains(0, haste);
        Assert.Contains(10, haste);
    }

    [Fact]
    public async Task RosterOwnsBothTrackedItems()
    {
        var source = new MockMatchDataSource(elapsedSeconds: () => 0);
        var roster = RosterResolver.Resolve((await source.GetSnapshotAsync())!);

        Assert.Contains(roster.Enemies, enemy => enemy.ItemIds.Contains(TrackedItemTable.ZhonyasHourglass));
        Assert.Contains(roster.Enemies, enemy => enemy.ItemIds.Contains(TrackedItemTable.GuardianAngel));
    }

    [Fact]
    public async Task GameTimeAdvancesSoTimersTick()
    {
        var elapsed = 0d;
        var source = new MockMatchDataSource(startGameTime: 900, elapsedSeconds: () => elapsed);

        var first = await source.GetSnapshotAsync();
        elapsed = 42;
        var second = await source.GetSnapshotAsync();

        Assert.Equal(900d, first!.GameTime, 3);
        Assert.Equal(942d, second!.GameTime, 3);
    }
}
