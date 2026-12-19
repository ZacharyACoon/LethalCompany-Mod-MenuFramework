using System;
using GameNetcodeStuff;
using HarmonyLib;

namespace MenuFramework
{
    /// <summary>Each time the start menu loads, adds the registered menus to it.</summary>
    [HarmonyPatch(typeof(MenuManager), "Start")]
    internal static class StartMenuPatch
    {
        private static void Postfix(MenuManager __instance)
        {
            try { StartMenu.Attach(__instance); }
            catch (Exception e) { Mod.Log.LogError($"Start menu attach failed: {e}"); }
        }
    }

    [HarmonyPatch(typeof(QuickMenuManager), "Start")]
    internal static class QuickMenuStartPatch
    {
        private static void Postfix(QuickMenuManager __instance)
        {
            try { EscapeMenu.Attach(__instance); }
            catch (Exception e) { Mod.Log.LogError($"Escape menu attach failed: {e}"); }
        }
    }

    /// <summary>Runs after other mods' patches, so the buttons they add become entries too.</summary>
    [HarmonyPatch(typeof(QuickMenuManager), "OpenQuickMenu")]
    internal static class QuickMenuOpenPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(QuickMenuManager __instance)
        {
            try { EscapeMenu.Opened(__instance); }
            catch (Exception e) { Mod.Log.LogError($"Escape menu open failed: {e}"); }
        }
    }

    /// <summary>The key that opens and closes the Esc menu. The game calls this for every player, and ignores all but your own.</summary>
    [HarmonyPatch(typeof(PlayerControllerB), "OpenMenu_performed")]
    internal static class MenuKeyPatch
    {
        public static bool Running { get; private set; }

        private static void Prefix() => Running = true;

        private static void Finalizer() => Running = false;
    }

    /// <summary>Closing the Esc menu with the key goes back one step first, while there is one. The Back and Resume buttons just close it.</summary>
    [HarmonyPatch(typeof(QuickMenuManager), "CloseQuickMenu")]
    internal static class QuickMenuClosePatch
    {
        private static bool Prefix(QuickMenuManager __instance)
        {
            if (!MenuKeyPatch.Running) return true;
            try { return !EscapeMenu.KeyPressed(__instance); }
            catch (Exception e)
            {
                Mod.Log.LogError($"Going back a menu failed: {e}");
                return true;
            }
        }

        private static void Postfix(QuickMenuManager __instance)
        {
            if (__instance.isMenuOpen) return; // it went back instead
            try { EscapeMenu.Closed(); }
            catch (Exception e) { Mod.Log.LogError($"Escape menu close failed: {e}"); }
        }
    }
}
