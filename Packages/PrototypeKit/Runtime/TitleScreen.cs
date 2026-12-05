using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Arman.PrototypeKit
{
    /// <summary>What a <see cref="TitleScreen"/> shows and does.</summary>
    public class TitleScreenOptions
    {
        public string Title { get; set; } = "";
        public string Tagline { get; set; } = "";
        public string StartLabel { get; set; } = "Start";
        public string QuitLabel { get; set; } = "Quit";

        /// <summary>Called after Start closes the title.</summary>
        public Action? OnStart { get; set; }

        /// <summary>Called by Quit; when null, Quit calls <see cref="AppHooks.Quit"/>.</summary>
        public Action? OnQuit { get; set; }

        /// <summary>Frame 0 is the resting portrait; with two or more, the others flicker now and then.</summary>
        public Sprite[]? PortraitFrames { get; set; }

        public Vector2 PortraitSize { get; set; } = new Vector2(304, 304);
        public Color Background { get; set; } = new Color(0.07f, 0.04f, 0.03f, 0.97f);
    }

    /// <summary>
    /// The launch screen: an optional portrait, the title in the accent colour, a tagline, and Start and
    /// Quit, over a backdrop that blocks clicks behind it.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        private Sprite[] _frames = Array.Empty<Sprite>();

        /// <summary>The portrait, or null when there are no frames.</summary>
        public Image? Portrait { get; private set; }

        public bool IsShowing => gameObject.activeSelf;

        public static TitleScreen Create(Transform parent, TitleScreenOptions options)
        {
            var theme = UiKit.Theme;
            var backdrop = UiKit.Box(
                parent,
                "TitleScreen",
                Vector2.zero,
                Vector2.zero,
                options.Background
            );
            UiKit.Stretch(backdrop.rectTransform);
            var title = backdrop.gameObject.AddComponent<TitleScreen>();
            var root = backdrop.transform;

            if (options.PortraitFrames is { Length: > 0 } frames)
            {
                title._frames = frames;
                var portrait = UiKit.Box(
                    root,
                    "Portrait",
                    new Vector2(0, 200),
                    options.PortraitSize,
                    Color.white
                );
                portrait.sprite = frames[0];
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
                title.Portrait = portrait;
            }

            var name = UiKit.Label(
                root,
                options.Title,
                120,
                new Vector2(0, -40),
                new Vector2(1400, 130)
            );
            name.name = "TitleLabel";
            name.color = theme.AccentColor;
            UiKit.Label(root, options.Tagline, 44, new Vector2(0, -130), new Vector2(1600, 60));

            var start = UiKit.Button(
                root,
                "StartButton",
                new Vector2(-200, -280),
                new Vector2(340, 100),
                theme.ButtonColor,
                () =>
                {
                    title.Hide();
                    options.OnStart?.Invoke();
                }
            );
            UiKit.Label(
                start.transform,
                options.StartLabel,
                40,
                Vector2.zero,
                new Vector2(340, 100)
            );
            var quit = UiKit.Button(
                root,
                "QuitButton",
                new Vector2(200, -280),
                new Vector2(340, 100),
                theme.DangerTint,
                () => (options.OnQuit ?? AppHooks.Quit)()
            );
            UiKit.Label(quit.transform, options.QuitLabel, 40, Vector2.zero, new Vector2(340, 100));

            backdrop.gameObject.SetActive(false);
            return title;
        }

        /// <summary>Opens the title over every sibling and starts the portrait's flicker.</summary>
        public void Show()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            StopAllCoroutines();
            if (Portrait != null && _frames.Length > 1)
            {
                StartCoroutine(Flicker(Portrait));
            }
        }

        public void Hide()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        /// <summary>Mostly still; every second or two the other frames flash for a few steps.</summary>
        private IEnumerator Flicker(Image portrait)
        {
            while (true)
            {
                portrait.sprite = _frames[0];
                yield return new WaitForSeconds(Random.Range(0.8f, 2.2f));
                for (var i = 0; i < 3; i++)
                {
                    portrait.sprite = _frames[1 + i % (_frames.Length - 1)];
                    yield return new WaitForSeconds(0.07f);
                }
            }
        }
    }
}
