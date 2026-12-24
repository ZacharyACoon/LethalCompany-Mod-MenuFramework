using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MenuFramework
{
    /// <summary>
    /// An editable text box in a menu's text, made by <see cref="Menus.TextBox"/>.
    /// </summary>
    internal class TextBox : InlineControl
    {
        public const string IdPrefix = MenuButtons.Prefix + "TextBox_";
        private const float Inset = 4f;
        private const float TextScale = 0.85f; // of the menu's text

        /// <summary>What a menu's content asked for.</summary>
        internal class Request
        {
            public string Value;
            public string Placeholder;
            public Action<string> OnChanged;
            public bool Disabled;
        }

        private TMP_InputField field;
        private Action<string> onChanged;
        private Action changed; // tells the menu, so it reads its text again
        private string value;   // as last given to onChanged
        private bool typing;
        private readonly List<(Graphic Text, Color Color)> texts = new List<(Graphic, Color)>(); // and their usual colours

        private static int typedAt = -10; // the last frame in which a box had the keyboard

        /// <summary>For a mouse press that is handled now: whether there was typing in a text box until then.</summary>
        public static bool WasTyping => Time.frameCount - typedAt <= 1;

        /// <summary>Makes its text black, to be read on the highlight, or gives it its own colour again.</summary>
        public override void Blacken(bool black)
        {
            foreach ((Graphic text, Color color) in texts)
                text.color = black ? new Color(0f, 0f, 0f, color.a) : color;
            field.caretColor = black ? Color.black : MenuButtons.HighlightColor;
        }

        public static void Create(TMP_Text body, Rect place, Request request, Action changed)
        {
            RectTransform box = AddControl(body, "TextBox", place);
            Image back = box.gameObject.AddComponent<Image>();
            Color orange = MenuButtons.HighlightColor;
            back.color = WithAlpha(orange, request.Disabled ? 0.04f : 0.1f);

            RectTransform viewport = AddRect(box, "Viewport");
            Stretch(viewport, Inset);
            viewport.gameObject.AddComponent<RectMask2D>();
            TMP_Text placeholder = AddText(viewport, body, "Placeholder");
            placeholder.alpha *= 0.4f;
            placeholder.text = request.Placeholder ?? "";
            TMP_Text text = AddText(viewport, body, "Text");
            if (request.Disabled)
            {
                placeholder.alpha *= DisabledStrength;
                text.alpha *= DisabledStrength;
            }

            // The input field looks for its parts when it's enabled, so it's set up switched off.
            box.gameObject.SetActive(false);
            TMP_InputField field = box.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = back;
            field.textViewport = viewport;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.richText = false; // typed tags show as typed
            field.restoreOriginalTextOnEscape = false; // Escape ends the edit and keeps it, like Enter
            field.customCaretColor = true;
            field.caretColor = orange;
            field.caretWidth = 2;
            field.selectionColor = WithAlpha(orange, 0.5f);
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            field.text = request.Value;
            field.interactable = !request.Disabled;

            TextBox self = box.gameObject.AddComponent<TextBox>();
            self.field = field;
            self.value = field.text;
            self.onChanged = request.OnChanged;
            self.changed = changed;
            self.texts.Add((text, text.color));
            self.texts.Add((placeholder, placeholder.color));
            field.onEndEdit.AddListener(_ => self.Commit());
            box.gameObject.SetActive(true);
        }

        private static TMP_Text AddText(RectTransform viewport, TMP_Text like, string name)
        {
            TextMeshProUGUI tmp = MenuText.Create(viewport, like, TextScale, name);
            tmp.textStyle = TMP_Style.NormalStyle; // a style is rich text, which is off here
            tmp.richText = false;
            tmp.alignment = TextAlignmentOptions.Left; // centers the font's line height; Midline centers the letters themselves, so a "g" moves the line
            Stretch(tmp.rectTransform, 0f);
            return tmp;
        }

        /// <summary>Editing ended (Enter, Escape, or a click elsewhere): keeps the text, if it changed.</summary>
        private void Commit()
        {
            if (field.text == value) return;
            value = field.text;
            try { onChanged(value); }
            catch (Exception e) { Mod.Log.LogError($"A text box's change to \"{value}\" failed: {e}"); }
            changed?.Invoke();
        }

        private void Update()
        {
            if (field.isFocused) typedAt = Time.frameCount;
            if (field.isFocused && ClickedElsewhere())
            {
                // The game's menus leave a box selected when the click is on something that can't be, such as a link.
                EventSystem current = EventSystem.current;
                if (current != null && !current.alreadySelecting && current.currentSelectedGameObject == gameObject)
                    current.SetSelectedGameObject(null);
            }

            if (typing == field.isFocused) return;
            typing = field.isFocused;
            if (typing) { GameKeys.Block(); return; }

            GameKeys.Unblock();
            // After Enter or Escape it's still the selected control; let go of it.
            EventSystem events = EventSystem.current;
            if (events != null && !events.alreadySelecting && events.currentSelectedGameObject == gameObject)
                events.SetSelectedGameObject(null);
        }

        /// <summary>Whether the left mouse button was pressed just now, outside the box.</summary>
        private bool ClickedElsewhere()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return false;
            Canvas canvas = field.textComponent.canvas;
            Camera camera = canvas != null ? canvas.rootCanvas.worldCamera : null;
            return !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, mouse.position.ReadValue(), camera);
        }

        private void OnDisable()
        {
            if (typing) GameKeys.Unblock();
            typing = false;
            if (field != null) Commit(); // the menu was closed while typing
        }
    }

    /// <summary>
    /// Keeps typing from also working the game: its keys (emotes, push to talk, closing the menu, other mods'
    /// keys) are switched off while a text box has the keyboard. The mouse keeps working in menus.
    /// </summary>
    internal static class GameKeys
    {
        private static readonly BlockedActions blocked = new BlockedActions();

        public static void Block() => blocked.Block(_ => true);

        public static void Unblock() => blocked.Unblock();
    }
}
