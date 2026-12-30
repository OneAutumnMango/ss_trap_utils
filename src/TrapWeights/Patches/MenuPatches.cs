using System;
using HarmonyLib;
using Menus.UI.Rules.GameRulesObstacleUi;
using TrapWeights.Menu;

namespace TrapWeights.Patches
{
    [HarmonyPatch]
    public static class MenuPatches
    {
        // Also runs when the menu opens: its OnEnable creates the cards, then calls Refresh.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameRulesObstacleMenu), nameof(GameRulesObstacleMenu.Refresh))]
        private static void RefreshPostfix(GameRulesObstacleMenu __instance) => Update(__instance);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameRulesObstaclesToRemove), "OnValidateElement")]
        private static void OnValidateElementPostfix(GameRulesObstaclesToRemove __instance) => Update(__instance);

        private static void Update(GameRulesObstacleMenu menu)
        {
            try
            {
                if (menu is GameRulesObstaclesToRemove traps && traps.isActiveAndEnabled) CardControls.UpdateAll(traps);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Trap weight controls failed: {e}");
            }
        }
    }
}
