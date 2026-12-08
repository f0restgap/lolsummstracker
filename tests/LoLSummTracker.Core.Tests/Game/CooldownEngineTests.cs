using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Tests.Game;

public sealed class CooldownEngineTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static PlayerState Enemy(
        string champion = "Darius",
        int[]? items = null,
        int? primaryTree = 8000,
        int? secondaryTree = 8400,
        string spellOne = SummonerSpells.Flash,
        string spellTwo = SummonerSpells.Teleport) =>
        new(champion, "TOP", "CHAOS", false, 9, items ?? Array.Empty<int>(),
            new RuneSelection(8010, primaryTree, secondaryTree), spellOne, spellTwo, null, null);

    private static MatchSnapshot Snapshot(double gameTime, params PlayerState[] players) =>
        new("CLASSIC", 11, gameTime, players);

    [Theory]
    [InlineData(SummonerSpells.Flash, 300d)]
    [InlineData(SummonerSpells.Teleport, 300d)]
    [InlineData(SummonerSpells.QuestTeleport, 390d)]
    [InlineData(SummonerSpells.Cleanse, 240d)]
    [InlineData(SummonerSpells.Ghost, 240d)]
    [InlineData(SummonerSpells.Ignite, 180d)]
    [InlineData(SummonerSpells.Barrier, 180d)]
    public void KnownSpellsStartFromTheBaseTable(string spellKey, double expected)
    {
        Assert.True(BaseCooldownTable.TryGet(spellKey, out var seconds));
        Assert.Equal(expected, seconds);
    }

    [Theory]
    [InlineData(3158, 10)]
    [InlineData(3171, 20)]
    public void HasteItemsAreKnown(int itemId, int expected)
    {
        Assert.True(SummonerHasteRules.TryGetItemHaste(itemId, out var haste));
        Assert.Equal(expected, haste);
    }

    [Fact]
    public void UnknownSpellIsUnsupportedAndRecordsNothing()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(spellOne: "SummonerUnknownSpell");

        var result = engine.Click(enemy, SpellSlot.One, 100, T0);

        Assert.Equal(CellClickResult.Unsupported, result);
        Assert.Empty(engine.Usages);
        Assert.False(BaseCooldownTable.TryGet("SummonerCherryFlash", out _));
    }

    [Fact]
    public void NoHasteUsesTheBaseCooldown()
    {
        var engine = new CooldownEngine();

        engine.Click(Enemy(), SpellSlot.One, 100, T0);

        Assert.Equal(300d, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void IonianBootsAloneShortenTheCooldown()
    {
        var engine = new CooldownEngine();

        engine.Click(Enemy(items: new[] { 3158 }), SpellSlot.One, 100, T0);

        Assert.Equal(300d / 1.10, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Theory]
    [InlineData(8300, 8400)]
    [InlineData(8000, 8300)]
    public void InspirationTreesAloneNoLongerAddHaste(int primaryTree, int secondaryTree)
    {
        var engine = new CooldownEngine();

        engine.Click(Enemy(primaryTree: primaryTree, secondaryTree: secondaryTree), SpellSlot.One, 100, T0);

        Assert.Equal(300d, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void MarkedRuneHasteShortensTheCooldown()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();

        engine.SetRuneHasteMark(enemy, true, 100);
        engine.Click(enemy, SpellSlot.One, 100, T0);

        Assert.Equal(300d / 1.18, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void BootsAndMarkedRuneHasteStack()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { 3158 });

        engine.SetRuneHasteMark(enemy, true, 100);
        engine.Click(enemy, SpellSlot.One, 100, T0);

        Assert.Equal(300d / 1.28, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void MarkAppliesToBothSpellSlots()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();

        engine.SetRuneHasteMark(enemy, true, 100);
        engine.Click(enemy, SpellSlot.One, 100, T0);
        engine.Click(enemy, SpellSlot.Two, 100, T0);

        Assert.All(engine.Usages, usage => Assert.Equal(300d / 1.18, usage.DurationSeconds, 3));
    }

    [Fact]
    public void MarkingRecomputesRunningCooldownFromItsStart()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.Click(enemy, SpellSlot.One, 100, T0);

        engine.SetRuneHasteMark(enemy, true, 150);

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(100d, usage.StartedAtGameTime, 3);
        Assert.Equal(300d / 1.18, usage.DurationSeconds, 3);
        Assert.Equal(300d / 1.18 - 50, usage.RemainingSeconds(150), 3);
    }

    [Fact]
    public void UnmarkingRestoresItemOnlyDuration()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { 3158 });
        engine.SetRuneHasteMark(enemy, true, 100);
        engine.Click(enemy, SpellSlot.One, 100, T0);

        engine.SetRuneHasteMark(enemy, false, 150);

        Assert.Equal(300d / 1.10, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void RecalculationCanExpireACooldownImmediately()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.Click(enemy, SpellSlot.One, 100, T0);

        // Base up-time is 400; the marked up-time (~354.2) is already past at 360.
        engine.SetRuneHasteMark(enemy, true, 360);

        Assert.Empty(engine.Usages);
    }

    [Fact]
    public void CompletingTheCheckPhaseFreezesMarks()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.SetRuneHasteMark(enemy, true, 100);
        engine.CompleteRuneCheck();

        engine.SetRuneHasteMark(enemy, false, 150);
        engine.Click(enemy, SpellSlot.One, 150, T0);

        Assert.True(engine.IsRuneHasteMarked(enemy.Key));
        Assert.Equal(300d / 1.18, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void ReopeningTheCheckPhaseAllowsMarkChanges()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.SetRuneHasteMark(enemy, true, 100);
        engine.CompleteRuneCheck();

        engine.ReopenRuneCheck();
        engine.SetRuneHasteMark(enemy, false, 150);
        engine.Click(enemy, SpellSlot.One, 150, T0);

        Assert.False(engine.IsRuneHasteMarked(enemy.Key));
        Assert.Equal(300d, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void AChangeAfterReopeningRecomputesRunningCooldown()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.SetRuneHasteMark(enemy, true, 100);
        engine.Click(enemy, SpellSlot.One, 100, T0);
        engine.CompleteRuneCheck();

        engine.ReopenRuneCheck();
        engine.SetRuneHasteMark(enemy, false, 150);

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(100d, usage.StartedAtGameTime, 3);
        Assert.Equal(300d, usage.DurationSeconds, 3);
    }

    [Fact]
    public void ClearResetsMarksAndTheCheckPhase()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.SetRuneHasteMark(enemy, true, 100);
        engine.CompleteRuneCheck();

        engine.Clear();

        Assert.False(engine.IsRuneHasteMarked(enemy.Key));
        Assert.False(engine.IsRuneCheckComplete);
    }

    [Fact]
    public void MarksArePrunedWhenTheEnemyLeavesTheRoster()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.SetRuneHasteMark(enemy, true, 100);

        engine.Reconcile(Snapshot(110), Array.Empty<PlayerState>());

        Assert.False(engine.IsRuneHasteMarked(enemy.Key));
    }

    [Fact]
    public void HasteAcquiredMidMatchOnlyAffectsLaterCooldowns()
    {
        var engine = new CooldownEngine();
        var beforeBoots = Enemy();
        var afterBoots = Enemy(items: new[] { 3158 });

        engine.Click(beforeBoots, SpellSlot.One, 100, T0);
        engine.Click(afterBoots, SpellSlot.Two, 140, T0.AddSeconds(40));

        var flash = engine.Usages.Single(u => u.Slot == SpellSlot.One);
        var teleport = engine.Usages.Single(u => u.Slot == SpellSlot.Two);
        Assert.Equal(300d, flash.DurationSeconds, 3);
        Assert.Equal(300d / 1.10, teleport.DurationSeconds, 3);
    }

    [Fact]
    public void AReReadRosterAppliesAPurchaseToTheNextCooldown()
    {
        var engine = new CooldownEngine();
        var beforeBoots = Enemy();
        engine.Reconcile(Snapshot(100, beforeBoots), new[] { beforeBoots });

        var afterBoots = beforeBoots with { ItemIds = new[] { 3158 } };
        engine.Reconcile(Snapshot(110, afterBoots), new[] { afterBoots });

        Assert.Equal(10, engine.HasteFor(afterBoots));
        engine.Click(afterBoots, SpellSlot.One, 120, T0);
        Assert.Equal(300d / 1.10, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void APurchaseDoesNotShortenARunningCooldown()
    {
        var engine = new CooldownEngine();
        var beforeBoots = Enemy();
        engine.Reconcile(Snapshot(100, beforeBoots), new[] { beforeBoots });
        engine.Click(beforeBoots, SpellSlot.One, 105, T0);
        Assert.Equal(300d, Assert.Single(engine.Usages).DurationSeconds, 3);

        var afterBoots = beforeBoots with { ItemIds = new[] { 3158 } };
        engine.Reconcile(Snapshot(110, afterBoots), new[] { afterBoots });

        Assert.Equal(300d, Assert.Single(engine.Usages).DurationSeconds, 3);
        Assert.Equal(10, engine.HasteFor(afterBoots));
    }

    [Fact]
    public void RemainingTimeIsDerivedFromTheGameClock()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.Click(enemy, SpellSlot.One, 100, T0);

        Assert.Equal(300d, engine.RemainingSeconds(enemy.Key, SpellSlot.One, 100), 3);
        Assert.Equal(180d, engine.RemainingSeconds(enemy.Key, SpellSlot.One, 220), 3);
        Assert.Equal(0d, engine.RemainingSeconds(enemy.Key, SpellSlot.One, 400), 3);
    }

    [Fact]
    public void ExpiredUsagesAreDroppedOnReconcile()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.Click(enemy, SpellSlot.One, 100, T0);

        engine.Reconcile(Snapshot(200, enemy), new[] { enemy });
        Assert.Single(engine.Usages);

        engine.Reconcile(Snapshot(399, enemy), new[] { enemy });
        Assert.Single(engine.Usages);

        engine.Reconcile(Snapshot(400, enemy), new[] { enemy });
        Assert.Empty(engine.Usages);
    }

    [Fact]
    public void BackwardsClockJumpReanchorsInsteadOfDrifting()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.Click(enemy, SpellSlot.One, 600, T0);

        engine.Reconcile(Snapshot(120, enemy), new[] { enemy });

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(120d, usage.StartedAtGameTime, 3);
        Assert.Equal(420d, usage.UpAtGameTime, 3);
    }

    [Fact]
    public void UsageIsDroppedWhenTheSlotHoldsADifferentSpell()
    {
        var engine = new CooldownEngine();
        var original = Enemy(spellOne: SummonerSpells.Flash);
        engine.Click(original, SpellSlot.One, 100, T0);

        var spellSwapped = Enemy(spellOne: SummonerSpells.Ghost);
        engine.Reconcile(Snapshot(110, spellSwapped), new[] { spellSwapped });

        Assert.Empty(engine.Usages);
    }

    [Fact]
    public void UsageIsDroppedWhenTheEnemyLeavesTheRoster()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();
        engine.Click(enemy, SpellSlot.One, 100, T0);

        engine.Reconcile(Snapshot(110), Array.Empty<PlayerState>());

        Assert.Empty(engine.Usages);
    }

    [Fact]
    public void SlotsAreTrackedIndependently()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();

        engine.Click(enemy, SpellSlot.One, 100, T0);
        engine.Click(enemy, SpellSlot.Two, 100, T0);

        Assert.Equal(2, engine.Usages.Count);
        Assert.True(engine.TryGetRunning(enemy.Key, SpellSlot.One, out _));
        Assert.True(engine.TryGetRunning(enemy.Key, SpellSlot.Two, out _));
    }

    [Fact]
    public void RepeatClickInsideTheDebounceWindowIsIgnored()
    {
        var engine = new CooldownEngine(TimeSpan.FromMilliseconds(1000));
        var enemy = Enemy();

        Assert.Equal(CellClickResult.Started, engine.Click(enemy, SpellSlot.One, 100, T0));
        Assert.Equal(CellClickResult.Ignored, engine.Click(enemy, SpellSlot.One, 100.2, T0.AddMilliseconds(200)));

        Assert.True(engine.TryGetRunning(enemy.Key, SpellSlot.One, out _));
    }

    [Fact]
    public void RepeatClickAfterTheDebounceWindowCancels()
    {
        var engine = new CooldownEngine(TimeSpan.FromMilliseconds(1000));
        var enemy = Enemy();

        engine.Click(enemy, SpellSlot.One, 100, T0);
        var result = engine.Click(enemy, SpellSlot.One, 100.5, T0.AddMilliseconds(1200));

        Assert.Equal(CellClickResult.Cancelled, result);
        Assert.False(engine.TryGetRunning(enemy.Key, SpellSlot.One, out _));
        Assert.Empty(engine.Usages);
    }

    [Fact]
    public void OtherSlotIsImmediatelyClickableEvenInsideTheDebounceWindow()
    {
        var engine = new CooldownEngine(TimeSpan.FromMilliseconds(1000));
        var enemy = Enemy();

        engine.Click(enemy, SpellSlot.One, 100, T0);
        var result = engine.Click(enemy, SpellSlot.Two, 100.1, T0.AddMilliseconds(100));

        Assert.Equal(CellClickResult.Started, result);
    }

    [Fact]
    public void DebounceChangeAppliesToSubsequentClicksWithoutRecreatingTheEngine()
    {
        var engine = new CooldownEngine(TimeSpan.FromMilliseconds(2000));
        var enemy = Enemy();

        engine.Click(enemy, SpellSlot.One, 100, T0);
        Assert.Equal(CellClickResult.Ignored, engine.Click(enemy, SpellSlot.One, 100.2, T0.AddMilliseconds(500)));

        engine.CancelDebounce = TimeSpan.FromMilliseconds(300);
        Assert.Equal(CellClickResult.Cancelled, engine.Click(enemy, SpellSlot.One, 100.4, T0.AddMilliseconds(600)));
    }

    [Fact]
    public void TrackedItemBaseCooldownsAreKnown()
    {
        Assert.True(TrackedItemTable.TryGet(TrackedItemTable.ZhonyasHourglass, out var zhonyas));
        Assert.True(TrackedItemTable.TryGet(TrackedItemTable.GuardianAngel, out var guardianAngel));
        Assert.Equal(120d, zhonyas);
        Assert.Equal(300d, guardianAngel);
    }

    [Fact]
    public void ItemClickStartsFromTheBaseCooldown()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { TrackedItemTable.ZhonyasHourglass });

        Assert.Equal(
            CellClickResult.Started,
            engine.ClickItem(enemy, TrackedItemTable.ZhonyasHourglass, 100, T0));
        Assert.Equal(120d, Assert.Single(engine.ItemUsages).DurationSeconds, 3);
    }

    [Fact]
    public void ItemClickRequiresOwnership()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy();

        Assert.Equal(
            CellClickResult.Unsupported,
            engine.ClickItem(enemy, TrackedItemTable.ZhonyasHourglass, 100, T0));
        Assert.Empty(engine.ItemUsages);
    }

    [Fact]
    public void UntrackedItemCannotStart()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { 9999 });

        Assert.Equal(CellClickResult.Unsupported, engine.ClickItem(enemy, 9999, 100, T0));
        Assert.Empty(engine.ItemUsages);
    }

    [Fact]
    public void RepeatItemClickInsideTheDebounceWindowIsIgnored()
    {
        var engine = new CooldownEngine(TimeSpan.FromMilliseconds(1000));
        var enemy = Enemy(items: new[] { TrackedItemTable.GuardianAngel });

        engine.ClickItem(enemy, TrackedItemTable.GuardianAngel, 100, T0);

        Assert.Equal(
            CellClickResult.Ignored,
            engine.ClickItem(enemy, TrackedItemTable.GuardianAngel, 100.2, T0.AddMilliseconds(200)));
        Assert.True(engine.TryGetRunningItem(enemy.Key, TrackedItemTable.GuardianAngel, out _));
    }

    [Fact]
    public void RepeatItemClickAfterTheDebounceWindowCancels()
    {
        var engine = new CooldownEngine(TimeSpan.FromMilliseconds(1000));
        var enemy = Enemy(items: new[] { TrackedItemTable.ZhonyasHourglass });

        engine.ClickItem(enemy, TrackedItemTable.ZhonyasHourglass, 100, T0);

        Assert.Equal(
            CellClickResult.Cancelled,
            engine.ClickItem(enemy, TrackedItemTable.ZhonyasHourglass, 100.5, T0.AddMilliseconds(1200)));
        Assert.Empty(engine.ItemUsages);
    }

    [Fact]
    public void ItemHasteShortsTheItemCooldown()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { TrackedItemTable.ZhonyasHourglass });
        engine.SetRuneHasteMark(enemy, true, 100);

        engine.ClickItem(enemy, TrackedItemTable.ZhonyasHourglass, 100, T0);

        Assert.Equal(120d / 1.10, Assert.Single(engine.ItemUsages).DurationSeconds, 3);
    }

    [Fact]
    public void MarkingRuneHasteRecomputesARunningItemCooldown()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { TrackedItemTable.ZhonyasHourglass });
        engine.ClickItem(enemy, TrackedItemTable.ZhonyasHourglass, 100, T0);

        engine.SetRuneHasteMark(enemy, true, 110);

        var usage = Assert.Single(engine.ItemUsages);
        Assert.Equal(100d, usage.StartedAtGameTime, 3);
        Assert.Equal(120d / 1.10, usage.DurationSeconds, 3);
    }

    [Fact]
    public void SellingTheItemDropsTheUsageButKeepsTheReservation()
    {
        var engine = new CooldownEngine();
        var withItem = Enemy(items: new[] { TrackedItemTable.ZhonyasHourglass });
        var withoutItem = Enemy();
        engine.Reconcile(Snapshot(100, withItem), new[] { withItem });
        engine.ClickItem(withItem, TrackedItemTable.ZhonyasHourglass, 100, T0);

        engine.Reconcile(Snapshot(110, withoutItem), new[] { withoutItem });

        Assert.Empty(engine.ItemUsages);
        Assert.Equal(1, engine.ReservedItemSlots);
    }

    [Fact]
    public void TwoEnemiesHoldingDifferentItemsShareOneReservedSlot()
    {
        var engine = new CooldownEngine();
        var guardianAngel = Enemy("Darius", new[] { TrackedItemTable.GuardianAngel });
        var zhonyas = Enemy("Viktor", new[] { TrackedItemTable.ZhonyasHourglass });

        engine.Reconcile(Snapshot(100, guardianAngel, zhonyas), new[] { guardianAngel, zhonyas });

        Assert.Equal(1, engine.ReservedItemSlots);
    }

    [Fact]
    public void ReservedSlotsMatchTheMostTrackedItemsOneEnemyHeld()
    {
        var engine = new CooldownEngine();
        var both = Enemy(items: new[] { TrackedItemTable.GuardianAngel, TrackedItemTable.ZhonyasHourglass });

        engine.Reconcile(Snapshot(100, both), new[] { both });
        Assert.Equal(2, engine.ReservedItemSlots);

        var oneSold = both with { ItemIds = new[] { TrackedItemTable.GuardianAngel } };
        engine.Reconcile(Snapshot(110, oneSold), new[] { oneSold });
        Assert.Equal(2, engine.ReservedItemSlots);
    }

    [Fact]
    public void ExpiredItemUsagesAreDroppedOnReconcile()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { TrackedItemTable.ZhonyasHourglass });
        engine.ClickItem(enemy, TrackedItemTable.ZhonyasHourglass, 100, T0);

        engine.Reconcile(Snapshot(200, enemy), new[] { enemy });
        Assert.Single(engine.ItemUsages);

        engine.Reconcile(Snapshot(220, enemy), new[] { enemy });
        Assert.Empty(engine.ItemUsages);
    }

    [Fact]
    public void BackwardsClockJumpReanchorsAnItemUsage()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { TrackedItemTable.ZhonyasHourglass });
        engine.ClickItem(enemy, TrackedItemTable.ZhonyasHourglass, 600, T0);

        engine.Reconcile(Snapshot(120, enemy), new[] { enemy });

        var usage = Assert.Single(engine.ItemUsages);
        Assert.Equal(120d, usage.StartedAtGameTime, 3);
        Assert.Equal(240d, usage.UpAtGameTime, 3);
    }

    [Fact]
    public void ItemUsageIsDroppedWhenTheEnemyLeavesTheRoster()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { TrackedItemTable.ZhonyasHourglass });
        engine.ClickItem(enemy, TrackedItemTable.ZhonyasHourglass, 100, T0);

        engine.Reconcile(Snapshot(110), Array.Empty<PlayerState>());

        Assert.Empty(engine.ItemUsages);
    }

    [Fact]
    public void ItemAndSpellUsagesAreIndependent()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { TrackedItemTable.GuardianAngel });
        engine.Click(enemy, SpellSlot.One, 100, T0);
        engine.ClickItem(enemy, TrackedItemTable.GuardianAngel, 100, T0);

        Assert.Single(engine.Usages);
        Assert.Single(engine.ItemUsages);

        engine.CancelItem(enemy.Key, TrackedItemTable.GuardianAngel);

        Assert.Single(engine.Usages);
        Assert.Empty(engine.ItemUsages);
    }

    [Fact]
    public void ClearResetsItemState()
    {
        var engine = new CooldownEngine();
        var enemy = Enemy(items: new[] { TrackedItemTable.GuardianAngel });
        engine.Reconcile(Snapshot(100, enemy), new[] { enemy });
        engine.ClickItem(enemy, TrackedItemTable.GuardianAngel, 100, T0);

        engine.Clear();

        Assert.Empty(engine.ItemUsages);
        Assert.Equal(0, engine.ReservedItemSlots);
    }
}
