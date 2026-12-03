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
    [InlineData(SummonerSpells.Cleanse, 240d)]
    [InlineData(SummonerSpells.Ghost, 240d)]
    [InlineData(SummonerSpells.Ignite, 180d)]
    [InlineData(SummonerSpells.Barrier, 180d)]
    public void KnownSpellsStartFromTheBaseTable(string spellKey, double expected)
    {
        Assert.True(BaseCooldownTable.TryGet(spellKey, out var seconds));
        Assert.Equal(expected, seconds);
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

    [Fact]
    public void CosmicInsightAloneShortensTheCooldown()
    {
        var engine = new CooldownEngine();

        engine.Click(Enemy(primaryTree: 8100, secondaryTree: 8300), SpellSlot.One, 100, T0);

        Assert.Equal(300d / 1.18, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void InspirationAsPrimaryTreeAlsoCounts()
    {
        var engine = new CooldownEngine();

        engine.Click(Enemy(primaryTree: 8300, secondaryTree: 8400), SpellSlot.One, 100, T0);

        Assert.Equal(300d / 1.18, Assert.Single(engine.Usages).DurationSeconds, 3);
    }

    [Fact]
    public void BootsAndCosmicInsightStack()
    {
        var engine = new CooldownEngine();

        engine.Click(Enemy(items: new[] { 3158 }, secondaryTree: 8300), SpellSlot.One, 100, T0);

        Assert.Equal(300d / 1.28, Assert.Single(engine.Usages).DurationSeconds, 3);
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
}
