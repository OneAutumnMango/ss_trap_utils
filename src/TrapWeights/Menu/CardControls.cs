using System;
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
    /// <summary>
    /// The weight controls on one trap card: a footer row below the trap's name. The card's own frame is made taller to
    /// hold it. Lives on the card's root, next to the game's CustomButton.
    /// </summary>
    public class CardControls : MonoBehaviour
    {
        /// <summary>The scale of every card on this screen. The game's resting scale: cards no longer grow.</summary>
        public const float CardScale = 0.7f;

        // Card units: the card is 350x500, centred, before the scale. Its name plate is the bottom of BackgroundOutline.
        /// <summary>How much taller the card gets. The grid's rows grow by the same, so the gap between cards stays.</summary>
        private const float FooterHeight = 44;
        /// <summary>The frame's inner edge: BackgroundOutline ends this far above the card's bottom.</summary>
        private const float FrameBottom = 16.67f;
        private const float PlateGap = 8, PlateWidth = 310, PlateHeight = 34, ButtonHeight = 26;
        private const float MinusX = -129, WeightX = -69, PlusX = -9, PercentX = 64, ResetX = 133;
        private const float StepWidth = 44, WeightWidth = 72, PercentWidth = 98, ResetWidth = 36;
        private const float WeightFontSize = 24, PercentFontSize = 21;
        /// <summary>Width of the ring around the card under the mouse, and the corner radius of the card's edge.</summary>
        private const float HighlightRing = 8, CardRadius = 12.5f;

        private static CardControls _highlighted;

        private ObstacleSelectionElement _element;
        private GradientImageWithBorderRadius _plate, _back;
        private Gradient _backColors;
        private RectTransform _controls;
        private TMP_Text _weight, _percent;
        private StripButton _minus, _weightButton, _plus, _reset;
        private WeightField _field;
        private float _footer;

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

            var cards = elements.Select(e => For(menu, e)).ToArray();
            var growth = 0f;
            foreach (var card in cards) growth = card.SetFooter(isHost);
            if (growth != 0) menu.gridLayout.cellSize += new Vector2(0, growth * CardScale);
            if (!isHost) return;

            var removed = GameManager.instance.networkVariables.obstaclesToRemove.Value;
            var weights = cards.Select(c => removed.Contains(c.Trap) ? 0 : c.Effective).ToArray();
            var total = weights.Sum();
            for (var i = 0; i < cards.Length; i++) cards[i].Show(Chance.Percent(weights[i], total));
        }

        /// <summary>Marks the card the mouse or gamepad is on, in place of the game's growing and tilting.</summary>
        public static void Highlight(ObstacleSelectionElement current)
        {
            var card = current ? current.GetComponent<CardControls>() : null;
            if (card == _highlighted) return;
            var previous = _highlighted;
            _highlighted = card;
            if (previous) previous.DrawHighlight();
            if (card) card.DrawHighlight();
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
            var material = _element.rarityIconHolder.material;
            var font = _element.nameLabel.font;
            _back = _element.cardWidth.GetComponent<GradientImageWithBorderRadius>();
            _backColors = _back.threeColorsGradient;

            // Drawn like the card's rarity plate, and below its overlay, so a turned-off card tints it too.
            _plate = Ui.Pill(_element.backgroundOutline.transform, "TrapWeights Plate", material, 0, 0, PlateWidth, PlateHeight);
            _plate.transform.SetSiblingIndex(_element.backgroundMainContainer.GetSiblingIndex() + 1);

            // Above everything on the card, or its shadow and overlay would take the clicks.
            _controls = (RectTransform)Ui.Create(_element.visualMainContainer, "TrapWeights Controls").transform;
            _controls.gameObject.AddComponent<Image>().color = Color.clear;
            _controls.gameObject.AddComponent<ClickBlocker>();
            var y = -(500 + FooterHeight) / 2 + FrameBottom + PlateGap + PlateHeight / 2;
            Ui.Place(_plate.rectTransform, 0, y, PlateWidth, PlateHeight);
            Ui.Place(_controls, 0, y, PlateWidth, PlateHeight);

            _field = _controls.gameObject.AddComponent<WeightField>();
            _field.Build(material, font, WeightFontSize, WeightX, WeightWidth, ButtonHeight, weight => Change(menu, () => Plugin.Store.Set(Id, weight, Vanilla)));

            _minus = Button(material, "Minus", MinusX, StepWidth, body => Icon.Create(body, Icon.Shape.Minus));
            _minus.onClick.AddListener(() => Change(menu, () => Plugin.Store.Decrease(Id, Vanilla)));
            _weightButton = Button(material, "Weight", WeightX, WeightWidth, body => _weight = Ui.Text(body, font, WeightFontSize, 0, WeightWidth, ButtonHeight));
            _weightButton.NormalTint = 0;
            _weightButton.interactable = Plugin.CanType;
            _weightButton.onClick.AddListener(() =>
            {
                _field.Open(Effective, _plate.threeColorsGradient.Evaluate(0.5f));
                _weightButton.gameObject.SetActive(false);
            });
            _field.Closed = () => _weightButton.gameObject.SetActive(true);
            _plus = Button(material, "Plus", PlusX, StepWidth, body => Icon.Create(body, Icon.Shape.Plus));
            _plus.onClick.AddListener(() => Change(menu, () => Plugin.Store.Increase(Id, Vanilla)));
            _percent = Ui.Text(_controls, font, PercentFontSize, PercentX, PercentWidth, ButtonHeight);
            _reset = Button(material, "Reset", ResetX, ResetWidth, body => Icon.Create(body, Icon.Shape.Reset));
            _reset.onClick.AddListener(() => Change(menu, () => Plugin.Store.Reset(Id)));
        }

        private StripButton Button(Material material, string name, float x, float width, Func<Transform, Graphic> content)
        {
            var body = Ui.Pill(_controls, name, material, x, 0, width, ButtonHeight);
            var button = body.gameObject.AddComponent<StripButton>();
            button.Init(body, content(body.transform));
            return button;
        }

        private static void Change(GameRulesObstaclesToRemove menu, Action change)
        {
            change();
            Plugin.Save();
            UpdateAll(menu);
        }

        /// <summary>Makes room for the footer, or takes it away. Returns how much taller the card got.</summary>
        private float SetFooter(bool visible)
        {
            _plate.gameObject.SetActive(visible);
            _controls.gameObject.SetActive(visible);
            var growth = (visible ? FooterHeight : 0) - _footer;
            if (growth == 0) return 0;
            _footer += growth;

            // The card grows evenly around its centre. BackgroundOutline stretches along with it.
            var frame = _element.backgroundOutline;
            var frameHeight = frame.rectTransform.rect.height;
            Grow(_element.mainShadow, growth);
            Grow(_element.cardWidth, growth);
            Grow(_element.visualMainContainer, growth);
            KeepRadius(frame, frameHeight, frameHeight + growth);

            var art = _element.backgroundMainContainer;
            if (Trap.isFullArt)
            {
                // The art fills the card, also behind the footer. The game sets its offsets again on every refresh.
                KeepRadius(art.GetComponent<MaskableVectorGraphic>(), frameHeight, frameHeight + growth);
                _element.imageContainer.anchoredPosition += new Vector2(0, growth / 2);
            }
            else
            {
                // The picture keeps its size and moves up with the card's top, so only the frame below it gets taller.
                art.sizeDelta -= new Vector2(0, growth);
                art.anchoredPosition += new Vector2(0, growth / 2);
            }
            DrawHighlight();
            return growth;
        }

        private static void Grow(RectTransform rt, float growth)
        {
            var height = rt.rect.height;
            rt.sizeDelta += new Vector2(0, growth);
            KeepRadius(rt.GetComponent<MaskableVectorGraphic>(), height, height + growth);
        }

        /// <summary>The radius is relative to the height, so a taller shape needs a smaller one for the same corners.</summary>
        private static void KeepRadius(MaskableVectorGraphic graphic, float oldHeight, float newHeight)
        {
            if (graphic) graphic.EditBorderRadius(graphic.borderRadius * oldHeight / newHeight);
        }

        private void Show(double percent)
        {
            // The card's current colours: by rarity, or grey while the trap is banned.
            var gradient = _element.rarityIconHolder.threeColorsGradient;
            _plate.EditGradientColors(gradient);
            var color = gradient.Evaluate(0.5f);
            foreach (var button in new[] { _minus, _weightButton, _plus, _reset }) button.SetColor(color);

            _weight.text = Effective.ToString(CultureInfo.InvariantCulture);
            _percent.text = percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
            _reset.gameObject.SetActive(Plugin.Store.IsOverridden(Id, Vanilla));
            _field.Sync();
            DrawHighlight();
        }

        /// <summary>The card's white back, in the card's colour and a little larger, shows as a ring around it.</summary>
        private void DrawHighlight()
        {
            var card = _element.visualMainContainer.sizeDelta;
            var on = _highlighted == this;
            var ring = on ? HighlightRing : 0;
            _element.cardWidth.sizeDelta = card + 2 * ring * Vector2.one;
            _back.EditGradientColors(on ? _element.rarityIconHolder.threeColorsGradient : _backColors);
            Ui.SetRadius(_back, CardRadius + ring, card.y + 2 * ring);
        }

        /// <summary>Swallows clicks between the buttons, which would otherwise bubble up and toggle the card.</summary>
        private class ClickBlocker : MonoBehaviour, IPointerClickHandler
        {
            public void OnPointerClick(PointerEventData eventData) { }
        }
    }

    /// <summary>A footer button: a lighter shade of the plate that brightens on hover and turns white when pressed.</summary>
    internal class StripButton : Button
    {
        private const float HoverTint = 0.45f, PressedTint = 1f, PressedIconScale = 0.8f;

        public float NormalTint = 0.2f;

        private MaskableVectorGraphic _body;
        private Graphic _content;
        private Color _color;

        public void Init(MaskableVectorGraphic body, Graphic content)
        {
            _body = body;
            _content = content;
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
            _content.color = pressed ? _color : Color.white;
            _content.rectTransform.localScale = Vector3.one * (pressed ? PressedIconScale : 1f);
        }
    }

    /// <summary>A button icon drawn as lines, because the game's font has no reset arrow.</summary>
    internal class Icon : MaskableGraphic
    {
        public enum Shape { Minus, Plus, Reset }

        // Card units. Feather is the soft edge that stands in for anti-aliasing.
        private const float Size = 20, HalfLine = 7, Thickness = 3.2f, Feather = 0.9f;
        private const float ArcRadius = 7, ArcStart = -170, ArcEnd = 110, HeadLength = 7.8f, HeadHalfWidth = 5.1f;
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
            Ui.Detach(button);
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
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            Place(label.rectTransform, x, 0, width, height);
            return label;
        }

        /// <summary>Removes the game's listeners and label from a copied button. Call before the copy wakes up.</summary>
        public static void Detach(CustomButton button)
        {
            button.useLocalizationString = false;
            button.onEnter = new UnityEvent();
            button.onExit = new UnityEvent();
            button.onDown = new UnityEvent();
            button.onUp = new UnityEvent();
            button.onSubmit = new UnityEvent();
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
