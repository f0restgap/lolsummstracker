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
        int? roleQuestItemId = null) =>
        new(champion, position, "CHAOS", false, 9, items ?? Array.Empty<int>(),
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
