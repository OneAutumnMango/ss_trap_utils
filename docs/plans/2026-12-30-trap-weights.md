# TrapWeights Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A BepInEx mod that lets the host set each trap's spawn weight from the cards on the game's trap on/off screen.
**Architecture:** `TrapWeights.Core` holds all the logic with no game references and is unit tested. The plugin applies Harmony patches to the weight lookup, the draw method and the trap menu.
**Tech Stack:** C#, netstandard2.1, BepInEx 6 (Unity Mono), HarmonyX, uGUI, TextMeshPro, xunit on net9.0.
**Spec:** `docs/specs/2026-12-30-trap-weights-design.md`
**Assumptions:**
- Assumes generation runs on the host: a client's weights have no effect.
- Assumes `RarityWeight` is not inlined before patching: if it is, overrides do nothing (Task 2 checks this in-game).

All paths are relative to `C:\msys64\home\david\slipandskid_modding\trap_weights`. The template repo is `..\map_editor` (read it, never change it). Decompiled game source is in `..\decompiled`.

## Global Constraints

- Step 10, weights clamped to 0..9999.
- Version 0.1.0, written only in `thunderstore/manifest.json` and `thunderstore/CHANGELOG.md`.
- Plugin GUID `slipskid.trapweights`, name `TrapWeights`.
- Controls are shown only to the host (`GameManager.instance.IsServer`).
- Thunderstore publish job present with `if: false`.
- No GitHub remote, no push.
- Never commit `Directory.Build.props.user`.

## Review Focus

- The only weighted trap is at max quantity or context-blocked, the rest are 0: the game's weights are used, not the first trap in the list (Task 2 test).
- Hand-edited config (spaces, duplicates, negatives, junk): bad entries are skipped, good ones load (Task 1 test).
- Menu refreshed or reopened repeatedly: one set of controls per card (Task 3 check).
- Clicking `-`, `+` or reset: the card does not toggle on/off (Task 3 check).
- Joining someone else's game: no controls, no errors (Task 3 check).

---

### Task 1: Repo scaffold and Core logic

**Files:**
- Create: `.gitignore`, `Directory.Build.props`, `Directory.Build.props.user.example`, `Directory.Build.props.user` (copy from `..\map_editor`), `TrapWeights.sln`, `thunderstore/manifest.json`
- Create: `src/TrapWeights.Core/TrapWeights.Core.csproj`, `WeightStore.cs`, `Chance.cs`
- Test: `tests/TrapWeights.Core.Tests/TrapWeights.Core.Tests.csproj`, `WeightStoreTests.cs`

**Interfaces:**
- Consumes: nothing
- Produces (namespace `TrapWeights.Core`):
  - `public sealed class WeightStore` with `public const int Step = 10, Max = 9999;`
  - `int Effective(string id, int vanilla)`, `bool IsOverridden(string id, int vanilla)`, `bool HasEntry(string id)`
  - `void Increase(string id, int vanilla)`, `void Decrease(string id, int vanilla)`, `void Reset(string id)`, `void ResetAll()`
  - `string Serialize()`, `static WeightStore Parse(string text, out List<string> skipped)`
  - `public static class Chance { static double Percent(int weight, int total); }`

**Security flag:** `none`

**Does NOT cover:** validating that ids are real traps (unknown ids are kept and ignored).

Copy the scaffold files from `..\map_editor` with these differences: `Version` regex unchanged; the `RequireProfileDir` condition names `TrapWeights`; `.gitignore` drops the `ONLINE_TESTING.md` lines. Manifest:

```json
{
  "name": "TrapWeights",
  "version_number": "0.1.0",
  "website_url": "",
  "description": "Set how often each trap appears in Slip & Skid, from the trap on/off screen. Host only.",
  "dependencies": ["SlipSkid_Modding-BepInExPack_SlipSkid-6.0.697"]
}
```

- [ ] **Step 1: Write the failing tests** (`WeightStoreTests.cs`)

