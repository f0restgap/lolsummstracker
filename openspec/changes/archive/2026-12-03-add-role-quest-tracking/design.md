# Design

## Context

See `proposal.md` for motivation and `specs/` for the behavior contract. The relevant current state:

- `PlayerState` exposes two spell ids, items, position, level, and runes; the parser reads only `items`, `summonerSpells`, and `runes`.
- `CooldownEngine` stores `SpellUsage` by `(playerKey, slot)` and derives remaining time from the game clock. Haste is item ids plus an optional rune mark; the item table knows only Ionian Boots of Lucidity (3158, +10).
- `BaseCooldownTable` has a single 300-second Teleport entry and no notion of game time or level.
- `OverlayPresenter` emits two `CellView`s per row; `OverlayWindow` builds two cells and one portrait per row, with a rune control beside the cells.
- `SizeToContent` drives the window width; the rune control column collapses after Done.
- The overlay has no tooltips by requirement.

The live API has no documented role-quest slot. A real capture did not contain `roleQuestItem` or `roleBoundItem`, while match history exposes `roleBoundItem`. The design therefore treats the field as optional and always provides a manual fallback.

## Goals / Non-Goals

**Goals:**

- Apply Top, Mid, and Bot role quest rewards automatically when the game exposes them.
- Let the user mark a role quest manually when it is not exposed, without adding tooltips or widening the window.
- Track the Top bonus Teleport as a third spell with its own usage and cooldowns.
- Keep Teleport's cooldown correct across the 10:00 transformation and the Top quest reduction.
- Preserve the existing per-match lifecycle of rune marks and the dynamic width behavior.

**Non-Goals:**

- Computing role quest points or predicting when a quest completes.
- Tracking role quests in modes without assigned positions (ARAM, Arena, URF).
- Changing the rune-haste flow, settings schema, or persistence.
- Adding a separate role-quest window or tray menu entries.

## Decisions

### Decision: Add an optional role-quest item to the player model

`PlayerState` gains an init-only `int? RoleQuestItemId` property rather than a new positional constructor parameter, so existing constructor call sites and tests keep compiling. The parser fills it when it can:

- Read a role-quest container by tolerant names (`roleQuestItem`, `roleQuest`, `questItem`, `roleBoundItem`, `roleSlotItem`), accepting either a number or an object with `itemID`/`itemId`.
- Fall back to a recursive scan for `itemID` only under property paths whose names contain `role`, `quest`, or `bound`; never scan the `items` array.
- Ignore missing, zero, or non-numeric values.

This keeps parsing tolerant of patch changes and avoids interpreting a normal inventory item as a quest reward. Alternative considered: extending the positional record; rejected because it churns every test and mock constructor for one optional field.

### Decision: Derive the bonus Teleport from role, spells, and mode instead of the API

`SpellSlot` gains `Three = 2`. `PlayerState` gains `HasTeleport`, `IsTop`, `IsBottom`, and `RoleQuestSpellId`. `RoleQuestSpellId` is `SummonerSpells.QuestTeleport` when the enemy is Top and neither reported slot is Teleport; otherwise null. A new `GamePositions` helper owns the API's `TOP`/`MIDDLE`/`BOTTOM`/`JUNGLE`/`UTILITY` values and treats empty, `NONE`, and `FILL` as unassigned.

`SummonerSpells.QuestTeleport` is a synthetic, locale-independent key. It is not a Data Dragon spell, so `CellView` gains an optional `ItemIconId`; the presenter sets 1220 for this spell and the overlay loads an item icon instead of a spell icon. `BaseCooldownTable` gains the synthetic key with 390 seconds. Alternative considered: reusing `SummonerTeleport` for the third cell; rejected because the two spells have different cooldowns and must be cancelable independently.

### Decision: Role quest state lives in `CooldownEngine`, keyed per match

The engine owns:

- `_topQuestMarks` and `_botQuestMarks` (manual sets).
- `_lastHasteBoots` (player key to the last haste boots item seen).
- `RoleQuestsEnabled`, set by `Reconcile` to `GameMode == CLASSIC && MapNumber == 11`.
- `IsTopQuestReported`/`IsBotQuestReported` from the role item and inventory, `IsTopQuestComplete`/`IsBotQuestComplete` including manual marks, and `HasteFor(enemy)`.

Detection rules:

- Top reported when the role slot or inventory holds 1220 or 1221.
- Bot reported when the role slot or inventory holds 1207, or the role slot holds a haste boots item.
- Bot completion counts the last haste boots when the role slot does not hold haste boots; this also covers an auto-reported 1207 whose boots are hidden.
- Effective item ids are the inventory, the role-slot item if it is not already present, and the remembered boots when Bot is complete and the role slot has no haste boots. A distinct set prevents double counting.
- Manual marks are accepted only for Top with Teleport and for Bot, only while role quests are enabled and the position is assigned, and are ignored while the game reports the reward.
- Each `Reconcile` refreshes the last-boots memory and compares the effective item ids and completion flags; a change calls `RecomputeUsages`. Vanished players are pruned, and `Clear()` resets all role-quest state with the rune state.

