using System.IO;

namespace LoLSummTracker.App.Ui;

/// <summary>
/// Append-only log for the compose path, so "nothing happens" can be answered with evidence instead
/// of guesses. Kept small by trimming when it grows.
/// </summary>
internal static class DiagnosticsLog
{
    private const long MaxBytes = 200 * 1024;

    private static readonly object Gate = new();

    public static string FilePath { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LoLSummTracker",
        "diagnostics.log");

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                var directory = System.IO.Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var info = new FileInfo(FilePath);
                if (info.Exists && info.Length > MaxBytes)
                {
                    File.Delete(FilePath);
                }

                File.AppendAllText(FilePath, $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
