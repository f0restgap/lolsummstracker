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
    /// <summary>The spell's base cooldown at cast, before haste and the Top quest reduction.</summary>
    public double BaseCooldownSeconds { get; init; }

    /// <summary>
    /// Set once a Teleport that started before 10:00 is observed after the transformation, so later
    /// recomputes keep the Unleashed cap instead of restoring the pre-transformation duration.
    /// </summary>
    public double? UnleashedCapBaseSeconds { get; init; }

    public double UpAtGameTime => StartedAtGameTime + DurationSeconds;

    public double RemainingSeconds(double gameTime) => Math.Max(0, UpAtGameTime - gameTime);

    public bool IsExpired(double gameTime) => gameTime >= UpAtGameTime;

    public SpellUsage Reanchor(double gameTime) => this with { StartedAtGameTime = gameTime };
}

/// <summary>
/// A recorded tracked-item usage. Like a spell usage, the stored value is the up-time on the game
/// clock, so remaining time is derived and cannot drift.
/// </summary>
public sealed record ItemUsage(
    string PlayerKey,
    int ItemId,
    double StartedAtGameTime,
    double DurationSeconds,
    DateTimeOffset TriggeredAtUtc)
{
    /// <summary>The item's base cooldown at cast, before item haste.</summary>
    public double BaseCooldownSeconds { get; init; }

    public double UpAtGameTime => StartedAtGameTime + DurationSeconds;

    public double RemainingSeconds(double gameTime) => Math.Max(0, UpAtGameTime - gameTime);

    public bool IsExpired(double gameTime) => gameTime >= UpAtGameTime;

    public ItemUsage Reanchor(double gameTime) => this with { StartedAtGameTime = gameTime };
}

/// <summary>
/// Tracks enemy summoner spell cooldowns: a click starts one, a repeat click after the debounce
/// cancels it, and expiry is derived from the game clock. Tracked items follow the same click-driven
/// lifecycle but are keyed by item id rather than a spell slot.
/// </summary>
public sealed class CooldownEngine
{
    private readonly Dictionary<string, SpellUsage> _usages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ItemUsage> _itemUsages = new(StringComparer.Ordinal);
    private readonly List<int> _reservedItemIds = new();
    private readonly HashSet<string> _runeHasteMarks = new(StringComparer.Ordinal);
    private readonly HashSet<string> _topQuestMarks = new(StringComparer.Ordinal);
    private readonly HashSet<string> _botQuestMarks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _lastHasteBoots = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _roleQuestSignatures = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _levelOverrides = new(StringComparer.Ordinal);

    public CooldownEngine(TimeSpan? cancelDebounce = null)
    {
        CancelDebounce = cancelDebounce ?? TimeSpan.FromMilliseconds(Settings.AppSettings.DefaultCancelDebounceMs);
    }

    public TimeSpan CancelDebounce { get; set; }

    public IReadOnlyCollection<SpellUsage> Usages => _usages.Values;

    public IReadOnlyCollection<ItemUsage> ItemUsages => _itemUsages.Values;

    /// <summary>
    /// Tracked item ids whose column has been reserved for the current match, in catalog order.
    /// Once reserved, an item stays reserved until the match ends, so the overlay width does not
    /// change on every purchase or sale.
    /// </summary>
    public IReadOnlyList<int> ReservedItemIds => _reservedItemIds;

    public bool IsRuneCheckComplete { get; private set; }

    /// <summary>Role quests are available only where Summoner's Rift assigns positions.</summary>
    public bool RoleQuestsEnabled { get; private set; }

    public bool IsRuneHasteMarked(string playerKey) => _runeHasteMarks.Contains(playerKey);

    /// <summary>
    /// The level used for an enemy's Teleport cooldown: the user's manual override when set,
    /// otherwise the level the game reports. Zero means the level is not known yet.
    /// </summary>
    public int LevelFor(PlayerState enemy) =>
        _levelOverrides.TryGetValue(enemy.Key, out var level) ? level : enemy.Level;

    public bool HasLevelOverride(string playerKey) => _levelOverrides.ContainsKey(playerKey);

    /// <summary>
    /// Sets or clears the level Teleport's cooldown uses, then re-derives that enemy's running
    /// Teleport timers from their original start, because the base cooldown moved with the level.
    /// </summary>
    public void SetLevelOverride(PlayerState enemy, int? level, double gameTime)
    {
        if (level is int value)
        {
            _levelOverrides[enemy.Key] = Math.Clamp(value, 1, TeleportCooldownRules.MaxChampionLevel);
        }
        else
        {
            _levelOverrides.Remove(enemy.Key);
        }

        ReDeriveTeleportBases(enemy);
        RecomputeUsages(enemy, gameTime);
    }

