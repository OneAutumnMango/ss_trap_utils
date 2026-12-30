using System.Globalization;
using System.Linq;
using Game;
using Menus.UI;
using Menus.UI.Rules.GameRulesObstacleUi;
using Obstacles;
using TMPro;
using TrapWeights.Core;
using TrapWeights.Patches;
using UI;
using UI.VectorGraphics;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TrapWeights.Menu
{
    /// <summary>The weight strip on one trap card. Lives on the card's root, next to the game's CustomButton.</summary>
    public class CardControls : MonoBehaviour
    {
        // Canvas units (1080 per screen height), relative to the card's centre. The card is 350x500 and scaled 0.7 at
        // rest, 0.75 when banned and 0.8 when hovered; rows are 390 apart. So a hovered card's name ends at y -176 and
        // the next row starts at -202 (banned) or -215: the strip fits between them.
        private const float StripY = -191, StripWidth = 235, StripHeight = 26, Outline = 2;
        private const float ButtonHeight = 22, ButtonWidth = 30;
        private const float MinusX = -100.5f, WeightX = -60, PlusX = -19.5f, PercentX = 44.5f, ResetX = 104.5f;
        private const float WeightWidth = 50, PercentWidth = 90;
        private const float WeightFontSize = 17, PercentFontSize = 15;
        /// <summary>Space below the last row, whose strip would otherwise be cut off by the scroll view.</summary>
        private const int BottomPadding = 16;

        private ObstacleSelectionElement _element;
        private RectTransform _strip;
        private GradientImageWithBorderRadius _fill;
        private TMP_Text _weight, _percent;
        private StripButton _minus, _plus, _reset;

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

            ResetAllButton.Show(menu, isHost);

            if (!isHost)
            {
                foreach (var controls in menu.holder.GetComponentsInChildren<CardControls>(true)) controls._strip.gameObject.SetActive(false);
                return;
            }

            if (menu.gridLayout.padding.bottom < BottomPadding)
            {
                menu.gridLayout.padding.bottom = BottomPadding;
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)menu.gridLayout.transform);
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
            var material = _element.rarityIconHolder.material;

            // A white rim like the card's own border keeps the strip apart from a hovered card's name plate.
            var rim = Ui.Pill(transform, "TrapWeights", material, 0, 0, StripWidth + 2 * Outline, StripHeight + 2 * Outline);
            rim.gameObject.AddComponent<ClickBlocker>();
            _strip = rim.rectTransform;
            _fill = Ui.Pill(_strip, "Fill", material, 0, 0, StripWidth, StripHeight);

            _minus = Button(menu, Icon.Shape.Minus, MinusX, ButtonWidth, () => Plugin.Store.Decrease(Id, Vanilla));
            _weight = Ui.Text(_strip, font, WeightFontSize, WeightX, WeightWidth, StripHeight);
            _plus = Button(menu, Icon.Shape.Plus, PlusX, ButtonWidth, () => Plugin.Store.Increase(Id, Vanilla));
            _percent = Ui.Text(_strip, font, PercentFontSize, PercentX, PercentWidth, StripHeight);
            _reset = Button(menu, Icon.Shape.Reset, ResetX, ButtonHeight, () => Plugin.Store.Reset(Id));
            Pin();
        }

        private StripButton Button(GameRulesObstaclesToRemove menu, Icon.Shape icon, float x, float width, UnityAction change)
        {
            var body = Ui.Pill(_strip, icon.ToString(), _element.rarityIconHolder.material, x, 0, width, ButtonHeight);
            var button = body.gameObject.AddComponent<StripButton>();
            button.Init(body, Icon.Create(body.transform, icon));
            button.onClick.AddListener(() =>
            {
                change();
                Plugin.Save();
                UpdateAll(menu);
            });
            return button;
        }

        private void Show(double percent)
        {
            // The card's current colours: by rarity, or grey while the trap is banned.
            var gradient = _element.rarityIconHolder.threeColorsGradient;
            _fill.EditGradientColors(gradient);
            var color = gradient.Evaluate(0.5f);
            _minus.SetColor(color);
            _plus.SetColor(color);
            _reset.SetColor(color);

            _weight.text = Effective.ToString(CultureInfo.InvariantCulture);
            _percent.text = percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
            _reset.gameObject.SetActive(Plugin.Store.IsOverridden(Id, Vanilla));
            _strip.gameObject.SetActive(true);
        }

        // The card grows and tilts under the mouse. Its scale is tweened in a LateUpdate, so undo it after all of those.
        private void OnEnable() => Canvas.willRenderCanvases += Pin;
        private void OnDisable() => Canvas.willRenderCanvases -= Pin;

        /// <summary>Keeps the strip still on screen by undoing the card's scale and rotation.</summary>
        private void Pin()
        {
            var scale = transform.localScale.x;
            if (!_strip || scale <= 0) return;
            var rotation = Quaternion.Inverse(transform.localRotation);
            _strip.localScale = Vector3.one / scale;
            _strip.localRotation = rotation;
            _strip.localPosition = rotation * new Vector3(0, StripY, 0) / scale;
        }

        /// <summary>Swallows clicks between the buttons, which would otherwise bubble up and toggle the card.</summary>
        private class ClickBlocker : MonoBehaviour, IPointerClickHandler
        {
            public void OnPointerClick(PointerEventData eventData) { }
        }
    }

    /// <summary>A strip button: a lighter shade of the strip that brightens on hover and turns white when pressed.</summary>
    internal class StripButton : Button
    {
        private const float NormalTint = 0.2f, HoverTint = 0.45f, PressedTint = 1f, PressedIconScale = 0.8f;

        private MaskableVectorGraphic _body;
        private Icon _icon;
        private Color _color;

        public void Init(MaskableVectorGraphic body, Icon icon)
        {
            _body = body;
            _icon = icon;
            targetGraphic = body;
            navigation = new Navigation { mode = Navigation.Mode.None };
        }

        public void SetColor(Color color)
        {
            _color = color;
            DoStateTransition(currentSelectionState, true);
        }

        // Runs before Init too, when the component is enabled.
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (!_body) return;
            var pressed = state == SelectionState.Pressed;
            var tint = pressed ? PressedTint : state == SelectionState.Highlighted ? HoverTint : NormalTint;
            _body.color = Color.Lerp(_color, Color.white, tint);
            _icon.color = pressed ? _color : Color.white;
            _icon.rectTransform.localScale = Vector3.one * (pressed ? PressedIconScale : 1f);
        }
    }

    /// <summary>A button icon drawn as lines, because the game's font has no reset arrow.</summary>
    internal class Icon : MaskableGraphic
    {
        public enum Shape { Minus, Plus, Reset }

        // Canvas units. Feather is the soft edge that stands in for anti-aliasing.
        private const float Size = 14, HalfLine = 5, Thickness = 2.2f, Feather = 0.6f;
        private const float ArcRadius = 5, ArcStart = -170, ArcEnd = 110, HeadLength = 5.5f, HeadHalfWidth = 3.6f;
        private const int ArcSteps = 28;

        private Shape _shape;

        public static Icon Create(Transform parent, Shape shape)
        {
            var icon = Ui.Create(parent, "Icon").AddComponent<Icon>();
            icon._shape = shape;
            icon.raycastTarget = false;
            Ui.Place(icon.rectTransform, 0, 0, Size, Size);
            return icon;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_shape == Shape.Reset)
            {
                DrawReset(vh);
                return;
            }
            Line(vh, new Vector2(-HalfLine, 0), new Vector2(HalfLine, 0));
            if (_shape == Shape.Plus) Line(vh, new Vector2(0, -HalfLine), new Vector2(0, HalfLine));
        }

        /// <summary>A counterclockwise arrow, open at the top left.</summary>
        private void DrawReset(VertexHelper vh)
        {
            var points = new Vector2[ArcSteps + 1];
            for (var i = 0; i <= ArcSteps; i++) points[i] = OnCircle(Mathf.Lerp(ArcStart, ArcEnd, (float)i / ArcSteps)) * ArcRadius;
            Line(vh, points);

            var outward = OnCircle(ArcEnd);
            var forward = new Vector2(-outward.y, outward.x);
            var end = points[ArcSteps];
            var first = vh.currentVertCount;
            Vertex(vh, end + outward * HeadHalfWidth, 1);
            Vertex(vh, end - outward * HeadHalfWidth, 1);
            Vertex(vh, end + forward * HeadLength, 1);
            vh.AddTriangle(first, first + 1, first + 2);
        }

        private static Vector2 OnCircle(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        private void Line(VertexHelper vh, params Vector2[] points)
        {
            const float inner = (Thickness - Feather) / 2, outer = (Thickness + Feather) / 2;
            for (var i = 0; i < points.Length; i++)
            {
                var along = (points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
                var side = new Vector2(-along.y, along.x);
                var first = vh.currentVertCount;
                Vertex(vh, points[i] - side * outer, 0);
                Vertex(vh, points[i] - side * inner, 1);
                Vertex(vh, points[i] + side * inner, 1);
                Vertex(vh, points[i] + side * outer, 0);
                if (i == 0) continue;
                for (var v = first; v < first + 3; v++)
                {
                    vh.AddTriangle(v - 4, v, v + 1);
                    vh.AddTriangle(v - 4, v + 1, v - 3);
                }
            }
        }

        private void Vertex(VertexHelper vh, Vector2 position, float alpha)
        {
            var c = color;
            c.a *= alpha;
            vh.AddVert(position, c, Vector4.zero);
        }
    }

    /// <summary>
    /// "Reset all weights", left of the game's reset button. That button row is shared by every rules tab, so this
    /// component sits on the trap menu and shows the button only while the menu is open.
    /// </summary>
    public class ResetAllButton : MonoBehaviour
    {
        // Canvas units. The game's row is 1100 wide and centred; a 4:3 screen leaves 170 beside it. The corner radii,
        // border and text size are the row's own.
        private const float RowWidth = 1100, MaxWidth = 340, Gap = 10, Border = 5, RowRadius = 16.5f, ButtonRadius = 9.5f;
        private const float MinFontSize = 8;

        private MaskableVectorGraphic _frame;
        private MaskableVectorGraphic[] _bodies;

        public static void Show(GameRulesObstaclesToRemove menu, bool visible)
        {
            var self = menu.GetComponent<ResetAllButton>();
            if (!self)
            {
                if (!visible) return;
                self = menu.gameObject.AddComponent<ResetAllButton>();
                self.Build(menu);
            }
            if (visible) self.Resize();
            self._frame.gameObject.SetActive(visible);
        }

        private void Build(GameRulesObstaclesToRemove menu)
        {
            var original = menu.resetButton;
            var frame = Ui.Create(original.transform.parent, "TrapWeights ResetAll");
            // Inactive, so that the copy wakes up only after it has lost the game's listeners and label.
            frame.SetActive(false);
            frame.AddComponent<LayoutElement>().ignoreLayout = true;
            _frame = frame.AddComponent<GradientImageWithBorderRadius>();
            _frame.material = original.targetGraphic.material;
            // As tall as the row, just outside its left edge.
            var rt = _frame.rectTransform;
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(1, 0.5f);
            rt.anchoredPosition = new Vector2(-Gap, 0);

            var button = Instantiate(original, rt);
            button.name = "Button";
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.useLocalizationString = false;
            button.onEnter = new UnityEvent();
            button.onExit = new UnityEvent();
            button.onDown = new UnityEvent();
            button.onUp = new UnityEvent();
            button.onSubmit = new UnityEvent();
            button.onSubmit.AddListener(() =>
            {
                Plugin.Store.ResetAll();
                Plugin.Save();
                CardControls.UpdateAll(menu);
            });
            button.label.text = "Reset all weights";
            button.label.enableWordWrapping = false;
            button.label.fontSizeMin = MinFontSize;

            var body = (RectTransform)button.transform;
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(Border, Border);
            body.offsetMax = new Vector2(-Border, -Border);
            _bodies = button.GetComponentsInChildren<MaskableVectorGraphic>(true);
        }

        private void Resize()
        {
            var canvas = (RectTransform)_frame.transform.GetComponentInParent<Canvas>(true).rootCanvas.transform;
            var width = Mathf.Min(MaxWidth, (canvas.rect.width - RowWidth) / 2 - 2 * Gap);
            _frame.rectTransform.sizeDelta = new Vector2(width, 0);
            Ui.SetRadius(_frame, RowRadius, width);
            foreach (var body in _bodies) Ui.SetRadius(body, ButtonRadius, width - 2 * Border);
        }

        // The menu's Refresh shows it again.
        private void OnDisable()
        {
            if (_frame) _frame.gameObject.SetActive(false);
        }
    }

    internal static class Ui
    {
        /// <summary>A white shape with round ends, drawn by the graphic and material the cards use.</summary>
        public static GradientImageWithBorderRadius Pill(Transform parent, string name, Material material, float x, float y, float width, float height)
        {
            var pill = Create(parent, name).AddComponent<GradientImageWithBorderRadius>();
            pill.material = material;
            Place(pill.rectTransform, x, y, width, height);
            SetRadius(pill, Mathf.Min(width, height) / 2, Mathf.Max(width, height));
            return pill;
        }

        /// <summary>The game's shader measures the radius in halves of the longer side.</summary>
        public static void SetRadius(MaskableVectorGraphic graphic, float radius, float longerSide) => graphic.EditBorderRadius(radius / (longerSide / 2));

        public static TMP_Text Text(Transform parent, TMP_FontAsset font, float size, float x, float width, float height)
        {
            var label = Create(parent, "Text").AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            Place(label.rectTransform, x, 0, width, height);
            return label;
        }

        /// <summary>Position and size relative to the parent's centre.</summary>
        public static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        public static GameObject Create(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
