using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;

namespace MenuFramework
{
    /// <summary>
    /// Keeps clicks in the Esc menu from also reaching the game, which otherwise still scans on a right click,
    /// and changes the spectated player on a left click. Everything the game and other mods have on a mouse button
    /// is switched off while the object this is on, the Esc menu's container, is showing. Being switched off or
    /// destroyed with it (leaving the game) switches them back on.
    /// </summary>
    internal class GameClicks : MonoBehaviour
    {
        // Talking and closing the menu should work in it, whatever they're bound to.
        private static readonly string[] Allowed = { "VoiceButton", "OpenMenu" };

        private readonly BlockedActions blocked = new BlockedActions();

        public static void BlockWhileShowing(GameObject menu)
        {
            if (menu != null && menu.GetComponent<GameClicks>() == null) menu.AddComponent<GameClicks>();
        }

        private void OnEnable() => Block();

        private void OnDisable() => blocked.Unblock();

        // Changing a key in the game's settings switches all of its actions back on.
        private void Update()
        {
            if (blocked.AnyEnabled) Block();
        }

        private void Block()
        {
            try { blocked.Block(a => !Allowed.Contains(a.name) && a.controls.Any(c => c.device is Mouse && c is ButtonControl)); }
            catch (Exception e) { Mod.Log.LogError($"Could not keep clicks from the game: {e}"); }
        }
    }

    /// <summary>Input actions that are switched off for now. Never the ones that work the menus themselves.</summary>
    internal class BlockedActions
    {
        private readonly List<InputAction> actions = new List<InputAction>();

        public bool AnyEnabled
        {
            get
            {
                foreach (InputAction action in actions)
                    if (action.enabled) return true;
                return false;
            }
        }

        public void Block(Func<InputAction, bool> which)
        {
            Unblock();
            var keep = new HashSet<InputAction>();
            foreach (InputSystemUIInputModule ui in UnityEngine.Object.FindObjectsOfType<InputSystemUIInputModule>())
                foreach (InputActionReference used in new[] { ui.point, ui.leftClick, ui.rightClick, ui.middleClick, ui.scrollWheel, ui.move, ui.submit, ui.cancel })
                    if (used != null && used.action != null) keep.Add(used.action);

            foreach (InputAction action in InputSystem.ListEnabledActions().Where(a => !keep.Contains(a) && which(a)))
            {
                actions.Add(action);
                action.Disable();
            }
        }

        public void Unblock()
        {
            foreach (InputAction action in actions)
            {
                try { action.Enable(); }
                catch (Exception e) { Mod.Log.LogWarning($"Could not switch \"{action.name}\" back on: {e.Message}"); }
            }
            actions.Clear();
        }
    }
}
