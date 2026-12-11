namespace LoLSummTracker.Core.Settings;

public sealed class AppSettings
{
    public const int DefaultCancelDebounceMs = 1000;
    public const int MinCancelDebounceMs = 0;
    public const int MaxCancelDebounceMs = 10_000;

    public int OverlayX { get; set; } = int.MinValue;

    public int OverlayY { get; set; } = int.MinValue;

    public int CancelDebounceMs { get; set; } = DefaultCancelDebounceMs;

    public bool ShowUpTimes { get; set; }

    /// <summary>
    /// Registers the executable in the current user's Windows startup list. On by default so a fresh
    /// install receives the overlay without remembering to launch it; the Settings checkbox turns it off.
    /// </summary>
    public bool StartWithWindows { get; set; } = true;

    public bool HasOverlayPosition => OverlayX != int.MinValue && OverlayY != int.MinValue;

    public AppSettings Normalize()
    {
        return new AppSettings
        {
            OverlayX = OverlayX,
            OverlayY = OverlayY,
            CancelDebounceMs = Math.Clamp(CancelDebounceMs, MinCancelDebounceMs, MaxCancelDebounceMs),
            ShowUpTimes = ShowUpTimes,
            StartWithWindows = StartWithWindows,
        };
    }
}
