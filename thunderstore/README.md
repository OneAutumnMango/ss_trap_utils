> **AI Disclosure:** this mod was made with AI.

# TrapWeights

Set how often each trap appears in Slip & Skid. The game only lets you turn traps on or off; this mod adds a weight to each one.

**Host only.** Traps are generated on the host, and the controls are shown only to the host.

## Controls

Open the trap on/off screen in the game rules. Each card gets a strip below the trap's name:

| Control | What it does |
|---|---|
| `-` / `+` | lowers or raises the weight by 10 (0 to 9999) |
| number | the current weight |
| % | the trap's approximate chance among the enabled traps |
| `R` (or a reset arrow) | goes back to the game's weight; shown only when you have changed it |

**Reset all weights**, to the left of the game's reset button, puts every trap back to the game's weight. The game's own reset button still only turns traps on or off.

The new buttons work with the mouse; there are no gamepad controls for them.

## Weights

- A higher weight makes a trap appear more often. The game's weights depend on rarity: Common 110, Uncommon 60, Rare 37, Ultra Rare 25, Legendary 12, Unique 2.
- Steps of 10 start from the current weight. Going down from a changed weight stops at the game's weight when it would pass it (a Unique trap: 2, `+` 12, `-` 2, `-` 0). From 0, `+` gives the game's weight if that is under 10, otherwise 10.
- **Weight 0:** the trap is never picked by the random draw.
- **All-zero fallback:** if a draw has nothing left to pick because of your weights (every candidate is 0, or the only weighted ones are not allowed at that moment), the game's own weights are used for that draw. A game rule that swaps in traps is instead skipped when all its candidates are 0.
- **The % is approximate.** It is the weight divided by the total of all enabled traps (0 for a disabled trap). Context rules, maximum quantities and the game's special rarity rules are not counted.
- Turning traps on or off, maximum quantities and the game's rarity rules work as before.

Weights are kept between sessions in `BepInEx/config/slipskid.trapweights.cfg`. They are not saved in the game's rule presets.

## Installing

Install through a mod manager (r2modman / Thunderstore), which also installs the required BepInEx pack (`SlipSkid_Modding-BepInExPack_SlipSkid`).
