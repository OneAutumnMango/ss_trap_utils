using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Menus;
using Menus.UI.Rules;
using Menus.UI.Rules.GameRulesObstacleUi;
using TrapWeights.Menu;
using UI.TabsSystem;

namespace TrapWeights.Patches
{
    /// <summary>
    /// The rules menu's hotkeys do nothing while a weight is typed: Esc and Backspace close it, R toggles it, Q and E
    /// change the tab, WASD and the arrows move the focus. Clicks on its buttons still work, because the press has
    /// already closed the field.
    /// </summary>
    [HarmonyPatch]
    public static class TypingKeysPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(GameRulesMenu), nameof(GameRulesMenu.CloseMenu));
            yield return AccessTools.Method(typeof(Tabs), nameof(Tabs.Next), Type.EmptyTypes);
            yield return AccessTools.Method(typeof(Tabs), nameof(Tabs.Previous), Type.EmptyTypes);
            yield return AccessTools.Method(typeof(GameRulesObstacleMenu), "OnPlayerNavigate");
            yield return AccessTools.Method(typeof(GameRulesPresetMenu), "OnPlayerNavigate");
        }

        private static bool Prefix() => !WeightField.BlocksKeys;
    }

    /// <summary>While a weight is typed, hovering a card must not take the focus, and the click that ends it must not toggle one.</summary>
    [HarmonyPatch]
    public static class TypingCardsPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(GameRulesObstacleMenu), "SetCurrentElement");
            yield return AccessTools.Method(typeof(GameRulesObstacleMenu), "ValidateObstacleDescription");
        }

        private static bool Prefix() => !WeightField.BlocksCards;
    }
}
