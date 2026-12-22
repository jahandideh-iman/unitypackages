using NUnit.Framework;
using UnityEngine;

namespace Arman.PrototypeKit.Tests.Editor
{
    public class WindowModeTests
    {
        [Test]
        public void AtLaunch_IsBorderlessFullscreen_AtTheMonitorsSize()
        {
            var choice = WindowMode.AtLaunch(2560, 1440);

            Assert.That(choice.Mode, Is.EqualTo(FullScreenMode.FullScreenWindow));
            Assert.That(choice.Width, Is.EqualTo(2560));
            Assert.That(choice.Height, Is.EqualTo(1440));
        }

        [Test]
        public void Toggle_FromFullscreen_IsA16By9WindowOf80Percent()
        {
            var choice = WindowMode.Toggle(FullScreenMode.FullScreenWindow, 2560, 1440);

            Assert.That(choice.Mode, Is.EqualTo(FullScreenMode.Windowed));
            Assert.That(choice.Width, Is.EqualTo(2048));
            Assert.That(choice.Height, Is.EqualTo(1152));
        }

        [Test]
        public void Toggle_OnAWideMonitor_KeepsTheWindow16By9_WithinTheHeight()
        {
            var wide = WindowMode.Toggle(FullScreenMode.FullScreenWindow, 3440, 1440);

            Assert.That(wide.Width / (float)wide.Height, Is.EqualTo(16f / 9f).Within(0.01f));
            Assert.That(wide.Height, Is.EqualTo(1152));

            var tall = WindowMode.Toggle(FullScreenMode.FullScreenWindow, 1920, 1200);
            Assert.That(tall.Width / (float)tall.Height, Is.EqualTo(16f / 9f).Within(0.01f));
            Assert.That(tall.Height, Is.LessThanOrEqualTo(1200 * 0.8f + 1));
        }

        [Test]
        public void Toggle_FromAWindow_GoesBackToFullscreen()
        {
            var choice = WindowMode.Toggle(FullScreenMode.Windowed, 2560, 1440);

            Assert.That(choice.Mode, Is.EqualTo(FullScreenMode.FullScreenWindow));
            Assert.That(choice.Width, Is.EqualTo(2560));
            Assert.That(choice.Height, Is.EqualTo(1440));
        }
    }
}
