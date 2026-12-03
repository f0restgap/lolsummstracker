namespace LoLSummTracker.Core.LiveClient;

public enum MatchStatus
{
    /// <summary>No match is running, or the game client is not reachable.</summary>
    Idle,

    /// <summary>A supported match is running and the roster is available.</summary>
    InMatch,

    /// <summary>A match is running on a map or mode this version does not support.</summary>
    UnsupportedMode,
}

public sealed class MatchChangedEventArgs : EventArgs
{
    public MatchChangedEventArgs(MatchSnapshot? snapshot, MatchStatus status)
    {
        Snapshot = snapshot;
        Status = status;
    }

    public MatchSnapshot? Snapshot { get; }

    public MatchStatus Status { get; }
}

/// <summary>
/// Polls the data source on a fixed interval with at most one request in flight, and exposes an
/// explicit no-match state instead of throwing.
/// </summary>
public sealed class MatchPoller
{
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(1);

    private readonly IMatchDataSource _source;
    private readonly TimeSpan _interval;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    public MatchPoller(
        IMatchDataSource source,
        TimeSpan? interval = null,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        _source = source;
        _interval = interval ?? DefaultInterval;
        _delay = delay ?? ((span, token) => Task.Delay(span, token));
    }

    public MatchSnapshot? Current { get; private set; }

    public MatchStatus Status { get; private set; } = MatchStatus.Idle;

    /// <summary>Why the most recent poll produced nothing, when the source can explain.</summary>
    public string? LastFailure => LastPollError ?? _source.LastFailure;

    public event EventHandler<MatchChangedEventArgs>? Changed;

    public async Task<MatchSnapshot?> PollOnceAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = await _source.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        Apply(snapshot);
        return snapshot;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await PollOnceAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // A throwing subscriber must not end polling permanently: the overlay would then
                // freeze on stale data with no visible cause.
                LastPollError = ex.GetType().Name + ": " + ex.Message;
            }

            await _delay(_interval, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Last exception raised while polling, for diagnostics.</summary>
    public string? LastPollError { get; private set; }

    private void Apply(MatchSnapshot? snapshot)
    {
        var status = snapshot switch
        {
            null => MatchStatus.Idle,
            { IsSupportedMode: false } => MatchStatus.UnsupportedMode,
            _ => MatchStatus.InMatch,
        };

        var statusChanged = status != Status;
        Current = snapshot;
        Status = status;

        if (statusChanged)
        {
            Changed?.Invoke(this, new MatchChangedEventArgs(snapshot, status));
        }
    }
}
