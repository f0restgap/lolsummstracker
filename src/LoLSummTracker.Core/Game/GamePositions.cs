namespace LoLSummTracker.Core.Game;

/// <summary>
/// The position labels the Live Client API reports for a player.
/// </summary>
public static class GamePositions
{
    public const string Top = "TOP";
    public const string Jungle = "JUNGLE";
    public const string Middle = "MIDDLE";
    public const string Bottom = "BOTTOM";
    public const string Utility = "UTILITY";

    public static bool IsAssigned(string? position) =>
        !string.IsNullOrWhiteSpace(position)
        && !string.Equals(position, "NONE", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(position, "FILL", StringComparison.OrdinalIgnoreCase);

    public static bool IsTop(string? position) =>
        string.Equals(position, Top, StringComparison.OrdinalIgnoreCase);

    public static bool IsBottom(string? position) =>
        string.Equals(position, Bottom, StringComparison.OrdinalIgnoreCase);
}
