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
            "appears by itself and disappears when the match ends. The tray label says whether the live game " +
            "client or mock data is in use.\n\n" +
            "Drag the ≡ grip to move the overlay. Its position persists across launches."),
        new("Starting and cancelling timers",
            "Left-click the spell cell for the enemy and spell you want to track. A running cell dims its icon " +
            "and shows the time in a dark strip. Click the same cell again after the cancel debounce (default " +
            "1000 ms) to cancel the cooldown.\n\n" +
            "A cell showing ? is a spell this build does not know. It deliberately refuses to start rather " +
            "than show a wrong timer. The overlay has no tooltips anywhere: every control is meant to be read " +
            "at a glance while you play."),
        new("Reading the timer",
            "The clock in the overlay header switches every running cell between remaining time and up time, " +
            "the absolute game-clock moment when the spell becomes available. The choice is saved and survives " +
            "matches and restarts.\n\n" +
            "A Top enemy without Teleport gets a third spell cell for the bonus Unleashed Teleport. Its three " +
            "cells are narrower, so the row stays the same width as every other row."),
        new("Rune check",
            "Every supported match starts a short rune-check phase. Press Tab in game, compare each enemy's " +
            "summoner spell cooldown with the base value, then click the Cosmic Insight icon at the end of a " +
            "row whose cooldown is shorter. Click DONE in the overlay header when you finish.\n\n" +
            "Completing the check freezes the marks for the match and removes the rune-check column. Tray " +
            "icon → Rune check… reopens the phase with the existing marks.\n\n" +
            "A forgotten mark, or pressing DONE too early, leaves that enemy on the base cooldown, so a timer " +
            "can run late by up to about 46 seconds on Flash. That is deliberate: a confirmed value beats a " +
            "guess."),
        new("Role quests",
            "Role quests apply only on Summoner's Rift with assigned positions.\n\n" +
            "Top: the portrait badge reduces Teleport's cooldown by 30 seconds after haste once marked " +
            "complete. An enemy who did not take Teleport instead gets the third spell cell for the bonus " +
            "Unleashed Teleport.\n\n" +
            "Mid: Crimson Lucidity grants +20 summoner haste and is read from the enemy's items " +
            "automatically.\n\n" +
            "Bot: the portrait badge toggles the quest manually. Boots in the role-quest slot are counted " +
            "automatically; when the slot is hidden, the last haste boots seen for that enemy are used.\n\n" +
            "A reward the game reports is shown lit and is read-only. Role-quest marks belong to the current " +
            "match and are never saved."),
        new("Settings and match data",
            "Tray icon → Settings… sets the cancel debounce: how long a running cell ignores clicks before a " +
            "second click cancels it.\n\n" +
            "Tray icon → Match data… shows what the game reported, including why a mode is unsupported. It is " +
            "the first place to look when the overlay does not behave as expected."),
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
            "The guide itself needs no network connection. If an icon cannot be downloaded, the overlay shows " +
            "a placeholder and tracking continues."),
    };
}
