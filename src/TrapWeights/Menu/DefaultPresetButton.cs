using Menus.UI.Rules;
using TrapWeights.Patches;
using UI;
using UnityEngine;
using UnityEngine.UI;

namespace TrapWeights.Menu
{
    /// <summary>
    /// "Set as default" in the preset's load popup, between the game's load and delete buttons. Their row shares its
    /// width equally between the visible buttons.
    /// </summary>
    public class DefaultPresetButton : MonoBehaviour
    {
        private CustomButton _button;
        private string _presetId;

        /// <summary>Call while the popup is closed.</summary>
        public static void Add(GameRulesPresetMenu menu)
        {
            if (menu.GetComponent<DefaultPresetButton>()) return;

            var original = menu.presetLoadButton;
            var button = Instantiate(original, original.transform.parent);
            button.name = "TrapWeights Default";
            button.transform.SetSiblingIndex(original.transform.GetSiblingIndex() + 1);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Ui.Detach(button);
            button.label.enableWordWrapping = false;

            var self = menu.gameObject.AddComponent<DefaultPresetButton>();
            self._button = button;
            button.onSubmit.AddListener(() => PresetPatches.Try("Changing the default preset", self.Toggle));
        }

        public static void Show(GameRulesPresetMenu menu, string presetId)
        {
            var self = menu.GetComponent<DefaultPresetButton>();
            if (!self) return;
            self._presetId = presetId;
            self.UpdateLabel();
        }

        private void Toggle()
        {
            if (Plugin.Presets.IsDefault(_presetId)) Plugin.Presets.ClearDefault();
            else Plugin.Presets.SetDefault(_presetId);
            UpdateLabel();
        }

        private void UpdateLabel() => _button.label.text = Plugin.Presets.IsDefault(_presetId) ? "Default (click to clear)" : "Set as default";
    }
}
