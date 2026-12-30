> **AI Disclosure:** this mod was made with AI.

# TrapUtils

Set how often each trap appears in Slip & Skid. The game only lets you turn traps on or off; this mod adds a weight to each one.

**Host only.** Traps are generated on the host, and the controls are shown only to the host.

## Controls

Open the trap on/off screen in the game rules. Each card gets a row of controls below the trap's name:

| Control | What it does |
|---|---|
| `-` / `+` | lowers or raises the weight (0 to 9999); the step grows with the weight |
| number | the current weight; click it to type one. Enter or a click elsewhere saves, Esc cancels |
| % | the trap's approximate chance among the enabled traps |
| reset arrow | goes back to the game's weight; shown only when you have changed it |

**Reset all weights**, to the left of the game's reset button, puts every trap back to the game's weight. The game's own reset button still only turns traps on or off.

The new buttons work with the mouse; there are no gamepad controls for them. Cards on this screen are outlined under the mouse instead of growing and tilting.

## Weights

- A higher weight makes a trap appear more often. The game's weights depend on rarity: Common 110, Uncommon 60, Rare 37, Ultra Rare 25, Legendary 12, Unique 2.
- `+` and `-` change the weight by 1 below 20, 5 below 50, 10 below 200, 50 below 1000 and 100 above that. A step that would pass the game's weight stops on it.
- **Weight 0:** the trap is never picked by the random draw.
- **All-zero fallback:** if a draw has nothing left to pick because of your weights (every candidate is 0, or the only weighted ones are not allowed at that moment), the game's own weights are used for that draw. A game rule that swaps in traps is instead skipped when all its candidates are 0.
- **The % is approximate.** It is the weight divided by the total of all enabled traps (0 for a disabled trap). Context rules, maximum quantities and the game's special rarity rules are not counted.
- Turning traps on or off, maximum quantities and the game's rarity rules work as before.

Weights are kept between sessions in `BepInEx/config/slipskid.traputils.cfg`.

## Presets

The game's rule presets also keep your weights:

- Saving a preset saves the current weights with it. Loading it brings them back.
- A preset without saved weights (the built-in ones, or one saved without this mod) puts all weights back to the game's.
- **Set as default** (added by this mod), in the window that opens when you click a preset, loads that preset each time you start hosting a classic game, online or local. The button then says **Default (click to clear)**. Only one preset can be the default, and built-in ones can be too.
- Nothing is loaded when you join someone else's game. A preset you save there has no weights.

With a default preset, weights you changed but did not save in a preset are replaced the next time you host. The files are in `BepInEx/config/TrapUtils`.

## Installing

Install through a mod manager (r2modman / Thunderstore), which also installs the required BepInEx pack (`SlipSkid_Modding-BepInExPack_SlipSkid`).
