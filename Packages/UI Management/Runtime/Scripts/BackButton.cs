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

        public BackButton()
        {
            _action.Enable();
        }

        public bool WasPressedThisFrame()
        {
            return _action.WasPressedThisFrame();
        }

        public void Dispose()
        {
            _action.Disable();
            _action.Dispose();
        }
#else
        public bool WasPressedThisFrame()
        {
            return Input.GetKeyDown(KeyCode.Escape);
        }

        public void Dispose() { }
#endif
    }
}
