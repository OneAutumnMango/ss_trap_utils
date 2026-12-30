using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.Mono;
using HarmonyLib;
using TrapWeights.Core;

namespace TrapWeights
{
    [BepInPlugin("slipskid.trapweights", "TrapWeights", BuildInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        public static WeightStore Store;
        internal static PresetStore Presets;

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

            var harmony = new Harmony("slipskid.trapweights");
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                Log.LogInfo($"TrapWeights {BuildInfo.Version} loaded");
            }
            catch (Exception e)
            {
                harmony.UnpatchSelf();
                Log.LogError($"Patching failed, the game's weights apply: {e}");
            }
        }

        /// <summary>Writes the overrides to the config file.</summary>
        public static void Save() => _weights.Value = Store.Serialize();
    }
}
