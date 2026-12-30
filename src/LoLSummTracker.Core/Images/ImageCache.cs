namespace LoLSummTracker.Core.Images;

/// <summary>
/// Disk-backed cache for images fetched from Data Dragon. Existing files are decoded before use so a
/// truncated or corrupt cache entry is deleted and downloaded again instead of staying broken for the
/// life of the patch. Failed or undecodable downloads are never written to disk.
/// </summary>
public sealed class ImageCache<TImage>
    where TImage : class
{
    private readonly string _cacheRoot;
    private readonly Func<string, CancellationToken, Task<byte[]?>> _download;
    private readonly Func<byte[], TImage?> _decode;
    private readonly Action<string>? _log;
    private readonly int _downloadAttempts;

    public ImageCache(
        string cacheRoot,
        Func<string, CancellationToken, Task<byte[]?>> download,
        Func<byte[], TImage?> decode,
        Action<string>? log = null,
        int downloadAttempts = 2)
    {
        if (downloadAttempts < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(downloadAttempts));
        }

        _cacheRoot = cacheRoot;
        _download = download;
        _decode = decode;
        _log = log;
        _downloadAttempts = downloadAttempts;
    }

    public async Task<TImage?> GetAsync(
        string cacheGroup,
        string version,
        string cacheKey,
        string url,
        CancellationToken cancellationToken = default)
    {
        var directory = Path.Combine(_cacheRoot, cacheGroup, version);
        var path = Path.Combine(directory, $"{cacheKey}.png");

        if (File.Exists(path))
        {
            var cachedBytes = await TryReadFileAsync(path, cancellationToken).ConfigureAwait(false);
            var cachedImage = cachedBytes is null ? null : TryDecode(cachedBytes, path);
            if (cachedImage is not null)
            {
                return cachedImage;
            }

            _log?.Invoke($"image cache entry unusable; removing {path}");
            TryDelete(path);
        }

        for (var attempt = 1; attempt <= _downloadAttempts; attempt++)
        {
            byte[]? bytes;
            try
            {
                bytes = await _download(url, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _log?.Invoke($"image download failed: {url} (attempt {attempt}/{_downloadAttempts}): {ex.Message}");
                continue;
            }

            if (bytes is null)
            {
                _log?.Invoke($"image download failed: {url} (attempt {attempt}/{_downloadAttempts}): no data");
                continue;
            }

            var image = TryDecode(bytes, url);
            if (image is null)
            {
                continue;
            }

            await TryWriteFileAsync(directory, path, bytes, cancellationToken).ConfigureAwait(false);
            return image;
        }

        return null;
    }

    private TImage? TryDecode(byte[] bytes, string source)
    {
        try
        {
            var image = _decode(bytes);
            if (image is not null)
            {
                return image;
            }

            _log?.Invoke($"image decode failed: {source}: empty result");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"image decode failed: {source}: {ex.Message}");
        }

        return null;
    }

    private async Task<byte[]?> TryReadFileAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            return await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _log?.Invoke($"image cache read failed: {path}: {ex.Message}");
            return null;
        }
    }

    private async Task TryWriteFileAsync(
        string directory,
        string path,
        byte[] bytes,
        CancellationToken cancellationToken)
    {
        var tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(directory);
            await File.WriteAllBytesAsync(tempPath, bytes, cancellationToken).ConfigureAwait(false);
            // Write to a temporary file and move it into place so a cancelled or concurrent write
            // can never leave a truncated PNG at the path other loads read.
            File.Move(tempPath, path, overwrite: true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            TryDelete(tempPath);
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(tempPath);
            _log?.Invoke($"image cache write failed: {path}: {ex.Message}");
        }
    }

    private void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log?.Invoke($"image cache delete failed: {path}: {ex.Message}");
        }
    }
}
