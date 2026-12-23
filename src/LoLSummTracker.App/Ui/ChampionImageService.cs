using System.Collections.Concurrent;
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
    private readonly ImageCache<BitmapSource> _cache;
    private readonly ConcurrentDictionary<string, BitmapSource> _memory = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _initGate = new(1, 1);
    private volatile ChampionCatalog? _catalog;
    private DateTime _catalogRetryAfterUtc = DateTime.MinValue;

    public ChampionImageService(string? cacheRoot = null, HttpMessageHandler? handler = null)
    {
        _cacheRoot = cacheRoot ?? System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ResourceRoot, "images");

        _http = handler is null
            ? new HttpClient { Timeout = TimeSpan.FromSeconds(10) }
            : new HttpClient(handler, disposeHandler: true);

        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Gankable/1.0 (personal use)");

        _cache = new ImageCache<BitmapSource>(
            _cacheRoot,
            DownloadImageBytesAsync,
            DecodeImage,
            DiagnosticsLog.Write);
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

        try
        {
            var catalog = await EnsureCatalogAsync(cancellationToken).ConfigureAwait(false);
            var key = catalog.ResolveImageKey(championName, championImageKey);
            if (key is null || catalog.Version.Length == 0)
            {
                return null;
            }

            var image = await _cache.GetAsync(
                "champions",
                catalog.Version,
                key,
                DataDragonUrls.ChampionSquare(catalog.Version, key),
                cancellationToken).ConfigureAwait(false);
            return Remember(memoryKey, image);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            DiagnosticsLog.Write($"champion portrait load failed: champion={championName}, key={championImageKey}: {ex}");
            return null;
        }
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

        try
        {
            var version = await ResolveVersionAsync(cancellationToken).ConfigureAwait(false);
            if (version.Length == 0)
            {
                return null;
            }

            var image = await _cache.GetAsync(
                "spells",
                version,
                spellKey,
                DataDragonUrls.SpellIcon(version, spellKey),
                cancellationToken).ConfigureAwait(false);
            return Remember(memoryKey, image);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            DiagnosticsLog.Write($"spell icon load failed: spell={spellKey}: {ex}");
            return null;
        }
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

        try
        {
            var version = await ResolveVersionAsync(cancellationToken).ConfigureAwait(false);
            if (version.Length == 0)
            {
                return null;
            }

            var cacheKey = itemId.ToString(CultureInfo.InvariantCulture);
            var image = await _cache.GetAsync(
                "items",
                version,
                cacheKey,
                DataDragonUrls.ItemIcon(version, itemId),
                cancellationToken).ConfigureAwait(false);
            return Remember(memoryKey, image);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            DiagnosticsLog.Write($"item icon load failed: item={itemId}: {ex}");
            return null;
        }
    }

    private BitmapSource? Remember(string memoryKey, BitmapSource? image)
    {
        if (image is not null)
        {
            _memory.TryAdd(memoryKey, image);
        }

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

            if (DateTime.UtcNow < _catalogRetryAfterUtc)
            {
                return ChampionCatalog.Empty;
            }

            var cachedPath = System.IO.Path.Combine(_cacheRoot, "champion.json");
            var json = await ReadFileAsync(cachedPath, TimeSpan.FromDays(7), cancellationToken).ConfigureAwait(false);
            var catalog = json is null ? null : ChampionCatalog.FromJson(json);
            if (catalog is null || catalog.Count == 0 || catalog.Version.Length == 0)
            {
                catalog = null;
                var version = await ResolveVersionAsync(cancellationToken).ConfigureAwait(false);
                json = await TryDownloadAsync(DataDragonUrls.ChampionData(version), cancellationToken).ConfigureAwait(false);
                if (json is not null)
                {
                    var downloaded = ChampionCatalog.FromJson(json);
                    if (downloaded.Count > 0 && downloaded.Version.Length > 0)
                    {
                        catalog = downloaded;
                        WriteFile(cachedPath, json);
                    }
                }
            }

            if (catalog is null)
            {
                // Do not latch an empty catalog: a transient metadata failure should not disable
                // portraits for the rest of the session, but wait briefly before trying again so a
                // cold overlay with several rows does not fire a metadata request per portrait.
                _catalogRetryAfterUtc = DateTime.UtcNow.AddSeconds(30);
                return ChampionCatalog.Empty;
            }

            _catalog = catalog;
            return catalog;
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

    private async Task<string?> TryDownloadAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                DiagnosticsLog.Write($"metadata download failed: {url}: HTTP {(int)response.StatusCode}");
                return null;
            }

            return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            DiagnosticsLog.Write($"metadata download failed: {url}: {ex.Message}");
            return null;
        }
    }

    private async Task<byte[]?> DownloadImageBytesAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"HTTP {(int)response.StatusCode} for {url}");
        }

        return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
    }

    private static BitmapSource? DecodeImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        var decodeFailed = false;
        var image = new BitmapImage();
        image.DecodeFailed += (_, _) => decodeFailed = true;
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        image.StreamSource = stream;
        image.EndInit();
        if (decodeFailed)
        {
            return null;
        }

        image.Freeze();
        return decodeFailed ? null : image;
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
