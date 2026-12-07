namespace LoLSummTracker.Core.Game;

/// <summary>
/// Enemy items tracked as their own cooldowns. The live API reports ownership in
/// <c>PlayerState.ItemIds</c> but never the item's cooldown or activation, so every timer is started
/// by a manual click; ownership only decides whether a cell exists.
/// </summary>
/// <remarks>
/// Base cooldowns are taken from Riot's Data Dragon <c>item.json</c> for the patch recorded in
/// <see cref="GameVersion"/> (<c>effect.Effect3Amount</c> is the active or passive cooldown). This
/// table is game data, not behavior, and is refreshed each patch. An item absent here is
/// intentionally left untrackable: a wrong timer is worse than no timer.
/// </remarks>
public static class TrackedItemTable
{
    public const string GameVersion = BaseCooldownTable.GameVersion;

    public const int ZhonyasHourglass = 3157;
    public const int GuardianAngel = 3026;

    /// <summary>Stable display order for item columns across the overlay.</summary>
    private static readonly int[] Order = { ZhonyasHourglass, GuardianAngel };

    private static readonly IReadOnlyList<int> ItemOrder = Array.AsReadOnly(Order);

    private static readonly Dictionary<int, double> Classic = new()
    {
        [ZhonyasHourglass] = 120,
        [GuardianAngel] = 300,
    };

    public static IReadOnlyList<int> ItemIds => ItemOrder;

    public static IReadOnlyDictionary<int, double> All => Classic;

    public static bool TryGet(int itemId, out double seconds) =>
        Classic.TryGetValue(itemId, out seconds);

    public static bool IsTracked(int itemId) => Classic.ContainsKey(itemId);
}
