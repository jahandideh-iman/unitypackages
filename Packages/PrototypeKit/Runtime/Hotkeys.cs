using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// Maps keys to actions, read from the Input System keyboard each frame. The kit binds nothing itself;
    /// a prototype typically binds Esc to its quit menu, M to mute and F11 to <see cref="WindowMode.ToggleNow"/>.
    /// </summary>
    public class Hotkeys : MonoBehaviour
    {
        private readonly List<(Key Key, Action Action)> _bindings = new List<(Key, Action)>();
        private readonly List<Key> _pressed = new List<Key>();

        public void Bind(Key key, Action action) => _bindings.Add((key, action));

        /// <summary>Runs every action bound to <paramref name="key"/>, as a press would.</summary>
        public void Trigger(Key key)
        {
            foreach (var binding in _bindings.ToArray())
            {
                if (binding.Key == key)
                {
                    binding.Action();
                }
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            _pressed.Clear();
            foreach (var binding in _bindings)
            {
                if (
                    binding.Key != Key.None
                    && !_pressed.Contains(binding.Key)
                    && keyboard[binding.Key].wasPressedThisFrame
                )
                {
                    _pressed.Add(binding.Key);
                }
            }

            foreach (var key in _pressed)
            {
                Trigger(key);
            }
        }
    }
}
