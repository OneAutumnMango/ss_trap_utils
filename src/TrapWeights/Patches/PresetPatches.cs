using System;
using System.Collections;
using Game;
using Game.GameMode;
using HarmonyLib;
using Menus;
using Menus.UI.Rules;
using TrapWeights.Core;
using TrapWeights.Menu;

namespace TrapWeights.Patches
{
    /// <summary>Keeps weights with the game's rule presets, and loads the default preset when hosting starts.</summary>
    [HarmonyPatch]
    public static class PresetPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameRulesPresetMenu), nameof(GameRulesPresetMenu.SavePreset))]
        private static void SavePostfix(GameRulesPresetMenu.GameRulesPreset preset, bool __result) => Try("Saving the preset's weights", () =>
        {
            // A client can save the host's rules, but does not know the host's weights.
            if (__result && GameManager.instance.IsServer) Plugin.Presets.Save(preset.id, Plugin.Store);
        });

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameRulesPresetMenu), nameof(GameRulesPresetMenu.DeletePreset))]
        private static void DeletePostfix(GameRulesPresetMenu.GameRulesPreset preset, bool __result) => Try("Deleting the preset's weights", () =>
        {
            if (__result) Plugin.Presets.Delete(preset.id);
        });

        // Every load ends here: the menu's and the default preset's.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameManagerNetworkVariables), nameof(GameManagerNetworkVariables.LoadPreset))]
        private static void LoadPostfix(GameManagerNetworkVariables __instance, GameRulesPresetMenu.GameRulesPreset preset)
        {
            // The game ignores these too.
            if (!__instance.IsServer || string.IsNullOrEmpty(preset.id)) return;

            var weights = new WeightStore();
            Try("Reading the preset's weights", () =>
            {
                weights = Plugin.Presets.Load(preset.id, out var skipped);
                foreach (var entry in skipped) Plugin.Log.LogWarning($"Skipped bad weight entry in preset '{preset.name}': {entry}");
            });
            Try("Applying the preset's weights", () =>
            {
                Plugin.Store = weights;
                Plugin.Save();
                // The game has already refreshed the cards, with the old weights.
                if (GameRulesMenu.instance) MenuPatches.Update(GameRulesMenu.instance.removeObstaclesMenu);
            });
        }

        // Runs once per hosted session: the game spawns these variables when the server starts, sets its default rules
        // here, and keeps them until the connection closes.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameManagerNetworkVariables), nameof(GameManagerNetworkVariables.OnNetworkSpawn))]
        private static void SpawnPostfix(GameManagerNetworkVariables __instance) => Try("Loading the default preset", () =>
        {
            if (__instance.IsServer && Plugin.Presets.DefaultId != null) __instance.StartCoroutine(LoadDefault(__instance));
        });

        /// <summary>Waits for the lobby, whose rules menu holds the built-in presets. Ends with the session, if that comes first.</summary>
        private static IEnumerator LoadDefault(GameManagerNetworkVariables variables)
        {
            while (!GameRulesMenu.instance) yield return null;
            // Let the rest of the lobby wake up.
            yield return null;

            Try("Loading the default preset", () =>
            {
                // The other modes have no rules menu, and time trial times would not be comparable.
                if (GameManager.instance.currentGameMode.type != GameMode.GameModeType.Classic) return;

                AccessTools.Method(typeof(GameRulesPresetMenu), "LoadAllPresets")
                    .Invoke(null, new object[] { GameRulesMenu.instance.presetMenu.gamePresetsFiles });
                var index = GameRulesPresetMenu.allPresets.FindIndex(p => Plugin.Presets.IsDefault(p.id));
                if (index >= 0) variables.LoadPreset(GameRulesPresetMenu.allPresets[index]);
                else Plugin.Log.LogWarning("The default preset was not found, the game's default rules apply");
            });
        }

        // The game has just closed the popup here, so the copied button does not wake up before it is set up.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameRulesPresetMenu), "OnEnable")]
        private static void MenuOpenPostfix(GameRulesPresetMenu __instance) => Try("Adding the default preset button", () => DefaultPresetButton.Add(__instance));

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameRulesPresetMenu), "OpenPresetLoadPopUp")]
        private static void PopUpPostfix(GameRulesPresetMenu __instance, GameRulesPresetMenu.GameRulesPreset preset) =>
            Try("Showing the default preset button", () => DefaultPresetButton.Show(__instance, preset.id));

        internal static void Try(string what, Action action)
        {
            try { action(); }
            catch (Exception e) { Plugin.Log.LogError($"{what} failed: {e}"); }
        }
    }
}
