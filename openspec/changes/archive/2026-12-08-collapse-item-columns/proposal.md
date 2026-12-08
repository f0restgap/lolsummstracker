# Collapse tracked-item columns into shared slots

## Why

Every tracked item currently reserves its own column for the whole match. With Zhonya's Hourglass and Guardian Angel supported that means two columns, yet in the vast majority of games no single enemy holds both, so most rows carry a permanently blank cell. In the reported case — Guardian Angel on one enemy and Zhonya's on another — one column is entirely empty even though no enemy could ever use both columns at once.

## What Changes

- Replace the per-item reserved columns with a per-match item **slot count**: the most tracked items any single enemy has held at once. It never shrinks during a match and is discarded when the match ends.
- Pack each row's owned tracked items into the leftmost slots in catalog order and leave the remaining slots blank, so different enemies show different items in the same column.
- An enemy that does hold two tracked items still gets two slots; the overlay widens at most once, when such an item is first seen.
- Resolve clicked item cells by player and slot, using the item currently shown in that slot, rather than by a per-item column identity.

## Out of Scope

- Changing which items are tracked or their base cooldowns.
- Persisting item-slot capacity across matches.
- Any change to spell, rune, or role-quest cells.
