using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using BepInEx;

namespace MenuFramework
{
    /// <summary>The places in the game a menu entry can be added to.</summary>
    public enum MenuLocation
    {
        /// <summary>The start menu (Host / Join / Settings / Credits / Quit).</summary>
        Start,

        /// <summary>The in-game Esc menu.</summary>
        Escape,
    }

    /// <summary>
    /// Where other mods register their menus, and their entries in the framework's own menu: what the Esc key opens in game,
    /// and "Mods" in the start menu. A mod's menu has a title, the content in a scrollable box, and a Back button.
    /// </summary>
    public static class Menus
    {
        internal class Menu
        {
            public string Title;    // empty: none
            public string Subtitle; // null or empty: none
            public Func<string> Content;
            public Action<string> OnClick; // null: links do nothing

            /// <summary>The text boxes in the text last read.</summary>
            public readonly List<MenuFramework.TextBox.Request> TextBoxes = new List<MenuFramework.TextBox.Request>();

            /// <summary>The sliders in the text last read.</summary>
            public readonly List<TextSlider.Request> Sliders = new List<TextSlider.Request>();

            /// <summary>The content's current text; an error message if reading it fails.</summary>
            public string Read()
            {
                TextBoxes.Clear();
                Sliders.Clear();
                Menu before = reading;
                reading = this;
                try { return EntryMarks.Add(Content() ?? ""); }
                catch (Exception e)
                {
                    TextBoxes.Clear();
                    Sliders.Clear();
                    Mod.Log.LogError($"The \"{Title}\" menu's content failed: {e}");
                    return "Could not load this menu. See the BepInEx log.";
                }
                finally { reading = before; }
            }

            /// <summary>One of the content's links was clicked. <paramref name="open"/> shows another menu over this one.</summary>
            public void Click(string id, Action<Menu> open)
            {
                if (OnClick == null) return;
                clicking = true;
                toOpen = null;
                try { OnClick(id); }
                catch (Exception e) { Mod.Log.LogError($"The \"{Title}\" menu's click on \"{id}\" failed: {e}"); }
                clicking = false;
                if (toOpen != null) open(toOpen);
            }
        }

        /// <summary>An open menu, and the one its Back button returns to (null: the game's own menu).</summary>
        internal class Level
        {
            public readonly Menu Menu;
            public readonly Level Back;
            public Level(Menu menu, Level back) { Menu = menu; Back = back; }
        }

        private static bool clicking; // a menu's onClick is running
        private static Menu toOpen;   // what it asked to open

        private static Menu reading; // the menu whose content is being read

        /// <summary>The menus with a button of their own in the start menu.</summary>
        internal static readonly List<Menu> InStartMenu = new List<Menu>();

        /// <summary>The mods' own menus, by the mod's GUID.</summary>
        private static readonly Dictionary<string, Menu> forMod = new Dictionary<string, Menu>();

        /// <summary>The priority of entries that were added without one. It puts them just above the game's "Settings".</summary>
        public const int DefaultPriority = 55;

        /// <summary>
        /// Adds a menu. Call it from your plugin's Awake, e.g.
        /// Menus.Add(MenuLocation.Escape, "My mod", () => "Line one\nLine two");
        /// </summary>
        /// <param name="location">Where its button goes. In the Esc menu it's an entry, with the title as its id.</param>
        /// <param name="title">The button's text and the menu's title.</param>
        /// <param name="content">The menu's text (TextMeshPro rich text), read each time the menu opens.</param>
        public static void Add(MenuLocation location, string title, Func<string> content) =>
            Add(location, title, null, content);

        /// <summary>Adds a menu with a subtitle: smaller, dimmed text under the title, up to two lines.</summary>
        public static void Add(MenuLocation location, string title, string subtitle, Func<string> content) =>
            Add(location, title, subtitle, content, null);

        internal static void Add(MenuLocation location, string title, string subtitle, Func<string> content, Action<string> onClick)
        {
            if (string.IsNullOrEmpty(title)) throw new ArgumentException("A menu needs a title.", nameof(title));
            if (content == null) throw new ArgumentNullException(nameof(content));
            var menu = new Menu { Title = title, Subtitle = subtitle, Content = content, OnClick = onClick };
            if (location == MenuLocation.Start) InStartMenu.Add(menu);
            else MainMenu.AddLink(title, title, DefaultPriority, _ => Open(menu), inGameOnly: true);
        }

