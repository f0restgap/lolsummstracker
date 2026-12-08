using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Tests.Game;

public sealed class RoleQuestEngineTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static PlayerState Enemy(
        string position = GamePositions.Top,
        string spellOne = SummonerSpells.Flash,
        string spellTwo = SummonerSpells.Teleport,
        int level = 9,
        int[]? items = null,
        int? roleQuestItemId = null,
        string champion = "Darius") =>
        new(champion, position, "CHAOS", false, level, items ?? Array.Empty<int>(),
            new RuneSelection(8010, 8000, 8400), spellOne, spellTwo, null, null)
        {
            RoleQuestItemId = roleQuestItemId,
        };

    private static MatchSnapshot Snapshot(double gameTime, params PlayerState[] players) =>
        new("CLASSIC", 11, gameTime, players);

    private static CooldownEngine Reconciled(double gameTime, params PlayerState[] enemies)
    {
        var engine = new CooldownEngine();
        engine.Reconcile(Snapshot(gameTime, enemies), enemies);
        return engine;
    }

    [Fact]
    public void ReportedTopRewardShortensTheUnleashedTeleport()
    {
        var enemy = Enemy(level: 10, roleQuestItemId: RoleQuestRules.TopQuestItemId);
        var engine = Reconciled(700, enemy);

        engine.Click(enemy, SpellSlot.Two, 700, T0);

        Assert.Equal(210d, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void TheTopRewardDoesNotShortenTheBasicTeleport()
    {
        var enemy = Enemy(roleQuestItemId: RoleQuestRules.TopQuestItemId);
        var engine = Reconciled(100, enemy);

        engine.Click(enemy, SpellSlot.Two, 100, T0);

        Assert.Equal(300d, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void ManualTopMarkShortensARunningUnleashedTeleportFromItsStart()
    {
        var enemy = Enemy(level: 10);
        var engine = Reconciled(700, enemy);
        engine.Click(enemy, SpellSlot.Two, 700, T0);

        engine.SetTopQuestMark(enemy, true, 710);

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(700d, usage.StartedAtGameTime, 3);
        Assert.Equal(210d, usage.DurationSeconds, 3);
    }

    [Fact]
    public void MarkingTheTopQuestLeavesARunningBasicTeleportAlone()
    {
        var enemy = Enemy(level: 10);
        var engine = Reconciled(100, enemy);
        engine.Click(enemy, SpellSlot.Two, 100, T0);

        engine.SetTopQuestMark(enemy, true, 120);

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(100d, usage.StartedAtGameTime, 3);
        Assert.Equal(300d, usage.DurationSeconds, 3);
    }

    [Fact]
    public void ReportedTopRewardWinsOverTheManualMark()
    {
        var enemy = Enemy(roleQuestItemId: RoleQuestRules.TopQuestItemId);
        var engine = Reconciled(100, enemy);

        engine.SetTopQuestMark(enemy, false, 110);

        Assert.True(engine.IsTopQuestReported(enemy));
        Assert.True(engine.IsTopQuestComplete(enemy));
    }

    [Fact]
    public void TopMarkIsIgnoredWithoutTeleport()
    {
        var enemy = Enemy(spellTwo: SummonerSpells.Ignite);
        var engine = Reconciled(100, enemy);

        engine.SetTopQuestMark(enemy, true, 100);

        Assert.False(engine.IsTopQuestComplete(enemy));
    }

    [Fact]
    public void TopQuestUpgradeAppliesToTheBaseBeforeHaste()
    {
        var enemy = Enemy(
            level: 10,
            items: new[] { 3158 },
            roleQuestItemId: RoleQuestRules.TopQuestItemId);
        var engine = Reconciled(700, enemy);

        engine.Click(enemy, SpellSlot.Two, 700, T0);

        Assert.Equal((240d - 30) / 1.10, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void ABasicTeleportOnlyHasHasteApplied()
    {
        var enemy = Enemy(items: new[] { 3158 }, roleQuestItemId: RoleQuestRules.TopQuestItemId);
        var engine = Reconciled(100, enemy);

        engine.Click(enemy, SpellSlot.Two, 100, T0);

        Assert.Equal(300d / 1.10, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Theory]
    [InlineData(599, 1, 300d)]
    [InlineData(600, 1, 330d)]
    [InlineData(600, 5, 290d)]
    [InlineData(600, 10, 240d)]
    [InlineData(600, 18, 240d)]
    [InlineData(600, 20, 240d)]
    public void TeleportUsesGameTimeAndLevel(double gameTime, int level, double expected)
    {
        var enemy = Enemy(level: level);
        var engine = Reconciled(gameTime, enemy);

        engine.Click(enemy, SpellSlot.Two, gameTime, T0);

        Assert.Equal(expected, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void TeleportAtTenMinutesUsesLevelHaste()
    {
        var enemy = Enemy(level: 10, items: new[] { 3158 });
        var engine = Reconciled(600, enemy);

        engine.Click(enemy, SpellSlot.Two, 600, T0);

        Assert.Equal(240d / 1.10, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void RunningTeleportIsCappedAtTheTenMinuteTransformation()
    {
        var enemy = Enemy(level: 10);
        var engine = Reconciled(570, enemy);
        engine.Click(enemy, SpellSlot.Two, 570, T0);

        engine.Reconcile(Snapshot(600, enemy), new[] { enemy });

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(270d, usage.DurationSeconds, 3);
        Assert.Equal(240d, usage.UnleashedCapBaseSeconds);
    }

    [Fact]
    public void ManualLevelIsUsedWhenTheGameReportsNone()
    {
        var enemy = Enemy(level: 0);
        var engine = Reconciled(700, enemy);
        engine.Click(enemy, SpellSlot.Two, 700, T0);

        Assert.Equal(330d, Assert.Single(engine.Usages).DurationSeconds, 3);

        engine.SetLevelOverride(enemy, 10, 710);

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(700d, usage.StartedAtGameTime, 3);
        Assert.Equal(240d, usage.DurationSeconds, 3);
        Assert.Equal(10, engine.LevelFor(enemy));
        Assert.True(engine.HasLevelOverride(enemy.Key));
    }

    [Fact]
    public void ManualLevelAppliesToNewTeleports()
    {
        var enemy = Enemy(level: 0);
        var engine = Reconciled(700, enemy);

        engine.SetLevelOverride(enemy, 5, 700);
        engine.Click(enemy, SpellSlot.Two, 700, T0);

        Assert.Equal(290d, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void ManualLevelAlsoMovesTheUnleashedCap()
    {
        var enemy = Enemy(level: 0);
        var engine = Reconciled(570, enemy);
        engine.Click(enemy, SpellSlot.Two, 570, T0);
        engine.Reconcile(Snapshot(600, enemy), new[] { enemy });

        engine.SetLevelOverride(enemy, 10, 610);

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(240d, usage.UnleashedCapBaseSeconds);
        Assert.Equal(270d, usage.DurationSeconds, 3);
    }

    [Fact]
    public void ManualLevelAboveTheChampionCapIsClamped()
    {
        var enemy = Enemy(level: 0);
        var engine = Reconciled(700, enemy);

        engine.SetLevelOverride(enemy, 99, 700);

        Assert.Equal(20, TeleportCooldownRules.MaxChampionLevel);
        Assert.Equal(20, engine.LevelFor(enemy));
    }

    [Fact]
    public void ManualLevelAtTheChampionCapUsesTheLowestUnleashedCooldown()
    {
        var enemy = Enemy(level: 0);
        var engine = Reconciled(700, enemy);

        engine.SetLevelOverride(enemy, TeleportCooldownRules.MaxChampionLevel, 700);
        engine.Click(enemy, SpellSlot.Two, 700, T0);

        Assert.Equal(240d, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void ManualLevelIsDroppedWhenTheEnemyLeavesTheRoster()
    {
        var enemy = Enemy(level: 0);
        var engine = Reconciled(100, enemy);
        engine.SetLevelOverride(enemy, 8, 100);

        engine.Reconcile(Snapshot(110), Array.Empty<PlayerState>());

        Assert.False(engine.HasLevelOverride(enemy.Key));
    }

    [Fact]
    public void TheReportedLevelStaysInUseUntilAManualOneReplacesIt()
    {
        var enemy = Enemy(level: 6);
        var engine = Reconciled(700, enemy);

        Assert.Equal(6, engine.LevelFor(enemy));

        engine.SetLevelOverride(enemy, null, 700);

        Assert.Equal(6, engine.LevelFor(enemy));
        Assert.False(engine.HasLevelOverride(enemy.Key));
    }

    [Fact]
    public void TopMarkAfterTransformationKeepsTheCap()
    {
        var enemy = Enemy(level: 10);
        var engine = Reconciled(570, enemy);
        engine.Click(enemy, SpellSlot.Two, 570, T0);
        engine.Reconcile(Snapshot(600, enemy), new[] { enemy });

        engine.SetTopQuestMark(enemy, true, 610);

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(240d, usage.DurationSeconds, 3);
    }

    [Fact]
    public void CappedTeleportExpiresAtTheCappedUpTime()
    {
        var enemy = Enemy(level: 10);
        var engine = Reconciled(570, enemy);
        engine.Click(enemy, SpellSlot.Two, 570, T0);
        engine.Reconcile(Snapshot(600, enemy), new[] { enemy });

        engine.Reconcile(Snapshot(840, enemy), new[] { enemy });

        Assert.Empty(engine.Usages);
    }

    [Fact]
    public void TopEnemyWithoutTeleportGetsTheBonusTeleportCell()
    {
        var enemy = Enemy(spellTwo: SummonerSpells.Ignite, items: new[] { 3158 });
        var engine = Reconciled(100, enemy);

        Assert.Equal(SummonerSpells.QuestTeleport, enemy.SpellId(SpellSlot.Three));
        Assert.Equal(CellClickResult.Started, engine.Click(enemy, SpellSlot.Three, 100, T0));

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(SpellSlot.Three, usage.Slot);
        Assert.Equal(390d / 1.10, usage.DurationSeconds, 3);
    }

    [Fact]
    public void BonusTeleportStartsAndCancelsIndependently()
    {
        var enemy = Enemy(spellTwo: SummonerSpells.Ignite);
        var engine = Reconciled(100, enemy);
        engine.Click(enemy, SpellSlot.One, 100, T0);
        engine.Click(enemy, SpellSlot.Three, 100, T0);

        Assert.Equal(2, engine.Usages.Count);
        var result = engine.Click(enemy, SpellSlot.Three, 100.5, T0.AddMilliseconds(1200));

        Assert.Equal(CellClickResult.Cancelled, result);
        Assert.True(engine.TryGetRunning(enemy.Key, SpellSlot.One, out _));
        Assert.False(engine.TryGetRunning(enemy.Key, SpellSlot.Three, out _));
    }

    [Fact]
    public void BonusTeleportIsDroppedWhenTheEnemyTakesTeleport()
    {
        var enemy = Enemy(spellTwo: SummonerSpells.Ignite);
        var engine = Reconciled(100, enemy);
        engine.Click(enemy, SpellSlot.Three, 100, T0);

        var withTeleport = enemy with { SpellTwoId = SummonerSpells.Teleport };
        engine.Reconcile(Snapshot(110, withTeleport), new[] { withTeleport });

        Assert.Empty(engine.Usages);
    }

    [Fact]
    public void RoleQuestsDoNotApplyOutsideClassicRift()
    {
        var enemy = Enemy(position: GamePositions.Top, spellTwo: SummonerSpells.Ignite, roleQuestItemId: 3158);
        var engine = new CooldownEngine();

        engine.Reconcile(new MatchSnapshot("ARAM", 12, 100, new[] { enemy }), new[] { enemy });

        Assert.False(engine.RoleQuestsEnabled);
        Assert.Equal(0, engine.HasteFor(enemy));
        Assert.Equal(CellClickResult.Unsupported, engine.Click(enemy, SpellSlot.Three, 100, T0));
    }

    [Fact]
    public void UnassignedPositionGetsNoRoleQuestEffects()
    {
        var enemy = Enemy(position: string.Empty, spellTwo: SummonerSpells.Ignite, roleQuestItemId: 3158);
        var engine = Reconciled(100, enemy);

        Assert.Null(enemy.SpellId(SpellSlot.Three));
        Assert.Equal(0, engine.HasteFor(enemy));
    }

    [Fact]
    public void MidUpgradedBootsAddTwentyHaste()
    {
        var enemy = Enemy(position: GamePositions.Middle, spellTwo: SummonerSpells.Ignite, items: new[] { 3171 });
        var engine = Reconciled(100, enemy);

        engine.Click(enemy, SpellSlot.One, 100, T0);

        Assert.Equal(300d / 1.20, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void BotRoleSlotBootsAreCountedWithoutAManualMark()
    {
        var enemy = Enemy(position: GamePositions.Bottom, spellTwo: SummonerSpells.Heal, roleQuestItemId: 3158);
        var engine = Reconciled(100, enemy);

        Assert.True(engine.IsBotQuestReported(enemy));
        Assert.Equal(10, engine.HasteFor(enemy));
        engine.Click(enemy, SpellSlot.One, 100, T0);
        Assert.Equal(300d / 1.10, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void BotManualMarkUsesTheLastHasteBootsSeen()
    {
        var withBoots = Enemy(
            position: GamePositions.Bottom,
            spellTwo: SummonerSpells.Heal,
            items: new[] { 3158 },
            champion: "Caitlyn");
        var engine = Reconciled(100, withBoots);

        var withoutBoots = withBoots with { ItemIds = Array.Empty<int>() };
        engine.Reconcile(Snapshot(110, withoutBoots), new[] { withoutBoots });
        Assert.Equal(0, engine.HasteFor(withoutBoots));

        engine.SetBotQuestMark(withoutBoots, true, 120);
        Assert.Equal(10, engine.HasteFor(withoutBoots));
        engine.Click(withoutBoots, SpellSlot.One, 120, T0.AddSeconds(20));
        Assert.Equal(300d / 1.10, Assert.Single(engine.Usages).DurationSeconds, 3);

        engine.SetBotQuestMark(withoutBoots, false, 130);
        Assert.Equal(0, engine.HasteFor(withoutBoots));
    }

    [Fact]
    public void BotRewardStillFallsBackToTheLastHasteBoots()
    {
        var withBoots = Enemy(
            position: GamePositions.Bottom,
            spellTwo: SummonerSpells.Heal,
            items: new[] { 3158 },
            champion: "Caitlyn");
        var engine = Reconciled(100, withBoots);

        var withReward = withBoots with { ItemIds = Array.Empty<int>(), RoleQuestItemId = RoleQuestRules.BotQuestItemId };
        engine.Reconcile(Snapshot(110, withReward), new[] { withReward });

        Assert.True(engine.IsBotQuestReported(withReward));
        Assert.Equal(10, engine.HasteFor(withReward));
    }

    [Fact]
    public void BootsAreNotDoubleCountedWhenInventoryAndRoleSlotAgree()
    {
        var enemy = Enemy(
            position: GamePositions.Bottom,
            spellTwo: SummonerSpells.Heal,
            items: new[] { 3158 },
            roleQuestItemId: 3158);
        var engine = Reconciled(100, enemy);

        Assert.Equal(10, engine.HasteFor(enemy));
    }

    [Fact]
    public void ReportedRewardAppearingMidMatchRecomputesRunningTeleport()
    {
        var enemy = Enemy(level: 10);
        var engine = Reconciled(700, enemy);
        engine.Click(enemy, SpellSlot.Two, 700, T0);

        var rewarded = enemy with { RoleQuestItemId = RoleQuestRules.TopQuestItemId };
        engine.Reconcile(Snapshot(710, rewarded), new[] { rewarded });

        var usage = Assert.Single(engine.Usages);
        Assert.Equal(700d, usage.StartedAtGameTime, 3);
        Assert.Equal(210d, usage.DurationSeconds, 3);
    }

    [Fact]
    public void RoleQuestMarksArePrunedWhenTheEnemyLeavesTheRoster()
    {
        var enemy = Enemy();
        var engine = Reconciled(100, enemy);
        engine.SetTopQuestMark(enemy, true, 100);
        Assert.True(engine.IsTopQuestComplete(enemy));

        engine.Reconcile(Snapshot(110), Array.Empty<PlayerState>());

        Assert.False(engine.IsTopQuestComplete(enemy));
        Assert.True(engine.RoleQuestsEnabled);
    }

    [Fact]
    public void ClearResetsRoleQuestState()
    {
        var enemy = Enemy();
        var engine = Reconciled(100, enemy);
        engine.SetTopQuestMark(enemy, true, 100);

        engine.Clear();

        Assert.False(engine.RoleQuestsEnabled);
        Assert.False(engine.IsTopQuestComplete(enemy));
    }
}
