# Lethal Company - Menu Framework Mod

## Authors

* Zachary A. Coon
* Anthropic Claude

## Description

A menu framework for other mods: they register their own menus (settings, UI) through it instead of each building menus from scratch.

## Features

* Provides a consistent menu interface for mods throughout Lethal Company
* Provides a mod list of installed mods.
* Provides consistent buttons, checkboxes, radio buttons, sliders, and more.

## Using it from another mod

Depend on it by GUID:

```csharp
[BepInDependency("zacharyacoon.menuframework")]
```

Then add a menu in your plugin's `Awake`, with `AddForMod`. Your mod's name becomes an entry in the Esc menu and in the start menu's Mods. It opens a menu with that name as the title, your text in a scrollable box, and a Back button. The text is read each time the menu opens.

```csharp
MenuFramework.Menus.AddForMod(Info.Metadata, () => "Line one\nLine two");
```

To put entries of your own in those menus, with no page for your mod in between, use `AddEntry`, with an id for the entry and its priority. It's meant for links to submenus (see `Menus.Open` below), and for sections of a few lines, which get an empty line around them. Two entries can use the same link ids.

```csharp
MenuFramework.Menus.AddEntry("me.mymod.players", 30, () => "<link=\"open\">Players</link>",
    id => MenuFramework.Menus.Open("Players", null, () => "Line one\nLine two"));
```

Entries are in order of priority, lowest first, then alphabetical. These are the defaults:

| Entry | Id | Priority |
| --- | --- | --- |
| Resume (hidden) | `MenuEntries.Resume` | 10 |
| Invite Friends | `MenuEntries.InviteFriends` | 20 |
| A mod's own menu (`AddForMod`) | the mod's GUID | 55 (`Menus.DefaultPriority`) |
| Settings | `MenuEntries.Settings` | 60 |
| Mod List | `MenuEntries.ModList` | 70 |
| Quit | `MenuEntries.Quit` | 80 |

`SetPriority` and `Hide` work on any entry, also the game's or another mod's:

```csharp
MenuFramework.Menus.SetPriority(Info.Metadata.GUID, 25);
MenuFramework.Menus.Hide(MenuFramework.MenuEntries.Resume, false); // show it
```

To add a button of your own to the start menu, above its Settings, use `Menus.Add(MenuLocation.Start, "Title", content)`. With `MenuLocation.Escape` it becomes an entry in the Esc menu only.

To make lines clickable, wrap them in `<link="id">` and pass what a click does with that id:

```csharp
MenuFramework.Menus.AddForMod(Info.Metadata, () => "<link=\"one\">> Line one</link>\nLine two", id => Logger.LogInfo($"Clicked {id}"));
```

A line that is one link is clickable and highlighted across the whole row. Links that share a line, such as `Save / Load`, are each highlighted on their own text only.

Every button, greyed out or not, shows as `> [Line one]`. The brackets are added around a link's text if you leave them out, except when it starts with `[` or `(`, as checkboxes and radio buttons do, or is a table row (`Menus.Row`). The `> ` goes once at the start of the line, after its indent.

While the Escape menu is open, clicks don't reach the game: every input action on a mouse button is switched off, other mods' included. Code that reads `Mouse.current` directly still sees them.

`Add` and `AddForMod` take an optional subtitle before the content. It shows under the title in smaller, dimmed text, up to two lines; anything longer is cut with "...".

```csharp
MenuFramework.Menus.AddForMod(Info.Metadata, "What this mod is for", () => "Line one\nLine two");
```

For a header in the framework's default style (dimmed, as in the Mod List), use `Menus.Header`. With several columns it makes a table with `Menus.Row`:

```csharp
MenuFramework.Menus.AddForMod(Info.Metadata, () => string.Join("\n",
    MenuFramework.Menus.Header("Setting", "Value"),
    MenuFramework.Menus.Row("Volume", "80%")));
```

For a checkbox, use `Menus.Checkbox` and flip your setting in the click. The text is read again after a click, so it shows the new state:

```csharp
MenuFramework.Menus.AddForMod(Info.Metadata, () => MenuFramework.Menus.Checkbox("on", "Enabled", enabled.Value), id => enabled.Value = !enabled.Value);
```