        /// <summary>
        /// Adds an entry to the framework's own menu, such as a link that opens a submenu, or a section of a few lines,
        /// which gets an empty line around it. Call it from your plugin's Awake, e.g.
        /// Menus.AddEntry("me.mymod.players", 30, () => "&lt;link=\"open\">Players&lt;/link>", id => Menus.Open("Players", null, PlayersContent));
        /// </summary>
        /// <param name="id">What to call the entry, such as your mod's GUID and a word. An entry with the same id is replaced.</param>
        /// <param name="priority">Where it goes: lowest first, then alphabetical by id. The priorities of the game's entries are in <see cref="MenuEntries"/>.</param>
        /// <param name="content">The entry's text (TextMeshPro rich text), read each time the menu opens and after a click in it. Empty for no entry.</param>
        /// <param name="onClick">Called with the id of a clicked &lt;link="id"&gt; in the text. It can open submenus; their Back button returns to the menu.</param>
        public static void AddEntry(string id, int priority, Func<string> content, Action<string> onClick = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A menu entry needs an id.", nameof(id));
            if (content == null) throw new ArgumentNullException(nameof(content));
            MainMenu.Add(id, id, priority, content, onClick);
        }

        /// <summary>
        /// Moves an entry, also the game's or another mod's. It can be called before the entry is added.
        /// </summary>
        /// <param name="id">One of <see cref="MenuEntries"/>, the id given to <see cref="AddEntry"/>, or the GUID of a mod with its own menu.</param>
        /// <param name="priority">Where it goes: lowest first.</param>
        public static void SetPriority(string id, int priority)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Which menu entry?", nameof(id));
            MainMenu.SetPriority(id, priority);
        }

