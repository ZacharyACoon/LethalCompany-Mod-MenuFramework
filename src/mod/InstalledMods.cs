using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;

namespace MenuFramework
{
    /// <summary>The loaded BepInEx plugins as an alphabetical table: name and version.</summary>
    internal static class InstalledMods
    {
        public static IEnumerable<string> Lines() =>
            Chainloader.PluginInfos.Values
                .OrderBy(p => p.Metadata.Name, StringComparer.OrdinalIgnoreCase)
                .Select(p => Menus.Row(p.Metadata.Name, p.Metadata.Version.ToString()))
                .Prepend(Menus.Header("Name", "Version"));
    }
}
