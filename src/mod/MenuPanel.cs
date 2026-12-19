using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MenuFramework
{
    /// <summary>
    /// The default menu, the same in the start menu and in game, also in size. It takes the place of the game's
    /// buttons, inside a corner-bracket border around nearly the whole screen, which is the start menu's own:
    ///
    ///   Title
    ///   Subtitle (optional)
    ///   content (scrolls when it doesn't fit)
    ///   > [Back]
    ///
    /// The menu that the Esc key opens has no title.
    /// Positions are worked out in the canvas's own units, which are the same size on both.
    /// </summary>
    internal class MenuPanel
    {
        private const string Prefix = MenuButtons.Prefix;
        private const float TitleScale = 1f;     // relative to the Esc menu's button text
        private const float BackScale = 0.75f;
        private const float ContentScale = 0.6f; // comes out the size of the Mod List mod's text
        private const float TitleTop = 48f;      // from the top of the screen, as in Recent Players
        private const float Gap = 8f;
        private const float Side = 31.2f;        // from the border's sides to the text, as the start menu's buttons are
        private const float Padding = 16f;       // between the content box's edges and its text, on every side
        private const float ScrollbarWidth = 4f;
        private const float TitleFill = 0.12f;
        private const float ContentFill = 0.06f;
        private const float BorderPixelsPerUnit = 3.36f; // the start menu's border's: smaller is larger corners

        private readonly Button template;         // the game's "Settings" button
        private readonly RectTransform canvasRect; // top-level UI canvas

        /// <summary>What the menu is put in.</summary>
        public Transform Parent;
        /// <summary>What in <see cref="Parent"/> the menu is drawn just above, which leaves the rest above the menu. Null to draw it above everything there.</summary>
        public Transform Above;
        /// <summary>The border around the menu, in canvas units.</summary>
        public Func<Rect> Border;
        /// <summary>The game's image of a border, drawn at <see cref="Border"/> while a menu is open. Null if the game has one there itself.</summary>
        public Func<Image> BorderImage;
        /// <summary>How much larger the Esc menu's button text is than this menu's.</summary>
        public float TextScale = 1f;
        /// <summary>What a menu takes the place of, while it's open. Null for nothing.</summary>
        public Func<IEnumerable<GameObject>> Replaces;
        /// <summary>Shown behind an open menu, if the game has no background there itself.</summary>
        public GameObject Backdrop;
        /// <summary>What the first menu's Back button does. Null to only close that menu.</summary>
        public Action Leave;
        /// <summary>Whether the Esc key does the same as the Back button. Not needed in game, which has that key itself: see <see cref="EscapeMenu.KeyPressed"/>.</summary>
        public bool EscapeGoesBack;
        /// <summary>Called when a menu has opened.</summary>
        public Action Opened;

        private GameObject panel; // the open menu, if any
        private Menus.Level shown; // what is in it
        private readonly List<GameObject> hidden = new List<GameObject>();

        public MenuPanel(Button template)
        {
            this.template = template;
            canvasRect = CanvasOf(template);
        }

        public bool IsOpen => panel != null;

        public static RectTransform CanvasOf(Component c) =>
            (RectTransform)c.GetComponentsInParent<Canvas>(true).Last().transform;

        /// <summary>Opens a menu, in the place of the one that's open. False if that failed.</summary>
        public bool Show(Menus.Level level)
        {
            try
            {
                Hide();
                Build(level);
                return true;
            }
            catch (Exception e)
            {
                Mod.Log.LogError($"Opening the \"{level.Menu.Title}\" menu failed: {e}");
                Hide();
                return false;
            }
        }

        public void Hide()
        {
            if (panel != null)
            {
                panel.SetActive(false); // now, so an edit in a text box is kept before another menu is read
                Object.Destroy(panel);
            }
            panel = null;
            shown = null;
            if (Backdrop != null) Backdrop.SetActive(false);
            foreach (GameObject go in hidden)
                if (go != null) go.SetActive(true);
            hidden.Clear();
        }

        /// <summary>Goes back to the menu that this one was opened from. False if there is none.</summary>
        public bool GoBack()
        {
            if (shown?.Back == null) return false;
            Show(shown.Back);
            return true;
        }

        private void BackPressed()
        {
            if (GoBack()) return;
            if (Leave != null) Leave();
            else Hide();
        }

        private void Build(Menus.Level level)
        {
            Menus.Menu menu = level.Menu;
            shown = level;

            Rect border = Border();
            float left = border.xMin + Side;
            float right = border.xMax - Side;

            panel = new GameObject(Prefix + "Panel", typeof(RectTransform));
            var root = (RectTransform)panel.transform;
            root.SetParent(Parent, false);
            root.localScale = Vector3.one * (canvasRect.lossyScale.y / Parent.lossyScale.y);
            Place(root, border);
            Image borderImage = BorderImage?.Invoke();
            if (borderImage != null) AddBorder(root, border, borderImage);

            float titleTop = Mathf.Min(canvasRect.rect.yMax - TitleTop, border.yMax - Gap);
            float contentTop = titleTop + Gap / 2f; // without a title, the content starts where its bar would
            if (!string.IsNullOrEmpty(menu.Title))
            {
                RectTransform titleBar = AddRect(root, "TitleBar");
                Image titleFill = titleBar.gameObject.AddComponent<Image>();
                titleFill.color = Fill(TitleFill);
                titleFill.raycastTarget = false;
                TextMeshProUGUI title = AddText(root, menu.Title, TitleScale);
                float titleHeight = title.preferredHeight;
                Place(title.rectTransform, Rect.MinMaxRect(left, titleTop - titleHeight, right, titleTop));
                Place(titleBar, Rect.MinMaxRect(left - Padding, titleTop - titleHeight - Gap / 2f, right + Padding, titleTop + Gap / 2f));
                contentTop = titleTop - titleHeight - Gap;
            }
            if (!string.IsNullOrEmpty(menu.Subtitle))
            {
                TextMeshProUGUI subtitle = AddText(root, "", ContentScale);
                float height = MenuText.SetSubtitle(subtitle, menu.Subtitle, right - left);
                Place(subtitle.rectTransform, Rect.MinMaxRect(left, contentTop - height, right, contentTop));
                contentTop -= height + Gap;
            }

            // Back is as far above the border's bottom as the title is below its top.
            GameObject back = MenuButtons.Copy(template, root, "> [Back]", BackPressed);
            float toCanvas = template.transform.lossyScale.y / canvasRect.lossyScale.y * TextScale; // button units to canvas units
            back.transform.localScale = Vector3.one * (toCanvas * BackScale);
            var backRect = (RectTransform)back.transform;
            Vector2 backSize = ((RectTransform)template.transform).rect.size;
            float backBottom = border.yMin + (border.yMax - titleTop);
            float backTop = backBottom + backSize.y * toCanvas * BackScale;
            Place(backRect, new Rect(left, backTop - backSize.y, backSize.x, backSize.y)); // pivot is top-left, so scaling keeps that corner

            // The box reaches out past the title by its padding, so all of the text lines up.
            AddContent(root, Rect.MinMaxRect(left - Padding, backTop + Gap, right + Padding, contentTop), level);

            if (Replaces != null)
                foreach (GameObject go in Replaces().ToList()) HideWhileOpen(go);
            if (Backdrop != null) Backdrop.SetActive(true);

            if (EscapeGoesBack) panel.AddComponent<EscapeKey>().Pressed = BackPressed;

            if (Above != null) root.SetSiblingIndex(Above.GetSiblingIndex() + 1); // it was added last, so nothing below it moves
            else root.SetAsLastSibling();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Opened?.Invoke();
        }

        /// <summary>A copy of the game's border, with corners as large as the start menu's.</summary>
        private void AddBorder(RectTransform root, Rect area, Image like)
        {
            RectTransform rt = AddRect(root, "Border");
            Place(rt, area);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = like.sprite;
            image.material = like.material;
            image.color = like.color;
            image.type = like.type;
            image.fillCenter = like.fillCenter;
            image.pixelsPerUnitMultiplier = BorderPixelsPerUnit;
            image.raycastTarget = false;
        }

        private void HideWhileOpen(GameObject go)
        {
            if (go == null || go == panel || !go.activeSelf) return;
            go.SetActive(false);
            hidden.Add(go);
        }

        /// <summary>The scrollable text box: mouse wheel, drag, or the bar on the right, which only shows when needed.</summary>
        private void AddContent(RectTransform root, Rect area, Menus.Level level)
        {
            RectTransform box = AddRect(root, "Content");
            Place(box, area);
            Image back = box.gameObject.AddComponent<Image>(); // also what catches the mouse wheel
            back.color = Fill(ContentFill);

            RectTransform viewport = AddRect(box, "Viewport");
            Stretch(viewport, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI body = AddText(viewport, "", ContentScale);
            body.enableWordWrapping = true;
            RectTransform content = body.rectTransform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0f, 1f);
            content.sizeDelta = content.anchoredPosition = Vector2.zero;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform bar = AddRect(box, "Scrollbar");
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = Vector2.one;
            bar.offsetMin = new Vector2(-ScrollbarWidth, 0f);
            bar.offsetMax = Vector2.zero;
            bar.gameObject.AddComponent<Image>().color = new Color(MenuButtons.HighlightColor.r, MenuButtons.HighlightColor.g, MenuButtons.HighlightColor.b, 0.15f);
            RectTransform handle = AddRect(bar, "Handle");
            Stretch(handle, Vector2.zero, Vector2.zero);
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = MenuButtons.HighlightColor;
            Scrollbar scrollbar = bar.gameObject.AddComponent<Scrollbar>();
            scrollbar.targetGraphic = handleImage;
            scrollbar.handleRect = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };

            ScrollRect scroll = box.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = body.fontSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            TextLinks.Set(body, level.Menu, id => level.Menu.Click(id, next => Show(new Menus.Level(next, level))));
            MenuText.LineSpace(body, out float above, out float below);
            body.margin = new Vector4(Padding, Mathf.Max(0f, Padding - above), Padding, Mathf.Max(0f, Padding - below));
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            TextLinks.PlaceControls(body);
            scroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>A faint orange fill.</summary>
        private static Color Fill(float strength)
        {
            Color orange = MenuButtons.HighlightColor;
            return new Color(orange.r, orange.g, orange.b, strength);
        }

        // ---------- UI building blocks ----------

        /// <summary>Text with the Esc menu buttons' look, at <paramref name="scale"/> times their size.</summary>
        private TextMeshProUGUI AddText(Transform parent, string text, float scale)
        {
            TextMeshProUGUI tmp = MenuText.Create(parent, template.GetComponentInChildren<TMP_Text>(true), scale * TextScale, "Text");
            tmp.text = text;
            return tmp;
        }

        private static RectTransform AddRect(Transform parent, string name)
        {
            var rt = (RectTransform)new GameObject(Prefix + name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        /// <summary>Gives it this size, with its top-left corner there, in canvas units.</summary>
        private void Place(RectTransform rt, Rect r)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = r.size;
            rt.position = canvasRect.TransformPoint(new Vector3(r.xMin, r.yMax, 0f));
        }

        /// <summary>Where it is, in the units of that canvas.</summary>
        public static Rect RectOf(RectTransform rt, RectTransform canvasRect)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 min = canvasRect.InverseTransformPoint(corners[0]), max = min;
            foreach (Vector3 corner in corners) // all four, in case a border piece is rotated
            {
                Vector2 p = canvasRect.InverseTransformPoint(corner);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
