using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MenuFramework
{
    /// <summary>
    /// The framework's own menu: what the Esc key opens in game, and "Mods" in the start menu. It's a list of entries from
    /// the mods, the framework and, in game, the game's own Esc menu (see <see cref="EscapeMenu"/>), lowest priority first.
    /// Entries with the same priority are alphabetical. An entry of several lines has an empty line around it.
    /// </summary>
    internal static class MainMenu
    {
        private class Entry
        {
            public string Id;
            public string Name; // to sort by
            public int Priority;
            public bool Hidden;
            public bool InGameOnly;
            public Func<string> Content;
            public Action<string> OnClick;
        }

        // What a click is called: this, the entry's place in the list, ":" and the entry's own id for it.
        private const string LinesId = MenuButtons.Prefix + "Lines:";

        private static readonly Regex LinkStart = new Regex("<link=\"?([^\">]*)\"?>");

        /// <summary>Only ever added to, so an entry's place in it stays the same.</summary>
        private static readonly List<Entry> entries = new List<Entry>();

        // What mods asked for, also for entries that aren't there yet. It goes before the entry's own.
        private static readonly Dictionary<string, int> priorities = new Dictionary<string, int>();
        private static readonly Dictionary<string, bool> hidden = new Dictionary<string, bool>();

        /// <summary>What the Esc key opens. It has no title, and its Back button closes it.</summary>
        public static readonly Menus.Menu InGame = new Menus.Menu { Title = "", Content = () => Content(true), OnClick = Click };

        public static void Init()
        {
            Menus.Add(MenuLocation.Start, "Mods", "List and manage mods.", () => Content(false), Click);
            AddLink(MenuEntries.ModList, "Mod List", 70, _ =>
                Menus.Open("Mod List", "Installed mods and their versions.", () => string.Join("\n", InstalledMods.Lines())));
        }

        /// <summary>Adds an entry, or replaces the one with that id.</summary>
        public static void Add(string id, string name, int priority, Func<string> content, Action<string> onClick, bool inGameOnly = false, bool hidden = false)
        {
            var entry = new Entry { Id = id, Name = name, Priority = priority, Hidden = hidden, InGameOnly = inGameOnly, Content = content, OnClick = onClick };
            int at = entries.FindIndex(e => e.Id == id);
            if (at >= 0) entries[at] = entry;
            else entries.Add(entry);
        }

        /// <summary>Adds an entry that is one line, all of it clickable.</summary>
        public static void AddLink(string id, string name, int priority, Action<string> onClick, bool inGameOnly = false) =>
            Add(id, name, priority, () => $"<link=\"open\">{name}</link>", onClick, inGameOnly);

        public static void SetPriority(string id, int priority) => priorities[id] = priority;

        public static void SetHidden(string id, bool hide) => hidden[id] = hide;

        private static int PriorityOf(Entry e) => priorities.TryGetValue(e.Id, out int priority) ? priority : e.Priority;

        private static bool IsHidden(Entry e) => hidden.TryGetValue(e.Id, out bool hide) ? hide : e.Hidden;

        private static string Content(bool inGame)
        {
            List<Entry> shown = entries.Where(e => (inGame || !e.InGameOnly) && !IsHidden(e))
                .OrderBy(PriorityOf).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();

            var text = new List<string>();
            bool afterSection = false;
            foreach (string lines in shown.Select(LinesOf).Where(l => l.Length > 0))
            {
                bool isSection = lines.Contains("\n");
                if (text.Count > 0 && (isSection || afterSection)) text.Add("");
                text.Add(lines);
                afterSection = isSection;
            }
            return string.Join("\n", text);
        }

        /// <summary>An entry's text, with its links renamed so that two entries can use the same id.</summary>
        private static string LinesOf(Entry entry)
        {
            string start = $"{LinesId}{entries.IndexOf(entry)}:";
            try
            {
                return LinkStart.Replace(entry.Content() ?? "", link =>
                {
                    string id = link.Groups[1].Value;
                    if (id.StartsWith(TextLinks.LinePrefix, StringComparison.Ordinal))
                        return $"<link=\"{TextLinks.LinePrefix}{start}{id.Substring(TextLinks.LinePrefix.Length)}\">";
                    bool own = id.StartsWith(MenuButtons.Prefix, StringComparison.Ordinal); // a text box or a greyed-out entry
                    return own ? link.Value : $"<link=\"{start}{id}\">";
                });
            }
            catch (Exception e) // the other entries still show
            {
                Mod.Log.LogError($"The menu entry \"{entry.Id}\" failed: {e}");
                return Menus.Disabled($"Could not load {entry.Name}. See the BepInEx log.");
            }
        }

        /// <summary>An id as the mod that made it knows it: without what <see cref="LinesOf"/> put before it.</summary>
        public static string OwnId(string id) =>
            id.StartsWith(LinesId, StringComparison.Ordinal) ? id.Substring(id.IndexOf(':', LinesId.Length) + 1) : id;

        private static void Click(string id)
        {
            if (!id.StartsWith(LinesId, StringComparison.Ordinal)) return;
            string[] parts = id.Substring(LinesId.Length).Split(new[] { ':' }, 2);
            entries[int.Parse(parts[0])].OnClick?.Invoke(parts[1]);
        }
    }
}
