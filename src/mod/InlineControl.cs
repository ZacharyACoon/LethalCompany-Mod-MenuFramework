using System;
using TMPro;
using UnityEngine;

namespace MenuFramework
{
    /// <summary>
    /// Something in a menu's text that isn't text: a <see cref="TextBox"/> or a <see cref="TextSlider"/>. The text has an
    /// empty link to mark its place; once the text is laid out, the control is put there, up to the next column or the
    /// line's end.
    /// </summary>
    internal abstract class InlineControl : MonoBehaviour
    {
        protected const float DisabledStrength = 0.25f; // like Menus.Disabled text

        /// <summary>The middle of the control, in the world.</summary>
        public Vector3 Center => transform.TransformPoint(((RectTransform)transform).rect.center);

        /// <summary>Makes it black, to be seen on the highlight, or gives it its own colour again.</summary>
        public abstract void Blacken(bool black);

        /// <summary>Whether a link with this id marks a control's place.</summary>
        public static bool IsId(string id) =>
            id.StartsWith(TextBox.IdPrefix, StringComparison.Ordinal) || id.StartsWith(TextSlider.IdPrefix, StringComparison.Ordinal);

        /// <summary>The number of the control in the menu's requests, if the link's id has this prefix.</summary>
        public static bool TryGetNumber(string id, string prefix, int count, out int number)
        {
            number = -1;
            return id.StartsWith(prefix, StringComparison.Ordinal) && int.TryParse(id.Substring(prefix.Length), out number) && number >= 0 && number < count;
        }

        /// <summary>Replaces the text's controls with the menu's. The text's layout must be up to date.</summary>
        /// <param name="changed">Called after the player changed one.</param>
        public static void PlaceAll(TMP_Text body, Menus.Menu menu, Action changed)
        {
            foreach (InlineControl old in body.GetComponentsInChildren<InlineControl>(true))
            {
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }

            TMP_TextInfo info = body.textInfo;
            for (int i = 0; i < info.linkCount; i++)
            {
                string id = info.linkInfo[i].GetLinkID();
                int first = info.linkInfo[i].linkTextfirstCharacterIndex;
                if (TryGetNumber(id, TextBox.IdPrefix, menu.TextBoxes.Count, out int box))
                    TextBox.Create(body, RectAt(body, first), menu.TextBoxes[box], changed);
                else if (TryGetNumber(id, TextSlider.IdPrefix, menu.Sliders.Count, out int slider))
                    TextSlider.Create(body, RectAt(body, first), menu.Sliders[slider], changed);
            }
        }

        /// <summary>The control's place, in the text's own units.</summary>
        private static Rect RectAt(TMP_Text body, int character)
        {
            TMP_TextInfo info = body.textInfo;
            TMP_CharacterInfo start = info.characterInfo[character];
            var face = body.font.faceInfo;
            float scale = (start.pointSize > 0f ? start.pointSize : body.fontSize) / face.pointSize * face.scale;

            // It stops a space before what comes next (Zac): the width of the space that marks its place.
            float space = start.xAdvance - start.origin;
            if (space <= 0f) space = body.fontSize / 2f;
            float right = body.rectTransform.rect.xMax - body.margin.z;
            for (int i = character + 1; i < info.characterCount; i++)
            {
                if (info.characterInfo[i].lineNumber != start.lineNumber) break;
                if (!info.characterInfo[i].isVisible && !IsMark(info, i)) continue;
                right = info.characterInfo[i].origin - space;
                break;
            }
            right = Mathf.Max(right, start.origin + body.fontSize * 2f);
            return Rect.MinMaxRect(start.origin, start.baseLine + face.descentLine * scale, right, start.baseLine + face.ascentLine * scale);
        }

        /// <summary>Whether a character is the place of a control.</summary>
        public static bool IsMark(TMP_TextInfo info, int character)
        {
            for (int i = 0; i < info.linkCount; i++)
            {
                TMP_LinkInfo link = info.linkInfo[i];
                if (character >= link.linkTextfirstCharacterIndex && character < link.linkTextfirstCharacterIndex + link.linkTextLength && IsId(link.GetLinkID())) return true;
            }
            return false;
        }

        /// <summary>The control's own object, at its place.</summary>
        protected static RectTransform AddControl(TMP_Text body, string name, Rect place)
        {
            RectTransform control = AddRect(body.transform, name);
            control.anchorMin = control.anchorMax = new Vector2(0.5f, 0.5f);
            control.pivot = new Vector2(0f, 1f);
            control.sizeDelta = new Vector2(place.width, place.height - 1f); // a gap between controls on neighbouring lines
            control.localPosition = new Vector3(place.xMin, place.yMax, 0f);
            return control;
        }

        protected static RectTransform AddRect(Transform parent, string name)
        {
            var rt = (RectTransform)new GameObject(MenuButtons.Prefix + name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            return rt;
        }

        protected static void Stretch(RectTransform rt, float sides)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(sides, 0f);
            rt.offsetMax = new Vector2(-sides, 0f);
        }

        protected static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
