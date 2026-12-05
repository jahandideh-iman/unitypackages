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

            banner.Show("Day 1 of 4");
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

            banner.Show("Day 1 of 4");
            var oneLine = rt.sizeDelta.y;
            banner.Show("Day 2 of 4\n<size=40>New curse in town</size>");
            var twoLines = rt.sizeDelta.y;

            Assert.That(oneLine, Is.GreaterThanOrEqualTo(110));
            Assert.That(rt.sizeDelta.x, Is.EqualTo(1000));
            Assert.That(twoLines, Is.GreaterThan(oneLine));
            Assert.That(
                text.preferredHeight,
                Is.LessThanOrEqualTo(text.rectTransform.rect.height + 0.5f)
            );
        }

        [Test]
        public void NeverTakesInput()
        {
            var banner = Banner.Create(_canvas.transform);
            banner.Show("Day 1 of 4");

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

            banner.Show("Day 1 of 4", clip);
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
