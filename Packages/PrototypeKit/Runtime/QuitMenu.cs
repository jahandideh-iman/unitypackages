using System;
using UnityEngine;
using UnityEngine.UI;

namespace Arman.PrototypeKit
{
    /// <summary>The texts of a <see cref="QuitMenu"/>.</summary>
    public class QuitMenuOptions
    {
        public string Title { get; set; } = "Leave the game?";

        /// <summary>Read on every <see cref="QuitMenu.Show"/>, so it can say whether the run is over.</summary>
        public Func<string>? Subtitle { get; set; }

        public string KeepPlaying { get; set; } = "Keep playing";
        public string QuitLabel { get; set; } = "Quit game";
        public string CopyLog { get; set; } = "Copy play log";
        public string Copied { get; set; } = "Copied - thank you!";
        public string NothingLogged { get; set; } = "Nothing logged yet";
    }

    /// <summary>
    /// "Leave the game?" over a dimmer that blocks clicks behind it. Also where unwatched testers copy
    /// their play log to send it. Copying never quits.
    /// </summary>
    public class QuitMenu : MonoBehaviour
    {
        private QuitMenuOptions _options = null!;
        private Text _subtitle = null!;
        private Text _copyLabel = null!;

        /// <summary>
        /// The menu's own canvas sorts here, above any other canvas, so nothing shown later draws over it
        /// or takes a click through the dimmer.
        /// </summary>
        public const int SortingOrder = 30000;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Builds the closed menu under <paramref name="parent"/>; Quit game calls <paramref name="onQuit"/>.</summary>
        public static QuitMenu Create(
            Transform parent,
            Action onQuit,
            QuitMenuOptions? options = null
        )
        {
            var theme = UiKit.Theme;
            var dimmer = UiKit.Box(
                parent,
                "QuitMenu",
                Vector2.zero,
                Vector2.zero,
                theme.OverlayColor
            );
            UiKit.Stretch(dimmer.rectTransform);
            var canvas = dimmer.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            dimmer.gameObject.AddComponent<GraphicRaycaster>();
            var menu = dimmer.gameObject.AddComponent<QuitMenu>();
            menu._options = options ?? new QuitMenuOptions();
            var o = menu._options;

            var box = UiKit
                .Panel(dimmer.transform, "QuitBox", Vector2.zero, new Vector2(800, 470))
                .transform;
            UiKit.Label(box, o.Title, 60, new Vector2(0, 150), new Vector2(740, 80));
            menu._subtitle = UiKit.Label(box, "", 34, new Vector2(0, 80), new Vector2(740, 50));

            var keep = UiKit.Button(
                box,
                "KeepPlayingButton",
                new Vector2(-180, -25),
                new Vector2(320, 100),
                theme.ButtonColor,
                menu.Hide
            );
            UiKit.Label(keep.transform, o.KeepPlaying, 38, Vector2.zero, new Vector2(320, 100));
            var quit = UiKit.Button(
                box,
                "QuitGameButton",
                new Vector2(180, -25),
                new Vector2(320, 100),
                theme.DangerTint,
                () => onQuit()
            );
            UiKit.Label(quit.transform, o.QuitLabel, 38, Vector2.zero, new Vector2(320, 100));
            var copy = UiKit.Button(
                box,
                "CopyLogButton",
                new Vector2(0, -150),
                new Vector2(460, 76),
                theme.ButtonColor,
                menu.CopyLog
            );
            menu._copyLabel = UiKit.Label(
                copy.transform,
                o.CopyLog,
                30,
                Vector2.zero,
                new Vector2(440, 76)
            );

            dimmer.gameObject.SetActive(false);
            return menu;
        }

        /// <summary>Opens the menu over everything, with a fresh copy label and subtitle.</summary>
        public void Show()
        {
            _copyLabel.text = _options.CopyLog;
            _subtitle.text = _options.Subtitle?.Invoke() ?? "";
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        public void Toggle()
        {
            if (IsOpen)
            {
                Hide();
            }
            else
            {
                Show();
            }
        }

        private void CopyLog()
        {
            var log = PlayLog.ReadAll();
            if (log.Length == 0)
            {
                _copyLabel.text = _options.NothingLogged;
                return;
            }

            AppHooks.CopyToClipboard(log);
            _copyLabel.text = _options.Copied;
        }
    }
}
