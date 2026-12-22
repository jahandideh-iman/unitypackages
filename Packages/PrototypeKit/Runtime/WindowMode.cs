using UnityEngine;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// Borderless fullscreen at the monitor's size, and a toggle to a 16:9 window of 80% of the monitor.
    /// Nothing runs unless the game calls <see cref="ApplyAtLaunch"/> or <see cref="ToggleNow"/>, and both do
    /// nothing in the Editor. Unity otherwise reopens a player at whatever window size it saved last.
    /// </summary>
    public static class WindowMode
    {
        private const float WindowShare = 0.8f;

        public readonly struct Choice
        {
            public readonly int Width;
            public readonly int Height;
            public readonly FullScreenMode Mode;

            public Choice(int width, int height, FullScreenMode mode)
            {
                Width = width;
                Height = height;
                Mode = mode;
            }
        }

        public static Choice AtLaunch(int nativeWidth, int nativeHeight) =>
            new Choice(nativeWidth, nativeHeight, FullScreenMode.FullScreenWindow);

        /// <summary>From a window, back to fullscreen; from fullscreen, the largest 16:9 window within 80% of the monitor.</summary>
        public static Choice Toggle(FullScreenMode current, int nativeWidth, int nativeHeight)
        {
            if (current == FullScreenMode.Windowed)
            {
                return AtLaunch(nativeWidth, nativeHeight);
            }

            var width = Mathf.RoundToInt(nativeWidth * WindowShare);
            var height = Mathf.RoundToInt(width * 9f / 16f);
            if (height > nativeHeight * WindowShare)
            {
                height = Mathf.RoundToInt(nativeHeight * WindowShare);
                width = Mathf.RoundToInt(height * 16f / 9f);
            }

            return new Choice(width, height, FullScreenMode.Windowed);
        }

        public static void ApplyAtLaunch()
        {
            if (Application.isEditor)
            {
                return;
            }

            var display = Screen.mainWindowDisplayInfo;
            Apply(AtLaunch(display.width, display.height));
        }

        public static void ToggleNow()
        {
            if (Application.isEditor)
            {
                return;
            }

            var display = Screen.mainWindowDisplayInfo;
            Apply(Toggle(Screen.fullScreenMode, display.width, display.height));
        }

        private static void Apply(Choice choice) =>
            Screen.SetResolution(choice.Width, choice.Height, choice.Mode);
    }
}
