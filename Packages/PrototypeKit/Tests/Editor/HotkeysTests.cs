using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Arman.PrototypeKit.Tests.Editor
{
    public class HotkeysTests
    {
        private GameObject _go = null!;

        [SetUp]
        public void SetUp() => _go = new GameObject("Hotkeys");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void Trigger_RunsEveryActionBoundToThatKey_AndNoOther()
        {
            var hotkeys = _go.AddComponent<Hotkeys>();
            var escape = 0;
            var escapeAgain = 0;
            var mute = 0;
            hotkeys.Bind(Key.Escape, () => escape++);
            hotkeys.Bind(Key.Escape, () => escapeAgain++);
            hotkeys.Bind(Key.M, () => mute++);

            hotkeys.Trigger(Key.Escape);

            Assert.That(escape, Is.EqualTo(1));
            Assert.That(escapeAgain, Is.EqualTo(1));
            Assert.That(mute, Is.EqualTo(0));
        }

        [Test]
        public void Trigger_ForAnUnboundKey_DoesNothing()
        {
            var hotkeys = _go.AddComponent<Hotkeys>();

            Assert.DoesNotThrow(() => hotkeys.Trigger(Key.F11));
        }
    }
}
