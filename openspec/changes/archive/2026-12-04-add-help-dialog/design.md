# Design

## Context

See `proposal.md`. The tray menu currently offers **Show overlay**, **Rune check…**, **Settings…**, **Match data…**, **About…**, and **Exit**. Informational text reuses `InfoWindow`, a fixed 520 px window that sizes to its `TextBlock` and has no `ScrollViewer`. The README contains a player-facing guide, but it is not shipped with the published single-file executable.

## Goals / Non-Goals

**Goals:**

- Open a usable guide from the tray in every mode, including `--mock`.
- Cover the interactions a player needs while the overlay is running.
- Keep the guide readable on small screens with scrolling and resizing.

**Non-Goals:**

- Mirroring or generating the guide from `README.md`.
- Adding search, hyperlinks, or interactive controls to the guide.
- Changing the overlay, tray actions other than Help, tracking, or settings.

## Decisions

### Decision: Use a dedicated HelpWindow rather than InfoWindow

`InfoWindow` is a fixed 520 px, size-to-content `TextBlock` with no scrolling. A full guide is taller than a small screen and would be clipped. `HelpWindow` uses a `ScrollViewer` over a `StackPanel` of headings and wrapped paragraphs, with a fixed initial size, a minimum size, and `CanResize`. The visual style stays plain, matching `SettingsWindow` and `InfoWindow`.

### Decision: Curate the guide instead of mirroring the README

`README.md` is not published beside the executable, and it contains maintainer material such as patch-day upkeep and release steps. Embedding the whole file would ship irrelevant and potentially stale content. `HelpContent` holds the player-facing sections as static C# strings, so the text travels inside the single-file executable and needs no network or files.

### Decision: Keep the dialog modal

**Help…** opens with `ShowDialog`, matching **Settings…**, **Match data…**, and **About…**. The overlay's polling and rendering continue on the dispatcher while the dialog is open, so timers keep updating and the overlay is not changed. The dialog can be closed with its standard window controls.

### Decision: Put the tray item above About

The guide is reference material, so it sits with the other informational actions: after **Match data…** and before **About…**.

## Risks / Trade-offs

- **The guide duplicates README text and can drift** → keep the in-app text focused on player actions and update it with the same change that alters those actions; `README.md` remains the detailed reference.
- **A fixed initial height is wrong on a small screen** → the window is resizable, scrolls, and has a modest minimum size; it starts centered and does not exceed a typical work area at 560×640.
- **Another modal window can be opened from the tray** → this matches the existing About and Settings behavior; closing the guide returns to the tray or the game unchanged.
- **Clicks on the guide cannot reach the game while it is open** → intentional: the guide is a normal dialog, and closing it restores the previous foreground behavior.

## Migration Plan

No data or settings migration. The action is additive; rollback is a source revert.
