using System;
using HarmonyLib;

namespace MenuFramework
{
    /// <summary>Log sink set by the loader that started the mod.</summary>
    internal class ModLogger
    {
        private readonly Action<string, string> write; // (level, message)
        public ModLogger(Action<string, string> write) { this.write = write; }

        public void LogInfo(string message) => Write("Info", message);
        public void LogWarning(string message) => Write("Warning", message);
        public void LogError(string message) => Write("Error", message);

        private void Write(string level, string message)
        {
            try { write(level, message); } catch { }
        }
    }

    /// <summary>Mod start-up.</summary>
    public static class Mod
    {
        public const string Guid = "zacharyacoon.menuframework";
        public const string Name = "Menu Framework";
        public const string ModName = "zacharyacoon_menu-framework";
        public const string Version = ModVersion.Value; // from git tags, e.g. 1.2.3 or 1.2.4-dev (Directory.Build.targets)

        internal static ModLogger Log = new ModLogger((l, m) => { });

        internal static void Init()
        {
            MainMenu.Init();

            // Patch each class separately so one renamed game method doesn't disable everything.
            var harmony = new Harmony(Guid);
            foreach (Type type in typeof(Mod).Assembly.GetTypes())
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
                try { harmony.CreateClassProcessor(type).Patch(); }
                catch (Exception e) { Log.LogError($"Failed to apply {type.Name}: {e.Message}"); }
            }

            Log.LogInfo($"Loaded {ModName} v{Version}.");
        }
    }
}
