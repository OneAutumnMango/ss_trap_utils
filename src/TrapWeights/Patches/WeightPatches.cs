using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Obstacles;
using TrapWeights.Core;

namespace TrapWeights.Patches
{
    [HarmonyPatch(typeof(ObstacleDescription))]
    public static class WeightPatches
    {
        // While set, the patches leave the game's weights and draw alone.
        private static bool _suppress;

        /// <summary>The game's weight, ignoring overrides.</summary>
        public static int Vanilla(ObstacleDescription d)
        {
            var previous = _suppress;
            _suppress = true;
            try { return d.RarityWeight; }
            finally { _suppress = previous; }
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(ObstacleDescription.RarityWeight), MethodType.Getter)]
        private static void RarityWeightPostfix(ObstacleDescription __instance, ref int __result)
        {
            if (!_suppress) __result = Plugin.Store.Effective(__instance.id.ToString(), __result);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(ObstacleDescription.GetRandomWeightedObstacleDescription))]
        private static void DrawPostfix(ObstacleDescription[] descriptions, Dictionary<ObstacleDescription, int> selectionHistory,
            (int, ObstacleDescription)[] currentList, int currentCount, ref ObstacleDescription __result)
        {
            // Only the main draw (which passes currentList) gets the fallback. ObstacleManager.ApplyBias passes none and
            // skips the bias on a null pick, so a trap set to 0 is never inserted by a bias.
            if (_suppress || currentList == null) return;

            var hasPick = __result != null;
            var poolHasEntry = descriptions.Any(d => Plugin.Store.HasEntry(d.id.ToString()));
            if (!Fallback.Needed(hasPick, hasPick ? __result.RarityWeight : 0, poolHasEntry)) return;

            _suppress = true;
            try { __result = ObstacleDescription.GetRandomWeightedObstacleDescription(descriptions, selectionHistory, currentList, currentCount); }
            finally { _suppress = false; }
        }
    }
}
