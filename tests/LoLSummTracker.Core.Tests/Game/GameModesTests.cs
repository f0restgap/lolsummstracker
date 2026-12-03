using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Tests.Game;

public sealed class GameModesTests
{
    [Theory]
    [InlineData("CLASSIC", 11, true)]        // Summoner's Rift, matchmade / custom / Co-op vs AI
    [InlineData("classic", 11, true)]
    [InlineData("PRACTICETOOL", 11, true)]   // same cooldown values as Classic
    [InlineData("ARAM", 12, true)]           // Howling Abyss
    [InlineData("aram", 12, true)]
    [InlineData("URF", 11, false)]           // unpublished mode modifier
    [InlineData("ARURF", 12, false)]
    [InlineData("CHERRY", 30, false)]        // per-round charges, not cooldowns
    [InlineData("ULTBOOK", 11, false)]       // spell slots swap mid-game
    [InlineData("CLASSIC", 12, false)]       // mode and map must agree
    [InlineData("ARAM", 11, false)]
    public void SupportIsDecidedByModeAndMapPair(string mode, int map, bool expected)
    {
        Assert.Equal(expected, GameModes.IsSupported(mode, map));
    }

    [Fact]
    public void UnknownModeIsRejected()
    {
        Assert.False(GameModes.IsSupported(null, 11));
        Assert.False(GameModes.IsSupported("WHATEVER", 99));
    }

    [Theory]
    [InlineData("URF", "modifiers Riot does not publish")]
    [InlineData("CHERRY", "per-round charges")]
    [InlineData("ULTBOOK", "swap")]
    public void RejectionExplainsItself(string mode, string expectedFragment)
    {
        Assert.Contains(expectedFragment, GameModes.DescribeUnsupported(mode, 11), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SnapshotSupportFollowsTheModeTable()
    {
        var aram = new MatchSnapshot("ARAM", 12, 0, Array.Empty<PlayerState>());
        var urf = new MatchSnapshot("URF", 11, 0, Array.Empty<PlayerState>());

        Assert.True(aram.IsSupportedMode);
        Assert.False(urf.IsSupportedMode);
    }

    [Theory]
    [InlineData(SummonerSpells.Mark, 80d)]
    [InlineData(SummonerSpells.Clarity, 240d)]
    public void HowlingAbyssSpellsAreTrackable(string spellKey, double expected)
    {
        Assert.True(BaseCooldownTable.TryGet(spellKey, out var seconds));
        Assert.Equal(expected, seconds);
        Assert.NotNull(SummonerSpells.Token(spellKey));
    }

    [Fact]
    public void AramSpellKeysCanonicalize()
    {
        Assert.Equal("SummonerSnowball", SummonerSpellKeys.Canonicalize("SummonerSnowball"));
        Assert.Equal("SummonerSnowball", SummonerSpellKeys.Canonicalize("SummonerCherryMark"));
        Assert.Equal("SummonerMana", SummonerSpellKeys.Canonicalize("SummonerMana"));
    }
}
