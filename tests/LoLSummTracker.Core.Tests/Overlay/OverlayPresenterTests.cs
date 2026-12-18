using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;
using LoLSummTracker.Core.Overlay;

namespace LoLSummTracker.Core.Tests.Overlay;

public sealed class OverlayPresenterTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static PlayerState Enemy(string champion, string position, string position2 = "MIDDLE",
        string spellOne = SummonerSpells.Flash, string spellTwo = SummonerSpells.Ignite,
        int[]? items = null) =>
        new(champion, position, "CHAOS", false, 9, items ?? Array.Empty<int>(),
            new RuneSelection(8010, 8000, 8400), spellOne, spellTwo, null, null);

    private static IReadOnlyList<PlayerState> FiveEnemies() => new[]
    {
        Enemy("Darius", "TOP", spellTwo: SummonerSpells.Teleport),
        Enemy("Vi", "JUNGLE", spellTwo: SummonerSpells.Smite),
        Enemy("Viktor", "MIDDLE"),
        Enemy("Caitlyn", "BOTTOM", spellTwo: SummonerSpells.Heal),
        Enemy("Lulu", "UTILITY", spellTwo: SummonerSpells.Exhaust),
    };

    [Fact]
    public void RendersFiveRowsWithTwoCellsEach()
    {
        var view = OverlayPresenter.Build(FiveEnemies(), new CooldownEngine(), 100, MatchStatus.InMatch);

        Assert.True(view.ShowRows);
        Assert.Equal(5, view.Rows.Count);
        Assert.All(view.Rows, row =>
        {
            Assert.Equal(SummonerSpells.Flash, row.One.SpellKey);
            Assert.Equal(CellState.Idle, row.One.State);
            Assert.Equal(CellState.Idle, row.Two.State);
        });
    }

    [Fact]
    public void RowCarriesChampionIdentity()
    {
        var view = OverlayPresenter.Build(FiveEnemies(), new CooldownEngine(), 100, MatchStatus.InMatch);

        Assert.Equal(
            new[] { "Darius", "Vi", "Viktor", "Caitlyn", "Lulu" },
            view.Rows.Select(r => r.ChampionName));
        Assert.Equal("CHAOS:Viktor", view.Rows[2].PlayerKey);
    }

    [Fact]
    public void RowCarriesChampionImageKeyForLocalizedNames()
    {
        var leeSin = Enemy("李青", "JUNGLE") with { ChampionImageKey = "LeeSin" };

        var view = OverlayPresenter.Build(new[] { leeSin }, new CooldownEngine(), 100, MatchStatus.InMatch);

        var row = Assert.Single(view.Rows);
        Assert.Equal("李青", row.ChampionName);
        Assert.Equal("LeeSin", row.ChampionImageKey);
    }

    /// <summary>
    /// Regression: the overlay showed the initial cooldown forever because the polling loop died
    /// off-thread. Whatever the platform, remaining time must fall as the game clock advances.
    /// </summary>
    [Fact]
    public void RemainingTimeFallsAsTheGameClockAdvances()
    {
        var enemies = FiveEnemies();
        var engine = new CooldownEngine();
        engine.Click(enemies[2], SpellSlot.One, 100, T0);

        var texts = new List<string>();
        foreach (var gameTime in new[] { 100d, 160d, 220d, 280d })
        {
            var view = OverlayPresenter.Build(enemies, engine, gameTime, MatchStatus.InMatch);
            texts.Add(view.Rows[2].One.TimeText);
        }

        Assert.Equal(new[] { "5:00", "4:00", "3:00", "2:00" }, texts);
    }

    [Fact]
    public void RunningCellShowsTickingRemainingTime()
    {
        var enemies = FiveEnemies();
        var engine = new CooldownEngine();
        var viktor = enemies[2];
        engine.Click(viktor, SpellSlot.One, 100, T0);

        var atStart = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);
        Assert.Equal("5:00", atStart.Rows[2].One.TimeText);
        Assert.True(atStart.Rows[2].One.IsRunning);

        var later = OverlayPresenter.Build(enemies, engine, 340, MatchStatus.InMatch);
        Assert.Equal("1:00", later.Rows[2].One.TimeText);

        var expired = OverlayPresenter.Build(enemies, engine, 400, MatchStatus.InMatch);
        Assert.Equal(CellState.Idle, expired.Rows[2].One.State);
        Assert.Equal(string.Empty, expired.Rows[2].One.TimeText);
    }

    [Fact]
    public void RunningStateIsPerCellSoBothSlotsAreIndependent()
    {
        var enemies = FiveEnemies();
        var engine = new CooldownEngine();
        engine.Click(enemies[2], SpellSlot.Two, 100, T0);

        var view = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);

        Assert.Equal(CellState.Idle, view.Rows[2].One.State);
        Assert.Equal(CellState.Running, view.Rows[2].Two.State);
        Assert.Equal(SummonerSpells.Ignite, view.Rows[2].Two.SpellKey);
    }

    [Fact]
    public void UnmappedSpellRendersAsUnsupportedRatherThanBlank()
    {
        var enemies = new[] { Enemy("Sett", "TOP", spellOne: "SummonerUnknownSpell") };

        var view = OverlayPresenter.Build(enemies, new CooldownEngine(), 100, MatchStatus.InMatch);

        Assert.Equal(CellState.Unsupported, view.Rows[0].One.State);
        Assert.Null(view.Rows[0].One.SpellKey);
    }

    [Fact]
    public void IdleMatchHidesRows()
    {
        var view = OverlayPresenter.Build(Array.Empty<PlayerState>(), new CooldownEngine(), 0, MatchStatus.Idle);

        Assert.False(view.ShowRows);
        Assert.Empty(view.Rows);
    }

    [Fact]
    public void UnsupportedModeShowsNoRowsSoNoRiftValuesLeak()
    {
        var view = OverlayPresenter.Build(FiveEnemies(), new CooldownEngine(), 0, MatchStatus.UnsupportedMode);

        Assert.False(view.ShowRows);
        Assert.Empty(view.Rows);
    }

    [Fact]
    public void MatchStateShowsRowsWithoutAnyStatusText()
    {
        var view = OverlayPresenter.Build(FiveEnemies(), new CooldownEngine(), 100, MatchStatus.InMatch);

        Assert.True(view.ShowRows);
        Assert.Equal(5, view.Rows.Count);
    }

    [Fact]
    public void RuneCheckPhaseAndMarksAreExposed()
    {
        var enemies = FiveEnemies();
        var engine = new CooldownEngine();
        engine.SetRuneHasteMark(enemies[2], true, 100);

        var view = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);

        Assert.True(view.RuneCheckActive);
        Assert.True(view.Rows[2].RuneHasteMarked);
        Assert.False(view.Rows[1].RuneHasteMarked);
    }

    [Fact]
    public void CompletedPhaseStillExposesMarks()
    {
        var enemies = FiveEnemies();
        var engine = new CooldownEngine();
        engine.SetRuneHasteMark(enemies[2], true, 100);
        engine.CompleteRuneCheck();

        var view = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);

        Assert.False(view.RuneCheckActive);
        Assert.True(view.Rows[2].RuneHasteMarked);
    }

    [Fact]
    public void ReopeningThePhaseMakesItActiveAgain()
    {
        var engine = new CooldownEngine();
        engine.CompleteRuneCheck();
        engine.ReopenRuneCheck();

        var view = OverlayPresenter.Build(FiveEnemies(), engine, 100, MatchStatus.InMatch);

        Assert.True(view.RuneCheckActive);
    }

    [Fact]
    public void MockRosterRuneCheckFlowAdjustsTimersAndRetiresControls()
    {
        var snapshot = MockMatchDataSource.BuildSnapshot(100);
        var enemies = RosterResolver.Resolve(snapshot).Enemies;
        var engine = new CooldownEngine();
        var viktor = enemies.Single(enemy => enemy.ChampionName == "Viktor");

        engine.Click(viktor, SpellSlot.One, 100, T0);
        var duringCheck = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);
        Assert.True(duringCheck.RuneCheckActive);
        Assert.Equal("4:10", duringCheck.Rows.Single(r => r.PlayerKey == viktor.Key).One.TimeText);

        engine.SetRuneHasteMark(viktor, true, 100);
        var marked = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);
        var markedRow = marked.Rows.Single(r => r.PlayerKey == viktor.Key);
        Assert.True(markedRow.RuneHasteMarked);
        Assert.Equal("3:38", markedRow.One.TimeText);

        engine.CompleteRuneCheck();
        var complete = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);
        Assert.False(complete.RuneCheckActive);
        Assert.True(complete.Rows.Single(r => r.PlayerKey == viktor.Key).RuneHasteMarked);

        engine.ReopenRuneCheck();
        Assert.True(OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch).RuneCheckActive);
    }

    [Fact]
    public void InspirationTreeAloneDoesNotMarkAnEnemy()
    {
        var enemy = new PlayerState(
            "Lulu", "UTILITY", "CHAOS", false, 9, Array.Empty<int>(),
            new RuneSelection(8214, 8300, 8400),
            SummonerSpells.Flash, SummonerSpells.Exhaust, null, null);

        var view = OverlayPresenter.Build(new[] { enemy }, new CooldownEngine(), 100, MatchStatus.InMatch);

        Assert.True(view.RuneCheckActive);
        Assert.False(view.Rows[0].RuneHasteMarked);
    }

    [Theory]
    [InlineData(0d, "0:00")]
    [InlineData(59.2d, "1:00")]
    [InlineData(65d, "1:05")]
    public void ClockTimeIsCeiledToWholeSeconds(double seconds, string expected)
    {
        Assert.Equal(expected, OverlayPresenter.FormatClock(seconds));
    }

    [Fact]
    public void RunningCellShowsAbsoluteUpTimeWhenRequested()
    {
        var enemies = FiveEnemies();
        var engine = new CooldownEngine();
        engine.Click(enemies[2], SpellSlot.One, 100, T0);

        var remaining = OverlayPresenter.Build(enemies, engine, 160, MatchStatus.InMatch);
        var upTime = OverlayPresenter.Build(enemies, engine, 160, MatchStatus.InMatch, showUpTimes: true);

        Assert.Equal("4:00", remaining.Rows[2].One.TimeText);
        Assert.Equal("6:40", upTime.Rows[2].One.TimeText);
    }

    [Fact]
    public void UpTimeModeLeavesIdleAndUnsupportedCellsUnchanged()
    {
        var enemies = FiveEnemies().Append(
            Enemy("Sett", "TOP", spellOne: "SummonerUnknownSpell")).ToList();
        var engine = new CooldownEngine();
        engine.Click(enemies[2], SpellSlot.One, 100, T0);

        var view = OverlayPresenter.Build(enemies, engine, 160, MatchStatus.InMatch, showUpTimes: true);

        Assert.Equal(CellState.Idle, view.Rows[1].One.State);
        Assert.Equal(string.Empty, view.Rows[1].One.TimeText);
        Assert.Equal(CellState.Unsupported, view.Rows[5].One.State);
        Assert.Null(view.Rows[5].One.SpellKey);
    }

    [Fact]
    public void DifferentEnemiesWithDifferentItemsShareOneSlot()
    {
        var darius = Enemy("Darius", "TOP", spellTwo: SummonerSpells.Teleport,
            items: new[] { TrackedItemTable.GuardianAngel });
        var viktor = Enemy("Viktor", "MIDDLE", items: new[] { TrackedItemTable.ZhonyasHourglass });
        var enemies = new[] { darius, viktor };
        var engine = new CooldownEngine();
        engine.Reconcile(new MatchSnapshot("CLASSIC", 11, 100, enemies), enemies);

        var view = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);

        Assert.Equal(1, view.ItemSlotCount);
        var dariusItem = Assert.Single(view.Rows.Single(row => row.PlayerKey == darius.Key).Items);
        Assert.Equal(TrackedItemTable.GuardianAngel, dariusItem.ItemId);
        Assert.Equal(ItemCellState.Idle, dariusItem.State);
        var viktorItem = Assert.Single(view.Rows.Single(row => row.PlayerKey == viktor.Key).Items);
        Assert.Equal(TrackedItemTable.ZhonyasHourglass, viktorItem.ItemId);
        Assert.Equal(ItemCellState.Idle, viktorItem.State);
    }

    [Fact]
    public void EnemyHoldingBothItemsGetsTwoSlotsInCatalogOrder()
    {
        var both = Enemy("Darius", "TOP", spellTwo: SummonerSpells.Teleport,
            items: new[] { TrackedItemTable.GuardianAngel, TrackedItemTable.ZhonyasHourglass });
        var none = Enemy("Viktor", "MIDDLE");
        var enemies = new[] { both, none };
        var engine = new CooldownEngine();
        engine.Reconcile(new MatchSnapshot("CLASSIC", 11, 100, enemies), enemies);

        var view = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);

        Assert.Equal(2, view.ItemSlotCount);
        Assert.Equal(
            new int?[] { TrackedItemTable.ZhonyasHourglass, TrackedItemTable.GuardianAngel },
            view.Rows.Single(row => row.PlayerKey == both.Key).Items.Select(item => item.ItemId));
        Assert.All(
            view.Rows.Single(row => row.PlayerKey == none.Key).Items,
            item => Assert.Equal(ItemCellState.Hidden, item.State));
    }

    [Fact]
    public void OwnedItemPacksIntoTheLeftmostSlotWhenAnotherSlotIsReserved()
    {
        var both = Enemy("Darius", "TOP", spellTwo: SummonerSpells.Teleport,
            items: new[] { TrackedItemTable.GuardianAngel, TrackedItemTable.ZhonyasHourglass });
        var onlyGuardianAngel = Enemy("Viktor", "MIDDLE",
            items: new[] { TrackedItemTable.GuardianAngel });
        var enemies = new[] { both, onlyGuardianAngel };
        var engine = new CooldownEngine();
        engine.Reconcile(new MatchSnapshot("CLASSIC", 11, 100, enemies), enemies);

        var view = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);

        var row = view.Rows.Single(item => item.PlayerKey == onlyGuardianAngel.Key);
        Assert.Equal(TrackedItemTable.GuardianAngel, row.Items[0].ItemId);
        Assert.Null(row.Items[1].ItemId);
        Assert.Equal(ItemCellState.Hidden, row.Items[1].State);
    }

    [Fact]
    public void ItemCellRunsAndFollowsTheDisplayMode()
    {
        var viktor = Enemy("Viktor", "MIDDLE", items: new[] { TrackedItemTable.ZhonyasHourglass });
        var engine = new CooldownEngine();
        engine.ClickItem(viktor, TrackedItemTable.ZhonyasHourglass, 100, T0);

        var remaining = OverlayPresenter.Build(new[] { viktor }, engine, 100, MatchStatus.InMatch);
        var item = Assert.Single(Assert.Single(remaining.Rows).Items);
        Assert.Equal(ItemCellState.Running, item.State);
        Assert.Equal("2:00", item.TimeText);

        var upTime = OverlayPresenter.Build(
            new[] { viktor }, engine, 100, MatchStatus.InMatch, showUpTimes: true);
        Assert.Equal("3:40", upTime.Rows[0].Items[0].TimeText);
    }

    [Fact]
    public void ItemCellReturnsToIdleAfterExpiry()
    {
        var viktor = Enemy("Viktor", "MIDDLE", items: new[] { TrackedItemTable.ZhonyasHourglass });
        var engine = new CooldownEngine();
        engine.ClickItem(viktor, TrackedItemTable.ZhonyasHourglass, 100, T0);

        var view = OverlayPresenter.Build(new[] { viktor }, engine, 220, MatchStatus.InMatch);

        var item = Assert.Single(Assert.Single(view.Rows).Items);
        Assert.Equal(ItemCellState.Idle, item.State);
        Assert.Equal(string.Empty, item.TimeText);
    }

    [Fact]
    public void ReservedSlotSurvivesTheItemBeingSold()
    {
        var withItem = Enemy("Viktor", "MIDDLE", items: new[] { TrackedItemTable.ZhonyasHourglass });
        var withoutItem = Enemy("Viktor", "MIDDLE");
        var engine = new CooldownEngine();
        engine.Reconcile(new MatchSnapshot("CLASSIC", 11, 100, new[] { withItem }), new[] { withItem });

        var before = OverlayPresenter.Build(new[] { withItem }, engine, 100, MatchStatus.InMatch);
        Assert.Equal(ItemCellState.Idle, Assert.Single(Assert.Single(before.Rows).Items).State);

        var after = OverlayPresenter.Build(new[] { withoutItem }, engine, 110, MatchStatus.InMatch);
        Assert.Equal(1, after.ItemSlotCount);
        var item = Assert.Single(Assert.Single(after.Rows).Items);
        Assert.Null(item.ItemId);
        Assert.Equal(ItemCellState.Hidden, item.State);
    }

    [Fact]
    public void MockRosterIncludesBothTrackedItems()
    {
        var snapshot = MockMatchDataSource.BuildSnapshot(100);
        var enemies = RosterResolver.Resolve(snapshot).Enemies;
        var engine = new CooldownEngine();
        engine.Reconcile(snapshot, enemies);

        var view = OverlayPresenter.Build(enemies, engine, 100, MatchStatus.InMatch);

        Assert.Equal(1, view.ItemSlotCount);
        Assert.Contains(
            view.Rows,
            row => row.Items.Any(item =>
                item.ItemId == TrackedItemTable.ZhonyasHourglass && item.IsOwned));
        Assert.Contains(
            view.Rows,
            row => row.Items.Any(item =>
                item.ItemId == TrackedItemTable.GuardianAngel && item.IsOwned));
    }
}
