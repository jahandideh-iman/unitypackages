using System;
using UnityEngine;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// The two calls that leave the game's own world: quitting and the system clipboard. Tests swap them
    /// for fakes and restore them afterwards.
    /// </summary>
    public static class AppHooks
    {
        /// <summary>Quits the player; in the Editor it leaves play mode.</summary>
        public static Action Quit { get; set; } = DefaultQuit;

        /// <summary>Puts text on the system clipboard.</summary>
        public static Action<string> CopyToClipboard { get; set; } = DefaultCopyToClipboard;

        public static void DefaultQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
            Application.Quit();
        }

        public static void DefaultCopyToClipboard(string text) =>
            GUIUtility.systemCopyBuffer = text;
    }
}
