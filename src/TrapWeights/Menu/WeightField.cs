using System;
using System.Globalization;
using TMPro;
using UI.VectorGraphics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TrapWeights.Menu
{
    /// <summary>
    /// Typing a card's weight. Enter or a press elsewhere saves; Esc or an empty field cancels. Enabled from opening
    /// until the press that closed it is over.
    /// </summary>
    internal class WeightField : MonoBehaviour
    {
        private const int MaxDigits = 4, CaretWidth = 2;
        /// <summary>The key that closed the field may reach the game's menu a frame or two later.</summary>
        private const int GuardFrames = 2;

        private static WeightField _active;
        private static int _guardedUntil = -1;
        private static bool _closedByKey;

        /// <summary>The field was closed, saved or not.</summary>
        public Action Closed;

        private GradientImageWithBorderRadius _body;
        private TMP_InputField _input;
        private Action<int> _save;
        private bool _open, _focused;

        /// <summary>The menu's hotkeys must do nothing: the keys are for the field.</summary>
        public static bool BlocksKeys => (_active && _active._open && _active._focused) || (_closedByKey && Time.frameCount <= _guardedUntil);

        /// <summary>Cards must not take the focus or be toggled, also not by the press that closes the field.</summary>
        public static bool BlocksCards => _active;

        public void Build(Material material, TMP_FontAsset font, float fontSize, float x, float width, float height, Action<int> save)
        {
            enabled = false;
            _save = save;
            _body = Ui.Pill(transform, "Field", material, x, 0, width, height);

            var area = (RectTransform)Ui.Create(_body.transform, "Text Area").transform;
            Ui.Place(area, 0, 0, width - 4, height);
            area.gameObject.AddComponent<RectMask2D>();
            var text = Ui.Text(area, font, fontSize, 0, width - 4, height);

            _input = _body.gameObject.AddComponent<TMP_InputField>();
            _input.textViewport = area;
            _input.textComponent = text;
            _input.fontAsset = font;
            _input.pointSize = fontSize;
            _input.targetGraphic = _body;
            _input.transition = Selectable.Transition.None;
            _input.navigation = new Navigation { mode = Navigation.Mode.None };
            _input.richText = false;
            _input.lineType = TMP_InputField.LineType.SingleLine;
            _input.characterValidation = TMP_InputField.CharacterValidation.Digit;
            _input.characterLimit = MaxDigits;
            _input.onFocusSelectAll = true;
            _input.restoreOriginalTextOnEscape = true;
            _input.customCaretColor = true;
            _input.caretWidth = CaretWidth;
            // TMP builds the caret in OnEnable, which ran before textComponent was set. Opening enables it again.
            _body.gameObject.SetActive(false);
        }

        public void Open(int weight, Color color)
        {
            if (_active && _active != this) _active.Close(save: true, byKey: false);
            _active = this;
            _open = true;
            _focused = false;
            enabled = true;

            _input.textComponent.color = color;
            _input.caretColor = color;
            _input.selectionColor = new Color(color.r, color.g, color.b, 0.35f);
            _body.gameObject.SetActive(true);
            _input.SetTextWithoutNotify(weight.ToString(CultureInfo.InvariantCulture));
            _input.ActivateInputField();
        }

        /// <summary>Hides a field that was open when the menu closed.</summary>
        public void Sync()
        {
            if (_open || !_body.gameObject.activeSelf) return;
            _body.gameObject.SetActive(false);
            Closed();
        }

        private void LateUpdate()
        {
            if (_open)
            {
                if (_input.isFocused) _focused = true;
                // The menu does not take the focus away on a press on its background, so look for the press itself.
                if (PressedOutside()) Close(save: true, byKey: false);
                else if (_focused && !_input.isFocused) Close(save: !_input.wasCanceled, byKey: true);
                return;
            }

            // The press that closed the field ends in a click, which must not toggle a card.
            if (Mouse.current?.leftButton.isPressed == true || Time.frameCount <= _guardedUntil) return;
            enabled = false;
        }

        private bool PressedOutside()
        {
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame
                && !RectTransformUtility.RectangleContainsScreenPoint(_body.rectTransform, mouse.position.ReadValue(), _body.canvas.worldCamera);
        }

        private void Close(bool save, bool byKey)
        {
            if (!_open) return;
            _open = false;
            _closedByKey = byKey;
            _guardedUntil = Time.frameCount + GuardFrames;
            var text = _input.text;
            var events = EventSystem.current;
            if (events && events.currentSelectedGameObject == _input.gameObject) events.SetSelectedGameObject(null);
            Sync();

            if (!save || !int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var weight)) return;
            try { _save(weight); }
            catch (Exception e) { Plugin.Log.LogError($"Saving a typed weight failed: {e}"); }
        }

        private void OnDisable()
        {
            _open = false;
            if (_active == this) _active = null;
        }
    }
}
