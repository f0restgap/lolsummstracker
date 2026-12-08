using System.Text;
using LoLSummTracker.Core.Game;
using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.App.Ui;

/// <summary>
/// Human-readable dump of what the local API reported. Used to confirm, during a real match, that
/// the roster, spells, items, and runes are being read as expected.
/// </summary>
public static class DiagnosticsText
{
    public static string Build(AppController controller)
    {
        var snapshot = controller.Snapshot;
        var builder = new StringBuilder();

        if (snapshot is null)
        {
            builder.AppendLine("No match data. Is a game running, and is the game client reachable on 127.0.0.1:2999?");
            if (!string.IsNullOrEmpty(controller.LastFailure))
            {
                builder.AppendLine();
                builder.AppendLine("Reason: " + controller.LastFailure);
            }

            return builder.ToString();
        }

        builder.AppendLine($"Mode: {snapshot.GameMode}   Map: {snapshot.MapNumber}   Game time: {snapshot.GameTime:0}s");
        builder.AppendLine($"Supported mode: {snapshot.IsSupportedMode}   Role quests: {controller.Engine.RoleQuestsEnabled}");
        builder.AppendLine($"Tracked item columns: [{string.Join(",", controller.Engine.ReservedItemIds)}]");
        if (!snapshot.IsSupportedMode)
        {
            builder.AppendLine($"Not tracked: {GameModes.DescribeUnsupported(snapshot.GameMode, snapshot.MapNumber)}");
        }
        builder.AppendLine($"Active player: {snapshot.ActivePlayerRiotId ?? snapshot.ActivePlayerSummonerName ?? "(unknown)"}");
        builder.AppendLine($"Players: {snapshot.Players.Count}");
        builder.AppendLine();

        foreach (var player in snapshot.Players)
        {
            var mark = controller.Enemies.Any(e => e.Key == player.Key) ? "ENEMY" : "     ";
            var haste = controller.Engine.HasteFor(player);
            var itemHaste = controller.Engine.ItemHasteFor(player);
            var questItem = player.RoleQuestItemId?.ToString() ?? "-";
            var level = controller.Engine.LevelFor(player);
            var levelText = level > 0 ? level.ToString() : "unknown";
            if (controller.Engine.HasLevelOverride(player.Key))
            {
                levelText += " (manual)";
            }

            var topQuest = controller.Engine.IsTopQuestComplete(player) ? "complete" : "open";
            var botQuest = controller.Engine.IsBotQuestComplete(player) ? "complete" : "open";
            builder.AppendLine(
                $"{mark} {player.Team,-5} {player.ChampionName,-14} {player.Position,-8} " +
                $"{player.SpellOneId ?? "?"} / {player.SpellTwoId ?? "?"}  level={levelText}  haste={haste}  " +
                $"itemHaste={itemHaste}  questItem={questItem} top={topQuest} bot={botQuest}  " +
                $"items=[{string.Join(",", player.ItemIds)}]");
        }

        return builder.ToString();
    }
}
