using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Tests.LiveClient;

public sealed class LiveClientDataParserTests
{
    private static string FixturePath(string name) =>
        System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private static MatchSnapshot ParseFixture(string name) =>
        LiveClientDataParser.TryParse(File.ReadAllText(FixturePath(name)))
        ?? throw new InvalidOperationException($"Fixture '{name}' failed to parse.");

    [Fact]
    public void ParsesRiotPublishedSample()
    {
        var snapshot = ParseFixture("riot-liveclientdata-sample.json");

        Assert.Equal("CLASSIC", snapshot.GameMode);
        Assert.Equal(11, snapshot.MapNumber);
        Assert.True(snapshot.IsSupportedMode);

        var player = Assert.Single(snapshot.Players);
        Assert.Equal("Annie", player.ChampionName);
        Assert.Equal("Annie", player.ChampionImageKey);
        Assert.Equal("ORDER", player.Team);
        Assert.Equal("SummonerFlash", player.SpellOneId);
        Assert.Equal("SummonerDot", player.SpellTwoId);
        Assert.Equal(8100, player.Runes.PrimaryTreeId);
        Assert.Equal(8200, player.Runes.SecondaryTreeId);
        Assert.Empty(player.ItemIds);
    }

    [Fact]
    public void ParsesFullTenPlayerRiftMatch()
    {
        var snapshot = ParseFixture("rift-10-player.json");

        Assert.Equal(10, snapshot.Players.Count);
        Assert.Equal(640d, snapshot.GameTime, 3);

        var enemies = snapshot.Players.Where(p => p.Team == "CHAOS").ToList();
        Assert.Equal(5, enemies.Count);
        Assert.Contains(enemies, p => p.ChampionName == "Darius" && p.ItemIds.Contains(3158));
        Assert.Contains(enemies, p => p.ChampionName == "Viktor" && p.SpellTwoId == "SummonerBoost");
        Assert.All(enemies, p => Assert.Equal("SummonerFlash", p.SpellOneId));
    }

    [Fact]
    public void SpellIdentityComesFromRawDisplayNameSoLocalizedDisplayNameIsIrrelevant()
    {
        const string json = """
        {
          "allPlayers": [{
            "championName": "Ahri",
            "team": "CHAOS",
            "summonerSpells": {
              "summonerSpellOne": { "displayName": "\u00c9clair", "rawDisplayName": "GeneratedTip_SummonerSpell_SummonerFlash_DisplayName" },
              "summonerSpellTwo": { "displayName": "Briquet", "rawDisplayName": "GeneratedTip_SummonerSpell_SummonerDot_DisplayName" }
            }
          }],
          "gameData": { "gameMode": "CLASSIC", "mapNumber": 11, "gameTime": 12.5 }
        }
        """;

        var snapshot = LiveClientDataParser.TryParse(json);

        Assert.NotNull(snapshot);
        var player = Assert.Single(snapshot!.Players);
        Assert.Equal("SummonerFlash", player.SpellOneId);
        Assert.Equal("SummonerDot", player.SpellTwoId);
    }

    [Fact]
    public void ChampionImageKeyComesFromRawChampionNameSoLocalizedNameIsIrrelevant()
    {
        const string json = """
        {
          "allPlayers": [{
            "championName": "李青",
            "rawChampionName": "game_character_displayname_LeeSin",
            "team": "CHAOS"
          }],
          "gameData": { "gameMode": "CLASSIC", "mapNumber": 11, "gameTime": 12.5 }
        }
        """;

        var snapshot = LiveClientDataParser.TryParse(json);

        Assert.NotNull(snapshot);
        var player = Assert.Single(snapshot!.Players);
        Assert.Equal("李青", player.ChampionName);
        Assert.Equal("LeeSin", player.ChampionImageKey);
    }

    [Fact]
    public void JannaRawChampionNameResolvesToItsDataDragonAssetKey()
    {
        const string json = """
        {
          "allPlayers": [{
            "championName": "Janna",
            "rawChampionName": "game_character_displayname_Janna",
            "team": "CHAOS"
          }],
          "gameData": { "gameMode": "CLASSIC", "mapNumber": 11, "gameTime": 12.5 }
        }
        """;

        var snapshot = LiveClientDataParser.TryParse(json);

        Assert.NotNull(snapshot);
        var player = Assert.Single(snapshot!.Players);
        Assert.Equal("Janna", player.ChampionName);
        Assert.Equal("Janna", player.ChampionImageKey);
    }

