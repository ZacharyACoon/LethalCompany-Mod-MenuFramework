using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MenuFramework
{
    /// <summary>
    /// Makes the &lt;link="id"&gt; parts of a menu's text clickable. The one under the mouse is highlighted
    /// like the game's buttons: an orange bar with black text. A link that has its line to itself is clickable
    /// and highlighted across the whole row; one that shares it (several buttons, or other text) just on its own text.
    /// A <see cref="Menus.Line"/> is clickable and highlighted across the whole row, except on the links, text boxes and sliders in it.
    /// It sits on the scroll view rather than the text, so the mouse reaches it from anything inside.
    /// </summary>
    internal class TextLinks : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IPointerMoveHandler, IPointerExitHandler
    {
        /// <summary>A checkmark. Shown as * if the game's font doesn't have one.</summary>
        public const string Check = "✓";

        /// <summary>Starts the id of the empty link that marks a <see cref="Menus.Line"/>; the line's own id follows.</summary>
        public const string LinePrefix = MenuButtons.Prefix + "Line:";

        /// <summary>The id of what is highlighted in the open menu, as its onClick gets it. Null if nothing is.</summary>
        public static string Hovered { get; private set; }
        private static TextLinks hoveredIn; // whose that is

        private TMP_Text body;
        private RectTransform area; // only the visible part of the text is clickable
        private Action<string> onClick;
        private Menus.Menu menu; // its text is read again after a click or edit that leaves it open
        private bool edited;     // a text box or slider changed, or a mod asked for it
        private string text = "";
        private string hovered;
        private RectTransform bar;
        private bool endedEdit; // the last press ended typing in a text box

        private bool inside; // the mouse, where it was last, and the camera that sees it
        private Vector2 mouse;
        private Camera mouseCamera;

        /// <summary>
        /// Sets the text to the menu's, and what clicking one of its links does. Call <see cref="PlaceControls"/>
        /// once the text is laid out.
        /// </summary>
        public static void Set(TMP_Text body, Menus.Menu menu, Action<string> onClick)
        {
            string text = Fix(body, menu.Read());

            ScrollRect scroll = body.GetComponentInParent<ScrollRect>(true);
            GameObject host = scroll != null ? scroll.gameObject : body.gameObject;
            if (!host.TryGetComponent(out TextLinks links)) links = host.AddComponent<TextLinks>();
            links.body = body;
            links.area = scroll != null && scroll.viewport != null ? scroll.viewport : (RectTransform)host.transform;
            links.onClick = onClick;
            links.menu = menu;
            links.edited = false;
            links.text = text;
            links.hovered = null;
            if (links.bar == null) links.bar = AddBar(body);
            links.bar.gameObject.SetActive(false);
            body.raycastTarget = true;
            body.text = text;
        }

        /// <summary>Puts the menu's text boxes and sliders where its text has them.</summary>
        public static void PlaceControls(TMP_Text body)
        {
            TextLinks links = body.GetComponentInParent<TextLinks>(true);
            if (links == null) return;
            body.ForceMeshUpdate(true);
            InlineControl.PlaceAll(body, links.menu, () => links.edited = true);
        }

        /// <summary>Reads the open menu's text again, once no text box or slider is in use.</summary>
        public static void Refresh()
        {
            foreach (TextLinks links in FindObjectsOfType<TextLinks>()) links.edited = true;
        }

        private void ReadAgain()
        {
            edited = false;
            text = Fix(body, menu.Read());
            // The highlight is redrawn on the new text next frame, if something is under the mouse there. Hidden till then,
            // or it would stay where the old line was when nothing is (e.g. a click removed the row under the mouse).
            hovered = null;
            if (bar != null) bar.gameObject.SetActive(false);
            body.text = text;
            PlaceControls(body);
        }

        private static string Fix(TMP_Text body, string text) =>
            text.Contains(Check) && !body.font.HasCharacter(Check[0], true, true) ? text.Replace(Check, "*") : text;

        /// <summary>The highlight: just before the text in the same parent, so it's drawn behind it.</summary>
        private static RectTransform AddBar(TMP_Text body)
        {
            var go = new GameObject(MenuButtons.Prefix + "Highlight", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(body.transform.parent, false);
            rt.SetSiblingIndex(body.transform.GetSiblingIndex());
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            Image image = go.AddComponent<Image>();
            image.color = MenuButtons.HighlightColor;
            image.raycastTarget = false;
            return rt;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) endedEdit = TextBox.WasTyping;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || e.dragging) return;
            int link = LinkAt(e.position, e.pressEventCamera);
            if (link < 0 || onClick == null) return;
            if (IsLine(link) && endedEdit) return; // clicking away from a text box isn't meant for the line
            Action<string> click = onClick;
            click(IdOf(link));
            if (onClick == click && isActiveAndEnabled) ReadAgain(); // otherwise another menu opened
        }

        public void OnPointerMove(PointerEventData e)
        {
            inside = true;
            mouse = e.position;
            mouseCamera = e.enterEventCamera;
        }

        public void OnPointerExit(PointerEventData e) => inside = false;

        private void OnDisable()
        {
            inside = edited = false;
            Highlight(-1);
        }

        // Every frame, so the highlight also follows the list when it scrolls under a still mouse.
        private void LateUpdate()
        {
            // Not while a text box or slider is in use: reading the text again replaces them all.
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (edited && !TextSlider.IsHeld && (selected == null || selected.GetComponent<TextBox>() == null)) ReadAgain();
            Highlight(inside && !TextSlider.IsHeld ? LinkAt(mouse, mouseCamera) : -1);
        }

        /// <summary>The index of the link there, or of the one or the <see cref="Menus.Line"/> that has that row; -1 if none.</summary>
        private int LinkAt(Vector2 position, Camera camera)
        {
            if (body == null || !RectTransformUtility.RectangleContainsScreenPoint(area, position, camera)) return -1;
            int link = TMP_TextUtilities.FindIntersectingLink(body, position, camera);
            if (link >= 0 && IsClickable(link)) return link;
            if (link >= 0 && IsControl(link)) return -1;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(body.rectTransform, position, camera, out Vector2 p)) return -1;
            if (link < 0) // not on a greyed-out link, which can only be part of a line
                for (int i = 0; i < body.textInfo.linkCount; i++)
                    if (IsClickable(i) && !IsLine(i) && TryGetBar(i, out Rect area) && area.Contains(p)) return i;

            for (int i = 0; i < body.textInfo.linkCount; i++)
                if (IsLine(i) && TryGetBar(i, out Rect area) && area.Contains(p)) return IsOnControl(position, camera) ? -1 : i;
            return -1;
        }

        private bool IsOnControl(Vector2 position, Camera camera)
        {
            foreach (InlineControl control in body.GetComponentsInChildren<InlineControl>())
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)control.transform, position, camera)) return true;
            return false;
        }

        private bool IsClickable(int link) =>
            !IsControl(link) && body.textInfo.linkInfo[link].GetLinkID() != EntryMarks.DisabledId;

        private bool IsLine(int link) =>
            body.textInfo.linkInfo[link].GetLinkID().StartsWith(LinePrefix, StringComparison.Ordinal);

        /// <summary>What a click on it is called.</summary>
        private string IdOf(int link)
        {
            string id = body.textInfo.linkInfo[link].GetLinkID();
            return IsLine(link) ? id.Substring(LinePrefix.Length) : id;
        }

        private bool IsControl(int link) => InlineControl.IsId(body.textInfo.linkInfo[link].GetLinkID());

        /// <summary>Where a link's highlight goes, in the text's own units.</summary>
        private bool TryGetBar(int link, out Rect area)
        {
            area = default;
            TMP_TextInfo info = body.textInfo;
            int first = info.linkInfo[link].linkTextfirstCharacterIndex;
            int end = Mathf.Min(first + info.linkInfo[link].linkTextLength, info.characterCount);
            bool isLine = IsLine(link);
            if (isLine) // its link is empty: it goes on to the end of the line
                for (end = first; end < info.characterCount && info.characterInfo[end].character != '\n';) end++;
            float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
            int firstLine = int.MaxValue, lastLine = -1;
            for (int i = first; i < end; i++)
            {
                TMP_CharacterInfo c = info.characterInfo[i];
                if (!c.isVisible) continue;
                TMP_LineInfo line = info.lineInfo[c.lineNumber];
                left = Mathf.Min(left, c.origin);
                right = Mathf.Max(right, c.xAdvance);
                bottom = Mathf.Min(bottom, line.descender);
                top = Mathf.Max(top, line.ascender);
                firstLine = Mathf.Min(firstLine, c.lineNumber);
                lastLine = Mathf.Max(lastLine, c.lineNumber);
            }
            if (lastLine < 0 || top <= bottom) return false;

            bool shared = false;
            for (int i = 0; i < info.characterCount && !shared && !isLine; i++)
            {
                if (i >= first && i < end) continue;
                TMP_CharacterInfo c = info.characterInfo[i];
                shared = c.lineNumber >= firstLine && c.lineNumber <= lastLine && (c.isVisible || InlineControl.IsMark(info, i));
            }

            if (shared)
            {
                float margin = body.fontSize * 0.15f;
                left -= margin;
                right += margin;
            }
            else
            {
                left = body.rectTransform.rect.xMin;
                right = body.rectTransform.rect.xMax;
            }
            area = Rect.MinMaxRect(left, bottom, right, top);
            return true;
        }

        private void Highlight(int link)
        {
            if (body == null || bar == null) return;
            Rect area = default;
            if (link >= 0 && !TryGetBar(link, out area)) link = -1;

            string id = link >= 0 ? body.textInfo.linkInfo[link].GetLinkID() : null;
            if (id != hovered)
            {
                hovered = id;
                body.text = id == null ? text : Blacken(text, id);
                bar.gameObject.SetActive(id != null);
                // The bar is also behind the text boxes and sliders of a highlighted line.
                bool line = id != null && IsLine(link);
                foreach (InlineControl control in body.GetComponentsInChildren<InlineControl>())
                    control.Blacken(line && area.Contains(body.transform.InverseTransformPoint(control.Center)));
            }
            if (id != null)
            {
                Hovered = MainMenu.OwnId(IdOf(link));
                hoveredIn = this;
            }
            else if (hoveredIn == this) Hovered = null;
            if (id == null) return;

            bar.position = body.transform.TransformPoint(new Vector3(area.xMin, area.yMax, 0f));
            bar.localScale = body.transform.localScale;
            bar.sizeDelta = area.size;
        }

        private static string Blacken(string text, string id)
        {
            string open = $"<link=\"{id}\">";
            int start = text.IndexOf(open, StringComparison.Ordinal);
            if (start < 0) return text;
            start += open.Length;
            int end = text.IndexOf("</link>", start, StringComparison.Ordinal);
            if (end >= 0 && id.StartsWith(LinePrefix, StringComparison.Ordinal))
            {
                start = end + "</link>".Length;
                end = text.IndexOf('\n', start);
                if (end < 0) end = text.Length;
            }
            return end < 0 ? text : text.Substring(0, start) + "<color=#000000>" + text.Substring(start, end - start) + "</color>" + text.Substring(end);
        }
    }
}
