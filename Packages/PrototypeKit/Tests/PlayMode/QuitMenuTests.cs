using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Arman.PrototypeKit.Tests.PlayMode
{
    public class QuitMenuTests
    {
        private Canvas _canvas = null!;
        private Action<string> _realCopy = null!;
        private string? _copied;
        private int _quits;
        private string _logPath = null!;

        [SetUp]
        public void SetUp()
        {
            _canvas = UiKit.CreateCanvas("QuitCanvas");
            _realCopy = AppHooks.CopyToClipboard;
            AppHooks.CopyToClipboard = s => _copied = s;
            _copied = null;
            _quits = 0;
            _logPath = Path.Combine(Path.GetTempPath(), "prototype-kit-quit-test-log.txt");
            File.Delete(_logPath);
            PlayLog.PathOverride = _logPath;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvas.gameObject);
            AppHooks.CopyToClipboard = _realCopy;
            PlayLog.PathOverride = null;
            File.Delete(_logPath);
            UiKit.Theme = null;
        }

        private QuitMenu Create(QuitMenuOptions? options = null) =>
            QuitMenu.Create(_canvas.transform, () => _quits++, options);

        private static Button ButtonNamed(QuitMenu menu, string name) =>
            menu.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

        private static string LabelOf(Button button) =>
            button.GetComponentInChildren<Text>(true).text;

        private static Rect WorldRect(Component c) => TestArt.WorldRect((RectTransform)c.transform);

        [Test]
        public void Opens_AsksFirst_KeepPlayingCloses_QuitCallsOnQuit()
        {
            var menu = Create();
            Assert.That(menu.IsOpen, Is.False, "the menu starts closed");
            Assert.That(menu.name, Is.EqualTo("QuitMenu"));

            menu.Show();
            Assert.That(menu.IsOpen, Is.True);
            var texts = menu.GetComponentsInChildren<Text>().Select(t => t.text).ToList();
            Assert.That(texts, Does.Contain("Leave the game?"));
            Assert.That(texts, Does.Contain("Keep playing"));
            Assert.That(texts, Does.Contain("Quit game"));
            Assert.That(_quits, Is.EqualTo(0), "opening the menu quit the game");

            ButtonNamed(menu, "KeepPlayingButton").onClick.Invoke();
            Assert.That(menu.IsOpen, Is.False);
            Assert.That(_quits, Is.EqualTo(0));

            menu.Show();
            ButtonNamed(menu, "QuitGameButton").onClick.Invoke();
            Assert.That(_quits, Is.EqualTo(1));
        }

        [Test]
        public void Toggle_OpensAndCloses()
        {
            var menu = Create();

            menu.Toggle();
            Assert.That(menu.IsOpen, Is.True);
            menu.Toggle();
            Assert.That(menu.IsOpen, Is.False);
        }

        [Test]
        public void Show_AfterANewSibling_IsStillOnTop()
        {
            var menu = Create();
            UiKit.Box(_canvas.transform, "AddedLater", Vector2.zero, Vector2.one, Color.white);

            menu.Show();

            Assert.That(
                menu.transform.GetSiblingIndex(),
                Is.EqualTo(_canvas.transform.childCount - 1)
            );
        }

        [Test]
        public void CopyPlayLog_PutsTheWholeLogOnTheClipboard_WithoutQuitting()
        {
            const string log =
                "--- session 2026-12-05 14:00:00 Game 0.1\n3.2 title_closed\n95.0 run_ended\n";
            File.WriteAllText(_logPath, log);
            var menu = Create();
            menu.Show();
            var copy = ButtonNamed(menu, "CopyLogButton");
            Assert.That(LabelOf(copy), Is.EqualTo("Copy play log"));

            copy.onClick.Invoke();

            Assert.That(_copied, Is.EqualTo(log));
            Assert.That(LabelOf(copy), Is.EqualTo("Copied - thank you!"));
            Assert.That(_quits, Is.EqualTo(0), "copying the log quit the game");
            Assert.That(menu.IsOpen, Is.True, "copying the log closed the menu");
        }

        [Test]
        public void CopyPlayLog_WithNoLog_SaysSo_AndResetsOnReopen()
        {
            var menu = Create();
            menu.Show();
            var copy = ButtonNamed(menu, "CopyLogButton");

            copy.onClick.Invoke();

            Assert.That(_copied, Is.Null, "an empty log reached the clipboard");
            Assert.That(LabelOf(copy), Is.EqualTo("Nothing logged yet"));
            menu.Hide();
            menu.Show();
            Assert.That(
                LabelOf(copy),
                Is.EqualTo("Copy play log"),
                "the button doesn't reset when the menu reopens"
            );
        }

        [Test]
        public void Subtitle_IsReadOnEveryShow()
        {
            var subtitle = "This run won't be saved.";
            var menu = Create(
                new QuitMenuOptions { Title = "Leave the forge?", Subtitle = () => subtitle }
            );

            menu.Show();
            var texts = menu.GetComponentsInChildren<Text>().Select(t => t.text).ToList();
            Assert.That(texts, Does.Contain("Leave the forge?"));
            Assert.That(texts, Does.Contain("This run won't be saved."));

            menu.Hide();
            subtitle = "Thanks for playing!";
            menu.Show();
            texts = menu.GetComponentsInChildren<Text>().Select(t => t.text).ToList();
            Assert.That(texts, Does.Contain("Thanks for playing!"));
            Assert.That(texts, Does.Not.Contain("This run won't be saved."));
        }

        [Test]
        public void TheButtons_DoNotOverlap()
        {
            var menu = Create();
            menu.Show();
            Canvas.ForceUpdateCanvases();
            var box = menu.GetComponentsInChildren<RectTransform>()
                .Single(t => t.name == "QuitBox");
            var buttons = box.GetComponentsInChildren<Button>();
            Assert.That(buttons.Length, Is.EqualTo(3));
            var boxRect = WorldRect(box);

            foreach (var b in buttons)
            {
                var r = WorldRect(b);
                Assert.That(
                    boxRect.Contains(r.min) && boxRect.Contains(r.max),
                    Is.True,
                    $"{b.name} leaves the box"
                );
                foreach (var o in buttons.Where(o => o != b))
                {
                    Assert.That(r.Overlaps(WorldRect(o)), Is.False, $"{b.name} overlaps {o.name}");
                }
            }
        }

        [Test]
        public void TheDimmer_BlocksClicks()
        {
            var menu = Create();
            var dimmer = menu.GetComponent<Image>();
            var rt = (RectTransform)menu.transform;

            Assert.That(dimmer.raycastTarget, Is.True);
            Assert.That(rt.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rt.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(rt.sizeDelta, Is.EqualTo(Vector2.zero));
            Assert.That(dimmer.color, Is.EqualTo(UiKit.Theme.OverlayColor));
        }

        // Draw order: canvases by sorting order, then graphics by depth inside their canvas.
        private static (int order, int depth) DrawKey(Graphic g) =>
            (g.canvas.sortingOrder, g.depth);

        private static bool DrawsAbove((int order, int depth) a, (int order, int depth) b) =>
            a.order > b.order || (a.order == b.order && a.depth > b.depth);

        [UnityTest]
        public IEnumerator ABannerShownAfterTheMenu_DrawsUnderIt()
        {
            var menu = Create();
            var banner = Banner.Create(_canvas.transform);
            menu.Show();

            banner.Show("Shown while the menu is open");
            yield return null; // depths are assigned when the canvases render
            Assert.That(banner.IsShowing && menu.IsOpen, Is.True);

            var lowestMenu = menu.GetComponentsInChildren<Graphic>()
                .Select(DrawKey)
                .OrderBy(k => k.order)
                .ThenBy(k => k.depth)
                .First();
            foreach (var graphic in banner.GetComponentsInChildren<Graphic>())
            {
                Assert.That(
                    DrawsAbove(DrawKey(graphic), lowestMenu),
                    Is.False,
                    graphic.name + " draws over the quit menu"
                );
            }
        }

        [UnityTest]
        public IEnumerator ACanvasWithAHigherSortingOrder_GetsNoClickThroughTheDimmer()
        {
            var events = new GameObject("Events", typeof(EventSystem));
            var top = UiKit.CreateCanvas("TopCanvas", 100);
            try
            {
                var target = UiKit.Box(
                    top.transform,
                    "Clickable",
                    Vector2.zero,
                    Vector2.zero,
                    Color.white
                );
                UiKit.Stretch(target.rectTransform);
                var menu = Create();
                menu.Show();
                yield return null; // the raycasters skip graphics that have not rendered yet

                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(
                    new PointerEventData(EventSystem.current)
                    {
                        position = new Vector2(Screen.width / 2f, Screen.height / 2f),
                    },
                    hits
                );

                Assert.That(hits, Is.Not.Empty);
                Assert.That(
                    hits[0].gameObject.transform.IsChildOf(menu.transform),
                    Is.True,
                    "the click reached " + hits[0].gameObject.name
                );
            }
            finally
            {
                Object.DestroyImmediate(top.gameObject);
                Object.DestroyImmediate(events);
            }
        }
    }
}
