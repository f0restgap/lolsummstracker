namespace LoLSummTracker.Core.LiveClient;

/// <summary>
/// Supplies the current match. Returns <c>null</c> when no match is running, which is the normal
/// state in lobby, in the client, and after the game closes.
/// </summary>
public interface IMatchDataSource
{
    Task<MatchSnapshot?> GetSnapshotAsync(CancellationToken cancellationToken = default);

    /// <summary>Why the last attempt produced nothing, when the source can tell.</summary>
    string? LastFailure => null;
}

/// <summary>
/// Deterministic source for tests and for an offline preview of the overlay.
/// </summary>
public sealed class FakeMatchDataSource : IMatchDataSource
{
    private MatchSnapshot? _next;

    public FakeMatchDataSource(MatchSnapshot? initial = null)
    {
        _next = initial;
    }

    public int CallCount { get; private set; }

    public void SetNext(MatchSnapshot? snapshot) => _next = snapshot;

    public Task<MatchSnapshot?> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        CallCount++;
        return Task.FromResult(_next);
    }
}
