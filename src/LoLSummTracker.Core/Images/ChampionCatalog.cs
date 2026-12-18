using System.Text;
using System.Text.Json;

namespace LoLSummTracker.Core.Images;

/// <summary>
/// Maps the champion names the game reports onto Data Dragon's asset keys.
/// </summary>
/// <remarks>
/// Data Dragon image paths use an asset key, not the display name: "Lee Sin" -> "LeeSin",
/// "Kai'Sa" -> "Kaisa", but also irregular ones such as "Nunu &amp; Willump" -> "Nunu". The key comes
/// from Riot's own <c>champion.json</c>; a normalised name is only a fallback for when that data is
/// unavailable.
/// </remarks>
public sealed class ChampionCatalog
{
    private const string RawChampionNamePrefix = "game_character_displayname_";

    private readonly Dictionary<string, string> _byName;

    private ChampionCatalog(string version, Dictionary<string, string> byName)
    {
        Version = version;
        _byName = byName;
    }

    public string Version { get; }

    public int Count => _byName.Count;

    public static ChampionCatalog Empty { get; } =
        new(string.Empty, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// Parses Data Dragon <c>champion.json</c>. Returns <see cref="Empty"/> on malformed input.
    /// </summary>
    public static ChampionCatalog FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Empty;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            var version = root.TryGetProperty("version", out var versionElement)
                ? versionElement.GetString() ?? string.Empty
                : string.Empty;

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
            {
                foreach (var champion in data.EnumerateObject())
                {
                    if (champion.Value.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    var key = champion.Value.TryGetProperty("id", out var idElement)
                        ? idElement.GetString()
                        : champion.Name;
                    var displayName = champion.Value.TryGetProperty("name", out var nameElement)
                        ? nameElement.GetString()
                        : null;

                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }

                    map[champion.Name] = key;
                    if (!string.IsNullOrEmpty(displayName))
                    {
                        map[displayName] = key;
                    }
                }
            }

            return new ChampionCatalog(version, map);
        }
        catch (JsonException)
        {
            return Empty;
        }
    }

    /// <summary>
    /// Extracts the locale-independent Data Dragon asset key from the live client's
    /// <c>rawChampionName</c>, for example "game_character_displayname_LeeSin" -> "LeeSin".
    /// Returns <c>null</c> when the value is absent or not in the expected form.
    /// </summary>
    public static string? AssetKeyFromRawChampionName(string? rawChampionName)
    {
        if (string.IsNullOrEmpty(rawChampionName)
            || !rawChampionName.StartsWith(RawChampionNamePrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var key = rawChampionName[RawChampionNamePrefix.Length..];
        return string.IsNullOrWhiteSpace(key) ? null : key;
    }

    /// <summary>
    /// Resolves the asset key for a champion the game named, preferring an explicit locale-independent
    /// key and falling back to the catalog lookup and then a normalised name.
    /// </summary>
    public string? ResolveImageKey(string championName, string? imageKey = null)
    {
        if (!string.IsNullOrWhiteSpace(imageKey))
        {
            return imageKey;
        }

        if (string.IsNullOrWhiteSpace(championName))
        {
            return null;
        }

        if (_byName.TryGetValue(championName, out var key))
        {
            return key;
        }

        var normalised = Normalize(championName);
        return normalised.Length == 0 ? null : normalised;
    }

    public static string Normalize(string championName)
    {
        var builder = new StringBuilder(championName.Length);
        foreach (var c in championName)
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }
}

public static class DataDragonUrls
{
    public const string Base = "https://ddragon.leagueoflegends.com";

    public static string Versions => $"{Base}/api/versions.json";

    public static string ChampionData(string version) => $"{Base}/cdn/{version}/data/en_US/champion.json";

    public static string ChampionSquare(string version, string imageKey) =>
        $"{Base}/cdn/{version}/img/champion/{imageKey}.png";

    public static string SpellIcon(string version, string spellKey) =>
        $"{Base}/cdn/{version}/img/spell/{spellKey}.png";

    public static string ItemIcon(string version, int itemId) =>
        $"{Base}/cdn/{version}/img/item/{itemId}.png";
}
