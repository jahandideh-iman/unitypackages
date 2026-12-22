#if ARMAN_INPUT_SYSTEM
using System.Collections;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Arman.UIManagement.Tests.UnityComponentCreationExtensions;

namespace Arman.UIManagement.Tests
{
    public class BackButtonTests
    {
        private readonly InputTestFixture _input = new();

        private UIManager _manager = null!;
        private int _exceptions;

        [SetUp]
        public void SetUp()
        {
            _input.Setup();
            _exceptions = 0;
            Application.logMessageReceived += CountExceptions;

            CreateGameObject(
                "UIManager",
                go =>
                {
                    Panel backgroundPanel = null!;
                    go.Child(
                        "PopupBackgroundPanel",
                        child =>
                            child
                                .AddComponent<Panel>(preAwake: panel =>
                                    SetField(panel, "BackgroundImage", child.AddComponent<Image>())
                                )
                                .Out(out backgroundPanel)
                    );
                    go.AddComponent<UIManager>(preAwake: manager =>
                            SetField(manager, "PopupBackgroundPanel", backgroundPanel)
                        )
                        .Out(out _manager);
                }
            );
            _manager.Init();
        }

        // The runner can pass a test whose Update threw, so the exceptions are counted here.
        [TearDown]
        public void TearDown()
        {
            CleanUpScene();
            Application.logMessageReceived -= CountExceptions;
            _input.TearDown();
            Assert.That(_exceptions, Is.Zero, "exceptions logged during the test");
        }

        [UnityTest]
        public IEnumerator Back_GoesToTheMainWindowOncePerPress()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var main = SetMainWindow();

            _input.Press(keyboard.escapeKey);
            yield return Frames();
            Assert.That(main.BackCount, Is.EqualTo(1));

            _input.Release(keyboard.escapeKey);
            yield return Frames();
            _input.Press(keyboard.escapeKey);
            yield return Frames();
            Assert.That(main.BackCount, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator Back_WithPopupsOpen_GoesOnlyToTheTopOne()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var main = SetMainWindow();
            var below = _manager.OpenPopUp(CreatePopup("Below"));
            var top = _manager.OpenPopUp(CreatePopup("Top"));

            _input.Press(keyboard.escapeKey);
            yield return Frames();

            Assert.That(top.BackCount, Is.EqualTo(1));
            Assert.That(below.BackCount, Is.Zero);
            Assert.That(main.BackCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Back_DuringATransition_IsIgnored()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            SetMainWindow();
            var popup = CreatePopup("Popup");
            SetField(
                popup,
                "<InTransition>k__BackingField",
                popup.gameObject.AddComponent<EndlessTransition>()
            );
            _manager.OpenPopUp(popup);

            _input.Press(keyboard.escapeKey);
            yield return Frames();

            Assert.That(_manager.IsTransitioning(), Is.True);
            Assert.That(popup.BackCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Back_BeforeAMainWindowIsSet_DoesNothing()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();

            _input.Press(keyboard.escapeKey);
            yield return Frames();

            Assert.That(keyboard.escapeKey.isPressed, Is.True);
        }

        [UnityTest]
        public IEnumerator Back_OnAKeyboardThatAppearsWithTheKey_IsNotLost()
        {
            var main = SetMainWindow();
            yield return null;

            var keyboard = InputSystem.AddDevice<Keyboard>();
            _input.Press(keyboard.escapeKey);
            yield return Frames();

            Assert.That(main.BackCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Back_AfterTheManagerIsDisabledAndEnabled_StillWorks()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var main = SetMainWindow();
            _manager.enabled = false;
            yield return null;
            _manager.enabled = true;

            _input.Press(keyboard.escapeKey);
            yield return Frames();

            Assert.That(main.BackCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator WithNoKeyboard_NothingIsLogged()
        {
            SetMainWindow();

            yield return Frames();

            Assert.That(Keyboard.current, Is.Null);
        }

        private static IEnumerator Frames()
        {
            yield return null;
            yield return null;
            yield return null;
        }

        private void CountExceptions(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception)
                _exceptions++;
        }

        private BackCountingWindow SetMainWindow()
        {
            var main = CreateGameObject("Main").AddComponent<BackCountingWindow>();
            _manager.SetMainWindow(main);
            return main;
        }

        private static BackCountingPopup CreatePopup(string name)
        {
            return CreateGameObject(name).AddComponent<BackCountingPopup>();
        }

        private static void SetField(object target, string name, object value)
        {
            const BindingFlags flags =
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            FieldInfo? field = null;
            for (var type = target.GetType(); field == null && type != null; type = type.BaseType)
                field = type.GetField(name, flags);
            Assert.That(field, Is.Not.Null, $"{target.GetType().Name} has no field '{name}'");
            field!.SetValue(target, value);
        }

        private class BackCountingWindow : Window
        {
            public int BackCount { get; private set; }

            public override void OnBackButtonPressed()
            {
                BackCount++;
            }
        }

        private class BackCountingPopup : PopupWindow
        {
            public int BackCount { get; private set; }

            public override void OnBackButtonPressed()
            {
                BackCount++;
            }
        }

        private class EndlessTransition : Transition
        {
            public override UniTask Play(CancellationToken cancellationToken)
            {
                return UniTask.Never(cancellationToken);
            }
        }
    }
}
#endif