```csharp
// Untouched_UsesVanilla:        Effective("a",37)==37, IsOverridden false, Serialize()==""
// Increase_FromVanilla:         Increase("a",37) -> 47
// Unique_UpDownDown:            vanilla 2: Increase -> 12; Decrease -> 2 (IsOverridden false); Decrease -> 0
// FromZero_LowVanilla:          vanilla 2 at 0: Increase -> 2
// FromZero_HighVanilla:         vanilla 37 at 0: Increase -> 10
// Decrease_PassingVanilla:      vanilla 37, Parse("a=40"): Decrease -> 37; Decrease -> 27
// Clamps:                       Parse("a=9995"): Increase -> 9999; Parse("a=0"): Decrease -> 0
// BackToVanilla_NotStored:      Increase then Decrease on vanilla 110 -> HasEntry false
// Reset_OneAndAll:              Reset("a") leaves "b"; ResetAll() -> Serialize()==""
// RoundTrip:                    Parse("b=5;a=0").Serialize()=="a=0;b=5"
// Parse_SkipsBadEntries:        Parse(" a = 20 ;junk;b=-1;c=10000;d=x;=5;a=30;;", out s):
//                               Serialize()=="a=30" (last wins), s.Count==5 ("junk","b=-1","c=10000","d=x","=5")
// Parse_NullOrEmpty:            both give Serialize()=="" and no skipped entries
// Percent:                      Percent(25,100)==25.0; Percent(0,0)==0.0
```

- [ ] **Step 2:** Run `dotnet test tests/TrapWeights.Core.Tests`. Expected: build FAILS, `WeightStore` not found.
- [ ] **Step 3: Implement** the interfaces above. `+`: from 0, `vanilla < Step ? vanilla : Step`, else `w + Step`. `-`: `w - Step`, but `vanilla` if `w > vanilla && w - Step < vanilla`; then clamp. A result equal to `vanilla` removes the entry. Format is `id=weight` joined by `;`, sorted by id (ordinal).
- [ ] **Step 4:** Run the same command. Expected: PASS.
- [ ] **Step 5: Commit** `Add scaffold and weight logic`

### Task 2: Plugin and generation patches

**Files:**
- Create: `src/TrapWeights/TrapWeights.csproj`, `Plugin.cs`, `Patches/WeightPatches.cs`, `src/TrapWeights.Core/Fallback.cs`, `build/make-stubs.ps1` (copy from `..\map_editor`), `lib/` (generated)
- Test: `tests/TrapWeights.Core.Tests/FallbackTests.cs`

**Interfaces:**
- Consumes: `WeightStore` (Task 1)
- Produces:
  - `TrapWeights.Plugin.Store` (`static WeightStore`), `Plugin.Save()` (writes `Store.Serialize()` to the config), `Plugin.Log`
  - `TrapWeights.Patches.WeightPatches.Vanilla(ObstacleDescription d) -> int` (the game's weight, ignoring overrides)
  - `TrapWeights.Core.Fallback.Needed(bool hasPick, int pickWeight, bool poolHasEntry) -> bool`

**Security flag:** `none`

**Does NOT cover:** the game's special rarity rules drawing from a pool whose traps are all 0 (the game's weights apply there, as the spec says).

The csproj is `..\map_editor\src\MapMaker\MapMaker.csproj` renamed, keeping the `VersionConstant` and `DeployToProfile` targets. References kept: Assembly-CSharp, UnityEngine, CoreModule, UI, UIModule, TextRenderingModule, TextMeshPro, Netcode.Runtime, Localization, BepInEx ×3, 0Harmony. Add others only if the build asks.

- [ ] **Step 1: Failing test**

```csharp
// NoPick_WithEntry_Needed:      Needed(false,0,true)  == true
// ZeroPick_WithEntry_Needed:    Needed(true,0,true)   == true
// GoodPick_NotNeeded:           Needed(true,10,true)  == false
// NoEntry_NeverNeeded:          Needed(false,0,false) == false
```

- [ ] **Step 2:** `dotnet test tests/TrapWeights.Core.Tests` FAILS, then implement `Fallback.Needed` and it PASSES.
- [ ] **Step 3: Implement `Plugin`**: config `General/Weights` (string, default `""`), parse with a warning per skipped entry, `Harmony.PatchAll()` in `Awake`; on exception `UnpatchSelf()` and log an error.
- [ ] **Step 4: Implement `WeightPatches`**:
  - Postfix on the `ObstacleDescription.RarityWeight` getter: `__result = Store.Effective(id, __result)` unless a static `_suppress` is set. `id` is `d.id.ToString()`.
  - Postfix on `ObstacleDescription.GetRandomWeightedObstacleDescription`: if not `_suppress` and `Fallback.Needed(...)`, set `_suppress`, call the method again with the same arguments into `__result`, clear `_suppress` in a `finally`.
  - `Vanilla(d)` reads `d.RarityWeight` with `_suppress` set, restoring the previous value.
