using LoLSummTracker.Core.Settings;

namespace LoLSummTracker.Core.Tests.Settings;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(),
        "lolsumm-settings-" + Guid.NewGuid().ToString("N"));

    private string SettingsPath => System.IO.Path.Combine(_directory, "nested", "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaults()
    {
        var settings = new SettingsStore(SettingsPath).Load();

        Assert.Equal(AppSettings.DefaultCancelDebounceMs, settings.CancelDebounceMs);
        Assert.False(settings.HasOverlayPosition);
        Assert.False(settings.ShowUpTimes);
        Assert.True(settings.StartWithWindows);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsEveryValue()
    {
        var store = new SettingsStore(SettingsPath);
        var original = new AppSettings
        {
            OverlayX = 120,
            OverlayY = 44,
            CancelDebounceMs = 1500,
            ShowUpTimes = true,
            StartWithWindows = false,
        };

        store.Save(original);
        var loaded = store.Load();

        Assert.Equal(120, loaded.OverlayX);
        Assert.Equal(44, loaded.OverlayY);
        Assert.Equal(1500, loaded.CancelDebounceMs);
        Assert.True(loaded.ShowUpTimes);
        Assert.False(loaded.StartWithWindows);
    }

    [Fact]
    public void Load_PartialFile_KeepsDefaultsForMissingFields()
    {
        WriteSettings("""{ "cancelDebounceMs": 2500 }""");

        var settings = new SettingsStore(SettingsPath).Load();

        Assert.Equal(2500, settings.CancelDebounceMs);
        Assert.False(settings.ShowUpTimes);
        Assert.True(settings.StartWithWindows);
    }

    [Fact]
    public void Load_CorruptFile_FallsBackToDefaults()
    {
        WriteSettings("{ not json at all");

        var settings = new SettingsStore(SettingsPath).Load();

        Assert.Equal(AppSettings.DefaultCancelDebounceMs, settings.CancelDebounceMs);
    }

    [Fact]
    public void Load_OutOfRangeValues_AreClamped()
    {
        WriteSettings("""{ "cancelDebounceMs": -50 }""");

        var settings = new SettingsStore(SettingsPath).Load();

        Assert.Equal(AppSettings.MinCancelDebounceMs, settings.CancelDebounceMs);
    }

    [Fact]
    public void Load_AcceptsCaseInsensitivePropertyNames()
    {
        WriteSettings("""{ "CancelDebounceMs": 700 }""");

        var settings = new SettingsStore(SettingsPath).Load();

        Assert.Equal(700, settings.CancelDebounceMs);
    }

    private void WriteSettings(string json)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, json);
    }
}

