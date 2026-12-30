using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Menus.UI;
using Menus.UI.Rules.GameRulesObstacleUi;
using TrapWeights.Menu;
using UnityEngine;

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

        // The game tilts the card under the mouse, which moves its buttons. Mark it instead.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameRulesObstacleMenu), "Update")]
        private static void MenuUpdatePostfix(GameRulesObstacleMenu __instance, ObstacleSelectionElement ____currentElement, bool ____isEditingOptions)
        {
            if (!(__instance is GameRulesObstaclesToRemove)) return;
            try
            {
                if (____currentElement) ____currentElement.transform.rotation = Quaternion.identity;
                CardControls.Highlight(____isEditingOptions ? ____currentElement : null);
            }
            catch (Exception e)
            {
                LogOnce(e);
            }
        }

        /// <summary>Shows the current weights on the trap cards, if they are visible.</summary>
        internal static void Update(GameRulesObstacleMenu menu)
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

        private static bool _logged;

        /// <summary>For code that runs every frame.</summary>
        private static void LogOnce(Exception e)
        {
            if (_logged) return;
            _logged = true;
            Plugin.Log.LogError($"Trap card highlight failed: {e}");
        }
    }

    /// <summary>Keeps the cards of the trap screen at one size: the game grows the one under the mouse and turned-off ones.</summary>
    [HarmonyPatch]
    public static class CardScalePatch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            new[] { "DefaultScale", "SelectedScale", "HoverScale", "SelectScale" }
                .Select(name => AccessTools.DeclaredPropertyGetter(typeof(GameRulesObstaclesToRemove), name));

        private static void Postfix(ref float __result) => __result = CardControls.CardScale;
    }
}
