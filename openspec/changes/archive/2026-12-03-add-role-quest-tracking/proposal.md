# Proposal

## Why

Summoner's Rift role quests change enemy summoner spell cooldowns in ways the tracker currently ignores: the Top reward can add a third Teleport and shorten Teleport's cooldown, Teleport itself evolves into Unleashed Teleport at 10:00, Mid's upgraded boots grant more summoner haste, and Bot's reward moves boots into a slot the live API may not report. Without accounting for these, tracked cooldowns can be minutes too long and a Top enemy can have an entire spell missing.

## What Changes

- Detect a role-quest reward item from the live client payload, with a compact per-enemy manual fallback when the game does not expose it.
- Model a third tracked spell for Top enemies who did not take Teleport: the bonus Unleashed Teleport from the Top quest, subject to summoner haste.
- Resolve Teleport dynamically: 300 s before 10:00, then Unleashed Teleport's level-based cooldown (330 s down to 240 s), with a 30 s reduction while the Top quest reward is active.
- Count the Mid quest's upgraded boots (Crimson Lucidity) at +20 summoner haste, and count Bot boots from the role-quest slot or, if absent, from the last haste boots the enemy held.
- Add a compact non-tooltip role-quest badge on eligible enemy portraits, and a third spell cell for the Top bonus Teleport.
- Keep role-quest marks per match, like rune-haste marks, and reset them when the match ends.

## Capabilities

### New Capabilities

- `role-quests`: detects, marks, and applies Summoner's Rift role quest rewards that affect summoner spell tracking, including the Top bonus Teleport and Bot boots relocation.

### Modified Capabilities

- `cooldown-engine`: Teleport gains an evolving cooldown, a third quest spell can be tracked, and role-quest haste and boots sources join the effective-haste calculation.
- `overlay-tracking`: eligible enemies gain a role-quest badge, Top enemies without Teleport gain a third spell cell rendered compactly within the two-cell width, and the footprint rules account for that cell.

## Impact

- `src/LoLSummTracker.Core/LiveClient/MatchModels.cs`, `LiveClientDataParser.cs`: role-quest item field and fallback parsing.
- `src/LoLSummTracker.Core/Game/CooldownEngine.cs`, `BaseCooldownTable.cs`, `SummonerHasteRules.cs`, `SummonerSpells.cs`: role-quest state, third slot, dynamic Teleport, item haste.
- `src/LoLSummTracker.Core/Overlay/OverlayPresenter.cs` and `src/LoLSummTracker.App/Ui/OverlayWindow.cs`, `AppController.cs`, `ChampionImageService.cs`: third cell, portrait badge, item icons.
- Tests and fixtures; mock data; README.
- No settings schema change; role-quest state is per match. The third spell cell does not widen the overlay: that row's three cells are compact so they match the width of every other row's two cells.
