using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;
using LoLSummTracker.Core.Overlay;

namespace LoLSummTracker.Core.Tests.Game;

/// <summary>
/// Regression for a crash reported from a real custom game: two players on one team with the same
/// champion produced duplicate tracking keys, and <c>CooldownEngine.Reconcile</c> threw
/// <c>ArgumentException: An item with the same key has already been added. Key: ORDER:Corki</c>
/// inside a UI timer tick, terminating the process.
/// </summary>
public sealed class DuplicateChampionTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private const string TwoCorkisJson = """
    {
      "activePlayer": { "riotId": "Me#EUW" },
      "allPlayers": [
        { "championName": "Corki", "team": "ORDER", "position": "MIDDLE", "riotId": "Me#EUW",
          "summonerSpells": { "summonerSpellOne": { "rawDisplayName": "GeneratedTip_SummonerSpell_SummonerFlash_DisplayName" } } },
        { "championName": "Corki", "team": "ORDER", "position": "BOTTOM", "riotId": "Ally#EUW",
          "summonerSpells": { "summonerSpellOne": { "rawDisplayName": "GeneratedTip_SummonerSpell_SummonerFlash_DisplayName" } } },
        { "championName": "Corki", "team": "CHAOS", "position": "TOP", "riotId": "Enemy1#EUW",
          "summonerSpells": { "summonerSpellOne": { "rawDisplayName": "GeneratedTip_SummonerSpell_SummonerFlash_DisplayName" } } },
        { "championName": "Corki", "team": "CHAOS", "position": "JUNGLE", "riotId": "Enemy2#EUW",
          "summonerSpells": { "summonerSpellOne": { "rawDisplayName": "GeneratedTip_SummonerSpell_SummonerFlash_DisplayName" } } }
      ],
      "gameData": { "gameMode": "CLASSIC", "mapNumber": 11, "gameTime": 600 }
    }
    """;

    private const string BotsWithoutRiotIdJson = """
    {
      "activePlayer": { "summonerName": "Me" },
      "allPlayers": [
        { "championName": "Corki", "team": "ORDER", "summonerName": "Me" },
        { "championName": "Corki", "team": "CHAOS", "summonerName": "Corki" },
        { "championName": "Corki", "team": "CHAOS", "summonerName": "Corki" }
      ],
      "gameData": { "gameMode": "CLASSIC", "mapNumber": 11, "gameTime": 600 }
    }
    """;

    [Fact]
    public void ParserGivesEveryPlayerADistinctKeyEvenWithIdenticalChampions()
    {
        var snapshot = LiveClientDataParser.TryParse(TwoCorkisJson)!;

        Assert.Equal(4, snapshot.Players.Count);
        Assert.Equal(4, snapshot.Players.Select(p => p.Key).Distinct().Count());
    }

    [Fact]
    public void ParserDisambiguatesBotsWhoseNamesAlsoCollide()
    {
        var snapshot = LiveClientDataParser.TryParse(BotsWithoutRiotIdJson)!;

        Assert.Equal(3, snapshot.Players.Count);
        Assert.Equal(3, snapshot.Players.Select(p => p.Key).Distinct().Count());
    }

    [Fact]
    public void ReconcileDoesNotThrowWhenKeysCollide()
    {
        var engine = new CooldownEngine();
        var snapshot = new MatchSnapshot("CLASSIC", 11, 600, Array.Empty<PlayerState>());
        var twin = Player("Corki", "CHAOS", null);

        // Two records that resolve to the same key, deliberately bypassing parser dedupe.
        var enemies = new[] { twin, twin };

        var exception = Record.Exception(() => engine.Reconcile(snapshot, enemies));

        Assert.Null(exception);
    }

    [Fact]
    public void ClickingOneOfTwoIdenticalChampionsTracksOnlyThatPlayer()
    {
        var snapshot = LiveClientDataParser.TryParse(TwoCorkisJson)!;
        var roster = RosterResolver.Resolve(snapshot);
        var first = roster.Enemies[0];
        var second = roster.Enemies[1];

        var engine = new CooldownEngine();
        engine.Click(first, SpellSlot.One, 600, T0);

        Assert.True(engine.TryGetRunning(first.Key, SpellSlot.One, out _));
        Assert.False(engine.TryGetRunning(second.Key, SpellSlot.One, out _));
    }

    [Fact]
    public void OverlayRendersBothIdenticalChampionsAsSeparateRows()
    {
        var snapshot = LiveClientDataParser.TryParse(TwoCorkisJson)!;
        var roster = RosterResolver.Resolve(snapshot);
        var engine = new CooldownEngine();
        var first = roster.Enemies[0];
        engine.Click(first, SpellSlot.One, 600, T0);

        var view = Present(roster, engine, 600);

        Assert.Equal(2, view.Rows.Count);
        Assert.Equal(2, view.Rows.Select(r => r.PlayerKey).Distinct().Count());
        Assert.Single(view.Rows.Where(r => r.One.IsRunning));
    }

    private static OverlayView Present(MatchRoster roster, CooldownEngine engine, double gameTime) =>
        OverlayPresenter.Build(roster.Enemies, engine, gameTime, MatchStatus.InMatch);

    private static PlayerState Player(string champion, string team, string? summonerName) =>
        new(champion, "TOP", team, false, 1, Array.Empty<int>(),
            new RuneSelection(null, null, null), SummonerSpells.Flash, SummonerSpells.Ignite, summonerName, null);
}
