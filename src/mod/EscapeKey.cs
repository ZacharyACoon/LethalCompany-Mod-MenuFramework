using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MenuFramework
{
    /// <summary>Does something when the Esc key is pressed, while the menu it's on shows.</summary>
    internal class EscapeKey : MonoBehaviour
    {
        public Action Pressed;

        private int addedAt;

        private void Awake() => addedAt = Time.frameCount;

        private void Update()
        {
            if (Time.frameCount == addedAt) return; // the press that went back to this menu doesn't count again
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (TextBox.WasTyping) return; // it only ended the edit
            Pressed();
        }
    }
}
