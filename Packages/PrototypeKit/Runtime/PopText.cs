using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// Floating "+5" / "-3" labels that pop, rise, fade and go back to a pool. One per layer; it lives in a
    /// stretched child of the layer so pops draw over the layer's other children.
    /// </summary>
    public class PopText : MonoBehaviour
    {
        private readonly Dictionary<Text, Coroutine> _running = new Dictionary<Text, Coroutine>();
        private ObjectPool<Text> _pool = null!;
        private int _fontSize;

        /// <summary>How long a pop lasts.</summary>
        public float Seconds { get; set; } = 0.7f;

        /// <summary>How far a pop rises, in canvas units.</summary>
        public float Rise { get; set; } = 70;

        public int ActiveCount => _pool.CountActive;

        public static PopText Create(RectTransform layer, int fontSize = 40)
        {
            var host = UiKit.Rect(layer, "PopText", Vector2.zero, Vector2.zero);
            UiKit.Stretch(host);
            var pops = host.gameObject.AddComponent<PopText>();
            pops._fontSize = fontSize;
            pops._pool = new ObjectPool<Text>(
                pops.CreateLabel,
                label =>
                {
                    label.transform.SetAsLastSibling();
                    label.gameObject.SetActive(true);
                },
                label => label.gameObject.SetActive(false),
                label => Destroy(label.gameObject)
            );
            return pops;
        }

        /// <summary>Pops <paramref name="text"/> at <paramref name="at"/>, a point in the layer's space.</summary>
        public Text Pop(Vector2 at, string text, Color color)
        {
            var label = _pool.Get();
            label.text = text;
            label.color = color;
            label.rectTransform.anchoredPosition = at;
            label.rectTransform.localScale = Vector3.one * 0.6f;
            _running[label] = StartCoroutine(Run(label, at, color));
            return label;
        }

        private Text CreateLabel()
        {
            var label = UiKit.Label(transform, "", _fontSize, Vector2.zero, new Vector2(320, 56));
            label.name = "Pop";
            return label;
        }

        private IEnumerator Run(Text label, Vector2 at, Color color)
        {
            var rt = label.rectTransform;
            for (var t = 0f; t < Seconds; t += Time.deltaTime)
            {
                var k = t / Seconds;
                rt.anchoredPosition = at + new Vector2(0, Rise * (1 - (1 - k) * (1 - k)));
                rt.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.6f, 1.15f, k / 0.15f) : 1f);
                label.color = new Color(
                    color.r,
                    color.g,
                    color.b,
                    color.a * (k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f)
                );
                yield return null;
            }

            _running.Remove(label);
            _pool.Release(label);
        }

        private void OnDisable()
        {
            // Coroutines die with the host; hand their labels back so none is left hanging mid-air.
            foreach (var label in _running.Keys)
            {
                _pool.Release(label);
            }

            _running.Clear();
        }
    }
}
