using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MenuFramework
{
    /// <summary>Adds buttons to the game's own menus, as copies of their "Settings" button.</summary>
    internal static class MenuButtons
    {
        public const string Prefix = "MenuFramework_";

        /// <summary>The orange bar behind the game's highlighted buttons.</summary>
        public static readonly Color HighlightColor = new Color32(0xFF, 0x70, 0x00, 0xFF);

        public static Button FindSettings(GameObject root) =>
            root == null ? null : root.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(b => (LabelOf(b) ?? "").IndexOf("settings", StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>The children of a button panel that are buttons.</summary>
        public static IEnumerable<Transform> Rows(Transform buttons) =>
            buttons.Cast<Transform>().Where(t => t.GetComponent<Button>() != null);

        /// <summary>Adds a button directly above <paramref name="anchor"/>, moving the ones above that up one slot.</summary>
        public static GameObject AddAbove(Transform anchor, Button settings, string title, UnityAction onClick)
        {
            Transform buttons = anchor.parent;
            // "> Settings" -> "> Title", keeping the game's prefix.
            string text = Regex.Replace(LabelOf(settings), "settings", m => title, RegexOptions.IgnoreCase);
            GameObject entry = Copy(settings, buttons, text, onClick);
            entry.name = Prefix + "Entry";
            entry.transform.SetSiblingIndex(anchor.GetSiblingIndex());
            if (buttons.GetComponent<LayoutGroup>() != null) return entry; // it places them itself

            float y = anchor.localPosition.y;
            List<Transform> others = Rows(buttons).Where(t => t != entry.transform).ToList();
            float[] gaps = others.Where(t => t.gameObject.activeSelf)
                .Select(t => Mathf.Abs(t.localPosition.y - y)).Where(g => g > 1f).ToArray();
            float step = gaps.Length > 0 ? gaps.Min() : ((RectTransform)anchor).rect.height * anchor.localScale.y * 1.2f;

            foreach (Transform t in others)
                if (t.localPosition.y > y + 1f) t.localPosition += new Vector3(0f, step, 0f);
            entry.transform.localPosition = anchor.localPosition + new Vector3(0f, step, 0f);
            return entry;
        }

        /// <summary>A copy of the button, so it highlights like the game's own, with its own text and click.</summary>
        public static GameObject Copy(Button source, Transform parent, string text, UnityAction onClick)
        {
            GameObject go = Object.Instantiate(source.gameObject, parent, false);
            go.name = Prefix + "Button";
            go.SetActive(true);

            Button button = go.GetComponent<Button>();
            button.interactable = true;
            button.onClick = new Button.ButtonClickedEvent(); // replaces the inspector-set handlers too
            button.onClick.AddListener(onClick);

            TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Overflow;
                label.text = text;
            }
            return go;
        }

        private static string LabelOf(Button b) => b.GetComponentInChildren<TMP_Text>(true)?.text;
    }
}
