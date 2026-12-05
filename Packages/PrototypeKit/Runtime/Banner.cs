using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// A panel that drops in from above the top of the screen with a small overshoot, holds, and lifts
    /// away, such as "Level 3 of 4". It grows to fit its text and never takes input.
    /// </summary>
    public class Banner : MonoBehaviour
    {
        private const float MinHeight = 110;
        private Text _text = null!;
        private float _width;

        /// <summary>Seconds to drop in, and again to lift away.</summary>
        public float DropSeconds { get; set; } = 0.35f;

        /// <summary>Seconds it rests on screen.</summary>
        public float HoldSeconds { get; set; } = 1.7f;

        /// <summary>Where its centre rests, below the top edge of its parent.</summary>
        public float ShownY { get; set; } = -200;

        public bool IsShowing => gameObject.activeSelf;

        private float HiddenY => ((RectTransform)transform).sizeDelta.y / 2 + 10;

        public static Banner Create(Transform parent, float width = 1000, int fontSize = 56)
        {
            var top = new Vector2(0.5f, 1);
            var panel = UiKit.Panel(
                parent,
                "Banner",
                Vector2.zero,
                new Vector2(width, MinHeight),
                top
            );
            var banner = panel.gameObject.AddComponent<Banner>();
            banner._width = width;
            banner._text = UiKit.Label(
                panel.transform,
                "",
                fontSize,
                Vector2.zero,
                new Vector2(width - 40, 100)
            );
            banner._text.supportRichText = true;
            banner._text.horizontalOverflow = HorizontalWrapMode.Wrap;
            // The panel is sized to the text, so never clip it: some fonts drop a last line that only just fits.
            banner._text.verticalOverflow = VerticalWrapMode.Overflow;
            foreach (var graphic in panel.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
            }

            panel.rectTransform.anchoredPosition = new Vector2(0, banner.HiddenY);
            panel.gameObject.SetActive(false);
            return banner;
        }

        /// <summary>Shows <paramref name="richText"/>, restarting if it is already showing.</summary>
        public void Show(string richText, AudioClip? landSound = null)
        {
            _text.text = richText;
            var height = Mathf.Max(MinHeight, Mathf.Ceil(_text.preferredHeight) + 10);
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(_width, height);
            _text.rectTransform.sizeDelta = new Vector2(_width - 40, height - 10);
            rt.anchoredPosition = new Vector2(0, HiddenY);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(Play(landSound));
        }

        private IEnumerator Play(AudioClip? landSound)
        {
            var rt = (RectTransform)transform;
            var hidden = new Vector2(0, HiddenY);
            var shown = new Vector2(0, ShownY);
            for (var t = 0f; t < DropSeconds; t += Time.deltaTime)
            {
                var k = 1 - (1 - t / DropSeconds) * (1 - t / DropSeconds);
                rt.anchoredPosition = Vector2.LerpUnclamped(
                    hidden,
                    shown,
                    k + 0.12f * Mathf.Sin(k * Mathf.PI)
                );
                yield return null;
            }

            rt.anchoredPosition = shown;
            if (landSound != null)
            {
                SoundPlayer.Play(landSound);
            }

            yield return new WaitForSeconds(HoldSeconds);
            for (var t = 0f; t < DropSeconds; t += Time.deltaTime)
            {
                rt.anchoredPosition = Vector2.Lerp(
                    shown,
                    hidden,
                    t / DropSeconds * (t / DropSeconds)
                );
                yield return null;
            }

            rt.anchoredPosition = hidden;
            gameObject.SetActive(false);
        }
    }
}
