using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace ModMenu.UI
{
    /// <summary>
    /// Waits for the next key press after a binding button was clicked and turns it into a
    /// KeyboardShortcut, with any modifier keys held at that moment. Escape is left to the page's
    /// escape handler (it cancels); Backspace clears the binding.
    /// </summary>
    internal sealed class KeybindCapture
    {
        public enum Result { Waiting, Captured, Cleared }

        private static readonly KeyCode[] ModifierKeys =
        {
            KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftShift, KeyCode.RightShift,
            KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.AltGr,
        };

        // Keys that can be a shortcut's main key: everything except modifiers, Escape (cancel),
        // the left and right mouse buttons (used to click the menu) and controller buttons.
        private static readonly KeyCode[] MainKeys = ((KeyCode[])Enum.GetValues(typeof(KeyCode)))
            .Distinct()
            .Where(k => k != KeyCode.None && k != KeyCode.Escape && k != KeyCode.Mouse0 && k != KeyCode.Mouse1
                        && k < KeyCode.JoystickButton0 && Array.IndexOf(ModifierKeys, k) < 0)
            .ToArray();

        private readonly int _startFrame;

        /// <summary>The row waiting for a key.</summary>
        public EntryRow Row { get; }

        public KeybindCapture(EntryRow row)
        {
            Row = row;
            _startFrame = Time.frameCount;
        }

        /// <summary>Checks this frame's input. Call once per frame while capturing.</summary>
        public Result Poll(out KeyboardShortcut shortcut)
        {
            shortcut = KeyboardShortcut.Empty;
            // Skip the frame of the click that started the capture.
            if (Time.frameCount <= _startFrame || !Input.anyKeyDown)
                return Result.Waiting;
            if (Input.GetKeyDown(KeyCode.Backspace))
                return Result.Cleared;

            foreach (KeyCode key in MainKeys)
            {
                if (!Input.GetKeyDown(key))
                    continue;
                var modifiers = new List<KeyCode>();
                foreach (KeyCode modifier in ModifierKeys)
                {
                    if (Input.GetKey(modifier))
                        modifiers.Add(modifier);
                }
                shortcut = new KeyboardShortcut(key, modifiers.ToArray());
                return Result.Captured;
            }
            return Result.Waiting;
        }
    }
}