To make a whole line clickable while it also has buttons, text boxes or sliders of its own, wrap it in `Menus.Line`. Anywhere on the line except on those, it's highlighted from side to side and a click calls `onClick` with the line's id. Greyed-out links count as part of the line. A click that ends typing in a text box doesn't click the line:

```csharp
MenuFramework.Menus.AddForMod(Info.Metadata,
    () => MenuFramework.Menus.Line("open", MenuFramework.Menus.Row("Save 1", "<link=\"delete\">[Delete]</link>")),
    id => Logger.LogInfo(id == "open" ? "Open" : "Delete"));
```

A menu's content is read when it opens and after a click or edit in it. If it changes by itself while the menu is open, such as a list of players, call `Menus.Refresh` to have it read again. It waits while the player types in a text box or drags a slider. Call it when something changed, not every frame.

`Menus.HighlightedId` is the id of the link or line that is highlighted right now, or null. A mod that draws icons of its own over a menu can use it to make them black on the highlight.

For a text box, use `Menus.TextBox` inside the menu's content, with the current text and what to do with an edit. It reaches to the next column, or to the end of the line. Enter, Escape or clicking elsewhere ends the edit and keeps it. The text is read again after an edit:

```csharp
MenuFramework.Menus.AddForMod(Info.Metadata, () =>
    MenuFramework.Menus.Row("Message", MenuFramework.Menus.TextBox(message.Value, v => message.Value = v, "Type here")));
```

For a slider, use `Menus.Slider` the same way, with the current value and what to do with a new one. It goes from 0 to 1, unless you give another lowest and highest value after that. It also reaches to the next column, or to the end of the line; to put more after it on the line, start that with a `<pos=50%>` tag. The action is called all the time while the slider is dragged, and the text is read again once it's let go:

```csharp
MenuFramework.Menus.AddForMod(Info.Metadata, () =>
    MenuFramework.Menus.Row("Volume", MenuFramework.Menus.Slider(volume.Value, v => volume.Value = v)));
```

To grey out an entry, wrap it in `Menus.Disabled`. It works on lines, rows, checkboxes, text boxes and sliders: they're dimmed and can't be highlighted, clicked or changed. The second argument is optional, for greying out only some of the time:

```csharp
MenuFramework.Menus.Disabled(MenuFramework.Menus.Checkbox("sound", "Play a sound", sound.Value), !enabled.Value)
```

To indent an entry, such as one that belongs to the entry above it, wrap it in `Menus.Indent`. It also works on several lines at once, and the second argument is how many steps (1 if left out):

```csharp
MenuFramework.Menus.Indent(MenuFramework.Menus.Checkbox("sound", "Play a sound", sound.Value))
```

To open a submenu, call `Menus.Open` from the click, with a title, an optional subtitle, the content and what its own clicks do. Back returns one level at a time, however deep it goes. `Menus.Open("other.mod.guid")` opens another mod's menu instead, and returns false if that mod has none:

```csharp
MenuFramework.Menus.AddForMod(Info.Metadata, () => "<link=\"players\">> Players</link>", id =>
{
    if (id == "players") MenuFramework.Menus.Open("Players", "Who you've played with.", () => "Line one\nLine two");
});
```

## Dependencies

Just needs docker or .net sdk 11 installed.

## Build Instructions

The mod version comes from git tags: a commit tagged `v1.2.3` builds as 1.2.3, later commits as 1.2.4-dev. It's used in the DLL file name. Pushing a `v1.2.3` tag to GitHub publishes a release with the DLL and Thunderstore zip.

* `docker-build-bepinex-mod.ps1` builds into `build\`:
  * `build\bepinex\mod_zacharyacoon_menu-framework_v{version}_{first 8 hex of the sha256}.dll`
  * `build\thunderstore.io\lethalcompany_zacharyacoon_menuframework_v{version}_{hash}.zip`
* `docker-build-bepinex-mod-and-install.ps1` builds, then copies the DLL into `<game>\BepInEx\plugins\` (pass `-GameDir` if the game isn't in the default Steam folder).
