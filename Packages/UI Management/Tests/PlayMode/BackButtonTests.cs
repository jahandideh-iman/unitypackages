#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER && ARMAN_INPUT_SYSTEM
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

        [SetUp]
        public void SetUp()
        {
            _input.Setup();
            _manager = CreateManager<UIManager>();
        }

        [TearDown]
        public void TearDown()
        {
            CleanUpScene();
            _input.TearDown();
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

        [UnityTest]
        public IEnumerator Back_InASubclassWithItsOwnOnEnable_StillWorks()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            _manager = CreateManager<ManagerWithOnEnable>();
            var main = SetMainWindow();
            yield return null;

            _input.Press(keyboard.escapeKey);
            yield return Frames();

            Assert.That(main.BackCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Back_WhenInputUpdatesLessOftenThanFrames_IsReadOnce()
        {
            // Stands in for input processed in FixedUpdate, whose timing a test cannot control.
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var main = SetMainWindow();
            yield return null;
            InputSystem.Update();

            _input.Press(keyboard.escapeKey);
            InputSystem.Update();
            yield return Frames();

            Assert.That(main.BackCount, Is.EqualTo(1));
        }

        private static IEnumerator Frames()
        {
            yield return null;
            yield return null;
            yield return null;
        }

        private static T CreateManager<T>()
            where T : UIManager
        {
            T manager = null!;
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
                    go.AddComponent<T>(preAwake: created =>
                            SetField(created, "PopupBackgroundPanel", backgroundPanel)
                        )
                        .Out(out manager);
                }
            );
            manager.Init();
            return manager;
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

        private class ManagerWithOnEnable : UIManager
        {
            private void OnEnable() { }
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
