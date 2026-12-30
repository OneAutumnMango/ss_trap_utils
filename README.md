# TrapWeights

A BepInEx mod for Slip & Skid that sets how often each trap appears.

- **Host only:** the controls are shown only to the host.
- **Where:** on each card of the trap on/off screen (`-`, weight, `+`, chance %, reset arrow, in a footer below the name), plus **Reset all weights** left of the game's reset button.
- **Step:** grows with the weight (1 below 20, 5 below 50, 10 below 200, 50 below 1000, else 100), from 0 to 9999. Click the weight to type one.
- **Presets:** the game's rule presets also save and load the weights, and one preset can be the default that loads when you start hosting. Stored in `BepInEx/config/TrapWeights`.
- **Weight 0:** the random draw never picks the trap.
- **All-zero fallback:** if your weights leave a draw with nothing to pick, the game's weights are used for that draw. A game rule that swaps in traps is instead skipped when all its candidates are 0.
- **The % is approximate:** context rules, maximum quantities and special rarity rules are not counted.

Player documentation: [thunderstore/README.md](thunderstore/README.md).

## Building

Copy `Directory.Build.props.user.example` to `Directory.Build.props.user` and set `ProfileDir` to your r2modman profile. A build of the plugin also deploys it to that profile.

```
dotnet test tests/TrapWeights.Core.Tests -c Release
pwsh build/package.ps1                  # dist/TrapWeights-<version>.zip
pwsh build/check-version.ps1 <version>  # manifest and changelog agree
pwsh build/make-stubs.ps1               # refresh lib/ after a game or BepInEx update
```

The version is written in `thunderstore/manifest.json` and `thunderstore/CHANGELOG.md`. Publishing to Thunderstore is disabled in the release workflow until the mod is ready.
