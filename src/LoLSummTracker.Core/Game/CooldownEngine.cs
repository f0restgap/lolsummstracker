using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Game;

public enum CellClickResult
{
    /// <summary>A new usage was recorded and the cell started counting down.</summary>
    Started,

    /// <summary>The spell has no known base cooldown, so nothing was recorded.</summary>
    Unsupported,

    /// <summary>A repeat click inside the cancel debounce window; the cooldown keeps running.</summary>
    Ignored,

    /// <summary>The running cooldown was cancelled.</summary>
    Cancelled,
}

/// <summary>
/// A recorded summoner spell usage. The stored value is the up-time on the game clock; remaining
/// time is always derived, so pausing, alt-tabbing, or a stalled poll cannot cause drift.
/// </summary>
public sealed record SpellUsage(
    string PlayerKey,
    SpellSlot Slot,
    string SpellKey,
    double StartedAtGameTime,
    double DurationSeconds,
    DateTimeOffset TriggeredAtUtc)
{
    public double UpAtGameTime => StartedAtGameTime + DurationSeconds;

    public double RemainingSeconds(double gameTime) => Math.Max(0, UpAtGameTime - gameTime);

    public bool IsExpired(double gameTime) => gameTime >= UpAtGameTime;

    public SpellUsage Reanchor(double gameTime) => this with { StartedAtGameTime = gameTime };
}

/// <summary>
/// Tracks enemy summoner spell cooldowns: a click starts one, a repeat click after the debounce
/// cancels it, and expiry is derived from the game clock.
/// </summary>
public sealed class CooldownEngine
{
    private readonly Dictionary<string, SpellUsage> _usages = new(StringComparer.Ordinal);

    public CooldownEngine(TimeSpan? cancelDebounce = null)
    {
        CancelDebounce = cancelDebounce ?? TimeSpan.FromMilliseconds(Settings.AppSettings.DefaultCancelDebounceMs);
    }

    public TimeSpan CancelDebounce { get; set; }

    public IReadOnlyCollection<SpellUsage> Usages => _usages.Values;

    public static string Key(string playerKey, SpellSlot slot) => $"{playerKey}|{slot}";

    public bool TryGetRunning(string playerKey, SpellSlot slot, out SpellUsage usage) =>
        _usages.TryGetValue(Key(playerKey, slot), out usage!) && usage is not null;

    public double RemainingSeconds(string playerKey, SpellSlot slot, double gameTime) =>
        TryGetRunning(playerKey, slot, out var usage) ? usage.RemainingSeconds(gameTime) : 0;

    public CellClickResult Click(PlayerState enemy, SpellSlot slot, double gameTime, DateTimeOffset nowUtc)
    {
        var key = Key(enemy.Key, slot);

        if (_usages.TryGetValue(key, out var running))
        {
            if (nowUtc - running.TriggeredAtUtc < CancelDebounce)
            {
                return CellClickResult.Ignored;
            }

            _usages.Remove(key);
            return CellClickResult.Cancelled;
        }

        var spellKey = enemy.SpellId(slot);
        if (!BaseCooldownTable.TryGet(spellKey, out var baseSeconds))
        {
            return CellClickResult.Unsupported;
        }

        var haste = SummonerHasteRules.Total(enemy);
        var duration = SummonerHasteRules.EffectiveCooldown(baseSeconds, haste);

        _usages[key] = new SpellUsage(enemy.Key, slot, spellKey!, gameTime, duration, nowUtc);
        return CellClickResult.Started;
    }

    /// <summary>
    /// Drops expired, stale, or vanished usages and re-anchors any usage left in the future by a
    /// clock jump, so the clock is the single source of truth.
    /// </summary>
    public void Reconcile(MatchSnapshot snapshot, IEnumerable<PlayerState> enemies)
    {
        // Index assignment rather than ToDictionary: duplicate keys must never throw here, because
        // this runs from a UI timer and an exception would kill the overlay mid-match.
        var byKey = new Dictionary<string, PlayerState>(StringComparer.Ordinal);
        foreach (var enemy in enemies)
        {
            byKey[enemy.Key] = enemy;
        }

        var gameTime = snapshot.GameTime;

        foreach (var pair in _usages.ToList())
        {
            var usage = pair.Value;

            if (!byKey.TryGetValue(usage.PlayerKey, out var enemy))
            {
                _usages.Remove(pair.Key);
                continue;
            }

            // Unsealed Spellbook and similar effects replace a spell mid-match; the old timer is
            // meaningless once the slot holds a different spell.
            if (!string.Equals(enemy.SpellId(usage.Slot), usage.SpellKey, StringComparison.Ordinal))
            {
                _usages.Remove(pair.Key);
                continue;
            }

            if (usage.IsExpired(gameTime))
            {
                _usages.Remove(pair.Key);
                continue;
            }

            if (usage.StartedAtGameTime > gameTime)
            {
                _usages[pair.Key] = usage.Reanchor(gameTime);
            }
        }
    }

    public void Cancel(string playerKey, SpellSlot slot) => _usages.Remove(Key(playerKey, slot));

    public void Clear() => _usages.Clear();
}