    public static string Key(string playerKey, SpellSlot slot) => $"{playerKey}|{slot}";

    public bool TryGetRunning(string playerKey, SpellSlot slot, out SpellUsage usage) =>
        _usages.TryGetValue(Key(playerKey, slot), out usage!) && usage is not null;

    public double RemainingSeconds(string playerKey, SpellSlot slot, double gameTime) =>
        TryGetRunning(playerKey, slot, out var usage) ? usage.RemainingSeconds(gameTime) : 0;

    public static string ItemKey(string playerKey, int itemId) => $"{playerKey}|item:{itemId}";

    public bool TryGetRunningItem(string playerKey, int itemId, out ItemUsage usage) =>
        _itemUsages.TryGetValue(ItemKey(playerKey, itemId), out usage!) && usage is not null;

    public double RemainingItemSeconds(string playerKey, int itemId, double gameTime) =>
        TryGetRunningItem(playerKey, itemId, out var usage) ? usage.RemainingSeconds(gameTime) : 0;

    /// <summary>
    /// Starts or cancels a tracked item's cooldown. The game never reports item activation, so a
    /// click is the only start; ownership only decides whether the item can be tracked at all.
    /// </summary>
    public CellClickResult ClickItem(PlayerState enemy, int itemId, double gameTime, DateTimeOffset nowUtc)
    {
        var key = ItemKey(enemy.Key, itemId);

        if (_itemUsages.TryGetValue(key, out var running))
        {
            if (nowUtc - running.TriggeredAtUtc < CancelDebounce)
            {
                return CellClickResult.Ignored;
            }

            _itemUsages.Remove(key);
            return CellClickResult.Cancelled;
        }

        if (!enemy.ItemIds.Contains(itemId) || !TrackedItemTable.TryGet(itemId, out var baseSeconds))
        {
            return CellClickResult.Unsupported;
        }

        var duration = ItemHasteRules.EffectiveCooldown(baseSeconds, ItemHasteFor(enemy));
        _itemUsages[key] = new ItemUsage(enemy.Key, itemId, gameTime, duration, nowUtc)
        {
            BaseCooldownSeconds = baseSeconds,
        };
        return CellClickResult.Started;
    }

    /// <summary>Item haste for the enemy, including the Cosmic Insight rune mark.</summary>
    public int ItemHasteFor(PlayerState enemy) =>
        ItemHasteRules.FromRuneMark(IsRuneHasteMarked(enemy.Key));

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
        if (slot == SpellSlot.Three && !RoleQuestsEnabled)
        {
            return CellClickResult.Unsupported;
        }

        if (!TryResolveBaseAtCast(enemy, spellKey, gameTime, out var baseSeconds))
        {
            return CellClickResult.Unsupported;
        }

        var effectiveBase = TeleportCooldownRules.IsUnleashed(spellKey, gameTime)
            ? TeleportCooldownRules.ApplyTopQuestUpgrade(baseSeconds, IsTopQuestComplete(enemy))
            : baseSeconds;
        var duration = SummonerHasteRules.EffectiveCooldown(effectiveBase, HasteFor(enemy));

