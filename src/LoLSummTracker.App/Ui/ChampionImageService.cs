using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Windows.Media.Imaging;
using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.Images;

namespace LoLSummTracker.App.Ui;

/// <summary>
/// Loads champion portraits from Data Dragon and caches them on disk, so a portrait is downloaded once
/// per patch. Every failure degrades to <c>null</c>: the overlay shows a placeholder rather than
/// breaking, and the tracker keeps working offline.
/// </summary>
public sealed class ChampionImageService : IDisposable
{
    private const string ResourceRoot = "LoLSummTracker";

    private readonly HttpClient _http;
    private readonly string _cacheRoot;
    private readonly Dictionary<string, BitmapSource?> _memory = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _initGate = new(1, 1);
    private ChampionCatalog? _catalog;

    public ChampionImageService(string? cacheRoot = null, HttpMessageHandler? handler = null)
    {
        _cacheRoot = cacheRoot ?? System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ResourceRoot, "images");

        _http = handler is null
            ? new HttpClient { Timeout = TimeSpan.FromSeconds(10) }
            : new HttpClient(handler, disposeHandler: true);

        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Gankable/1.0 (personal use)");
    }

    public async Task<BitmapSource?> GetAsync(
        string championName,
        string? championImageKey = null,
        CancellationToken cancellationToken = default)
    {
        var memoryKey = string.IsNullOrWhiteSpace(championImageKey)
            ? championName
            : "champion:" + championImageKey;
        if (_memory.TryGetValue(memoryKey, out var cached))
        {
            return cached;
        }

        BitmapSource? image = null;
        try
        {
            var catalog = await EnsureCatalogAsync(cancellationToken).ConfigureAwait(false);
            var key = catalog.ResolveImageKey(championName, championImageKey);
            if (key is not null && catalog.Version.Length > 0)
            {
                image = await LoadOrDownloadAsync(
                    "champions",
                    catalog.Version,
                    key,
                    DataDragonUrls.ChampionSquare(catalog.Version, key),
                    cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or NotSupportedException)
        {
            image = null;
        }

        _memory[memoryKey] = image;
        return image;
    }

    public async Task<BitmapSource?> GetSpellIconAsync(string spellKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(spellKey))
        {
            return null;
        }

        var memoryKey = "spell:" + spellKey;
        if (_memory.TryGetValue(memoryKey, out var cached))
        {
            return cached;
        }

        BitmapSource? image = null;
        try
        {
            var version = await ResolveVersionAsync(cancellationToken).ConfigureAwait(false);
            if (version.Length > 0)
            {
                image = await LoadOrDownloadAsync(
                    "spells",
                    version,
                    spellKey,
                    DataDragonUrls.SpellIcon(version, spellKey),
                    cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or NotSupportedException)
        {
            image = null;
        }

        _memory[memoryKey] = image;
        return image;
    }

    public async Task<BitmapSource?> GetItemIconAsync(int itemId, CancellationToken cancellationToken = default)
    {
        if (itemId <= 0)
        {
            return null;
        }

        var memoryKey = "item:" + itemId.ToString(CultureInfo.InvariantCulture);
        if (_memory.TryGetValue(memoryKey, out var cached))
        {
            return cached;
        }

        BitmapSource? image = null;
        try
        {
            var version = await ResolveVersionAsync(cancellationToken).ConfigureAwait(false);
            if (version.Length > 0)
            {
                image = await LoadOrDownloadAsync(
                    "items",
                    version,
                    itemId.ToString(CultureInfo.InvariantCulture),
                    DataDragonUrls.ItemIcon(version, itemId),
                    cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or NotSupportedException)
        {
            image = null;
        }

        _memory[memoryKey] = image;
        return image;
    }

    public void Dispose()
    {
        _http.Dispose();
        _initGate.Dispose();
    }

    private async Task<ChampionCatalog> EnsureCatalogAsync(CancellationToken cancellationToken)
    {
        if (_catalog is not null)
        {
            return _catalog;
        }

        await _initGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_catalog is not null)
            {
                return _catalog;
            }

            var cachedPath = System.IO.Path.Combine(_cacheRoot, "champion.json");
            var json = await ReadFileAsync(cachedPath, TimeSpan.FromDays(7), cancellationToken).ConfigureAwait(false);

            if (json is null)
            {
                json = await TryDownloadAsync(DataDragonUrls.ChampionData(await ResolveVersionAsync(cancellationToken).ConfigureAwait(false)), cancellationToken).ConfigureAwait(false);
                if (json is not null)
                {
                    WriteFile(cachedPath, json);
                }
            }

            _catalog = json is null ? ChampionCatalog.Empty : ChampionCatalog.FromJson(json);
            return _catalog;
        }
        finally
        {
            _initGate.Release();
        }
    }

    private async Task<string> ResolveVersionAsync(CancellationToken cancellationToken)
    {
        var cachedPath = System.IO.Path.Combine(_cacheRoot, "version.txt");
        var cached = await ReadFileAsync(cachedPath, TimeSpan.FromHours(12), cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(cached))
        {
            return cached.Trim();
        }

        var json = await TryDownloadAsync(DataDragonUrls.Versions, cancellationToken).ConfigureAwait(false);
        var version = TryReadLatestVersion(json);
        if (version is not null)
        {
            WriteFile(cachedPath, version);
            return version;
        }

        return BaseCooldownTable.GameVersion;
    }

    private static string? TryReadLatestVersion(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array
                && document.RootElement.GetArrayLength() > 0)
            {
                return document.RootElement[0].GetString();
            }
        }
        catch (System.Text.Json.JsonException)
        {
        }

        return null;
    }

    private async Task<BitmapSource?> LoadOrDownloadAsync(
        string cacheGroup,
        string version,
        string cacheKey,
        string url,
        CancellationToken cancellationToken)
    {
        var directory = System.IO.Path.Combine(_cacheRoot, cacheGroup, version);
        var path = System.IO.Path.Combine(directory, $"{cacheKey}.png");

        if (!File.Exists(path))
        {
            var bytes = await TryDownloadBytesAsync(url, cancellationToken).ConfigureAwait(false);
            if (bytes is null)
            {
                return null;
            }

            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(path, bytes);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        return TryLoadImage(path);
    }

    private static BitmapSource? TryLoadImage(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    private async Task<string?> TryDownloadAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(false);
            return response.IsSuccessStatusCode
                ? await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false)
                : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    private async Task<byte[]?> TryDownloadBytesAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(false);
            return response.IsSuccessStatusCode
                ? await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false)
                : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    private static async Task<string?> ReadFileAsync(string path, TimeSpan maxAge, CancellationToken cancellationToken)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || DateTime.UtcNow - info.LastWriteTimeUtc > maxAge)
            {
                return null;
            }

            return await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void WriteFile(string path, string contents)
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, contents);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
