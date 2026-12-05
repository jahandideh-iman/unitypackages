using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Arman.PrototypeKit.Tests.PlayMode
{
    public class BannerTests
    {
        private Canvas _canvas = null!;
        private readonly List<AudioClip?> _played = new List<AudioClip?>();

        [SetUp]
        public void SetUp()
        {
            _canvas = UiKit.CreateCanvas("BannerCanvas");
            _played.Clear();
            SoundPlayer.Played += Record;
        }

        [TearDown]
        public void TearDown()
        {
            SoundPlayer.Played -= Record;
            Time.timeScale = 1;
            Object.DestroyImmediate(_canvas.gameObject);
            UiKit.Theme = null;
        }

        private void Record(AudioClip? clip, float pitch, float volume) => _played.Add(clip);

        private static IEnumerator WaitUntilHidden(Banner banner, float realSeconds)
        {
            for (
                var end = Time.realtimeSinceStartup + realSeconds;
                Time.realtimeSinceStartup < end && banner.IsShowing;

            )
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Show_DropsIn_Holds_AndLiftsAway()
        {
            var banner = Banner.Create(_canvas.transform);
            var rt = (RectTransform)banner.transform;
            Assert.That(banner.IsShowing, Is.False);
            Assert.That(rt.anchorMin, Is.EqualTo(new Vector2(0.5f, 1)));
            Assert.That(rt.anchorMax, Is.EqualTo(new Vector2(0.5f, 1)));
            Time.timeScale = 4;

            banner.Show("Level 1 of 4");
            Assert.That(banner.IsShowing, Is.True);
            Assert.That(
                rt.anchoredPosition.y - rt.sizeDelta.y / 2,
                Is.GreaterThan(0),
                "it starts above the screen"
            );
            // 0.35 s drop, then 1.7 s hold: at about 1 s of game time it is resting in place.
            for (var end = Time.realtimeSinceStartup + 0.25f; Time.realtimeSinceStartup < end; )
            {
                yield return null;
            }

            Assert.That(rt.anchoredPosition.y, Is.EqualTo(banner.ShownY).Within(0.01f));
            yield return WaitUntilHidden(banner, 3);
            Assert.That(banner.IsShowing, Is.False, "the banner never lifted away");
            Assert.That(banner.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void Show_GrowsToFitTwoLines()
        {
            var banner = Banner.Create(_canvas.transform);
            var rt = (RectTransform)banner.transform;
            var text = banner.GetComponentInChildren<Text>();

            banner.Show("Level 1 of 4");
            var oneLine = rt.sizeDelta.y;
            banner.Show("Level 2 of 4\n<size=40>Something new appears</size>");
            var twoLines = rt.sizeDelta.y;

            Assert.That(oneLine, Is.GreaterThanOrEqualTo(110));
            Assert.That(rt.sizeDelta.x, Is.EqualTo(1000));
            Assert.That(twoLines, Is.GreaterThan(oneLine));
            Assert.That(
                text.preferredHeight,
                Is.LessThanOrEqualTo(text.rectTransform.rect.height + 0.5f)
            );
        }

        // Some pixel fonts drop a last line that only just fits its rect (the tooltip pads for it);
        // the banner's panel is already sized to its text, so the text is never clipped at all.
        [Test]
        public void Text_IsNeverClippedVertically()
        {
            var banner = Banner.Create(_canvas.transform);
            var text = banner.GetComponentInChildren<Text>();

            Assert.That(text.verticalOverflow, Is.EqualTo(VerticalWrapMode.Overflow));
        }

        [UnityTest]
        public IEnumerator Show_NeverDropsALine_AtAnyUiScale()
        {
            var banner = Banner.Create(_canvas.transform);
            var text = banner.GetComponentInChildren<Text>();
            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            var texts = new[]
            {
                "Level 2\n<size=40>Something new appears</size>",
                "Level 3\n<size=40>Two lines here</size>\n<size=40>and a third one</size>",
                "A long single heading that has to wrap across more than one line of the banner",
            };
            foreach (
                var uiScale in new[] { 0.3333f, 0.4f, 0.5f, 0.5625f, 0.667f, 0.75f, 1f, 1.333f, 2f }
            )
            {
                scaler.scaleFactor = uiScale;
                yield return null;
                foreach (var s in texts)
                {
                    banner.Show(s);
                    Canvas.ForceUpdateCanvases();
                    var full = new TextGenerator();
                    full.Populate(
                        text.text,
                        text.GetGenerationSettings(
                            new Vector2(text.rectTransform.rect.width, 10000)
                        )
                    );
                    Assert.That(
                        text.cachedTextGenerator.characterCountVisible,
                        Is.EqualTo(full.characterCountVisible),
                        $"'{s}' at UI scale {uiScale}: a line is dropped"
                    );
                }
            }
        }

        [Test]
        public void NeverTakesInput()
        {
            var banner = Banner.Create(_canvas.transform);
            banner.Show("Level 1 of 4");

            foreach (var graphic in banner.GetComponentsInChildren<Graphic>(true))
            {
                Assert.That(graphic.raycastTarget, Is.False, graphic.name + " takes clicks");
            }
        }

        [UnityTest]
        public IEnumerator ShowTwice_Restarts_AndEndsHidden()
        {
            var banner = Banner.Create(_canvas.transform);
            var rt = (RectTransform)banner.transform;
            Time.timeScale = 4;
            banner.Show("first");
            for (var end = Time.realtimeSinceStartup + 0.25f; Time.realtimeSinceStartup < end; )
            {
                yield return null;
            }

            banner.Show("second");

            Assert.That(
                rt.anchoredPosition.y,
                Is.GreaterThan(banner.ShownY + 1),
                "the second show did not restart the drop"
            );
            Assert.That(banner.GetComponentInChildren<Text>().text, Is.EqualTo("second"));
            yield return WaitUntilHidden(banner, 3);
            Assert.That(banner.IsShowing, Is.False);
        }

        [UnityTest]
        public IEnumerator Landing_PlaysTheSound()
        {
            var clip = AudioClip.Create("land", 441, 1, 44100, false);
            var banner = Banner.Create(_canvas.transform);
            Time.timeScale = 4;

            banner.Show("Level 1 of 4", clip);
            Assert.That(_played, Is.Empty, "the sound played before the banner landed");
            for (var end = Time.realtimeSinceStartup + 0.25f; Time.realtimeSinceStartup < end; )
            {
                yield return null;
            }

            Assert.That(_played, Is.EqualTo(new[] { clip }));
            Object.Destroy(clip);
        }
    }
}