        _usages[key] = new SpellUsage(enemy.Key, slot, spellKey!, gameTime, duration, nowUtc)
        {
            BaseCooldownSeconds = baseSeconds,
        };
        return CellClickResult.Started;
    }

    private bool TryResolveBaseAtCast(
        PlayerState enemy,
        string? spellKey,
        double gameTime,
        out double baseSeconds)
    {
        if (string.Equals(spellKey, SummonerSpells.Teleport, StringComparison.Ordinal))
        {
            baseSeconds = TeleportCooldownRules.BaseAtCast(gameTime, LevelFor(enemy));
            return true;
        }

        if (BaseCooldownTable.TryGet(spellKey, out baseSeconds))
        {
            return true;
        }

        baseSeconds = 0;
        return false;
    }

    /// <summary>The effective summoner haste, including role-quest items and a frozen rune mark.</summary>
    public int HasteFor(PlayerState enemy)
    {
        var itemIds = RoleQuestsEnabled && GamePositions.IsAssigned(enemy.Position)
            ? RoleQuestRules.EffectiveItemIds(enemy, IsBotQuestComplete(enemy), LastBoots(enemy.Key))
            : enemy.ItemIds;

        return SummonerHasteRules.FromItems(itemIds)
            + (IsRuneHasteMarked(enemy.Key) ? SummonerHasteRules.RuneHaste : 0);
    }

    public bool IsTopQuestReported(PlayerState enemy) =>
        RoleQuestsEnabled && enemy.IsTop && RoleQuestRules.IsTopQuestReported(enemy);

    public bool IsBotQuestReported(PlayerState enemy) =>
        RoleQuestsEnabled && enemy.IsBottom && RoleQuestRules.IsBotQuestReported(enemy);

    public bool IsTopQuestComplete(PlayerState enemy) =>
        RoleQuestsEnabled
        && enemy.IsTop
        && (IsTopQuestReported(enemy) || _topQuestMarks.Contains(enemy.Key));

    public bool IsBotQuestComplete(PlayerState enemy) =>
        RoleQuestsEnabled
        && enemy.IsBottom
        && (IsBotQuestReported(enemy) || _botQuestMarks.Contains(enemy.Key));

    private int? LastBoots(string playerKey) =>
        _lastHasteBoots.TryGetValue(playerKey, out var itemId) ? itemId : null;

    /// <summary>
    /// Marks or unmarks the Top quest for a Top enemy holding Teleport. A reward reported by the game
    /// wins over the mark, and a change re-derives running usages from their original start.
    /// </summary>
    public void SetTopQuestMark(PlayerState enemy, bool marked, double gameTime)
    {
        if (!RoleQuestsEnabled || !enemy.IsTop || !enemy.HasTeleport || IsTopQuestReported(enemy))
        {
            return;
        }

        var changed = marked
            ? _topQuestMarks.Add(enemy.Key)
            : _topQuestMarks.Remove(enemy.Key);

        if (changed)
        {
            ApplyRoleQuestChange(enemy, gameTime);
        }
    }

    /// <summary>
    /// Marks or unmarks the Bot quest. The reward itself is boots relocation, so completion enables
    /// the remembered-boots fallback when the role slot does not expose the boots.
    /// </summary>
    public void SetBotQuestMark(PlayerState enemy, bool marked, double gameTime)
    {
        if (!RoleQuestsEnabled || !enemy.IsBottom || IsBotQuestReported(enemy))
        {
            return;
        }

        var changed = marked
            ? _botQuestMarks.Add(enemy.Key)
            : _botQuestMarks.Remove(enemy.Key);

        if (changed)
        {
            ApplyRoleQuestChange(enemy, gameTime);
        }
    }

    private void ApplyRoleQuestChange(PlayerState enemy, double gameTime)
    {
        _roleQuestSignatures[enemy.Key] = BuildRoleQuestSignature(enemy);
        RecomputeUsages(enemy, gameTime);
    }

    private void RefreshLastHasteBoots(PlayerState enemy)
    {
        if (RoleQuestRules.LastHasteBoots(enemy) is int itemId)
        {
            _lastHasteBoots[enemy.Key] = itemId;
        }
    }

    /// <summary>
    /// The state that re-derives running usages. Only a role quest completing or the role slot
    /// changing should rewrite an in-flight cooldown: the game fixes haste when a spell is cast, so
    /// an ordinary purchase or sale must affect later casts without shortening a running one.
    /// </summary>
    private string BuildRoleQuestSignature(PlayerState enemy) =>
        $"{IsTopQuestComplete(enemy)}|{IsBotQuestComplete(enemy)}|{enemy.RoleQuestItemId}";

    private void ClearRoleQuestState()
    {
        _topQuestMarks.Clear();
        _botQuestMarks.Clear();
        _lastHasteBoots.Clear();
        _roleQuestSignatures.Clear();
    }

    /// <summary>
    /// Marks or unmarks an enemy's rune haste for the current match. Ignored once the rune check is
    /// complete; a change re-derives every running usage of that enemy from its original start.
    /// </summary>
    public void SetRuneHasteMark(PlayerState enemy, bool marked, double gameTime)
    {
        if (IsRuneCheckComplete)
        {
            return;
        }

        var changed = marked
            ? _runeHasteMarks.Add(enemy.Key)
            : _runeHasteMarks.Remove(enemy.Key);

        if (changed)
        {
            RecomputeUsages(enemy, gameTime);
        }
    }

    public void CompleteRuneCheck() => IsRuneCheckComplete = true;

    public void ReopenRuneCheck() => IsRuneCheckComplete = false;

    /// <summary>
    /// Moves an enemy's running Teleport usages onto the base cooldown of the level now in effect.
    /// Only a level change re-derives the base: a level the game reports during an ordinary
    /// cooldown does not reduce that cooldown, because the game fixes it when the spell is cast.
    /// </summary>
    private void ReDeriveTeleportBases(PlayerState enemy)
    {
        var level = LevelFor(enemy);

        foreach (var pair in _usages.ToList())
        {
            var usage = pair.Value;
            if (!string.Equals(usage.PlayerKey, enemy.Key, StringComparison.Ordinal)
                || !string.Equals(usage.SpellKey, SummonerSpells.Teleport, StringComparison.Ordinal))
            {
                continue;
            }

            var updated = usage with
            {
                BaseCooldownSeconds = TeleportCooldownRules.BaseAtCast(usage.StartedAtGameTime, level),
            };

            if (updated.UnleashedCapBaseSeconds is not null)
            {
                updated = updated with { UnleashedCapBaseSeconds = TeleportCooldownRules.UnleashedBase(level) };
            }

            _usages[pair.Key] = updated;
        }
    }

    private void RecomputeUsages(PlayerState enemy, double gameTime)
    {
        var haste = HasteFor(enemy);
        var topQuestComplete = IsTopQuestComplete(enemy);

        foreach (var pair in _usages.ToList())
        {
            var usage = pair.Value;
            if (!string.Equals(usage.PlayerKey, enemy.Key, StringComparison.Ordinal))
            {
                continue;
            }

            if (!TryResolveStoredBase(usage, out var baseSeconds))
            {
                _usages.Remove(pair.Key);
                continue;
            }

            var effectiveBase = TeleportCooldownRules.IsUnleashed(usage.SpellKey, usage.StartedAtGameTime)
                ? TeleportCooldownRules.ApplyTopQuestUpgrade(baseSeconds, topQuestComplete)
                : baseSeconds;
            var duration = SummonerHasteRules.EffectiveCooldown(effectiveBase, haste);
            if (usage.UnleashedCapBaseSeconds is double capBaseSeconds)
            {
                var capEffectiveBase = TeleportCooldownRules.ApplyTopQuestUpgrade(capBaseSeconds, topQuestComplete);
                var capRemaining = SummonerHasteRules.EffectiveCooldown(capEffectiveBase, haste);

                var capUpAt = TeleportCooldownRules.TransformationGameTime + capRemaining;
                duration = Math.Min(duration, Math.Max(0, capUpAt - usage.StartedAtGameTime));
            }

            var updated = usage with
            {
                DurationSeconds = duration,
            };

            if (updated.IsExpired(gameTime))
            {
                _usages.Remove(pair.Key);
            }
            else
            {
                _usages[pair.Key] = updated;
            }
        }

        RecomputeItemUsages(enemy, gameTime);
    }

    private void RecomputeItemUsages(PlayerState enemy, double gameTime)
    {
        var haste = ItemHasteFor(enemy);

        foreach (var pair in _itemUsages.ToList())
        {
            var usage = pair.Value;
            if (!string.Equals(usage.PlayerKey, enemy.Key, StringComparison.Ordinal))
            {
                continue;
            }

            if (!enemy.ItemIds.Contains(usage.ItemId) || !TryResolveStoredItemBase(usage, out var baseSeconds))
            {
                _itemUsages.Remove(pair.Key);
                continue;
            }

            var updated = usage with
            {
                DurationSeconds = ItemHasteRules.EffectiveCooldown(baseSeconds, haste),
            };

            if (updated.IsExpired(gameTime))
            {
                _itemUsages.Remove(pair.Key);
            }
            else
            {
                _itemUsages[pair.Key] = updated;
            }
        }
    }

    private static bool TryResolveStoredBase(SpellUsage usage, out double baseSeconds)
    {
        if (usage.BaseCooldownSeconds > 0)
        {
            baseSeconds = usage.BaseCooldownSeconds;
            return true;
        }

        return BaseCooldownTable.TryGet(usage.SpellKey, out baseSeconds);
    }

    private static bool TryResolveStoredItemBase(ItemUsage usage, out double baseSeconds)
    {
        if (usage.BaseCooldownSeconds > 0)
        {
            baseSeconds = usage.BaseCooldownSeconds;
            return true;
        }

        return TrackedItemTable.TryGet(usage.ItemId, out baseSeconds);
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
        var wasRoleQuestsEnabled = RoleQuestsEnabled;
        RoleQuestsEnabled = RoleQuestRules.IsEnabled(snapshot.GameMode, snapshot.MapNumber);
        ReserveTrackedItems(byKey.Values);

        if (!RoleQuestsEnabled)
        {
            _topQuestMarks.Clear();
            _botQuestMarks.Clear();
            _lastHasteBoots.Clear();

            if (wasRoleQuestsEnabled)
            {
                foreach (var enemy in byKey.Values)
                {
                    RecomputeUsages(enemy, gameTime);
                }

                foreach (var key in _usages.Where(pair => pair.Value.Slot == SpellSlot.Three).Select(pair => pair.Key).ToList())
                {
                    _usages.Remove(key);
                }
            }

            _roleQuestSignatures.Clear();
        }
        else
        {
            foreach (var enemy in byKey.Values)
            {
                if (!GamePositions.IsAssigned(enemy.Position))
                {
                    if (_roleQuestSignatures.Remove(enemy.Key))
                    {
                        RecomputeUsages(enemy, gameTime);
                    }

                    continue;
                }

                RefreshLastHasteBoots(enemy);
                var signature = BuildRoleQuestSignature(enemy);
                if (!_roleQuestSignatures.TryGetValue(enemy.Key, out var previous) || previous != signature)
                {
                    _roleQuestSignatures[enemy.Key] = signature;
                    RecomputeUsages(enemy, gameTime);
                }
            }
        }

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

            if (string.Equals(usage.SpellKey, SummonerSpells.Teleport, StringComparison.Ordinal)
                && usage.StartedAtGameTime < TeleportCooldownRules.TransformationGameTime
                && gameTime >= TeleportCooldownRules.TransformationGameTime
                && usage.UnleashedCapBaseSeconds is null)
            {
                var capBaseSeconds = TeleportCooldownRules.UnleashedBase(LevelFor(enemy));
                var capEffectiveBase = TeleportCooldownRules.ApplyTopQuestUpgrade(
                    capBaseSeconds,
                    IsTopQuestComplete(enemy));
                var capRemaining = SummonerHasteRules.EffectiveCooldown(capEffectiveBase, HasteFor(enemy));

                var capUpAt = TeleportCooldownRules.TransformationGameTime + capRemaining;
                var cappedDuration = Math.Max(0, capUpAt - usage.StartedAtGameTime);
                usage = usage with { UnleashedCapBaseSeconds = capBaseSeconds };
                if (usage.DurationSeconds > cappedDuration)
                {
                    usage = usage with { DurationSeconds = cappedDuration };
                }

                _usages[pair.Key] = usage;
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

        foreach (var pair in _itemUsages.ToList())
        {
            var usage = pair.Value;

            if (!byKey.TryGetValue(usage.PlayerKey, out var enemy)
                || !enemy.ItemIds.Contains(usage.ItemId)
                || !TryResolveStoredItemBase(usage, out _))
            {
                _itemUsages.Remove(pair.Key);
                continue;
            }

            if (usage.IsExpired(gameTime))
            {
                _itemUsages.Remove(pair.Key);
                continue;
            }

            if (usage.StartedAtGameTime > gameTime)
            {
                _itemUsages[pair.Key] = usage.Reanchor(gameTime);
            }
        }

        _runeHasteMarks.RemoveWhere(key => !byKey.ContainsKey(key));
        _topQuestMarks.RemoveWhere(key => !byKey.ContainsKey(key));
        _botQuestMarks.RemoveWhere(key => !byKey.ContainsKey(key));
        foreach (var key in _levelOverrides.Keys.Where(key => !byKey.ContainsKey(key)).ToList())
        {
            _levelOverrides.Remove(key);
        }

        foreach (var key in _lastHasteBoots.Keys.Where(key => !byKey.ContainsKey(key)).ToList())
        {
            _lastHasteBoots.Remove(key);
        }

        foreach (var key in _roleQuestSignatures.Keys.Where(key => !byKey.ContainsKey(key)).ToList())
        {
            _roleQuestSignatures.Remove(key);
        }
    }

    private void ReserveTrackedItems(IEnumerable<PlayerState> enemies)
    {
        var reserved = new HashSet<int>(_reservedItemIds);
        foreach (var enemy in enemies)
        {
            foreach (var itemId in enemy.ItemIds)
            {
                if (TrackedItemTable.IsTracked(itemId))
                {
                    reserved.Add(itemId);
                }
            }
        }

        _reservedItemIds.Clear();
        foreach (var itemId in TrackedItemTable.ItemIds)
        {
            if (reserved.Contains(itemId))
            {
                _reservedItemIds.Add(itemId);
            }
        }
    }

    public void Cancel(string playerKey, SpellSlot slot) => _usages.Remove(Key(playerKey, slot));

    public void CancelItem(string playerKey, int itemId) => _itemUsages.Remove(ItemKey(playerKey, itemId));

    public void Clear()
    {
        _usages.Clear();
        _itemUsages.Clear();
        _reservedItemIds.Clear();
        _runeHasteMarks.Clear();
        _levelOverrides.Clear();
        ClearRoleQuestState();
        IsRuneCheckComplete = false;
        RoleQuestsEnabled = false;
    }
}
