using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Arman.PrototypeKit.Tests.PlayMode
{
    public class TitleScreenTests
    {
        private Canvas _canvas = null!;
        private Action _realQuit = null!;
        private int _hookQuits;

        [SetUp]
        public void SetUp()
        {
            _canvas = UiKit.CreateCanvas("TitleCanvas");
            _realQuit = AppHooks.Quit;
            _hookQuits = 0;
            AppHooks.Quit = () => _hookQuits++;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1;
            Object.DestroyImmediate(_canvas.gameObject);
            AppHooks.Quit = _realQuit;
            UiKit.Theme = null;
        }

        private static Button ButtonNamed(Component root, string name) =>
            root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

        private static Sprite[] Frames(int count) =>
            Enumerable.Range(0, count).Select(_ => TestArt.SlicedSprite(8, 0)).ToArray();

        [Test]
        public void Show_DrawsOverEverything_AndBlocksClicks()
        {
            var title = TitleScreen.Create(
                _canvas.transform,
                new TitleScreenOptions { Title = "Test Game" }
            );
            Assert.That(title.IsShowing, Is.False, "the title starts hidden");
            UiKit.Box(_canvas.transform, "AddedLater", Vector2.zero, Vector2.one, Color.white);

            title.Show();

            Assert.That(title.IsShowing, Is.True);
            Assert.That(title.name, Is.EqualTo("TitleScreen"));
            Assert.That(
                title.transform.GetSiblingIndex(),
                Is.EqualTo(_canvas.transform.childCount - 1)
            );
            var backdrop = title.GetComponent<Image>();
            var rt = (RectTransform)title.transform;
            Assert.That(backdrop.raycastTarget, Is.True);
            Assert.That(rt.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rt.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(backdrop.color, Is.EqualTo(new Color(0.07f, 0.04f, 0.03f, 0.97f)));
        }

        [Test]
        public void StartAndQuit_CallTheirActions()
        {
            var starts = 0;
            var quits = 0;
            var title = TitleScreen.Create(
                _canvas.transform,
                new TitleScreenOptions
                {
                    Title = "Test Game",
                    StartLabel = "Light the forge",
                    OnStart = () => starts++,
                    OnQuit = () => quits++,
                }
            );
            title.Show();
            var start = ButtonNamed(title, "StartButton");
            Assert.That(start.GetComponentInChildren<Text>().text, Is.EqualTo("Light the forge"));

            ButtonNamed(title, "QuitButton").onClick.Invoke();
            Assert.That(quits, Is.EqualTo(1));
            Assert.That(title.IsShowing, Is.True, "quit closed the title");

            start.onClick.Invoke();
            Assert.That(starts, Is.EqualTo(1));
            Assert.That(title.IsShowing, Is.False, "start leaves the title up");
            Assert.That(_hookQuits, Is.EqualTo(0));
        }

        [Test]
        public void WithNoQuitAction_QuitGoesThroughAppHooks()
        {
            var title = TitleScreen.Create(
                _canvas.transform,
                new TitleScreenOptions { Title = "Test Game" }
            );
            title.Show();

            ButtonNamed(title, "QuitButton").onClick.Invoke();

            Assert.That(_hookQuits, Is.EqualTo(1));
        }

        [Test]
        public void Title_UsesTheAccentColour()
        {
            var theme = ScriptableObject.CreateInstance<UiTheme>();
            theme.AccentColor = Color.cyan;
            UiKit.Theme = theme;

            var title = TitleScreen.Create(
                _canvas.transform,
                new TitleScreenOptions
                {
                    Title = "Test Game",
                    Tagline = "Runes trigger their neighbours.",
                }
            );

            var label = title
                .GetComponentsInChildren<Text>(true)
                .Single(t => t.name == "TitleLabel");
            Assert.That(label.text, Is.EqualTo("Test Game"));
            Assert.That(label.color, Is.EqualTo(Color.cyan));
            Assert.That(
                title.GetComponentsInChildren<Text>(true).Select(t => t.text),
                Does.Contain("Runes trigger their neighbours.")
            );
            Object.DestroyImmediate(theme);
        }

        [UnityTest]
        public IEnumerator WithFrames_ThePortraitFlickers_AndHideStopsIt()
        {
            var frames = Frames(3);
            var title = TitleScreen.Create(
                _canvas.transform,
                new TitleScreenOptions { Title = "Test Game", PortraitFrames = frames }
            );
            var portrait = title.Portrait!;
            Assert.That(portrait, Is.Not.Null);
            Assert.That(portrait.name, Is.EqualTo("Portrait"));
            Assert.That(portrait.raycastTarget, Is.False);
            Time.timeScale = 10;

            title.Show();
            Assert.That(portrait.sprite, Is.SameAs(frames[0]));
            var flickered = false;
            for (
                var end = Time.realtimeSinceStartup + 5;
                Time.realtimeSinceStartup < end && !flickered;

            )
            {
                yield return null;
                flickered = portrait.sprite != frames[0];
            }

            Assert.That(flickered, Is.True, "the portrait never left frame 0");
            title.Hide();
            var stopped = portrait.sprite;
            for (var end = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < end; )
            {
                yield return null;
                Assert.That(
                    portrait.sprite,
                    Is.SameAs(stopped),
                    "the portrait kept changing after Hide"
                );
            }
        }

        [Test]
        public void WithNoFrames_HasNoPortrait()
        {
            var title = TitleScreen.Create(
                _canvas.transform,
                new TitleScreenOptions { Title = "Test Game" }
            );

            Assert.That(title.Portrait, Is.Null);
            Assert.That(
                title.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Portrait"),
                Is.False
            );
        }
    }
}
