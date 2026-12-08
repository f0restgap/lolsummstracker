using System.Diagnostics;
using LoLSummTracker.Core.Game;

namespace LoLSummTracker.Core.LiveClient;

/// <summary>
/// Stand-in for the game client so the overlay can be exercised over any window (for example
/// Practice Tool) without matchmade games. It returns a fixed Summoner's Rift enemy roster with a
/// game clock that advances in real time.
/// </summary>
/// <remarks>
/// Enabled only when the application is started with <c>--mock</c>. This is a development aid for
/// judging click ergonomics and the composed line; it reports invented players, so it must never be
/// the default source.
/// </remarks>
public sealed class MockMatchDataSource : IMatchDataSource
{
    public const string ActivePlayerRiotId = "Practice Player#MOCK";
    public const double DefaultStartGameTime = 900;

    private readonly double _startGameTime;
    private readonly Func<double> _elapsedSeconds;
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public MockMatchDataSource(double startGameTime = DefaultStartGameTime, Func<double>? elapsedSeconds = null)
    {
        _startGameTime = startGameTime;
        _elapsedSeconds = elapsedSeconds ?? (() => _clock.Elapsed.TotalSeconds);
    }

    public double CurrentGameTime => _startGameTime + _elapsedSeconds();

    public Task<MatchSnapshot?> GetSnapshotAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<MatchSnapshot?>(BuildSnapshot(CurrentGameTime));

    public static MatchSnapshot BuildSnapshot(double gameTime)
    {
        var players = new List<PlayerState>
        {
            // Own team: present so roster resolution has something to match against.
            Player("Garen", "TOP", "ORDER", ActivePlayerRiotId, 8010, 8000, 8400,
                SummonerSpells.Flash, SummonerSpells.Teleport),
            Player("Lee Sin", "JUNGLE", "ORDER", "Ally Lee#MOCK", 8010, 8000, 8300,
                SummonerSpells.Flash, SummonerSpells.Smite),
            Player("Ahri", "MIDDLE", "ORDER", "Ally Ahri#MOCK", 8112, 8100, 8200,
                SummonerSpells.Flash, SummonerSpells.Ignite),
            Player("Jinx", "BOTTOM", "ORDER", "Ally Jinx#MOCK", 8008, 8000, 8200,
                SummonerSpells.Flash, SummonerSpells.Heal),
            Player("Thresh", "UTILITY", "ORDER", "Ally Thresh#MOCK", 8439, 8400, 8300,
                SummonerSpells.Flash, SummonerSpells.Ignite),

            // Enemy team: varied haste and spells so every cell, role-quest control, and timer is
            // exercised. Darius has no Teleport, so the Top quest's third cell is visible.
            Player("Darius", "TOP", "CHAOS", "Enemy Darius#MOCK", 8010, 8000, 8300,
                SummonerSpells.Flash, SummonerSpells.Ignite, items: new[] { 3158, 3026 }),
            Player("Vi", "JUNGLE", "CHAOS", "Enemy Vi#MOCK", 8010, 8000, 8100,
                SummonerSpells.Flash, SummonerSpells.Smite),
            Player("Viktor", "MIDDLE", "CHAOS", "Enemy Viktor#MOCK", 8229, 8200, 8300,
                SummonerSpells.Flash, SummonerSpells.Cleanse, items: new[] { 3171, 3157 }),
            Player("Caitlyn", "BOTTOM", "CHAOS", "Enemy Caitlyn#MOCK", 8021, 8000, 8200,
                SummonerSpells.Flash, SummonerSpells.Heal, roleQuestItemId: 3158),
            Player("Lulu", "UTILITY", "CHAOS", "Enemy Lulu#MOCK", 8465, 8400, 8200,
                SummonerSpells.Flash, SummonerSpells.Teleport, items: new[] { 3158 }),
        };

        return new MatchSnapshot("CLASSIC", 11, gameTime, players)
        {
            ActivePlayerRiotId = ActivePlayerRiotId,
            ActivePlayerSummonerName = "Practice Player",
        };
    }

    private static PlayerState Player(
        string champion,
        string position,
        string team,
        string riotId,
        int keystone,
        int primaryTree,
        int secondaryTree,
        string spellOne,
        string spellTwo,
        int[]? items = null,
        int? roleQuestItemId = null) =>
        new(champion, position, team, false, 9, items ?? Array.Empty<int>(),
            new RuneSelection(keystone, primaryTree, secondaryTree), spellOne, spellTwo,
            riotId.Split('#')[0], riotId)
        {
            RoleQuestItemId = roleQuestItemId,
        };
}
