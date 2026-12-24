using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace MenuFramework
{
    /// <summary>
    /// The marks around what can be clicked. A button that performs an action has [ ] around it, and one that only opens a menu or goes back
    /// hasn't (Zac): see <see cref="Menus.Button"/> and <see cref="Menus.Submenu"/>. A plain link doesn't say which it is: it gets
    /// brackets when it shares its line with other text, so that it reads "Text [Button]". This also starts every line that has something to
    /// click with "> ", like the game's own buttons, whether or not the mod wrote them. It goes after the line's indent. Greyed-out entries have it too, so a line doesn't move
    /// when it's enabled or disabled.
    /// </summary>
    internal static class EntryMarks
    {
        /// <summary>The link id that <see cref="Menus.Disabled"/> gives to links, so they're known but not clickable.</summary>
        public const string DisabledId = MenuButtons.Prefix + "Disabled";

        /// <summary>In a link's text: it gets no brackets. Taken out before the text is shown.</summary>
        public const string NoBrackets = "<" + MenuButtons.Prefix + "NoBrackets>";

        private const string Mark = "> ";
        private static readonly Regex Tag = new Regex("\\G<[^<>\n]+>");
        private static readonly Regex Links = new Regex("<link=\"?([^\">]*)");
        private static readonly Regex AnyTag = new Regex("<[^<>\n]+>");
        private static readonly Regex Link = new Regex("<link=\"?([^\">]*)\"?>(.*?)</link>");
        // What a link shows: tags and spaces, a "> " if the mod wrote one, the text itself, and more tags and spaces.
        private static readonly Regex Label = new Regex("^((?:<[^<>]+>|\\s)*(?:>(?:<[^<>]+>|\\s)*)?)([^\\s<].*?)((?:<[^<>]+>|\\s)*)$");

        public static string Add(string text) =>
            string.Join("\n", text.Split('\n').Select(line => AddToLine(Link.Replace(line, link => IsEmbedded(line, link) ? AddBrackets(link) : link.Value).Replace(NoBrackets, ""))));

        /// <summary>The label in brackets, after its "> " if it has one. As it is if it has them already.</summary>
        public static string Bracket(string label)
        {
            Match parts = Regex.Match(label ?? "", "^(\\s*(?:>\\s*)?)(.*?)(\\s*)$", RegexOptions.Singleline);
            string text = parts.Groups[2].Value;
            if (text.Length == 0 || text[0] == '[' && text[text.Length - 1] == ']') return label;
            return $"{parts.Groups[1].Value}[{text}]{parts.Groups[3].Value}";
        }

        /// <summary>
        /// Whether the line has text of its own besides this link, or other links. Only such a plain link gets brackets, so it stands out
        /// from the text around it (Zac); one on a line of its own, or in a table's column, doesn't.
        /// </summary>
        private static bool IsEmbedded(string line, Match link)
        {
            if (line.Contains("<pos=")) return false; // a table row: its buttons are a column of their own (Zac)
            string rest = AnyTag.Replace(line.Remove(link.Index, link.Length), "").Trim();
            if (rest.StartsWith(">", StringComparison.Ordinal)) rest = rest.Substring(1).Trim(); // the line's mark
            return rest.Length > 0;
        }

        /// <summary>
        /// Not around a text box or slider, or a link that is a table row. A link that starts with a bracket is a checkbox or
        /// a radio button, or has them already. A <see cref="Menus.Submenu"/> never gets them.
        /// </summary>
        private static string AddBrackets(Match link)
        {
            Group shown = link.Groups[2];
            if (shown.Value.Contains(NoBrackets)) return link.Value;
            Match label = Label.Match(shown.Value);
            if (!label.Success || "[(".IndexOf(label.Groups[2].Value[0]) >= 0) return link.Value;
            if (shown.Value.Contains("<pos=") || InlineControl.IsId(link.Groups[1].Value)) return link.Value;
            string before = link.Value.Substring(0, shown.Index - link.Index);
            return $"{before}{label.Groups[1].Value}[{label.Groups[2].Value}]{label.Groups[3].Value}</link>";
        }

        private static string AddToLine(string line)
        {
            if (line.IndexOf("<link=", StringComparison.Ordinal) < 0) return line;

            // Find the first letter, past tags (indent, dimming, links) and spaces.
            int at = 0, link = -1; // link: where the link that the first letter is in starts
            string alpha = null;   // the dimming in effect before it
            while (at < line.Length)
            {
                Match tag = Tag.Match(line, at);
                if (tag.Success)
                {
                    if (tag.Value.StartsWith("</link", StringComparison.Ordinal)) link = -1;
                    else if (tag.Value.StartsWith("<link=", StringComparison.Ordinal))
                    {
                        if (InlineControl.IsId(Links.Match(tag.Value).Groups[1].Value)) return line.Insert(at, Mark); // a text box or slider comes first
                        link = at;
                    }
                    else if (link < 0 && tag.Value.StartsWith("<alpha=", StringComparison.Ordinal)) alpha = tag.Value;
                    at += tag.Length;
                }
                else if (char.IsWhiteSpace(line[at])) at++;
                else break;
            }
            if (at >= line.Length) return line;

            bool marked = line[at] == '>';
            if (link < 0 || HasLineToItself(line, at)) return marked ? line : line.Insert(at, Mark);

            // The line has more than this link: the mark is the line's, so it goes before the link, not in it.
            if (marked) line = line.Remove(at, at + 1 < line.Length && line[at + 1] == ' ' ? 2 : 1);
            // If it starts with a greyed-out entry but has another that isn't, the mark isn't greyed out either.
            bool dimmed = alpha != null && Links.Matches(line).Cast<Match>().Any(l => l.Groups[1].Value != DisabledId);
            return line.Insert(link, dimmed ? "<alpha=#FF>" + Mark + alpha : Mark);
        }

        /// <summary>Whether nothing but tags follows the link that's open at this point.</summary>
        private static bool HasLineToItself(string line, int at)
        {
            int end = line.IndexOf("</link>", at, StringComparison.Ordinal);
            if (end < 0) return true; // it goes on to the next line
            string rest = line.Substring(end);
            return !rest.Contains("<link=") && AnyTag.Replace(rest, "").Trim().Length == 0;
        }
    }
}
