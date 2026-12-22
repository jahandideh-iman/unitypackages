using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Arman.PrototypeKit.Tests.PlayMode
{
    public class JuiceTests
    {
        private Canvas _canvas = null!;
        private RectTransform _layer = null!;

        [SetUp]
        public void SetUp()
        {
            _canvas = UiKit.CreateCanvas("JuiceCanvas");
            _layer = UiKit.Rect(
                _canvas.transform,
                "Layer",
                Vector2.zero,
                UiKit.ReferenceResolution
            );
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvas.gameObject);
            UiKit.Theme = null;
        }

        [UnityTest]
        public IEnumerator Punch_EndsAtScaleOne()
        {
            var target = UiKit.Rect(_layer, "Card", Vector2.zero, new Vector2(100, 100));
            var punch = Juice.Punch(target, 1.4f, 0.1f);

            Assert.That(punch.MoveNext(), Is.True);
            Assert.That(target.localScale.x, Is.GreaterThan(1.3f), "the punch starts big");
            yield return punch;

            Assert.That(target.localScale, Is.EqualTo(Vector3.one));
        }

        [UnityTest]
        public IEnumerator Shake_MovesThenRestoresThePosition()
        {
            var target = UiKit.Rect(_layer, "Case", new Vector2(30, -40), new Vector2(100, 100));
            var shake = Juice.Shake(target, 9, 0.1f);

            Assert.That(shake.MoveNext(), Is.True);
            Assert.That(
                target.anchoredPosition,
                Is.Not.EqualTo(new Vector2(30, -40)),
                "the shake did not move it"
            );
            Assert.That(
                Vector2.Distance(target.anchoredPosition, new Vector2(30, -40)),
                Is.LessThanOrEqualTo(9.01f)
            );
            yield return shake;

            Assert.That(target.anchoredPosition, Is.EqualTo(new Vector2(30, -40)));
        }

        [UnityTest]
        public IEnumerator CountUp_EndsOnTheTarget_AndReportsChanges()
        {
            var label = UiKit.Label(_layer, "", 30, Vector2.zero, new Vector2(300, 50));
            var changes = new List<(float Progress, float Time)>();

            yield return Juice.CountUp(
                label,
                "Gold ",
                0,
                112,
                0.5f,
                k => changes.Add((k, Time.time))
            );

            Assert.That(label.text, Is.EqualTo("Gold 112"));
            Assert.That(changes, Is.Not.Empty, "no change was reported");
            Assert.That(changes.All(c => c.Progress >= 0 && c.Progress <= 1), Is.True);
            for (var i = 1; i < changes.Count; i++)
            {
                Assert.That(
                    changes[i].Time - changes[i - 1].Time,
                    Is.GreaterThanOrEqualTo(0.049f),
                    "reported too often"
                );
                Assert.That(changes[i].Progress, Is.GreaterThan(changes[i - 1].Progress));
            }
        }

        [UnityTest]
        public IEnumerator Arc_EndsAtTheTarget_AndRisesInTheMiddle()
        {
            var coin = UiKit.Rect(_layer, "Coin", Vector2.zero, new Vector2(20, 20));
            var from = new Vector2(-300, -100);
            var to = new Vector2(300, 0);
            var highest = float.MinValue;
            var arc = Juice.Arc(coin, from, to, 260, 0.3f);

            while (arc.MoveNext())
            {
                highest = Mathf.Max(highest, coin.anchoredPosition.y);
                yield return arc.Current;
            }

            Assert.That(coin.anchoredPosition, Is.EqualTo(to));
            Assert.That(
                highest,
                Is.GreaterThan((from.y + to.y) / 2 + 260 * 0.4f).And.GreaterThan(to.y),
                "the arc did not rise"
            );
        }

        [UnityTest]
        public IEnumerator Pop_RisesFadesAndReturnsToThePool()
        {
            var pops = PopText.Create(_layer);
            pops.Seconds = 0.3f;
            Assert.That(pops.Seconds, Is.EqualTo(0.3f));
            Assert.That(pops.Rise, Is.EqualTo(70));

            var label = pops.Pop(new Vector2(100, 0), "+5", Color.yellow);
            Assert.That(label.text, Is.EqualTo("+5"));
            Assert.That(label.raycastTarget, Is.False);
            Assert.That(pops.ActiveCount, Is.EqualTo(1));
            var highest = float.MinValue;
            var faintest = 1f;
            for (
                var end = Time.realtimeSinceStartup + 2;
                Time.realtimeSinceStartup < end && pops.ActiveCount > 0;

            )
            {
                yield return null;
                highest = Mathf.Max(highest, label.rectTransform.anchoredPosition.y);
                if (label.gameObject.activeSelf)
                {
                    faintest = Mathf.Min(faintest, label.color.a);
                }
            }

            Assert.That(pops.ActiveCount, Is.EqualTo(0), "the pop never went back to the pool");
            Assert.That(label.gameObject.activeSelf, Is.False);
            Assert.That(highest, Is.GreaterThan(30), "the pop did not rise");
            Assert.That(faintest, Is.LessThan(0.9f), "the pop did not fade");
            var children = pops.transform.childCount;

            var again = pops.Pop(Vector2.zero, "-3", Color.grey);

            Assert.That(again, Is.SameAs(label), "the second pop made a new label");
            Assert.That(pops.transform.childCount, Is.EqualTo(children));
            Assert.That(again.color.a, Is.EqualTo(1).Within(0.01f));
        }
    }
}
