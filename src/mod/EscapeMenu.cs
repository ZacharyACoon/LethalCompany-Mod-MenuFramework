using System.Linq;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MenuFramework
{
    /// <summary>
    /// Puts the framework's <see cref="MainMenu"/> in the place of the game's Esc menu, with the game's own buttons as entries
    /// in it. The game's menu is still there and works as always, but its buttons and player list can't be seen or clicked.
    /// While the game shows its settings, or asks whether to quit, our menu makes room, and comes back after.
    /// It is drawn just above the game's buttons, so whatever other mods put on top of the game's menu is on top of ours too,
    /// and gets its own clicks.
    /// With a controller the game's own menu stays, because ours only works with a mouse.
    /// </summary>
    internal class EscapeMenu : MonoBehaviour
    {
        private static EscapeMenu current;

        private QuickMenuManager game;
        private RectTransform buttons;    // what holds the game's buttons, and the border around them
        private RectTransform canvasRect; // top-level UI canvas
        private MenuPanel panel;
        private bool replaced; // ours shows, rather than the game's

        /// <summary>Sets it up, on the object that shows and hides with the game's menu.</summary>
        public static void Attach(QuickMenuManager qm)
        {
            if (qm == null || qm.menuContainer == null) return;
            GameClicks.BlockWhileShowing(qm.menuContainer);
            if (current != null && current.game == qm) return;

            Button template = MenuButtons.FindSettings(qm.mainButtonsPanel);
            if (template == null)
            {
                Mod.Log.LogWarning("Could not find the Esc menu's \"Settings\" button; the Esc menu stays the game's own.");
                return;
            }

            current = qm.menuContainer.AddComponent<EscapeMenu>();
            current.game = qm;
            current.buttons = (RectTransform)template.transform.parent;
            current.canvasRect = MenuPanel.CanvasOf(template);
            current.panel = new MenuPanel(template) { Above = qm.mainButtonsPanel.transform, Parent = qm.mainButtonsPanel.transform.parent, Border = current.StartMenuBorder, BorderImage = current.BorderImage, Leave = qm.CloseQuickMenu };
        }

        /// <summary>The game's Esc menu was just opened.</summary>
        public static void Opened(QuickMenuManager qm)
        {
            Attach(qm);
            if (current == null || current.game != qm) return;
            current.AddGameEntries(); // each time, for buttons that other mods add late
            current.Replace(StartOfRound.Instance == null || !StartOfRound.Instance.localPlayerUsingController);
            current.LateUpdate(); // now, so the game's menu isn't seen first
        }

        /// <summary>
        /// The Esc key (or Tab) is about to close the game's menu. Goes back one step instead, if there is one: out of a
        /// text box, then from a submenu, or from the game's settings, to the menu before it. False if there is none.
        /// </summary>
        public static bool KeyPressed(QuickMenuManager qm) => current != null && current.game == qm && current.replaced && current.GoBack();

        private bool GoBack()
        {
            if (TextBox.WasTyping) return true; // it only ended the edit
            if (!GamePanelIsOpen) return panel.GoBack();

            // What the game does when it closes its menu, but for closing it.
            if (IsShowing(game.settingsPanel)) IngamePlayerSettings.Instance.DiscardChangedSettings();
            game.CloseQuickMenuPanels();
            return true;
        }

        public static void Closed()
        {
            if (current != null) current.panel.Hide();
        }

        private void LateUpdate()
        {
            if (!replaced) return;
            Deselect();
            if (GamePanelIsOpen) panel.Hide();
            else if (!panel.IsOpen && !panel.Show(new Menus.Level(MainMenu.InGame, null))) Replace(false); // so there's still a menu
        }

        /// <summary>The game hides its buttons while it shows something else, such as its settings.</summary>
        private bool GamePanelIsOpen =>
            !game.mainButtonsPanel.activeSelf || IsShowing(game.settingsPanel) || IsShowing(game.leaveGameConfirmPanel);

        private static bool IsShowing(GameObject go) => go != null && go.activeSelf;

        /// <summary>The game selects its "Resume" button, which the Enter key would then press unseen.</summary>
        private void Deselect()
        {
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            if (selected != null && selected.transform.IsChildOf(game.mainButtonsPanel.transform)) events.SetSelectedGameObject(null);
        }

        private void Replace(bool replace)
        {
            replaced = replace;
            if (!replace) panel.Hide();
            SetVisible(game.mainButtonsPanel, !replace);
            SetVisible(game.playerListPanel, !replace);
        }

        /// <summary>Not by switching it off, because the game does that itself to go from one of its panels to another.</summary>
        private static void SetVisible(GameObject go, bool visible)
        {
            if (go == null) return;
            if (!go.TryGetComponent(out CanvasGroup group)) group = go.AddComponent<CanvasGroup>();
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
        }

        // ---------- the game's buttons ----------

        private void AddGameEntries()
        {
            foreach (Button button in MenuButtons.Rows(buttons).Select(t => t.GetComponent<Button>()))
            {
                switch (button.name)
                {
                    case "Resume": Add(button, MenuEntries.Resume, "Resume", 10, hidden: true); break;
                    case "InvitePlayers": AddInviteFriends(button); break;
                    case "Settings": Add(button, MenuEntries.Settings, "Settings", 60); break;
                    case "Quit": Add(button, MenuEntries.Quit, "Quit", 80, action: true); break;
                    default: // another mod's
                        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
                        string label = text != null && text.text != null ? text.text.Trim('>', ' ', '\n') : "";
                        if (label.Length > 0) Add(button, MenuEntries.OtherButton + label, label, Menus.DefaultPriority);
                        break;
                }
            }
        }

        /// <summary>An entry that does what the button does. It's greyed out when the button is, and gone when the button is.</summary>
        private static void Add(Button button, string id, string label, int priority, bool hidden = false, bool action = false) =>
            MainMenu.Add(id, label, priority, () => TextOf(button, action ? EntryMarks.Bracket(label) : label), _ => button.onClick.Invoke(), inGameOnly: true, hidden: hidden);

        private static string TextOf(Button button, string label)
        {
            if (button == null || !button.gameObject.activeSelf) return "";
            bool dimmed = button.TryGetComponent(out CanvasGroup group) && group.alpha < 0.5f; // how the game greys out "Invite friends"
            return Menus.Disabled(Link(label), dimmed || !button.interactable);
        }

        private static string Link(string label) => $"<link=\"click\">{label}</link>";

        /// <summary>
        /// The game stops inviting for good once the first mission starts. In someone else's game it keeps working here: whether
        /// the friend can join is up to the host, who may allow it between missions.
        /// </summary>
        private static void AddInviteFriends(Button button)
        {
            const string label = "Invite Friends";
            MainMenu.Add(MenuEntries.InviteFriends, label, 20, () => CanInviteAsClient ? Link(label) : TextOf(button, label), _ =>
            {
                if (CanInviteAsClient) GameNetworkManager.Instance.InviteFriendsUI(); // what the button does before that
                else button.onClick.Invoke();
            }, inGameOnly: true);
        }

        /// <summary>In someone else's game, with a Steam lobby to invite to.</summary>
        private static bool CanInviteAsClient =>
            NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsHost
            && GameNetworkManager.Instance != null && GameNetworkManager.Instance.currentLobby.HasValue;

        // ---------- the border ----------

        /// <summary>
        /// Where the start menu has its border: this far in from the edges of its canvas, whose units are the same size
        /// as this one's (both are scaled to at least 900 x 450).
        /// </summary>
        private Rect StartMenuBorder()
        {
            Rect screen = canvasRect.rect;
            return Rect.MinMaxRect(screen.xMin + 15.05f, screen.yMin + 14.33f, screen.xMax - 24.69f, screen.yMax - 17.89f);
        }

        /// <summary>The game's own border image, beside the buttons. Null if there is none.</summary>
        private Image BorderImage()
        {
            Image image = buttons.Cast<Transform>().Where(t => t.gameObject.activeSelf && t.GetComponentInChildren<Button>(true) == null)
                .Select(t => t.GetComponent<Image>()).FirstOrDefault(i => i != null && i.enabled && i.sprite != null);
            return image != null ? image : null; // a real null, so ?. works on it
        }
    }
}
