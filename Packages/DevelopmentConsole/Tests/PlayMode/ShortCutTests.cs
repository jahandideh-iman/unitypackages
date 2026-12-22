#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER && ARMAN_INPUT_SYSTEM
using System;
using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;
using Object = UnityEngine.Object;

namespace Arman.DevelopmentConsole.Tests
{
    public class TestOptions : DevelopmentOptionsDefinition
    {
        public static int Combo;
        public static int Renamed;
        public static int Unsupported;

        [ShortCut(KeyCode.LeftShift, KeyCode.G)]
        public static void RunCombo() => Combo++;

        [ShortCut(KeyCode.LeftControl, KeyCode.Alpha1)]
        public static void RunRenamed() => Renamed++;

        [ShortCut(KeyCode.Mouse0)]
        public static void RunUnsupported() => Unsupported++;
    }

    public class ShortCutTests
    {
        private readonly InputTestFixture _input = new();

        private GameObject? _console;

        [SetUp]
        public void SetUp()
        {
            _input.Setup();
            TestOptions.Combo = 0;
            TestOptions.Renamed = 0;
            TestOptions.Unsupported = 0;
        }

        [TearDown]
        public void TearDown()
        {
            if (_console != null)
                Object.DestroyImmediate(_console);
            _input.TearDown();
        }

        [UnityTest]
        public IEnumerator AShortcut_FiresOnceWhenItsLastKeyGoesDown()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            CreateConsole();

            _input.Press(keyboard.leftShiftKey);
            yield return Frames();
            Assert.That(TestOptions.Combo, Is.Zero);

            _input.Press(keyboard.gKey);
            yield return Frames();
            Assert.That(TestOptions.Combo, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator AKeyNamedDifferently_StillFires()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            CreateConsole();

            _input.Press(keyboard.leftCtrlKey);
            _input.Press(keyboard.digit1Key);
            yield return Frames();

            Assert.That(TestOptions.Renamed, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator AnUnsupportedKey_LogsOneErrorAndIsSkipped()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            CreateConsole();

            _input.Press(mouse.leftButton);
            _input.Press(keyboard.leftShiftKey);
            _input.Press(keyboard.gKey);
            yield return Frames();

            Assert.That(TestOptions.Unsupported, Is.Zero);
            Assert.That(TestOptions.Combo, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WithNoKeyboard_NothingIsLogged()
        {
            CreateConsole();

            yield return Frames();

            Assert.That(Keyboard.current, Is.Null);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ADestroyedPanel_StopsListeningForErrors()
        {
            var errors = 0;
            CreateConsole().OnErrorDetected.AddListener(() => errors++);

            Object.DestroyImmediate(_console);
            LogAssert.Expect(LogType.Error, "after the panel is gone");
            Debug.LogError("after the panel is gone");

            Assert.That(errors, Is.Zero);
        }

        [TestCase(KeyCode.A, Key.A)]
        [TestCase(KeyCode.F1, Key.F1)]
        [TestCase(KeyCode.Space, Key.Space)]
        [TestCase(KeyCode.Escape, Key.Escape)]
        [TestCase(KeyCode.LeftShift, Key.LeftShift)]
        [TestCase(KeyCode.UpArrow, Key.UpArrow)]
        [TestCase(KeyCode.Alpha0, Key.Digit0)]
        [TestCase(KeyCode.Alpha1, Key.Digit1)]
        [TestCase(KeyCode.Alpha9, Key.Digit9)]
        [TestCase(KeyCode.Keypad0, Key.Numpad0)]
        [TestCase(KeyCode.Keypad9, Key.Numpad9)]
        [TestCase(KeyCode.KeypadEnter, Key.NumpadEnter)]
        [TestCase(KeyCode.KeypadPlus, Key.NumpadPlus)]
        [TestCase(KeyCode.KeypadMinus, Key.NumpadMinus)]
        [TestCase(KeyCode.KeypadMultiply, Key.NumpadMultiply)]
        [TestCase(KeyCode.KeypadDivide, Key.NumpadDivide)]
        [TestCase(KeyCode.KeypadPeriod, Key.NumpadPeriod)]
        [TestCase(KeyCode.KeypadEquals, Key.NumpadEquals)]
        [TestCase(KeyCode.Return, Key.Enter)]
        [TestCase(KeyCode.BackQuote, Key.Backquote)]
        [TestCase(KeyCode.Numlock, Key.NumLock)]
        [TestCase(KeyCode.Print, Key.PrintScreen)]
        [TestCase(KeyCode.Menu, Key.ContextMenu)]
        [TestCase(KeyCode.LeftControl, Key.LeftCtrl)]
        [TestCase(KeyCode.RightControl, Key.RightCtrl)]
        [TestCase(KeyCode.AltGr, Key.RightAlt)]
        [TestCase(KeyCode.LeftCommand, Key.LeftMeta)]
        [TestCase(KeyCode.LeftWindows, Key.LeftMeta)]
        [TestCase(KeyCode.RightCommand, Key.RightMeta)]
        [TestCase(KeyCode.RightWindows, Key.RightMeta)]
        public void ToKey_MatchesEachKeyCode(KeyCode keyCode, Key expected)
        {
            Assert.That(ShortCutKeyboard.ToKey(keyCode), Is.EqualTo(expected));
        }

        [TestCase(KeyCode.None)]
        [TestCase(KeyCode.Exclaim)]
        [TestCase(KeyCode.Plus)]
        [TestCase(KeyCode.Mouse0)]
        [TestCase(KeyCode.JoystickButton0)]
        public void ToKey_HasNoKeyFor(KeyCode keyCode)
        {
            Assert.That(ShortCutKeyboard.ToKey(keyCode), Is.Null);
        }

        [Test]
        public void ToKey_NeverReturnsNone()
        {
            foreach (KeyCode keyCode in Enum.GetValues(typeof(KeyCode)))
            {
                var key = ShortCutKeyboard.ToKey(keyCode);
                if (key == null)
                    continue;
                Assert.That(key, Is.Not.EqualTo(Key.None), $"KeyCode.{keyCode}");
                Assert.That(Enum.IsDefined(typeof(Key), key), Is.True, $"KeyCode.{keyCode}");
            }
        }

        [Test]
        public void PollingAKey_AllocatesNothing()
        {
            InputSystem.AddDevice<Keyboard>();
            ShortCutKeyboard.IsPressed(KeyCode.G);

            Assert.That(
                () =>
                {
                    ShortCutKeyboard.WasPressedThisFrame(KeyCode.G);
                    ShortCutKeyboard.IsPressed(KeyCode.G);
                },
                Is.Not.AllocatingGCMemory()
            );
        }

        private DevelopmentConsolePanel CreateConsole()
        {
            LogAssert.Expect(LogType.Error, new Regex("RunUnsupported.*Mouse0"));

            _console = new GameObject("Console");
            _console.SetActive(false);
            var toolsPanel = new GameObject("ToolsPanel", typeof(Canvas));
            toolsPanel.transform.SetParent(_console.transform, false);
            var panel = _console.AddComponent<DevelopmentConsolePanel>();
            panel.ToolsPanel = toolsPanel.GetComponent<Canvas>();
            panel.OnErrorDetected = new UnityEvent();
            _console.SetActive(true);
            return panel;
        }

        private static IEnumerator Frames()
        {
            yield return null;
            yield return null;
            yield return null;
        }
    }
}
#endif