The engine exposes `SetTopQuestMark`/`SetBotQuestMark` that mutate, recompute, and otherwise ignore. This keeps the state per match and makes the UI a thin caller.

### Decision: Teleport uses a stored base cooldown plus a transformation cap

`TeleportCooldownRules` owns:

- `UnleashedBase(level) = max(240, 330 - 10 * (clamp(level, 1, 10) - 1))`.
- `BaseAtCast(gameTime, level) = gameTime < 600 ? 300 : UnleashedBase(level)`.
- `TopQuestReduction = 30`.

`SpellUsage` gains init-only `BaseCooldownSeconds` (the base at cast without the Top reduction) and `double? UnleashedCapBaseSeconds`. At click:

- `base = BaseAtCast(gameTime, enemy.Level)` for Teleport, 390 for the quest Teleport, otherwise the table value.
- `duration = max(0, EffectiveCooldown(base, haste) - (topQuest && spell is Teleport ? 30 : 0))`.
- Store the base, spell key, slot, start, and trigger time.

Recomputation uses the stored base, so leveling up does not rewrite a running cooldown; it applies the current Top reduction and haste. The 30-second Top reduction is treated as a flat reduction of the final cooldown, matching the wording "30 seconds shorter"; this is a single rule to revisit if the game turns out to reduce the base before haste. When the clock first reaches 10:00 for a Teleport that started earlier, `Reconcile` stores `UnleashedCapBaseSeconds = UnleashedBase(level at transformation)` and caps the up-time to `600 + max(0, EffectiveCooldown(capBase, haste) - (topQuest ? 30 : 0))`. Later recomputes keep that cap and reapply current haste/reduction. This is idempotent and preserves the transformation even when a mark changes after 10:00. Alternative considered: recomputing a pre-10:00 Teleport with the current level; rejected because a level-up must not shorten a running cooldown.

### Decision: The overlay badge sits inside the portrait, the third cell inside the row

`EnemyRowView` gains init-only `CellView? Quest` and `RoleQuestBadgeView? RoleQuestBadge`. `RoleQuestBadgeView` carries the icon item id (1221 Top, 1207 Bot), completion, and whether it is interactive. The presenter exposes a third cell only when `RoleQuestsEnabled`, the position is Top, and Teleport is absent; a badge only for Top with Teleport and for Bot.

The overlay:

- Builds the third cell when `row.Quest` is not null and keys it by `SpellSlot.Three` in the existing cell dictionary.
- Renders that row's three cells at 26×40 px (24 px icons, 7 px timer text) so they occupy the same 84 px as the two standard 40×40 cells in every other row. The three compact cells are 2 px narrower than a standard cell after the 2 px gap, and the row's total spell width is identical.
- Includes the quest-cell presence in the row signature, so a mid-match spell or role change rebuilds rows once; a mark change never rebuilds.
- Adds a 12×12 badge inside the portrait's 28×28 grid at the bottom-right. It is not a row child and has no margin that affects layout, so marks cannot widen the window.
- Draws the badge with the item icon loader, dims the incomplete state, lights the complete state, and only sets the interactive tag when the reward is not reported.
- Consumes badge clicks like cell clicks, without activation or focus, and reassigns nothing on hover beyond the border.
- Adds no tooltips.

Because the three-cell row is exactly as wide as a two-cell row, the third cell never changes the overlay's width, and no empty spell column appears in the other rows. The width is still driven by the widest row, which is now the same for every row. The rune-control column remains the only width change: 150 px during the check and 130 px after Done. Alternative considered: widening the two-cell rows to fill the gap, or letting the rune controls go ragged; both leave unused space or make icon sizes inconsistent.

### Decision: Item icons reuse the Data Dragon cache

`DataDragonUrls.ItemIcon` and `ChampionImageService.GetItemIconAsync(int itemId)` cache under `items/<version>/<id>.png`. The overlay uses 1220 for the third cell and 1221/1207 for the badges. Failure returns null and the existing placeholder path is used.

## Risks / Trade-offs

- **The live API may never report the role-quest slot** → the manual badge covers it; detection is additive and tolerant.
- **Role quest completion timing is invisible** → the user marks it when it happens; running timers recompute from their starts.
- **Unleashed Teleport's level curve may change** → `TeleportCooldownRules` is a small, versioned rule next to the base table; the wiki template currently gives 330 to 240 over levels 1–10.
- **The 10:00 transformation cap is an approximation** → documented in the engine and applied once; tests pin the behavior.
- **A missed 10:00 poll uses a later level for the cap** → the poll runs at 250 ms; the risk is a one-off level difference.
- **Remembered Bot boots can be stale** → the fallback only applies when the role slot does not expose the boots and the quest is complete.
- **The compact Top cells are smaller than every other row's cells** → 24 px icons and 7 px timer text still fit the normal four-character clock; verified against the mock, and the 26×40 px hit target remains usable.
- **A 12 px badge covers portrait art** → bottom-right corner and a dark backing keep it legible; no layout growth.

## Migration Plan

No settings or persisted state change. Existing installs pick up role quest detection automatically; manual marks start absent each match. Rollback is a source revert; there is no stored schema to undo.