        /// <summary>Hides an entry, also the game's or another mod's. It can be called before the entry is added.</summary>
        /// <param name="id">As for <see cref="SetPriority"/>.</param>
        /// <param name="hide">False shows it, also if it's hidden by default.</param>
        public static void Hide(string id, bool hide = true)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Which menu entry?", nameof(id));
            MainMenu.SetHidden(id, hide);
        }

        /// <summary>
        /// Adds an entry with the mod's GUID as its id and the <see cref="DefaultPriority"/>. For mods made before
        /// <see cref="AddEntry"/>, which can do more.
        /// </summary>
        public static void AddToMods(BepInPlugin mod, Func<string> content, Action<string> onClick = null)
        {
            if (mod == null) throw new ArgumentNullException(nameof(mod));
            if (content == null) throw new ArgumentNullException(nameof(content));
            MainMenu.Add(mod.GUID, mod.Name, DefaultPriority, content, onClick);
        }

        /// <summary>
        /// Gives a mod its own menu, opened by clicking the mod's name in the framework's own menu. Its Back button returns
        /// there. The entry's id is the mod's GUID. Call it from your plugin's Awake, e.g.
        /// Menus.AddForMod(Info.Metadata, () => "Line one\nLine two");
        /// </summary>
        /// <param name="mod">The mod. Its name is the menu's title.</param>
        /// <param name="content">The menu's text (TextMeshPro rich text), read each time the menu opens.</param>
        /// <param name="onClick">Called with the id of a clicked &lt;link="id"&gt; in the text. The menu stays open.</param>
        public static void AddForMod(BepInPlugin mod, Func<string> content, Action<string> onClick = null) =>
            AddForMod(mod, null, content, onClick);

        /// <summary>Gives a mod its own menu with a subtitle: smaller, dimmed text under the title, up to two lines.</summary>
        public static void AddForMod(BepInPlugin mod, string subtitle, Func<string> content, Action<string> onClick = null)
        {
            if (mod == null) throw new ArgumentNullException(nameof(mod));
            if (content == null) throw new ArgumentNullException(nameof(content));
            var menu = new Menu { Title = mod.Name, Subtitle = subtitle, Content = content, OnClick = onClick };
            forMod[mod.GUID] = menu;
            MainMenu.AddLink(mod.GUID, mod.Name, DefaultPriority, _ => Open(menu));
        }

        // ---------- submenus ----------

        /// <summary>
        /// Opens a submenu from a menu's onClick. Its Back button returns to the menu that was clicked, through
        /// any number of levels.
        /// </summary>
        /// <param name="title">The submenu's title.</param>
        /// <param name="subtitle">Smaller, dimmed text under the title, up to two lines. Null for none.</param>
        /// <param name="content">The submenu's text, read each time it opens.</param>
        /// <param name="onClick">Called with the id of a clicked link in the submenu. It can open further submenus.</param>
        public static void Open(string title, string subtitle, Func<string> content, Action<string> onClick = null)
        {
            if (string.IsNullOrEmpty(title)) throw new ArgumentException("A menu needs a title.", nameof(title));
            if (content == null) throw new ArgumentNullException(nameof(content));
            Open(new Menu { Title = title, Subtitle = subtitle, Content = content, OnClick = onClick });
        }

        /// <summary>
        /// Opens another mod's menu (see <see cref="AddForMod(BepInPlugin, Func{string}, Action{string})"/>) from a
        /// menu's onClick, as a submenu. False if that mod isn't installed or has no menu.
        /// </summary>
        public static bool Open(string modGuid)
        {
            if (modGuid == null || !forMod.TryGetValue(modGuid, out Menu menu)) return false;
            Open(menu);
            return true;
        }

        private static void Open(Menu menu)
        {
            if (!clicking) throw new InvalidOperationException("Use Menus.Open inside a menu's onClick.");
            toOpen = menu; // shown once the click is done
        }

        // ---------- text for menus ----------

        /// <summary>
        /// A button that performs an action as soon as it's clicked, e.g. "[Save]". The framework puts the brackets around the label,
        /// unless it has them already. Clicks come to the menu's onClick with <paramref name="id"/>.
        /// </summary>
        public static string Button(string id, string label) => $"<link=\"{id}\">{EntryMarks.Bracket(label)}</link>";

        /// <summary>
        /// A button that only opens a submenu, e.g. "Ban List". It never gets brackets, also when it shares its line with other text.
        /// </summary>
        public static string Submenu(string id, string label) => $"<link=\"{id}\">{EntryMarks.NoBrackets}{label}</link>";

        private const string HeaderAlpha = "#40"; // a quarter of the text's strength
        private const int IndentWidth = 4;        // percent of the menu's width: about 4 characters
        private const int LineLength = 100;       // about how many characters fit across a menu

        /// <summary>
        /// A header line in the framework's default style: dimmer than the rest of the text.
        /// Give it several columns to line up with <see cref="Row"/>s of as many.
        /// </summary>
        public static string Header(params string[] columns) => $"<alpha={HeaderAlpha}>{Row(columns)}<alpha=#FF>";

        /// <summary>
        /// A table line. The first column gets half of the menu's width and the others share the rest.
        /// Text too long for its column is cut with "...", unless it has rich-text tags.
        /// </summary>
        public static string Row(params string[] columns)
        {
            int others = columns.Length - 1;
            if (others < 1) return string.Concat(columns);

            float width = 50f / others; // percent, for each column after the first
            string row = Cut(columns[0], LineLength / 2 - 3); // room for a "> " in front
            for (int i = 1; i <= others; i++)
            {
                string start = (50f + width * (i - 1)).ToString("0.##", CultureInfo.InvariantCulture);
                row += $"<pos={start}%>" + Cut(columns[i], (int)(LineLength * width / 100f) - 2);
            }
            return row;
        }

        /// <summary>
        /// A clickable checkbox line, e.g. "> [✓] Label". Clicks come to the menu's onClick with
        /// <paramref name="id"/>; the menu's text is read again after, so return the new state from it.
        /// </summary>
        public static string Checkbox(string id, string label, bool on) =>
            $"<link=\"{id}\">> [{(on ? TextLinks.Check : " ")}] {label}</link>";

        /// <summary>
        /// Makes a whole line clickable, while the links, text boxes and sliders in it keep working on their own, e.g.
        /// Menus.Line("open", Menus.Row("Name", "&lt;link=\"delete\">[Delete]&lt;/link>")).
        /// Anywhere else on the line, also on greyed-out links, it's highlighted from side to side, and a click
        /// comes to the menu's onClick with <paramref name="id"/>. A click that ends typing in a text box doesn't count.
        /// </summary>
        /// <param name="text">One line, such as a <see cref="Row"/>.</param>
        public static string Line(string id, string text) => $"<link=\"{TextLinks.LinePrefix}{id}\"></link>{text}";

        /// <summary>
        /// The id of the link or <see cref="Line"/> that is highlighted under the mouse right now, as onClick would get it.
        /// Null if there is none. For mods that draw something of their own over a menu, such as icons, which should be
        /// black on the highlight.
        /// </summary>
        public static string HighlightedId => TextLinks.Hovered;

        /// <summary>
        /// Reads the open menu's content again, for when it changed while the menu is open, such as a list of players.
        /// It happens before the next frame, or once the player is done typing in a text box or dragging a slider. Does nothing while no menu is open.
        /// </summary>
        public static void Refresh() => TextLinks.Refresh();

        /// <summary>
        /// An editable, single-line text box, for use in a menu's content, e.g.
        /// Menus.Row("Name", Menus.TextBox(name.Value, v => name.Value = v)).
        /// It reaches to the next column, or to the end of the line. Enter, Escape or clicking
        /// elsewhere ends the edit and keeps it.
        /// </summary>
        /// <param name="value">The text in the box when the menu opens.</param>
        /// <param name="onChanged">Called with the new text after an edit. The menu's content is read again after.</param>
        /// <param name="placeholder">Dimmed text shown while the box is empty.</param>
        public static string TextBox(string value, Action<string> onChanged, string placeholder = null)
        {
            if (onChanged == null) throw new ArgumentNullException(nameof(onChanged));
            if (reading == null) throw new InvalidOperationException("Use Menus.TextBox inside a menu's content, so it's made each time the menu is read.");
            reading.TextBoxes.Add(new MenuFramework.TextBox.Request { Value = value ?? "", Placeholder = placeholder, OnChanged = onChanged });
            return $"<link=\"{MenuFramework.TextBox.IdPrefix}{reading.TextBoxes.Count - 1}\"> </link>";
        }

        /// <summary>
        /// A slider to drag, for use in a menu's content, e.g.
        /// Menus.Row("Volume", Menus.Slider(volume.Value, v => volume.Value = v)).
        /// Like a <see cref="TextBox"/>, it reaches to the next column, or to the end of the line.
        /// </summary>
        /// <param name="value">Where it is when the menu opens.</param>
        /// <param name="onChanged">Called with the new value, all the time while it's dragged. The menu's content is read again once it's let go.</param>
        /// <param name="min">The value at the left end.</param>
        /// <param name="max">The value at the right end.</param>
        public static string Slider(float value, Action<float> onChanged, float min = 0f, float max = 1f)
        {
            if (onChanged == null) throw new ArgumentNullException(nameof(onChanged));
            if (reading == null) throw new InvalidOperationException("Use Menus.Slider inside a menu's content, so it's made each time the menu is read.");
            reading.Sliders.Add(new TextSlider.Request { Value = value, Min = min, Max = max, OnChanged = onChanged });
            return $"<link=\"{TextSlider.IdPrefix}{reading.Sliders.Count - 1}\"> </link>";
        }

        /// <summary>
        /// Greys out part of a menu's text, such as a line, <see cref="Row"/>, <see cref="Checkbox"/>,
        /// <see cref="TextBox"/> or <see cref="Slider"/>: it's dimmed like a header, and can't be highlighted, clicked or changed.
        /// </summary>
        /// <param name="disabled">False leaves it as it is, so the state can be passed straight in.</param>
        public static string Disabled(string text, bool disabled = true)
        {
            if (!disabled || string.IsNullOrEmpty(text)) return text;

            text = Regex.Replace(text, "<link=\"?([^\">]*)\"?>(.*?)</link>", link =>
            {
                string id = link.Groups[1].Value;
                if (!InlineControl.IsId(id)) return $"<link=\"{EntryMarks.DisabledId}\">{link.Groups[2].Value}</link>";
                // A text box or slider keeps its link, which marks its place.
                if (reading == null) return link.Value;
                if (InlineControl.TryGetNumber(id, MenuFramework.TextBox.IdPrefix, reading.TextBoxes.Count, out int box)) reading.TextBoxes[box].Disabled = true;
                else if (InlineControl.TryGetNumber(id, TextSlider.IdPrefix, reading.Sliders.Count, out int slider)) reading.Sliders[slider].Disabled = true;
                return link.Value;
            }, RegexOptions.Singleline);
            return $"<alpha={HeaderAlpha}>{text}<alpha=#FF>";
        }

        /// <summary>
        /// Moves part of a menu's text to the right, such as an entry that belongs to the one above it. It works
        /// on one or more lines, including a <see cref="Row"/> (whose other columns stay in place),
        /// <see cref="Checkbox"/>, <see cref="TextBox"/> or <see cref="Slider"/>. Wrapped lines are indented too.
        /// </summary>
        /// <param name="levels">How many steps. Indenting text that's already indented adds to it.</param>
        public static string Indent(string text, int levels = 1)
        {
            if (levels < 1 || string.IsNullOrEmpty(text)) return text;

            int width = levels * IndentWidth;
            // The tag sets the indent rather than adding to it, so deeper ones inside need raising.
            text = Regex.Replace(text, "<indent=([0-9]+)%>", inner => $"<indent={int.Parse(inner.Groups[1].Value) + width}%>");
            return $"<indent={width}%>{text}</indent>";
        }

        private static string Cut(string s, int max)
        {
            if (s == null) return "";
            return s.Length <= max || max <= 3 || s.Contains("<") ? s : s.Substring(0, max - 3) + "...";
        }
    }
}
