#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER && ARMAN_INPUT_SYSTEM
#define USE_INPUT_SYSTEM
#endif

using UnityEngine;
#if USE_INPUT_SYSTEM
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace Arman.DevelopmentConsole
{
    /// <summary>
    /// The keys of a <see cref="ShortCutAttribute"/>. They are read through the Input System when that is
    /// the project's only input handling, and through the legacy Input class otherwise.
    /// </summary>
    internal static class ShortCutKeyboard
    {
#if USE_INPUT_SYSTEM
        // Shortcuts are polled every frame, and finding a key by its name allocates.
        private static readonly Dictionary<KeyCode, Key?> _keys = new Dictionary<KeyCode, Key?>();

        public static bool IsSupported(KeyCode keyCode)
        {
            return ToKey(keyCode) != null;
        }

        public static bool WasPressedThisFrame(KeyCode keyCode)
        {
            return ControlOf(keyCode)?.wasPressedThisFrame ?? false;
        }

        public static bool IsPressed(KeyCode keyCode)
        {
            return ControlOf(keyCode)?.isPressed ?? false;
        }

        /// <summary>The key at the same place on a US keyboard, or null when there is none.</summary>
        public static Key? ToKey(KeyCode keyCode)
        {
            if (!_keys.TryGetValue(keyCode, out var key))
            {
                key = FindKey(keyCode);
                _keys[keyCode] = key;
            }
            return key;
        }

        private static Key? FindKey(KeyCode keyCode)
        {
            // Key puts Digit0 after Digit9, so Alpha0 is not part of this range.
            if (keyCode >= KeyCode.Alpha1 && keyCode <= KeyCode.Alpha9)
                return Key.Digit1 + (keyCode - KeyCode.Alpha1);
            if (keyCode >= KeyCode.Keypad0 && keyCode <= KeyCode.Keypad9)
                return Key.Numpad0 + (keyCode - KeyCode.Keypad0);

            switch (keyCode)
            {
                case KeyCode.None:
                    return null;
                case KeyCode.Alpha0:
                    return Key.Digit0;
                case KeyCode.KeypadEnter:
                    return Key.NumpadEnter;
                case KeyCode.KeypadPlus:
                    return Key.NumpadPlus;
                case KeyCode.KeypadMinus:
                    return Key.NumpadMinus;
                case KeyCode.KeypadMultiply:
                    return Key.NumpadMultiply;
                case KeyCode.KeypadDivide:
                    return Key.NumpadDivide;
                case KeyCode.KeypadPeriod:
                    return Key.NumpadPeriod;
                case KeyCode.KeypadEquals:
                    return Key.NumpadEquals;
                case KeyCode.Return:
                    return Key.Enter;
                case KeyCode.BackQuote:
                    return Key.Backquote;
                case KeyCode.Numlock:
                    return Key.NumLock;
                case KeyCode.Print:
                    return Key.PrintScreen;
                case KeyCode.Menu:
                    return Key.ContextMenu;
                case KeyCode.LeftControl:
                    return Key.LeftCtrl;
                case KeyCode.RightControl:
                    return Key.RightCtrl;
                case KeyCode.AltGr:
                    return Key.RightAlt;
                case KeyCode.LeftCommand:
                case KeyCode.LeftWindows:
                    return Key.LeftMeta;
                case KeyCode.RightCommand:
                case KeyCode.RightWindows:
                    return Key.RightMeta;
            }

            // IsDefined, because TryParse also accepts the number an unnamed KeyCode prints as.
            if (Enum.TryParse(keyCode.ToString(), out Key key) && Enum.IsDefined(typeof(Key), key))
                return key;
            return null;
        }

        private static KeyControl? ControlOf(KeyCode keyCode)
        {
            return ToKey(keyCode) is { } key ? Keyboard.current?[key] : null;
        }
#else
        public static bool IsSupported(KeyCode keyCode)
        {
            return true;
        }

        public static bool WasPressedThisFrame(KeyCode keyCode)
        {
            return Input.GetKeyDown(keyCode);
        }

        public static bool IsPressed(KeyCode keyCode)
        {
            return Input.GetKey(keyCode);
        }
#endif
    }
}
