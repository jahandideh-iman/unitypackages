#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER && ARMAN_INPUT_SYSTEM
#define USE_INPUT_SYSTEM
#endif

using System;
#if USE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#else
using UnityEngine;
#endif

namespace Arman.UIManagement
{
    /// <summary>
    /// The Escape key, which is also Android's Back button. It is read through the Input System when that
    /// is the project's only input handling, and through the legacy Input class otherwise.
    /// </summary>
    internal sealed class BackButton : IDisposable
    {
#if USE_INPUT_SYSTEM
        // An action, not a poll of Keyboard.current: on Android that can be null until the first key
        // event, which would lose the first Back after a cold start.
        private readonly InputAction _action = new(
            "Back",
            InputActionType.Button,
            "<Keyboard>/escape"
        );

        // Not the action's WasPressedThisFrame: that stays true for several frames when the project
        // processes input less often than it renders.
        private bool _wasPressed;

        public BackButton()
        {
            _action.performed += _ => _wasPressed = true;
            _action.Enable();
        }

        /// <summary>Whether it was pressed since the last call. Call it once every frame.</summary>
        public bool ConsumePress()
        {
            var wasPressed = _wasPressed;
            _wasPressed = false;
            return wasPressed;
        }

        public void Dispose()
        {
            _action.Disable();
            _action.Dispose();
        }
#else
        public bool ConsumePress()
        {
            return Input.GetKeyDown(KeyCode.Escape);
        }

        public void Dispose() { }
#endif
    }
}
