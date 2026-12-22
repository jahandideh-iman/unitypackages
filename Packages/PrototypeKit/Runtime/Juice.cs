using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// Small coroutines that make a change feel physical. Run them with <c>StartCoroutine</c>; each ends
    /// in its exact rest state. They run on scaled time.
    /// </summary>
    public static class Juice
    {
        /// <summary>Jumps <paramref name="target"/> to <paramref name="scale"/> and eases it back to 1.</summary>
        public static IEnumerator Punch(Transform target, float scale = 1.4f, float seconds = 0.25f)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var k = t / seconds;
                target.localScale = Vector3.one * Mathf.Lerp(scale, 1f, 1 - (1 - k) * (1 - k));
                yield return null;
            }

            target.localScale = Vector3.one;
        }

        /// <summary>
        /// Jolts <paramref name="target"/> around where it is now, fading out, then puts it back. Stop a
        /// running shake before starting another, or the second one takes the jolted spot as home.
        /// </summary>
        public static IEnumerator Shake(
            RectTransform target,
            float pixels = 9,
            float seconds = 0.25f
        )
        {
            var rest = target.anchoredPosition;
            try
            {
                for (var t = 0f; t < seconds; t += Time.deltaTime)
                {
                    var strength = pixels * (1 - t / seconds);
                    target.anchoredPosition = rest + Random.insideUnitCircle.normalized * strength;
                    yield return null;
                }
            }
            finally
            {
                target.anchoredPosition = rest;
            }
        }

        /// <summary>
        /// Ticks <paramref name="label"/> from <paramref name="from"/> to <paramref name="to"/>, easing out.
        /// <paramref name="onChange"/> gets the progress (0–1) when the shown number changes, at most
        /// every 0.05 s, which suits a tick sound.
        /// </summary>
        public static IEnumerator CountUp(
            Text label,
            string prefix,
            int from,
            int to,
            float seconds,
            Action<float>? onChange = null
        )
        {
            var shown = from;
            var lastChange = float.NegativeInfinity;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var k = t / seconds;
                var value = Mathf.RoundToInt(Mathf.Lerp(from, to, 1 - (1 - k) * (1 - k)));
                if (onChange != null && value != shown && t - lastChange >= 0.05f)
                {
                    onChange(k);
                    lastChange = t;
                }

                shown = value;
                label.text = prefix + value;
                yield return null;
            }

            label.text = prefix + to;
        }

        /// <summary>Flies <paramref name="target"/> on a curve that peaks about <paramref name="lift"/>/2 above the midpoint.</summary>
        public static IEnumerator Arc(
            RectTransform target,
            Vector2 from,
            Vector2 to,
            float lift,
            float seconds
        )
        {
            var control = (from + to) / 2 + new Vector2(0, lift);
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var k = t / seconds;
                target.anchoredPosition =
                    (1 - k) * (1 - k) * from + 2 * (1 - k) * k * control + k * k * to;
                yield return null;
            }

            target.anchoredPosition = to;
        }
    }
}
