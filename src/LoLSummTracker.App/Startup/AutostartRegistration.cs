using System.IO;
using System.Security;
using LoLSummTracker.App.Ui;
using Microsoft.Win32;

namespace LoLSummTracker.App.Startup;

/// <summary>
/// Keeps the current user's Run key in step with <see cref="Core.Settings.AppSettings.StartWithWindows"/>.
/// Per-user only: no administrator rights and no installer, matching the single-exe distribution.
/// </summary>
internal static class AutostartRegistration
{
    internal const string ValueName = "Gankable";

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>
    /// Writes or deletes the Run value to match <paramref name="enabled"/>. Called on every launch so the
    /// entry is repaired after the executable moves and never drifts away from the saved setting.
    /// </summary>
    public static void Reconcile(bool enabled)
    {
        try
        {
            if (!enabled)
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
                key?.DeleteValue(ValueName, throwOnMissingValue: false);
                return;
            }

            var command = ExecutableCommand();
            if (command is null || IsCurrent(command))
            {
                return;
            }

            // CreateSubKey also covers a profile whose Run key is missing, while the read above avoids
            // requesting write access on a locked-down machine when nothing needs changing.
            using var writeKey = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
            writeKey?.SetValue(ValueName, command, RegistryValueKind.String);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            // A locked-down registry must never stop the overlay from starting.
            DiagnosticsLog.Write($"autostart reconcile failed: {ex.Message}");
        }
    }

    private static bool IsCurrent(string command)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: false);
        return key is not null
            && string.Equals(key.GetValue(ValueName) as string, command, StringComparison.Ordinal);
    }

    private static string? ExecutableCommand()
    {
        // Assembly.Location is unreliable in the single-file build, so Environment.ProcessPath is the
        // source. Quoting keeps paths with spaces intact.
        var path = Environment.ProcessPath;
        return string.IsNullOrWhiteSpace(path) ? null : $"\"{path}\"";
    }
}
