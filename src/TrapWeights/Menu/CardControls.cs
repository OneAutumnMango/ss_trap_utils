using System.Globalization;
using System.Linq;
using Game;
using Menus.UI;
using Menus.UI.Rules.GameRulesObstacleUi;
using Obstacles;
using TMPro;
using TrapWeights.Core;
using TrapWeights.Patches;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TrapWeights.Menu
{
    /// <summary>The weight strip on one trap card. Lives on the card's root, next to the game's CustomButton.</summary>
    public class CardControls : MonoBehaviour
    {
        private ObstacleSelectionElement _element;
        private GameObject _strip;
        private TMP_Text _weight, _percent;
        private GameObject _reset;

        private ObstacleDescription Trap => _element.Description;
        private string Id => Trap.id.ToString();
        private int Vanilla => WeightPatches.Vanilla(Trap);
        private int Effective => Plugin.Store.Effective(Id, Vanilla);

        /// <summary>Adds missing controls to the menu and shows the current weights. Only the host sees them.</summary>
        public static void UpdateAll(GameRulesObstaclesToRemove menu)
        {
            var isHost = GameManager.instance.IsServer;
            var elements = menu.holder.GetComponentsInChildren<ObstacleSelectionElement>(true).Where(e => e.Description).ToArray();
            if (elements.Length == 0) return;

            ResetAllButton.Show(menu, elements[0].nameLabel.font, isHost);

            if (!isHost)
            {
                foreach (var controls in menu.holder.GetComponentsInChildren<CardControls>(true)) controls._strip.SetActive(false);
                return;
            }

            var removed = GameManager.instance.networkVariables.obstaclesToRemove.Value;
            var cards = elements.Select(e => For(menu, e)).ToArray();
            var weights = cards.Select(c => removed.Contains(c.Trap) ? 0 : c.Effective).ToArray();
            var total = weights.Sum();
            for (var i = 0; i < cards.Length; i++) cards[i].Show(Chance.Percent(weights[i], total));
        }

        private static CardControls For(GameRulesObstaclesToRemove menu, ObstacleSelectionElement element)
        {
            var controls = element.GetComponent<CardControls>();
            if (controls) return controls;

            controls = element.gameObject.AddComponent<CardControls>();
            controls._element = element;
            controls.Build(menu);
            return controls;
        }

        private void Build(GameRulesObstaclesToRemove menu)
        {
            var font = _element.nameLabel.font;

            // The card is 350x500 around the root's centre and its name ends at y -232. The strip covers the border
            // below that and part of the gap to the next row.
            var strip = Ui.Panel(transform, "TrapWeights", new Color(0.06f, 0.07f, 0.13f, 0.95f));
            Ui.Place(strip.rectTransform, 0, -254, 336, 40);
            strip.gameObject.AddComponent<ClickBlocker>();
            _strip = strip.gameObject;

            Button(menu, "-", -144, () => Plugin.Store.Decrease(Id, Vanilla));
            _weight = Ui.Text(strip.transform, "", font, 24);
            Ui.Place(_weight.rectTransform, -84, 0, 72, 36);
            Button(menu, "+", -24, () => Plugin.Store.Increase(Id, Vanilla));
            _percent = Ui.Text(strip.transform, "", font, 22);
            Ui.Place(_percent.rectTransform, 60, 0, 100, 36);
            // The game's font has no reset arrow.
            _reset = Button(menu, font.HasCharacter('\u21ba', true) ? "\u21ba" : "R", 144, () => Plugin.Store.Reset(Id));
        }

        private GameObject Button(GameRulesObstaclesToRemove menu, string label, float x, UnityAction change)
        {
            var button = Ui.Button(_strip.transform, label, _element.nameLabel.font, 26, () =>
            {
                change();
                Plugin.Save();
                UpdateAll(menu);
            });
            Ui.Place((RectTransform)button.transform, x, 0, 44, 36);
            return button.gameObject;
        }

        private void Show(double percent)
        {
            _strip.SetActive(true);
            _weight.text = Effective.ToString(CultureInfo.InvariantCulture);
            _percent.text = percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
            _reset.SetActive(Plugin.Store.IsOverridden(Id, Vanilla));
        }

        /// <summary>Swallows clicks between the buttons, which would otherwise bubble up and toggle the card.</summary>
        private class ClickBlocker : MonoBehaviour, IPointerClickHandler
        {
            public void OnPointerClick(PointerEventData eventData) { }
        }
    }

    /// <summary>
    /// "Reset all weights", left of the game's reset button. That button row is shared by every rules tab, so this
    /// component sits on the trap menu and shows the button only while the menu is open.
    /// </summary>
    public class ResetAllButton : MonoBehaviour
    {
        private GameObject _button;

        public static void Show(GameRulesObstaclesToRemove menu, TMP_FontAsset font, bool visible)
        {
            var self = menu.GetComponent<ResetAllButton>();
            if (!self)
            {
                if (!visible) return;
                self = menu.gameObject.AddComponent<ResetAllButton>();
                self.Build(menu, font);
            }
            self._button.SetActive(visible);
        }

        private void Build(GameRulesObstaclesToRemove menu, TMP_FontAsset font)
        {
            var button = Ui.Button(menu.resetButton.transform.parent, "Reset all\nweights", font, 22, () =>
            {
                Plugin.Store.ResetAll();
                Plugin.Save();
                CardControls.UpdateAll(menu);
            });
            button.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            // Outside the row, whose two buttons fill it. 168 wide in total still fits a 4:3 screen.
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
            rt.pivot = new Vector2(1, 0.5f);
            rt.anchoredPosition = new Vector2(-8, 0);
            rt.sizeDelta = new Vector2(160, 70);
            _button = button.gameObject;
        }

        // The menu's Refresh shows it again.
        private void OnDisable()
        {
            if (_button) _button.SetActive(false);
        }
    }

    internal static class Ui
    {
        public static Image Panel(Transform parent, string name, Color color)
        {
            var image = Create(parent, name).AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static TMP_Text Text(Transform parent, string text, TMP_FontAsset font, float size)
        {
            var label = Create(parent, "Text").AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        public static Button Button(Transform parent, string label, TMP_FontAsset font, float size, UnityAction onClick)
        {
            var image = Panel(parent, "TrapWeights " + label, new Color(0.28f, 0.31f, 0.50f, 1f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            button.colors = colors;
            button.onClick.AddListener(onClick);

            var rt = Text(image.transform, label, font, size).rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>Position and size relative to the parent's centre.</summary>
        public static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static GameObject Create(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
