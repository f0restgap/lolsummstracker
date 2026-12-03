# Tasks

## 1. Data model and parser

- [x] 1.1 Add `GamePositions`, `SpellSlot.Three`, `SummonerSpells.QuestTeleport`, and the `PlayerState` role-quest helpers (`RoleQuestItemId`, `HasTeleport`, `IsTop`, `IsBottom`, `RoleQuestSpellId`); verify the solution builds and existing Core tests still pass.
- [x] 1.2 Parse a role-quest item from tolerant property names and a role/quest/bound-only nested `itemID` fallback, never from the `items` array; add parser tests for object, numeric, nested, missing, and false-positive cases and verify they pass.
- [x] 1.3 Add the 390-second quest Teleport entry and Crimson Lucidity (3171, +20 haste) to the game data, plus role-quest item constants; verify the new item/base tests and existing cooldown tests pass.

## 2. Role-quest state in the engine

- [x] 2.1 Add `RoleQuestRules` and engine state for enabled mode, reported Top/Bot rewards, manual marks, last haste boots, and effective item ids; verify tests cover auto Top/Bot detection, role gating, and no-position behavior.
- [x] 2.2 Wire effective role-quest items into `HasteFor`/cooldown calculation, including Bot role-slot boots, the remembered Bot boots fallback, and no double counting; verify haste tests cover 3171, 3158 in the role slot, and inventory plus role-slot duplicates.
- [x] 2.3 Implement `SetTopQuestMark`/`SetBotQuestMark` with recompute, reported-reward override, role restriction, per-match pruning in `Reconcile`, and reset in `Clear`; verify mark, unmark, prune, and reset tests pass.
- [x] 2.4 Update diagnostics to show the effective haste and role-quest item/mark state; verify the diagnostics build compiles and a mock run shows the values.

## 3. Teleport and the third spell

- [x] 3.1 Add `TeleportCooldownRules` and stored base cooldown data on usages, applying 300 seconds before 10:00, the level-based Unleashed cooldown after 10:00, haste, and the 30-second Top reduction; verify tests for levels 1, 5, and 10+, before/after 10:00, and reduced Teleport pass.
- [x] 3.2 Apply the 10:00 transformation cap to a running Teleport and keep it through later recomputes; verify tests for a pre-10:00 Teleport still running at 10:00, a later mark change, and expiry.
- [x] 3.3 Expose and track `SpellSlot.Three` for Top enemies without Teleport: start, cancel, independent state, haste, reconciliation when the spell or role changes, and rejection when role quests are disabled; verify the new engine tests pass.

## 4. Presenter

- [x] 4.1 Add `CellView.ItemIconId`, `EnemyRowView.Quest`, and `RoleQuestBadgeView`; expose the third cell and the Top/Bot badge only when role quests are enabled and the role qualifies; verify presenter tests for each role and mode.
- [x] 4.2 Verify running/idle/up-time/unsupported behavior of the third cell and the complete/incomplete/interactive states of both badges with presenter tests.
- [x] 4.3 Run the full existing presenter test file and confirm the two-cell, rune-check, and display-mode tests still pass unchanged.

## 5. Overlay and application wiring

- [x] 5.1 Add `DataDragonUrls.ItemIcon` and `ChampionImageService.GetItemIconAsync` with the same cache and failure behavior as spell icons; verify the URL/cache tests pass.
- [x] 5.2 Render the third cell with the item icon and include the quest-cell presence in the row signature so role/spell changes rebuild once; verify with a WPF harness that the cell starts, cancels, and shows the item icon.
- [x] 5.3 Add the 12×12 portrait badge with complete/incomplete/interactive states, item icons 1221/1207, consumed clicks, no tooltip, and no layout growth; verify with the harness that a mark changes only the badge and does not change window width or height.
- [x] 5.4 Add `AppController.ToggleRoleQuest` and wire the badge click; verify a harness click starts/removes the corresponding effect and leaves the game focus path unchanged.
- [x] 5.5 Update the mock roster to show a Top enemy without Teleport (third cell), a Bot role-slot boots badge, and Mid upgraded boots; verify the mock snapshot tests and a mock run.
- [x] 5.6 Update `README.md` for role-quest detection, the manual portrait badge, the Top third cell, evolving Teleport, and the 3171/3158 haste values; verify the documented behavior matches the mock and tests.
- [x] 5.7 Render a three-cell Top row with compact cells so its spell width matches a two-cell row; verify no empty spell column remains and the overlay width stays 150 px during the rune check and 130 px after Done.

## 6. Integration verification

- [x] 6.1 Build the solution with zero warnings and run the full test suite; verify all tests pass.
- [x] 6.2 Run the mock overlay and verify the third cell, both badge states, the rune-check width shrink/grow, no tooltips, and unchanged drag/focus behavior.
- [x] 6.3 Check the working tree for temporary harness or downloaded role-icon files and remove them; verify `git status` is clean apart from the intended source and change files.

## Workflow follow-up

- Review the completed change, then archive it and sync the main specs.
- Commit the archived change with the repository's required co-author trailer.
