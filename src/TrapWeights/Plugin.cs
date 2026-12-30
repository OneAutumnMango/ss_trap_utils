using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.Mono;
using HarmonyLib;
using TrapWeights.Core;
using TrapWeights.Patches;

namespace TrapWeights
{
    [BepInPlugin("slipskid.trapweights", "TrapWeights", BuildInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        public static WeightStore Store;
        internal static PresetStore Presets;
        /// <summary>Weights can be typed: the patches that keep the keys and clicks from the game's menu are in place.</summary>
        internal static bool CanType { get; private set; }

        private static ConfigEntry<string> _weights;

        private void Awake()
        {
            Log = Logger;

            _weights = Config.Bind("General", "Weights", "",
                "Trap weight overrides as id=weight pairs joined by ';'. Traps not listed use the game's weight.");
            Store = WeightStore.Parse(_weights.Value, out var skipped);
            foreach (var entry in skipped)
                Log.LogWarning($"Skipped bad weight entry: {entry}");

            Presets = new PresetStore(Path.Combine(Paths.ConfigPath, "TrapWeights"));

            // Useless without each other: weights that can't be seen, or controls that do nothing.
            var weights = Patch(typeof(WeightPatches));
            var menu = Patch(typeof(MenuPatches));
            if (weights == null || menu == null)
            {
                weights?.UnpatchSelf();
                menu?.UnpatchSelf();
                Log.LogError("A required patch failed, the game's weights apply");
                return;
            }

            // The mod works without these. Both typing patches are tried, so that both failures are logged.
            var keys = Patch(typeof(TypingKeysPatch));
            var cards = Patch(typeof(TypingCardsPatch));
            CanType = keys != null && cards != null;
            Patch(typeof(PresetPatches));
            Patch(typeof(CardScalePatch));
            Log.LogInfo($"TrapWeights {BuildInfo.Version} loaded");
        }

        /// <summary>Applies one patch class completely or not at all. Returns null if it failed.</summary>
        private static Harmony Patch(Type type)
        {
            // An id of its own, so that undoing it leaves the other classes alone.
            var harmony = new Harmony("slipskid.trapweights." + type.Name);
            try
            {
                harmony.CreateClassProcessor(type).Patch();
                return harmony;
            }
            catch (Exception e)
            {
                harmony.UnpatchSelf();
                Log.LogError($"{type.Name} failed: {e}");
                return null;
            }
        }

        /// <summary>Writes the overrides to the config file.</summary>
        public static void Save() => _weights.Value = Store.Serialize();
    }
}
