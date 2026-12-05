using UnityEngine;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// The look of every piece the kit builds: font, 9-sliced sprites, colours and the click sound.
    /// Every field is optional. With no sprite a piece draws as a plain coloured box, and with no font
    /// it uses Unity's built-in <c>LegacyRuntime.ttf</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Prototype Kit/UI Theme", fileName = "UiTheme")]
    public class UiTheme : ScriptableObject
    {
        private static Font? _builtInFont;

        [field: SerializeField]
        public Font? Font { get; set; }

        /// <summary>Canvas units per art pixel: a 1-pixel sprite border becomes this many units.</summary>
        [field: SerializeField]
        public float PixelScale { get; set; } = 4;

        [field: SerializeField]
        public Sprite? PanelSprite { get; set; }

        [field: SerializeField]
        public Sprite? ButtonSprite { get; set; }

        [field: SerializeField]
        public Sprite? TooltipSprite { get; set; }

        /// <summary>A panel's colour, and the tint over <see cref="PanelSprite"/> when one is set.</summary>
        [field: SerializeField]
        public Color PanelColor { get; set; } = new Color(0.17f, 0.12f, 0.1f, 0.96f);

        /// <summary>The usual tint for a button the kit builds itself.</summary>
        [field: SerializeField]
        public Color ButtonColor { get; set; } = new Color(0.8f, 0.52f, 0.25f, 1f);

        [field: SerializeField]
        public Color TextColor { get; set; } = Color.white;

        /// <summary>Headings: the title screen's title and the quit menu's question.</summary>
        [field: SerializeField]
        public Color AccentColor { get; set; } = new Color(1f, 0.82f, 0.35f, 1f);

        /// <summary>The tint for a button that ends something, such as quitting the game.</summary>
        [field: SerializeField]
        public Color DangerTint { get; set; } = new Color(0.85f, 0.35f, 0.3f, 1f);

        [field: SerializeField]
        public Color ShadowColor { get; set; } = new Color(0f, 0f, 0f, 0.7f);

        [field: SerializeField]
        public Vector2 ShadowDistance { get; set; } = new Vector2(3, -3);

        [field: SerializeField]
        public Color TooltipTextColor { get; set; } = Color.white;

        /// <summary>The dimmer behind a modal screen.</summary>
        [field: SerializeField]
        public Color OverlayColor { get; set; } = new Color(0f, 0f, 0f, 0.6f);

        [field: SerializeField]
        public AudioClip? ClickSound { get; set; }

        [field: SerializeField]
        public float ClickVolume { get; set; } = 0.6f;

        /// <summary><see cref="Font"/>, or Unity's built-in font when none is set.</summary>
        public Font ResolvedFont
        {
            get
            {
                if (Font != null)
                {
                    return Font;
                }

                if (_builtInFont == null)
                {
                    _builtInFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }

                return _builtInFont;
            }
        }
    }
}