- [ ] **Step 5:** Create stubs and build. Run `./build/make-stubs.ps1`, then `dotnet build src/TrapWeights -c Release`. Expected: 0 errors, DLLs copied to `<ProfileDir>\BepInEx\plugins\TrapWeights`. If `refasmer` is missing, ask the user before installing it.
- [ ] **Step 6: In-game check** (user launches the modded profile): put one trap at weight 9999 by editing the config, host a game. Expected: that trap dominates the offers and `BepInEx/LogOutput.log` has no TrapWeights errors. If it does not dominate, the getter was inlined: replace the getter postfix by a prefix on the draw method that does the weighted draw itself.
- [ ] **Step 7: Commit** `Add plugin and weight patches`

### Task 3: Card controls

**Files:**
- Create: `src/TrapWeights/Patches/MenuPatches.cs`, `src/TrapWeights/Menu/CardControls.cs`

**Interfaces:**
- Consumes: `Plugin.Store`, `Plugin.Save()`, `WeightPatches.Vanilla`, `Chance.Percent`
- Produces: nothing

**Security flag:** `none`

**Does NOT cover:** gamepad input; non-host players; the start-modifiers screen.

- [ ] **Step 1: Implement `MenuPatches`**: postfix on `GameRulesObstacleMenu.Refresh` and on `GameRulesObstaclesToRemove.OnValidateElement` (so % follows on/off). Act only when the menu is a `GameRulesObstaclesToRemove`, is active and the player is host. Cards: `menu.holder.GetComponentsInChildren<ObstacleSelectionElement>(true)`.
- [ ] **Step 2: Implement `CardControls : MonoBehaviour`**, one per card, added to the object holding the card's `CustomButton` (not the tilting element) and reused if present. Bottom strip: `-`, weight, `+`, `%` to one decimal, and `↺` active only when `IsOverridden`. Plain uGUI `Button`s with `Navigation.Mode.None`; font from `element.nameLabel.font`. Any click saves and updates every card. Total for % is the sum of effective weights of traps not in `obstaclesToRemove`; a disabled trap shows 0.
- [ ] **Step 3: Add "Reset all weights"**: a new `Button` beside `menu.resetButton` (do not clone it: the clone keeps the game's reset listener), `LayoutElement.ignoreLayout = true`, created once. It calls `ResetAll()`, saves and updates.
- [ ] **Step 4:** `dotnet build src/TrapWeights -c Release`. Expected: 0 errors.
- [ ] **Step 5: In-game check** (user): controls fit and are readable on the cards; `-`/`+`/`↺` do not toggle the card; reopening the menu five times shows one set; disabling a trap changes the others' %; reset all works and the game's reset button still only affects on/off; weights survive a restart; a joining client without the mod sees no error. Fix what fails, rebuild, recheck.
- [ ] **Step 6: Commit** `Add trap weight controls to the trap menu`

### Task 4: Packaging, CI and docs

**Files:**
- Create: `build/package.ps1`, `build/check-version.ps1`, `.github/workflows/ci.yml`, `.github/workflows/release.yml`, `thunderstore.toml`, `thunderstore/README.md`, `thunderstore/CHANGELOG.md`, `thunderstore/icon.png`, `README.md`

**Interfaces:**
- Consumes: project paths from Tasks 1 and 2
- Produces: nothing

**Security flag:** `none`

Copy from `..\map_editor`, renaming `MapMaker` to `TrapWeights` and `MapMaker.Format` to `TrapWeights.Core`. Differences: `package.ps1` has no `maps/.keep` (stage or expected list); the `thunderstore` job has `if: false` with the comment `# Disabled until the mod is ready.`; toml description matches the manifest. CHANGELOG starts `## 0.1.0`. READMEs say: host only, where the controls are, step 10, weight 0, the all-zero fallback, % is approximate. `icon.png` is a new 256x256 PNG drawn with `System.Drawing` (original art).

- [ ] **Step 1:** Create the files.
- [ ] **Step 2:** `./build/check-version.ps1 0.1.0` prints `All version strings are 0.1.0`.
- [ ] **Step 3:** `./build/package.ps1` creates `dist/TrapWeights-0.1.0.zip`.
- [ ] **Step 4:** `dotnet test tests/TrapWeights.Core.Tests -c Release` PASSES.
- [ ] **Step 5: Commit** `Add packaging, workflows and docs`
