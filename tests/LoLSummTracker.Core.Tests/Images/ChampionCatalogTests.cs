using LoLSummTracker.Core.Images;

namespace LoLSummTracker.Core.Tests.Images;

public sealed class ChampionCatalogTests
{
    private const string Sample = """
    {
      "type": "champion",
      "version": "16.23.1",
      "data": {
        "Aatrox": { "id": "Aatrox", "key": "266", "name": "Aatrox" },
        "LeeSin": { "id": "LeeSin", "key": "64", "name": "Lee Sin" },
        "Kaisa": { "id": "Kaisa", "key": "145", "name": "Kai'Sa" },
        "Nunu": { "id": "Nunu", "key": "20", "name": "Nunu & Willump" },
        "Wukong": { "id": "MonkeyKing", "key": "62", "name": "Wukong" },
        "Janna": { "id": "Janna", "key": "40", "name": "Janna" }
      }
    }
    """;

    [Fact]
    public void ParsesVersionAndChampions()
    {
        var catalog = ChampionCatalog.FromJson(Sample);

        Assert.Equal("16.23.1", catalog.Version);
        Assert.True(catalog.Count >= 5, $"expected at least 5 name mappings, saw {catalog.Count}");
    }

    [Theory]
    [InlineData("Lee Sin", "LeeSin")]
    [InlineData("Kai'Sa", "Kaisa")]
    [InlineData("Nunu & Willump", "Nunu")]
    [InlineData("Wukong", "MonkeyKing")]
    [InlineData("Aatrox", "Aatrox")]
    [InlineData("Janna", "Janna")]
    public void ResolvesDisplayNamesToAssetKeys(string displayName, string expected)
    {
        Assert.Equal(expected, ChampionCatalog.FromJson(Sample).ResolveImageKey(displayName));
    }

    [Fact]
    public void UnknownChampionFallsBackToANormalisedName()
    {
        Assert.Equal("BrandNewChamp", ChampionCatalog.FromJson(Sample).ResolveImageKey("Brand-New Champ"));
    }

    [Theory]
    [InlineData("game_character_displayname_LeeSin", "LeeSin")]
    [InlineData("game_character_displayname_Kaisa", "Kaisa")]
    [InlineData("game_character_displayname_Janna", "Janna")]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("LeeSin", null)]
    [InlineData("game_character_displayname_", null)]
    [InlineData("game_character_displayname_   ", null)]
    public void ExtractsAssetKeyFromRawChampionName(string? raw, string? expected)
    {
        Assert.Equal(expected, ChampionCatalog.AssetKeyFromRawChampionName(raw));
    }

    [Fact]
    public void ExplicitAssetKeyWinsOverLocalizedDisplayName()
    {
        var catalog = ChampionCatalog.FromJson(Sample);

        Assert.Equal("LeeSin", catalog.ResolveImageKey("李青", "LeeSin"));
    }

    [Fact]
    public void MissingAssetKeyFallsBackToLocalizedLookup()
    {
        var catalog = ChampionCatalog.FromJson(Sample);

        Assert.Equal("LeeSin", catalog.ResolveImageKey("Lee Sin", null));
        Assert.Equal("LeeSin", catalog.ResolveImageKey("Lee Sin", ""));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not json")]
    public void MalformedInputYieldsAnEmptyCatalog(string json)
    {
        Assert.Equal(0, ChampionCatalog.FromJson(json).Count);
    }

    [Fact]
    public void EmptyCatalogStillNormalises()
    {
        Assert.Equal("LeeSin", ChampionCatalog.Empty.ResolveImageKey("Lee Sin"));
        Assert.Null(ChampionCatalog.Empty.ResolveImageKey("   "));
    }

    [Fact]
    public void ImageUrlsAreDataDragonPaths()
    {
        Assert.Equal(
            "https://ddragon.leagueoflegends.com/cdn/16.23.1/img/champion/LeeSin.png",
            DataDragonUrls.ChampionSquare("16.23.1", "LeeSin"));
        Assert.Equal(
            "https://ddragon.leagueoflegends.com/cdn/16.23.1/data/en_US/champion.json",
            DataDragonUrls.ChampionData("16.23.1"));
        Assert.Equal(
            "https://ddragon.leagueoflegends.com/cdn/16.23.1/img/spell/SummonerFlash.png",
            DataDragonUrls.SpellIcon("16.23.1", "SummonerFlash"));
        Assert.Equal(
            "https://ddragon.leagueoflegends.com/cdn/16.23.1/img/item/1220.png",
            DataDragonUrls.ItemIcon("16.23.1", 1220));
    }
}
