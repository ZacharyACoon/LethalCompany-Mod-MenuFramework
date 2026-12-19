using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MenuFramework
{
    /// <summary>A slider in a menu's text, made by <see cref="Menus.Slider"/>. It looks like a text box that is filled up to its value.</summary>
    internal class TextSlider : InlineControl, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public const string IdPrefix = MenuButtons.Prefix + "Slider_";
        private const float HandleWidth = 4f;

        /// <summary>What a menu's content asked for.</summary>
        internal class Request
        {
            public float Value, Min, Max;
            public Action<float> OnChanged;
            public bool Disabled;
        }

        private static TextSlider held; // the one the mouse went down on

        /// <summary>Whether a slider is being dragged.</summary>
        public static bool IsHeld => held != null && Mouse.current != null && Mouse.current.leftButton.isPressed;

        private Action<float> onChanged;
        private Action changed; // tells the menu, so it reads its text again
        private bool moved;     // since the mouse went down
        private readonly List<(Graphic Part, Color Color)> parts = new List<(Graphic, Color)>(); // and their usual colours

        public override void Blacken(bool black)
        {
            foreach ((Graphic part, Color color) in parts)
                part.color = black ? new Color(0f, 0f, 0f, color.a) : color;
        }

        public static void Create(TMP_Text body, Rect place, Request request, Action changed)
        {
            RectTransform box = AddControl(body, "Slider", place);
            box.gameObject.SetActive(false); // until it's set up
            TextSlider self = box.gameObject.AddComponent<TextSlider>();
            float strength = request.Disabled ? DisabledStrength : 1f;
            self.AddPart(box, request.Disabled ? 0.1f : 0.25f); // like a text box

            RectTransform fill = AddRect(box, "Fill");
            Stretch(fill, 0f);
            self.AddPart(fill, 0.4f * strength);

            RectTransform handleArea = AddRect(box, "HandleArea");
            Stretch(handleArea, HandleWidth / 2f);
            RectTransform handle = AddRect(handleArea, "Handle");
            handle.sizeDelta = new Vector2(HandleWidth, 0f);
            self.AddPart(handle, strength);

            Slider slider = box.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.minValue = request.Min;
            slider.maxValue = request.Max;
            slider.SetValueWithoutNotify(request.Value);
            slider.interactable = !request.Disabled;

            self.onChanged = request.OnChanged;
            self.changed = changed;
            slider.onValueChanged.AddListener(self.Change);
            box.gameObject.SetActive(true);
        }

        private void AddPart(RectTransform rt, float alpha)
        {
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = WithAlpha(MenuButtons.HighlightColor, alpha);
            parts.Add((image, image.color));
        }

        private void Change(float value)
        {
            moved = true;
            try { onChanged(value); }
            catch (Exception e) { Mod.Log.LogError($"A slider's change to {value} failed: {e}"); }
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) held = this;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) LetGo();
        }

        /// <summary>Takes the click, so that letting go of the slider doesn't click the line it's on.</summary>
        public void OnPointerClick(PointerEventData e) { }

        private void LetGo()
        {
            if (held == this) held = null;
            if (moved) changed?.Invoke();
            moved = false;
        }

        private void OnDisable()
        {
            if (held == this) held = null;
        }
    }
}
