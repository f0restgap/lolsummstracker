using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;
using LoLSummTracker.Core.Overlay;

namespace LoLSummTracker.Core.Tests.Overlay;

public sealed class RoleQuestPresenterTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static PlayerState Enemy(
        string champion,
        string position,
        string spellTwo = SummonerSpells.Ignite,
        int[]? items = null,
        int? roleQuestItemId = null,
        int level = 9) =>
        new(champion, position, "CHAOS", false, level, items ?? Array.Empty<int>(),
            new RuneSelection(8010, 8000, 8400), SummonerSpells.Flash, spellTwo, null, null)
        {
            RoleQuestItemId = roleQuestItemId,
        };

    private static CooldownEngine Reconciled(double gameTime, params PlayerState[] enemies)
    {
        var engine = new CooldownEngine();
        engine.Reconcile(new MatchSnapshot("CLASSIC", 11, gameTime, enemies), enemies);
        return engine;
    }

    private static OverlayView Build(CooldownEngine engine, double gameTime, params PlayerState[] enemies) =>
        OverlayPresenter.Build(enemies, engine, gameTime, MatchStatus.InMatch);

    [Fact]
    public void TopEnemyWithTeleportGetsTheTopBadgeAndNoThirdCell()
    {
        var enemy = Enemy("Darius", GamePositions.Top, SummonerSpells.Teleport);
        var engine = Reconciled(100, enemy);

        var row = Assert.Single(Build(engine, 100, enemy).Rows);

        Assert.Null(row.Quest);
        Assert.NotNull(row.RoleQuestBadge);
        Assert.Equal(RoleQuestRules.TopBadgeIconItemId, row.RoleQuestBadge!.IconItemId);
        Assert.False(row.RoleQuestBadge.Complete);
        Assert.True(row.RoleQuestBadge.Interactive);
    }

    [Fact]
    public void TeleportHolderShowsTheLevelItsCooldownUses()
    {
        var enemy = Enemy("Darius", GamePositions.Top, SummonerSpells.Teleport);
        var engine = Reconciled(700, enemy);

        var badge = Assert.Single(Build(engine, 700, enemy).Rows).LevelBadge;

        Assert.NotNull(badge);
        Assert.True(badge!.Known);
        Assert.Equal(9, badge.Level);
    }

    [Fact]
    public void MissingLevelIsShownAsUnknownUntilTheUserSetsOne()
    {
        var enemy = Enemy("Darius", GamePositions.Top, SummonerSpells.Teleport, level: 0);
        var engine = Reconciled(700, enemy);

        Assert.False(Assert.Single(Build(engine, 700, enemy).Rows).LevelBadge!.Known);

        engine.SetLevelOverride(enemy, 4, 700);

        var badge = Assert.Single(Build(engine, 700, enemy).Rows).LevelBadge!;
        Assert.True(badge.Known);
        Assert.Equal(4, badge.Level);
    }

    [Fact]
    public void OnlyHeldTeleportGetsALevelBadge()
    {
        var holdingTeleport = Enemy("Darius", GamePositions.Top, SummonerSpells.Teleport);
        var freeTeleport = Enemy("Sett", GamePositions.Top, SummonerSpells.Ignite);
        var mid = Enemy("Viktor", GamePositions.Middle, SummonerSpells.Ignite);
        var engine = Reconciled(100, holdingTeleport, freeTeleport, mid);

        var rows = Build(engine, 100, holdingTeleport, freeTeleport, mid).Rows;

        Assert.NotNull(rows[0].LevelBadge);

        // The quest's free Teleport is a flat 390 seconds, so its level changes nothing.
        Assert.Null(rows[1].LevelBadge);
        Assert.Null(rows[2].LevelBadge);
    }

    [Fact]
    public void ReportedTopRewardMakesTheBadgeCompleteAndReadOnly()
    {
        var enemy = Enemy("Darius", GamePositions.Top, SummonerSpells.Teleport, roleQuestItemId: 1221);
        var engine = Reconciled(100, enemy);

        var row = Assert.Single(Build(engine, 100, enemy).Rows);

        Assert.True(row.RoleQuestBadge!.Complete);
        Assert.False(row.RoleQuestBadge.Interactive);
    }

    [Fact]
    public void ManuallyCompletedTopBadgeStaysInteractive()
    {
        var enemy = Enemy("Darius", GamePositions.Top, SummonerSpells.Teleport);
        var engine = Reconciled(100, enemy);
        engine.SetTopQuestMark(enemy, true, 100);

        var row = Assert.Single(Build(engine, 100, enemy).Rows);

        Assert.True(row.RoleQuestBadge!.Complete);
        Assert.True(row.RoleQuestBadge.Interactive);
    }

    [Fact]
    public void ManuallyCompletedBotBadgeStaysInteractive()
    {
        var enemy = Enemy("Caitlyn", GamePositions.Bottom, SummonerSpells.Heal);
        var engine = Reconciled(100, enemy);
        engine.SetBotQuestMark(enemy, true, 100);

        var row = Assert.Single(Build(engine, 100, enemy).Rows);

        Assert.True(row.RoleQuestBadge!.Complete);
        Assert.True(row.RoleQuestBadge.Interactive);
    }

    [Fact]
    public void TopEnemyWithoutTeleportGetsTheThirdCellAndNoBadge()
    {
        var enemy = Enemy("Darius", GamePositions.Top);
        var engine = Reconciled(100, enemy);

        var row = Assert.Single(Build(engine, 100, enemy).Rows);

        Assert.Null(row.RoleQuestBadge);
        Assert.NotNull(row.Quest);
        Assert.Equal(SummonerSpells.QuestTeleport, row.Quest!.SpellKey);
        Assert.Equal(RoleQuestRules.TopTeleportIconItemId, row.Quest.ItemIconId);
        Assert.Equal(CellState.Idle, row.Quest.State);
    }

    [Fact]
    public void BotEnemyGetsTheBotBadge()
    {
        var enemy = Enemy("Caitlyn", GamePositions.Bottom, SummonerSpells.Heal);
        var engine = Reconciled(100, enemy);

        var row = Assert.Single(Build(engine, 100, enemy).Rows);

        Assert.Null(row.Quest);
        Assert.NotNull(row.RoleQuestBadge);
        Assert.Equal(RoleQuestRules.BotBadgeIconItemId, row.RoleQuestBadge!.IconItemId);
        Assert.False(row.RoleQuestBadge.Complete);
        Assert.True(row.RoleQuestBadge.Interactive);
    }

    [Fact]
    public void BotRoleSlotBootsMakeTheBadgeCompleteAndReadOnly()
    {
        var enemy = Enemy("Caitlyn", GamePositions.Bottom, SummonerSpells.Heal, roleQuestItemId: 3158);
        var engine = Reconciled(100, enemy);

        var row = Assert.Single(Build(engine, 100, enemy).Rows);

        Assert.True(row.RoleQuestBadge!.Complete);
        Assert.False(row.RoleQuestBadge.Interactive);
    }

    [Theory]
    [InlineData(GamePositions.Middle)]
    [InlineData(GamePositions.Jungle)]
    [InlineData(GamePositions.Utility)]
    public void OtherRolesGetNoBadgeOrThirdCell(string position)
    {
        var enemy = Enemy("Viktor", position);
        var engine = Reconciled(100, enemy);

        var row = Assert.Single(Build(engine, 100, enemy).Rows);

        Assert.Null(row.Quest);
        Assert.Null(row.RoleQuestBadge);
    }

    [Fact]
    public void RoleQuestsAreHiddenWhenDisabled()
    {
        var enemy = Enemy("Darius", GamePositions.Top);
        var engine = new CooldownEngine();

        var row = Assert.Single(Build(engine, 100, enemy).Rows);

        Assert.Null(row.Quest);
        Assert.Null(row.RoleQuestBadge);
    }

    [Fact]
    public void ThirdCellRunsAndFollowsTheDisplayMode()
    {
        var enemy = Enemy("Darius", GamePositions.Top);
        var engine = Reconciled(100, enemy);
        engine.Click(enemy, SpellSlot.Three, 100, T0);

        var remaining = Build(engine, 160, enemy).Rows.Single();
        Assert.Equal(CellState.Running, remaining.Quest!.State);
        Assert.Equal("5:30", remaining.Quest.TimeText);

        var upTime = OverlayPresenter.Build(new[] { enemy }, engine, 160, MatchStatus.InMatch, showUpTimes: true);
        Assert.Equal("8:10", upTime.Rows.Single().Quest!.TimeText);
    }
}
