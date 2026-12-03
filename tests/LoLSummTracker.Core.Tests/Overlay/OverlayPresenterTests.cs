using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;
using LoLSummTracker.Core.Overlay;

namespace LoLSummTracker.Core.Tests.Overlay;

public sealed class OverlayPresenterTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static PlayerState Enemy(string champion, string position, string position2 = "MIDDLE",
        string spellOne = SummonerSpells.Flash, string spellTwo = SummonerSpells.Ignite) =>
        new(champion, position, "CHAOS", false, 9, Array.Empty<int>(),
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
            Assert.Equal("F", row.One.Token);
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
        Assert.Equal("I", view.Rows[2].Two.Token);
    }

    [Fact]
    public void UnmappedSpellRendersAsUnsupportedRatherThanBlank()
    {
        var enemies = new[] { Enemy("Sett", "TOP", spellOne: "SummonerUnknownSpell") };

        var view = OverlayPresenter.Build(enemies, new CooldownEngine(), 100, MatchStatus.InMatch);

        Assert.Equal(CellState.Unsupported, view.Rows[0].One.State);
        Assert.Equal("?", view.Rows[0].One.Token);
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

    [Theory]
    [InlineData(0d, "0:00")]
    [InlineData(59.2d, "1:00")]
    [InlineData(65d, "1:05")]
    public void RemainingTimeIsCeiledToWholeSeconds(double seconds, string expected)
    {
        Assert.Equal(expected, OverlayPresenter.FormatRemaining(seconds));
    }
}
