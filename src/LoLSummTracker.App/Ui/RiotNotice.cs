namespace LoLSummTracker.App.Ui;

public static class RiotNotice
{
    /// <summary>
    /// Riot's required third-party boilerplate, shown in the About surface.
    /// </summary>
    public const string Disclaimer =
        "LoL Summ Tracker isn't endorsed by Riot Games and doesn't reflect the views or opinions of " +
        "Riot Games or anyone officially involved in producing or managing Riot Games properties. " +
        "Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.";

    public const string Scope =
        "Personal-use tracker. Reads only the game client's local Live Client Data API " +
        "(champion, items, runes, summoner spells, game clock). No memory reading, no injection, " +
        "no input synthesis into the game. Composed text is placed on the clipboard; you paste it.";
}
