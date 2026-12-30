# TrapWeights: typing, adaptive steps, card footer, presets

Changes to `2026-12-30-trap-weights-design.md`. Where the two differ, this file wins.

## Steps
- `+` and `-` step by the band of the weight: 1 below 20, 5 below 50, 10 below 200, 50 below 1000, else 100.
- `+` uses the band of the current weight `w`; `-` uses the band of `w - 1`, so up then down returns to the same value.
- Clamp 0..9999. A step that would pass the game's weight stops on it (both directions). A weight equal to the game's is not stored.
- Replaces the fixed step of 10 and its from-zero special case.

## Typing
- Clicking the weight turns it into an input field (digits only, 4 max).
- Enter or clicking elsewhere saves, Esc cancels, empty cancels. Neither Esc nor any typed key may close the menu, change tabs or toggle a card.

## Card footer
- The controls (`-`, weight, `+`, %, reset) are a footer inside each card's own frame, under the name plate.
- They use the card's own frame, colours, pattern material and font, so they read as part of the card, for every rarity, full-art cards and turned-off cards.
- Cards on the trap on/off screen highlight on hover but do not grow or tilt. Other screens are unchanged.
- Clicking a control never toggles the card. Rows must not overlap and the last row is fully reachable.
- "Reset all weights" is unchanged.

## Presets
The game's presets (`GameRulesPresetMenu`) save rules, turned-off traps and start modifiers. The mod extends them.
- Saving a preset also saves the weight overrides, keyed by preset id, in the mod's own folder under `BepInEx/config` (never inside the game's `rulespresets` folder).
- Loading a preset restores its weights. A preset with no saved weights, including built-in ones, resets all weights to the game's.
- Deleting a preset deletes its saved weights and clears it as default.
- A "Set as default" button in the preset's load popup toggles that preset as default (at most one), and shows which state it is in.
- The default preset is loaded when you start hosting, online or local. Nothing happens when you join someone else. A missing or unreadable default does nothing.
- Built-in presets can be the default.

## Non-goals
Gamepad control of the new buttons and field; sharing presets with clients; game settings outside the rules menu.

## Testing
Unit tests: stepping bands and round trips, preset weight save/load/delete, default set/clear, bad files. In-game: the rest.
