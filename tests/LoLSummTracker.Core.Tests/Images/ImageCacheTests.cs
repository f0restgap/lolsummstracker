using System.Text;
using LoLSummTracker.Core.Images;

namespace LoLSummTracker.Core.Tests.Images;

public sealed class ImageCacheTests
{
    private const string ValidPayload = "valid-png";
    private const string CorruptPayload = "not-a-png";

    [Fact]
    public async Task DownloadsOnceAndThenServesFromDisk()
    {
        using var temp = new TempDirectory();
        var downloads = 0;
        var cache = CreateCache(temp.Path, _ =>
        {
            downloads++;
            return Task.FromResult<byte[]?>(Encoding.UTF8.GetBytes(ValidPayload));
        });

        var first = await cache.GetAsync("champions", "16.23.1", "Janna", "https://example.test/Janna.png");
        var second = await cache.GetAsync("champions", "16.23.1", "Janna", "https://example.test/Janna.png");

        Assert.Equal("image:" + ValidPayload, first);
        Assert.Equal("image:" + ValidPayload, second);
        Assert.Equal(1, downloads);
        Assert.True(File.Exists(Path.Combine(temp.Path, "champions", "16.23.1", "Janna.png")));
    }

    [Fact]
    public async Task FailedDownloadIsNotCachedAndRetriesOnTheNextRequest()
    {
        using var temp = new TempDirectory();
        var downloads = 0;
        var cache = CreateCache(temp.Path, _ =>
        {
            downloads++;
            return Task.FromResult<byte[]?>(downloads == 1 ? null : Encoding.UTF8.GetBytes(ValidPayload));
        }, downloadAttempts: 1);

        var first = await cache.GetAsync("champions", "16.23.1", "Janna", "https://example.test/Janna.png");
        Assert.Null(first);
        Assert.False(File.Exists(Path.Combine(temp.Path, "champions", "16.23.1", "Janna.png")));

        var second = await cache.GetAsync("champions", "16.23.1", "Janna", "https://example.test/Janna.png");

        Assert.Equal("image:" + ValidPayload, second);
        Assert.Equal(2, downloads);
        Assert.True(File.Exists(Path.Combine(temp.Path, "champions", "16.23.1", "Janna.png")));
    }

    [Fact]
    public async Task RetriesATransientDownloadFailureWithinTheSameRequest()
    {
        using var temp = new TempDirectory();
        var downloads = 0;
        var cache = CreateCache(temp.Path, _ =>
        {
            downloads++;
            if (downloads == 1)
            {
                throw new HttpRequestException("temporary failure");
            }

            return Task.FromResult<byte[]?>(Encoding.UTF8.GetBytes(ValidPayload));
        });

        var image = await cache.GetAsync("champions", "16.23.1", "Janna", "https://example.test/Janna.png");

        Assert.Equal("image:" + ValidPayload, image);
        Assert.Equal(2, downloads);
    }

    [Fact]
    public async Task ReplacesACorruptCacheFileAfterDownloadingFreshBytes()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "champions", "16.23.1", "Janna.png");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, CorruptPayload);
        var logs = new List<string>();
        var downloads = 0;
        var cache = new ImageCache<string>(
            temp.Path,
            (_, _) =>
            {
                downloads++;
                return Task.FromResult<byte[]?>(Encoding.UTF8.GetBytes(ValidPayload));
            },
            Decode,
            logs.Add);

        var image = await cache.GetAsync("champions", "16.23.1", "Janna", "https://example.test/Janna.png");

        Assert.Equal("image:" + ValidPayload, image);
        Assert.Equal(1, downloads);
        Assert.Equal(ValidPayload, await File.ReadAllTextAsync(path));
        Assert.Contains(logs, line => line.Contains("image decode failed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DoesNotWriteAnUndecodableDownloadToDisk()
    {
        using var temp = new TempDirectory();
        var logs = new List<string>();
        var cache = new ImageCache<string>(
            temp.Path,
            (_, _) => Task.FromResult<byte[]?>(Encoding.UTF8.GetBytes(CorruptPayload)),
            Decode,
            logs.Add,
            downloadAttempts: 1);

        var image = await cache.GetAsync("champions", "16.23.1", "Janna", "https://example.test/Janna.png");

        Assert.Null(image);
        Assert.False(File.Exists(Path.Combine(temp.Path, "champions", "16.23.1", "Janna.png")));
        Assert.Contains(logs, line => line.Contains("image decode failed", StringComparison.Ordinal));
    }

    private static ImageCache<string> CreateCache(
        string root,
        Func<string, Task<byte[]?>> download,
        int downloadAttempts = 2)
    {
        return new ImageCache<string>(
            root,
            (url, _) => download(url),
            Decode,
            downloadAttempts: downloadAttempts);
    }

    private static string? Decode(byte[] bytes)
    {
        var text = Encoding.UTF8.GetString(bytes);
        if (!string.Equals(text, ValidPayload, StringComparison.Ordinal))
        {
            throw new InvalidDataException("corrupt image payload");
        }

        return "image:" + text;
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "lolsummstracker-tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }
}
