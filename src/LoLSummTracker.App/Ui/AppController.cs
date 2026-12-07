using System.Windows;
using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;
using LoLSummTracker.Core.Settings;

namespace LoLSummTracker.App.Ui;

/// <summary>
/// Holds the live state the UI renders: settings, the cooldown engine, and the current roster.
/// </summary>
public sealed class AppController : IDisposable
{
    private readonly SettingsStore _store;
    private readonly MatchPoller _poller;
    private readonly SynchronizationContext? _uiContext = SynchronizationContext.Current;
    private IReadOnlyList<PlayerState> _enemies = Array.Empty<PlayerState>();

    public AppController(SettingsStore store, IMatchDataSource source)
    {
        _store = store;
        Settings = store.Load();
        Engine = new CooldownEngine(TimeSpan.FromMilliseconds(Settings.CancelDebounceMs));
        _poller = new MatchPoller(source);
        _poller.Changed += OnPollerChangedHandler;
    }

    private EventHandler<MatchChangedEventArgs> OnPollerChangedHandler => _onPollerChanged ??= (_, _) => OnMatchChanged();

    private EventHandler<MatchChangedEventArgs>? _onPollerChanged;

    public AppSettings Settings { get; private set; }

    public CooldownEngine Engine { get; }

    public MatchStatus Status => _poller.Status;

    public string? LastFailure => _poller.LastFailure;

    public MatchSnapshot? Snapshot => _poller.Current;

    public IReadOnlyList<PlayerState> Enemies => _enemies;

    public bool ShowUpTimes => Settings.ShowUpTimes;

    public event EventHandler? StateChanged;

    public event EventHandler<string>? Notice;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _poller.RunAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
    }

    public void Tick()
    {
        var snapshot = _poller.Current;
        if (snapshot is null || _enemies.Count == 0)
        {
            return;
        }

        Engine.Reconcile(snapshot, _enemies);
        RaiseStateChanged();
    }

    public CellClickResult ClickCell(PlayerState enemy, SpellSlot slot)
    {
        var gameTime = _poller.Current?.GameTime ?? 0;
        var result = Engine.Click(enemy, slot, gameTime, DateTimeOffset.UtcNow);
        RaiseStateChanged();
        return result;
    }

    public CellClickResult ClickItem(PlayerState enemy, int itemId)
    {
        var gameTime = _poller.Current?.GameTime ?? 0;
        var result = Engine.ClickItem(enemy, itemId, gameTime, DateTimeOffset.UtcNow);
        RaiseStateChanged();
        return result;
    }

    public void ToggleRuneHaste(PlayerState enemy)
    {
        var gameTime = _poller.Current?.GameTime ?? 0;
        Engine.SetRuneHasteMark(enemy, !Engine.IsRuneHasteMarked(enemy.Key), gameTime);
        RaiseStateChanged();
    }

    public void ToggleRoleQuest(PlayerState enemy)
    {
        var gameTime = _poller.Current?.GameTime ?? 0;
        if (enemy.IsTop && enemy.HasTeleport)
        {
            Engine.SetTopQuestMark(enemy, !Engine.IsTopQuestComplete(enemy), gameTime);
        }
        else if (enemy.IsBottom)
        {
            Engine.SetBotQuestMark(enemy, !Engine.IsBotQuestComplete(enemy), gameTime);
        }

        RaiseStateChanged();
    }

    public void CompleteRuneCheck()
    {
        Engine.CompleteRuneCheck();
        RaiseStateChanged();
    }

    public void ReopenRuneCheck()
    {
        if (Status != MatchStatus.InMatch || _enemies.Count == 0)
        {
            return;
        }

        Engine.ReopenRuneCheck();
        RaiseStateChanged();
    }

    public void ToggleTimeDisplay()
    {
        Settings.ShowUpTimes = !Settings.ShowUpTimes;
        Settings = Settings.Normalize();
        _store.Save(Settings);
        RaiseStateChanged();
    }

    public void UpdateCancelDebounce(int milliseconds)
    {
        Settings.CancelDebounceMs = milliseconds;
        Settings = Settings.Normalize();
        Engine.CancelDebounce = TimeSpan.FromMilliseconds(Settings.CancelDebounceMs);
        _store.Save(Settings);
        RaiseStateChanged();
    }

    public void SaveOverlayPosition(int x, int y)
    {
        Settings.OverlayX = x;
        Settings.OverlayY = y;
        _store.Save(Settings);
    }

    public void Dispose()
    {
        _poller.Changed -= OnPollerChangedHandler;
    }

    private void OnMatchChanged()
    {
        var snapshot = _poller.Current;
        if (snapshot is null || !snapshot.IsSupportedMode)
        {
            _enemies = Array.Empty<PlayerState>();
            Engine.Clear();
        }
        else
        {
            _enemies = RosterResolver.Resolve(snapshot).Enemies;
        }

        DiagnosticsLog.Write(
            $"match: status={_poller.Status} mode='{snapshot?.GameMode ?? "-"}' map={snapshot?.MapNumber ?? 0} " +
            $"enemies={_enemies.Count} failure='{_poller.LastFailure ?? "none"}'");

        RaiseStateChanged();
    }

    /// <summary>
    /// Polls run on the thread pool, so events are posted to the UI thread before any subscriber
    /// touches WPF objects. Without this the handlers threw off-thread, which killed the polling loop
    /// and froze every displayed timer.
    /// </summary>
    private void RaiseStateChanged()
    {
        if (StateChanged is null)
        {
            return;
        }

        if (_uiContext is null || SynchronizationContext.Current == _uiContext)
        {
            StateChanged.Invoke(this, EventArgs.Empty);
            return;
        }

        _uiContext.Post(_ => StateChanged?.Invoke(this, EventArgs.Empty), null);
    }

    private void RaiseNotice(string message)
    {
        if (Notice is null)
        {
            return;
        }

        if (_uiContext is null || SynchronizationContext.Current == _uiContext)
        {
            Notice.Invoke(this, message);
            return;
        }

        _uiContext.Post(_ => Notice?.Invoke(this, message), null);
    }
}