    [Fact]
    public void MalformedRawChampionNameLeavesImageKeyMissing()
    {
        const string json = """
        {
          "allPlayers": [{
            "championName": "Lee Sin",
            "rawChampionName": "LeeSin",
            "team": "CHAOS"
          }],
          "gameData": { "gameMode": "CLASSIC", "mapNumber": 11, "gameTime": 12.5 }
        }
        """;

        var snapshot = LiveClientDataParser.TryParse(json);

        Assert.NotNull(snapshot);
        var player = Assert.Single(snapshot!.Players);
        Assert.Null(player.ChampionImageKey);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    public void MalformedPayloadReturnsNullOrEmpty(string json)
    {
        var snapshot = LiveClientDataParser.TryParse(json);

        if (json == "[]")
        {
            Assert.NotNull(snapshot);
            Assert.Empty(snapshot!.Players);
            return;
        }

        Assert.Null(snapshot);
    }

    [Fact]
    public void MissingOptionalFieldsDegradeWithoutThrowing()
    {
        const string json = """
        { "allPlayers": [ { "championName": "Sett" } ], "gameData": { "gameMode": "CLASSIC", "mapNumber": 11 } }
        """;

        var snapshot = LiveClientDataParser.TryParse(json);

        Assert.NotNull(snapshot);
        var player = Assert.Single(snapshot!.Players);
        Assert.Equal("Sett", player.ChampionName);
        Assert.Null(player.ChampionImageKey);
        Assert.Null(player.SpellOneId);
        Assert.Null(player.SpellTwoId);
        Assert.Empty(player.ItemIds);
        Assert.Null(player.Runes.PrimaryTreeId);
        Assert.Equal(0d, snapshot.GameTime);
    }

    [Theory]
    [InlineData("GeneratedTip_SummonerSpell_SummonerFlash_DisplayName", "SummonerFlash")]
    [InlineData("GeneratedTip_SummonerSpell_SummonerTeleport_DisplayName", "SummonerTeleport")]
    [InlineData("GeneratedTip_Champion_Flash_DisplayName", null)]
    [InlineData("SummonerFlash", null)]
    public void RawDisplayNameParsingIsStrict(string raw, string? expected)
    {
        Assert.Equal(expected, SummonerSpellKeys.FromRawDisplayName(raw));
    }

    /// <summary>
    /// Observed in a live Summoner's Rift match. Without canonicalization these spells were reported
    /// as unsupported, which silently made Teleport and Smite untrackable.
    /// </summary>
    [Theory]
    [InlineData("S12_SummonerTeleportUpgrade", "SummonerTeleport")]
    [InlineData("SummonerTeleportUpgrade", "SummonerTeleport")]
    [InlineData("SummonerSmiteAvatarOffensive", "SummonerSmite")]
    [InlineData("SummonerSmiteAvatarDefensive", "SummonerSmite")]
    [InlineData("Summoner_UltBookSmitePlaceholder", "SummonerSmite")]
    [InlineData("SummonerFlash", "SummonerFlash")]
    [InlineData("SummonerDot", "SummonerDot")]
    [InlineData("SummonerBarrier", "SummonerBarrier")]
    [InlineData("SummonerHaste", "SummonerHaste")]
    [InlineData("SummonerBoost", "SummonerBoost")]
    public void SpellVariantsCollapseOntoCanonicalKeys(string rawKey, string expected)
    {
        Assert.Equal(expected, SummonerSpellKeys.Canonicalize(rawKey));
    }

    [Fact]
    public void LiveTeleportVariantResolvesThroughTheFullRawName()
    {
        var key = SummonerSpellKeys.FromRawDisplayName(
            "GeneratedTip_SummonerSpell_S12_SummonerTeleportUpgrade_DisplayName");

        Assert.Equal("SummonerTeleport", key);
        Assert.True(Core.Game.BaseCooldownTable.TryGet(key, out var seconds));
        Assert.Equal(300d, seconds);
    }

    [Fact]
    public void DisplayNameFallbackUsedWhenRawNameMissing()
    {
        Assert.Equal("SummonerHaste", SummonerSpellKeys.Resolve(null, "Ghost"));
        Assert.Null(SummonerSpellKeys.Resolve(null, "Not A Spell"));
    }

    [Fact]
    public void ParsesRoleQuestItemFromNestedObject()
    {
        const string player = """
        {
          "championName": "Darius",
          "team": "CHAOS",
          "roleQuestItem": { "itemID": 1221 }
        }
        """;

        Assert.Equal(1221, ParseRoleQuestItem(player));
    }

    [Fact]
    public void ParsesRoleQuestItemFromNumericRewardProperty()
    {
        const string player = """
        {
          "championName": "Caitlyn",
          "team": "CHAOS",
          "roleBoundItem": 3158
        }
        """;

        Assert.Equal(3158, ParseRoleQuestItem(player));
    }

    [Fact]
    public void ParsesRoleQuestItemFromDeepQuestObject()
    {
        const string player = """
        {
          "championName": "Caitlyn",
          "team": "CHAOS",
          "roleQuest": { "progress": { "itemID": 1207 } }
        }
        """;

        Assert.Equal(1207, ParseRoleQuestItem(player));
    }

    [Fact]
    public void IgnoresNormalInventoryItemsWhenLookingForRoleQuest()
    {
        const string player = """
        {
          "championName": "Darius",
          "team": "CHAOS",
          "items": [ { "itemID": 3158, "count": 1 } ],
          "roleQuestItem": { "itemID": 0 }
        }
        """;

        Assert.Null(ParseRoleQuestItem(player));
    }

    [Fact]
    public void IgnoresUnrelatedNestedItemIds()
    {
        const string player = """
        {
          "championName": "Darius",
          "team": "CHAOS",
          "scores": { "itemID": 3158 }
        }
        """;

        Assert.Null(ParseRoleQuestItem(player));
    }

    private static int? ParseRoleQuestItem(string playerJson)
    {
        var json = $$"""
        {
          "allPlayers": [ {{playerJson}} ],
          "gameData": { "gameMode": "CLASSIC", "mapNumber": 11, "gameTime": 100 }
        }
        """;

        var snapshot = LiveClientDataParser.TryParse(json);
        Assert.NotNull(snapshot);
        return Assert.Single(snapshot!.Players).RoleQuestItemId;
    }
}
