using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MenuFramework
{
    /// <summary>
    /// The start menu (Host / Join / Settings / Credits / Quit): adds a button above "Settings" for each
    /// registered menu, which opens in a <see cref="MenuPanel"/>, the same as in the Esc menu. The game's logo and
    /// buttons are hidden while one is open. Their border is part of the object that holds them, so it stays.
    /// </summary>
    internal static class StartMenu
    {
        // The Esc menu shows the same 15 point text enlarged: its panel is scaled by 0.45 and its buttons by 2.8.
        private const float EscapeTextScale = 0.45f * 2.8f;
        // The Esc menu's background: dark orange, and very slightly see-through.
        private static readonly Color EscapeBackground = new Color(0.3396f, 0.1327f, 0.0368f, 0.9725f);

        public static void Attach(MenuManager mm)
        {
            if (mm == null || mm.isInitScene || mm.menuButtons == null) return;

            Button settings = MenuButtons.FindSettings(mm.menuButtons);
            if (settings == null)
            {
                Mod.Log.LogWarning("Could not find the start menu's \"Settings\" button; menus not added.");
                return;
            }

            var border = (RectTransform)mm.menuButtons.transform;
            RectTransform canvas = MenuPanel.CanvasOf(settings);
            var panel = new MenuPanel(settings)
            {
                // Inside it, so the game's loading screen, which replaces the buttons, replaces an open menu too.
                Parent = border,
                Border = () => MenuPanel.RectOf(border, canvas),
                TextScale = EscapeTextScale,
                EscapeGoesBack = true,
                Backdrop = AddBackdrop(border),
                Replaces = () => border.Cast<Transform>().Select(t => t.gameObject),
                Opened = () => { try { mm.PlayConfirmSFX(); } catch { } },
            };

            // The first one, the framework's own "Mods", stays the lowest.
            Transform anchor = settings.transform;
            foreach (Menus.Menu menu in Menus.InStartMenu)
            {
                GameObject entry = MenuButtons.AddAbove(anchor, settings, menu.Title, () => panel.Show(new Menus.Level(menu, null)));
                if (anchor == settings.transform) anchor = entry.transform;
            }
        }

        /// <summary>The Esc menu's background, over the whole screen, just behind the border.</summary>
        private static GameObject AddBackdrop(RectTransform border)
        {
            var go = new GameObject(MenuButtons.Prefix + "Background", typeof(RectTransform));
            go.SetActive(false);
            var rt = (RectTransform)go.transform;
            rt.SetParent(border.parent, false);
            rt.SetSiblingIndex(border.GetSiblingIndex());
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Image image = go.AddComponent<Image>();
            image.color = EscapeBackground;
            image.raycastTarget = false;
            return go;
        }
    }
}
