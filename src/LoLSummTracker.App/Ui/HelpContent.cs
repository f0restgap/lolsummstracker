namespace LoLSummTracker.App.Ui;

internal sealed record HelpSection(string Heading, string Body);

/// <summary>
/// Curated player-facing guide. The text is embedded in the assembly because the published build is
/// a single executable and <c>README.md</c> is not shipped beside it.
/// </summary>
internal static class HelpContent
{
    public static IReadOnlyList<HelpSection> Sections { get; } = new HelpSection[]
    {
        new("Getting started",
            "Gankable lives in the tray; there is no main window. When a supported match starts, the overlay " +
            "appears by itself and disappears when the match ends.\n\n" +
            "Drag the ≡ grip to move the overlay. Its position persists across launches."),
        new("Starting and cancelling timers",
            "When an enemy uses a summoner spell, click the corresponding cell on the overlay to start tracking " +
            "it. A running cell dims its icon and shows the remaining time in a dark strip. Click the same cell " +
            "again after the cancel debounce (default 1000 ms) to cancel tracking if you misclicked."),
        new("Reading the timer",
            "The clock in the overlay header switches every running cell between remaining time and up time, " +
            "the absolute game-clock moment when the spell becomes available. The choice is saved and survives " +
            "matches and restarts."),
        new("Rune check",
            "Every supported match starts a short rune-check phase. Gankable cannot read rune choices from the " +
            "game client, so it cannot track Cosmic Insight's haste on its own; press Tab in game, compare each " +
            "enemy's summoner spell cooldown with the base value, then click the Cosmic Insight icon at the end " +
            "of a row whose cooldown is shorter. Click DONE in the overlay header when you finish.\n\n" +
            "Completing the check freezes the marks for the match and removes the rune-check column. Tray " +
            "icon → Rune check… reopens the phase with the existing marks.\n\n" +
            "A forgotten mark, or pressing DONE too early, leaves that enemy on the base cooldown, so a timer " +
            "can run late by up to about 46 seconds on Flash. That is deliberate: a confirmed value beats a " +
            "guess."),
        new("Role quests",
            "Role quests apply only on Summoner's Rift with assigned positions.\n\n" +
            "Top: the portrait badge upgrades the Unleashed Teleport, taking 30 seconds off its base cooldown once marked complete " +
            "(haste then applies); the flat 300-second basic Teleport before 10:00 keeps its cooldown. An enemy who did not take " +
            "Teleport instead gets the third spell cell for the bonus Unleashed Teleport (flat 390 seconds).\n\n" +
            "Mid: Crimson Lucidity grants +20 summoner haste and is read from the enemy's items " +
            "automatically.\n\n" +
            "Bot: the portrait badge toggles the quest manually. Boots in the role-quest slot are counted " +
            "automatically; when the slot is hidden, the last haste boots seen for that enemy are used.\n\n" +
            "A reward the game reports is shown lit and is read-only. Role-quest marks belong to the current " +
            "match and are never saved."),
        new("Teleport levels", "Teleport's cooldown scales with the enemy's level. Enemies who hold Teleport show a small level " +
            "number on their portrait; click it to raise the level, right-click to lower it, or scroll over it to move " +
            "faster. Set it when the game reports no level (the badge shows ?) — a running Teleport is recalculated from " +
            "its original start. The Top quest's free Teleport is a flat 390 seconds and needs no level."),
        new("Settings and match data",
            "Tray icon → Settings… sets the cancel debounce: how long a running cell ignores clicks before a " +
            "second click cancels it.\n\n" +
            "The same window has \"Start Gankable with Windows\", on by default. Gankable lives in the tray and " +
            "waits until a supported match appears, so Windows can launch it at sign-in without a main window. " +
            "The option writes a per-user startup entry and needs no administrator rights or installer. Clear " +
            "it to remove the entry.\n\n" +
            "Tray icon → Match data… shows what the game reported, including why a mode is unsupported. It is " +
            "the first place to look when the overlay does not behave as expected. Items, spell slots, and " +
            "levels are re-read about once a second, so purchases and level-ups appear without a restart."),
        new("Troubleshooting",
            "Overlay missing above the game: set League to Borderless or Windowed. Exclusive fullscreen draws " +
            "above every other window.\n\n" +
            "A cell shows ?: the game reported a spell this build does not know. No timer is shown rather " +
            "than a wrong one.\n\n" +
            "An icon is missing: the neutral placeholder is intentional, and tracking continues.\n\n" +
            "To reopen this guide later, choose Tray icon → Help…."),
        new("Data and privacy",
            "Gankable reads the game client's local endpoint at 127.0.0.1:2999 and downloads champion, spell, " +
            "and item icons from Riot's Data Dragon. Images are cached under %APPDATA%\\LoLSummTracker and " +
            "are reused. There are no accounts, no Riot API keys, and no telemetry.\n\n" +
            "If an icon cannot be downloaded, the overlay shows a placeholder and tracking continues."),
    };
}
