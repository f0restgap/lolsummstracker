namespace LoLSummTracker.Core.LiveClient;

/// <summary>
/// Resolves the locale-independent spell key the game reports, and maps the game's internal spell
/// variants onto the canonical keys used by the cooldown table.
/// </summary>
/// <remarks>
/// <c>summonerSpells</c> entries carry no numeric id, and <c>displayName</c> is localized, so the only
/// stable identifier is <c>rawDisplayName</c>, for example
/// "GeneratedTip_SummonerSpell_SummonerFlash_DisplayName".
/// <para>
/// The game does not always report the canonical key: a live Summoner's Rift match reported
/// <c>S12_SummonerTeleportUpgrade</c> and <c>SummonerSmiteAvatarOffensive</c>. Those variants must map
/// onto the canonical spell, or the most common summoner spells would silently be untrackable, so
/// after exact matches this falls back to spell-family matching.
/// </para>
/// </remarks>
public static class SummonerSpellKeys
{
    private const string Prefix = "GeneratedTip_SummonerSpell_";
    private const string Suffix = "_DisplayName";

    private static readonly Dictionary<string, string> Canonical = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SummonerBarrier"] = "SummonerBarrier",
        ["SummonerBoost"] = "SummonerBoost",
        ["SummonerDot"] = "SummonerDot",
        ["SummonerExhaust"] = "SummonerExhaust",
        ["SummonerFlash"] = "SummonerFlash",
        ["SummonerHaste"] = "SummonerHaste",
        ["SummonerHeal"] = "SummonerHeal",
        ["SummonerSmite"] = "SummonerSmite",
        ["SummonerTeleport"] = "SummonerTeleport",
        ["SummonerSnowball"] = "SummonerSnowball",
        ["SummonerMana"] = "SummonerMana",
    };

    private static readonly (string Marker, string Canonical)[] Families =
    {
        ("Teleport", "SummonerTeleport"),
        ("Smite", "SummonerSmite"),
        ("Flash", "SummonerFlash"),
        ("Barrier", "SummonerBarrier"),
        ("Exhaust", "SummonerExhaust"),
        ("Heal", "SummonerHeal"),
        ("Cleanse", "SummonerBoost"),
        ("Boost", "SummonerBoost"),
        ("Ghost", "SummonerHaste"),
        ("Haste", "SummonerHaste"),
        ("Ignite", "SummonerDot"),
        ("Dot", "SummonerDot"),
        ("Snowball", "SummonerSnowball"),
        ("Mark", "SummonerSnowball"),
        ("Mana", "SummonerMana"),
        ("Clarity", "SummonerMana"),
    };

    private static readonly Dictionary<string, string> DisplayNameFallback = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Barrier"] = "SummonerBarrier",
        ["Cleanse"] = "SummonerBoost",
        ["Exhaust"] = "SummonerExhaust",
        ["Flash"] = "SummonerFlash",
        ["Ghost"] = "SummonerHaste",
        ["Heal"] = "SummonerHeal",
        ["Ignite"] = "SummonerDot",
        ["Smite"] = "SummonerSmite",
        ["Teleport"] = "SummonerTeleport",
        ["Mark"] = "SummonerSnowball",
        ["Clarity"] = "SummonerMana",
    };

    public static string? Resolve(string? rawDisplayName, string? displayName)
    {
        if (!string.IsNullOrEmpty(rawDisplayName))
        {
            var key = FromRawDisplayName(rawDisplayName);
            if (key is not null)
            {
                return key;
            }
        }

        if (!string.IsNullOrEmpty(displayName) && DisplayNameFallback.TryGetValue(displayName, out var fallback))
        {
            return fallback;
        }

        return null;
    }

    /// <summary>
    /// Extracts the raw key and canonicalizes it. Returns <c>null</c> for names that are not summoner
    /// spells at all.
    /// </summary>
    public static string? FromRawDisplayName(string rawDisplayName)
    {
        if (!rawDisplayName.StartsWith(Prefix, StringComparison.Ordinal)
            || !rawDisplayName.EndsWith(Suffix, StringComparison.Ordinal))
        {
            return null;
        }

        var key = rawDisplayName[Prefix.Length..^Suffix.Length];
        return key.Length == 0 ? null : Canonicalize(key);
    }

    /// <summary>
    /// Maps a raw spell key onto its canonical form, accepting the game's variants.
    /// </summary>
    public static string Canonicalize(string rawKey)
    {
        if (Canonical.TryGetValue(rawKey, out var exact))
        {
            return exact;
        }

        foreach (var (marker, canonical) in Families)
        {
            if (rawKey.Contains(marker, StringComparison.OrdinalIgnoreCase))
            {
                return canonical;
            }
        }

        return rawKey;
    }
}
