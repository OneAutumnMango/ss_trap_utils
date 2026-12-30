# TrapWeights: design

A standalone BepInEx mod for Slip & Skid that sets how often each trap appears. The game only lets you turn traps on or off.

## Scope

- One weight per trap, edited on the cards of the game's trap on/off screen.
- Reset one trap, or all traps, to the game's weights.
- Weights persist between game sessions.

Non-goals (first version): per-rarity-tier settings, gamepad controls for the new buttons, saving weights in the game's rule presets, syncing to or showing controls on clients, publishing to Thunderstore.

## How the game picks traps

`ObstacleDescription.GetRandomWeightedObstacleDescription` draws by `RarityWeight`, a lookup on the trap's rarity: Common 110, Uncommon 60, Rare 37, UltraRare 25, Legendary 12, Unique 2. A trap scores 0 if its generation context is invalid or it has reached `maxQuantity`. Generation runs on the host.

## Architecture

| Unit | Does | Depends on |
|---|---|---|
| `TrapWeights.Core` | Stores overrides (trap id to weight), steps, resets, computes chance %, converts to and from a string | nothing from the game |
| Weight patch | Harmony postfix on the `RarityWeight` getter: returns the override if there is one | Core |
| Menu patch | Adds the controls to `GameRulesObstaclesToRemove` cards and the reset-all button | Core, game UI |
| Plugin | Loads the BepInEx config, applies patches | BepInEx |

## Behaviour

**Weights**
- `+` and `-` change the weight by 10, clamped to 0..9999.
- The first step starts from the game's weight. Stepping from a value below 10 down gives 0, except that `-` returns to the game's weight when it would pass it (Unique: 2, `+` gives 12, `-` gives 2, `-` gives 0).
- From 0, `+` gives the game's weight if that is under 10, otherwise 10.
- A weight equal to the game's is not stored, so reset and "back to default" are the same state.
- Overrides are keyed by trap id and kept in one config entry. Traps without an entry, including ones added by game updates, use the game's weight. Entries for unknown ids are kept and ignored.

**Menu** (host only)
- Each card shows `-`, the weight, `+`, an approximate chance %, and a reset button that appears when the weight is overridden.
- The screen has a "Reset all weights" button. The game's own reset button stays about on/off only.
- Clicking any of the new controls must not toggle the card.
- Chance % = weight / sum of the weights of all enabled traps; 0 for a disabled trap. It is approximate: context rules, max quantity and the game's special rarity rules are not counted.

**Generation**
- Weight 0 means the random draw never picks the trap, and a bias never inserts it: a bias whose candidates are all 0 is skipped.
- On/off, max quantity, context rules and rarity rules (minimum rarity, biases) are unchanged.

## Error handling

- All enabled traps at 0: the main draw uses the game's weights instead, so generation never falls through to the first trap in the list. A game rule that swaps in traps (a bias) is skipped when all its candidates are 0.
- Malformed config entries are skipped with a warning; the rest load.
- If a patch target is missing after a game update, log an error and leave the game unmodified.

## Failure modes checked

| Risk | Handling |
|---|---|
| Mono inlines the small `RarityWeight` getter, so the postfix never runs | Patch at plugin load, before first generation, and confirm in-game. If it fails, patch `GetRandomWeightedObstacleDescription` instead |
| A candidate pool (e.g. modifiers only) is all 0 while other traps are not | The all-zero fallback is evaluated on the pool being drawn from, not on every trap. It applies to the main draw only; a bias whose candidates are all 0 is skipped |
| Card buttons do not fit on the 0.7-scale cards | Check the layout in-game early, before polishing |

The second row means the fallback needs a postfix on `GetRandomWeightedObstacleDescription`: when the main draw picks nothing or a weight-0 trap, it draws again with the game's weights. This also covers the case where the only weighted traps are blocked by context or max quantity.

## Repo

`slipandskid_modding/trap_weights/`, local git, laid out like `map_editor`: `src/`, `tests/`, `build/`, `lib/` stubs, `thunderstore/`, `.github/workflows/`. Version starts at 0.1.0, read from `thunderstore/manifest.json`. The Thunderstore publish job is present but disabled with `if: false`.

## Testing

- Unit tests (Core): stepping and clamping, the low-weight cases above, reset one and all, chance %, config round-trip and malformed input.
- In-game: patches apply, controls fit and do not toggle cards, a weight of 0 and a very large weight visibly change what is offered, weights survive a restart, a client without the mod can join.
