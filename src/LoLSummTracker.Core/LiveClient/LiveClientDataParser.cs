using System.Text.Json;
using LoLSummTracker.Core.Images;

namespace LoLSummTracker.Core.LiveClient;

/// <summary>
/// Maps the official <c>/liveclientdata/allgamedata</c> payload onto <see cref="MatchSnapshot"/>.
/// Parsing is tolerant: unknown and missing fields degrade instead of failing, because the game
/// client adds and renames fields between patches.
/// </summary>
public static class LiveClientDataParser
{
    public static MatchSnapshot? TryParse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return Parse(document.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static MatchSnapshot Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return MatchSnapshot.Empty;
        }

        var gameMode = string.Empty;
        var mapNumber = 0;
        var gameTime = 0d;

        if (TryGetProperty(root, "gameData", out var gameData))
        {
            gameMode = GetString(gameData, "gameMode") ?? string.Empty;
            mapNumber = GetInt(gameData, "mapNumber");
            gameTime = GetDouble(gameData, "gameTime");
        }

        var players = new List<PlayerState>();
        if (TryGetProperty(root, "allPlayers", out var allPlayers) && allPlayers.ValueKind == JsonValueKind.Array)
        {
            var usedKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var element in allPlayers.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var player = ParsePlayer(element);
                players.Add(AssignUniqueKey(player, usedKeys));
            }
        }

        string? activeRiotId = null;
        string? activeSummonerName = null;
        if (TryGetProperty(root, "activePlayer", out var activePlayer))
        {
            activeRiotId = GetString(activePlayer, "riotId");
            activeSummonerName = GetString(activePlayer, "summonerName");
        }

        return new MatchSnapshot(gameMode, mapNumber, gameTime, players)
        {
            ActivePlayerRiotId = activeRiotId,
            ActivePlayerSummonerName = activeSummonerName,
        };
    }

    /// <summary>
    /// Guarantees a unique tracking key. Two players can share a champion and even a summoner name
    /// (custom games with bots), so collisions are suffixed rather than allowed to crash the engine.
    /// </summary>
    private static PlayerState AssignUniqueKey(PlayerState player, HashSet<string> usedKeys)
    {
        if (usedKeys.Add(player.Key))
        {
            return player;
        }

        for (var suffix = 2; ; suffix++)
        {
            var candidate = $"{player.Key}#{suffix}";
            if (usedKeys.Add(candidate))
            {
                return player with { KeyOverride = candidate };
            }
        }
    }

    private static PlayerState ParsePlayer(JsonElement element)
    {
        var items = new List<int>();
        if (TryGetProperty(element, "items", out var itemArray) && itemArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in itemArray.EnumerateArray())
            {
                var itemId = GetInt(item, "itemID");
                if (itemId > 0)
                {
                    items.Add(itemId);
                }
            }
        }

        var runes = new RuneSelection(null, null, null);
        if (TryGetProperty(element, "runes", out var runeElement) && runeElement.ValueKind == JsonValueKind.Object)
        {
            runes = new RuneSelection(
                GetOptionalInt(runeElement, "keystone", "id"),
                GetOptionalInt(runeElement, "primaryRuneTree", "id"),
                GetOptionalInt(runeElement, "secondaryRuneTree", "id"));
        }

        string? spellOne = null;
        string? spellTwo = null;
        if (TryGetProperty(element, "summonerSpells", out var spells) && spells.ValueKind == JsonValueKind.Object)
        {
            spellOne = ParseSpell(spells, "summonerSpellOne");
            spellTwo = ParseSpell(spells, "summonerSpellTwo");
        }

        var player = new PlayerState(
            ChampionName: GetString(element, "championName") ?? string.Empty,
            Position: GetString(element, "position") ?? string.Empty,
            Team: GetString(element, "team") ?? string.Empty,
            IsDead: GetBool(element, "isDead"),
            Level: GetInt(element, "level"),
            ItemIds: items,
            Runes: runes,
            SpellOneId: spellOne,
            SpellTwoId: spellTwo,
            SummonerName: GetString(element, "summonerName"),
            RiotId: GetString(element, "riotId"))
        {
            ChampionImageKey = ChampionCatalog.AssetKeyFromRawChampionName(
                GetString(element, "rawChampionName")),
        };

        var roleQuestItemId = ParseRoleQuestItemId(element);
        return roleQuestItemId is null ? player : player with { RoleQuestItemId = roleQuestItemId };
    }

    private static readonly string[] RoleQuestPropertyNames =
    {
        "roleQuestItem",
        "roleQuest",
        "questItem",
        "roleBoundItem",
        "roleSlotItem",
        "roleQuestItemId",
    };

    /// <summary>
    /// The role-quest slot is undocumented and absent from some live payloads. Read it tolerantly,
    /// but only from role/quest/bound-shaped paths so a normal nested item id is never mistaken for it.
    /// </summary>
    private static int? ParseRoleQuestItemId(JsonElement player)
    {
        foreach (var propertyName in RoleQuestPropertyNames)
        {
            if (!TryGetProperty(player, propertyName, out var value))
            {
                continue;
            }

            var itemId = FindItemId(value, inRoleContext: true, depth: 0);
            if (itemId is not null)
            {
                return itemId;
            }
        }

        return FindItemId(player, inRoleContext: false, depth: 0);
    }

    private static int? FindItemId(JsonElement element, bool inRoleContext, int depth)
    {
        if (depth > 4)
        {
            return null;
        }

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.NameEquals("items"))
                {
                    continue;
                }

                var roleContext = inRoleContext
                    || property.Name.Contains("role", StringComparison.OrdinalIgnoreCase)
                    || property.Name.Contains("quest", StringComparison.OrdinalIgnoreCase)
                    || property.Name.Contains("bound", StringComparison.OrdinalIgnoreCase);

                if (roleContext && IsItemIdProperty(property.Name) && TryGetPositiveInt(property.Value) is int itemId)
                {
                    return itemId;
                }

                var nested = FindItemId(property.Value, roleContext, depth + 1);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var nested = FindItemId(item, inRoleContext, depth + 1);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }
        else if (inRoleContext && TryGetPositiveInt(element) is int direct)
        {
            return direct;
        }

        return null;
    }

    private static bool IsItemIdProperty(string name) =>
        string.Equals(name, "itemID", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "itemId", StringComparison.OrdinalIgnoreCase);

    private static int? TryGetPositiveInt(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) && number > 0
            ? number
            : null;

    private static string? ParseSpell(JsonElement spells, string propertyName)
    {
        if (!TryGetProperty(spells, propertyName, out var spell) || spell.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return SummonerSpellKeys.Resolve(
            GetString(spell, "rawDisplayName"),
            GetString(spell, "displayName"));
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(name, out value)
            && value.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            return true;
        }

        value = default;
        return false;
    }

    private static string? GetString(JsonElement element, string name) =>
        TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static int GetInt(JsonElement element, string name) =>
        TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : 0;

    private static double GetDouble(JsonElement element, string name) =>
        TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number)
            ? number
            : 0d;

    private static bool GetBool(JsonElement element, string name) =>
        TryGetProperty(element, name, out var value)
        && value.ValueKind is JsonValueKind.True or JsonValueKind.False
        && value.GetBoolean();

    private static int? GetOptionalInt(JsonElement element, string parentName, string childName) =>
        TryGetProperty(element, parentName, out var parent) && GetInt(parent, childName) is var number && number != 0
            ? number
            : null;
}
