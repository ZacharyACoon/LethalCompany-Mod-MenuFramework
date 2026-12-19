using TMPro;
using UnityEngine;

namespace MenuFramework
{
    /// <summary>Text made to look like the game's own.</summary>
    internal static class MenuText
    {
        private const int SubtitleLines = 2;

        /// <summary>New, empty text with the look of <paramref name="like"/>, at <paramref name="scale"/> times its on-screen size.</summary>
        public static TextMeshProUGUI Create(Transform parent, TMP_Text like, float scale, string name)
        {
            var go = new GameObject(MenuButtons.Prefix + name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (like != null)
            {
                tmp.font = like.font;
                tmp.fontSharedMaterial = like.fontSharedMaterial;
                tmp.fontStyle = like.fontStyle;
                tmp.characterSpacing = like.characterSpacing;
                tmp.color = like.color;
                tmp.styleSheet = like.styleSheet;
                tmp.textStyle = like.textStyle; // the game's style adds the orange colour
                tmp.fontSize = like.fontSize * scale * like.transform.lossyScale.y / go.transform.lossyScale.y;
            }
            tmp.enableAutoSizing = false;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.raycastTarget = false;
            return tmp;
        }

        /// <summary>
        /// The empty space a line of text has above its capital letters and below its baseline, so padding can
        /// be measured to the letters themselves. In the text's own units.
        /// </summary>
        public static void LineSpace(TMP_Text tmp, out float above, out float below)
        {
            tmp.ForceMeshUpdate(true);
            float size = tmp.fontSize; // the first letter's size says more: the game's style changes it
            if (tmp.textInfo.characterCount > 0 && tmp.textInfo.characterInfo[0].pointSize > 0f)
                size = tmp.textInfo.characterInfo[0].pointSize;

            var face = tmp.font.faceInfo;
            float scale = size / face.pointSize * face.scale;
            float capitals = face.capLine > 0f ? face.capLine : face.ascentLine * 0.75f;
            above = Mathf.Max(0f, (face.ascentLine - capitals) * scale);
            below = Mathf.Max(0f, -face.descentLine * scale);
        }

        /// <summary>
        /// Sets a menu's subtitle, in the same dimmed style as table headers. It wraps, and what doesn't fit
        /// in two lines is cut with "...". Returns the height it needs at that width.
        /// </summary>
        public static float SetSubtitle(TMP_Text tmp, string subtitle, float width)
        {
            tmp.enableWordWrapping = true;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.maxVisibleLines = SubtitleLines;
            float most = tmp.GetPreferredValues("X\nX", width, 0f).y + 1f;
            tmp.text = Menus.Header(subtitle);
            return Mathf.Min(most, tmp.GetPreferredValues(tmp.text, width, 0f).y + 1f); // a little spare, so rounding doesn't cut a line
        }
    }
}
