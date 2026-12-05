using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// Static uGUI builders for a prototype that makes its screens in code rather than in prefabs.
    /// Every piece takes its look from <see cref="Theme"/>.
    /// </summary>
    public static class UiKit
    {
        private static UiTheme? _theme;
        private static UiTheme? _defaultTheme;

        /// <summary>The size the kit lays screens out at; <see cref="CreateCanvas"/> scales from it.</summary>
        public static readonly Vector2 ReferenceResolution = new Vector2(1920, 1080);

        /// <summary>The theme every builder reads. Set it once at startup; unset, it is a default theme.</summary>
        public static UiTheme Theme
        {
            get
            {
                if (_theme != null)
                {
                    return _theme;
                }

                if (_defaultTheme == null)
                {
                    _defaultTheme = ScriptableObject.CreateInstance<UiTheme>();
                    _defaultTheme.name = "Default UiTheme";
                    _defaultTheme.hideFlags = HideFlags.DontSave;
                }

                return _defaultTheme;
            }
            set => _theme = value;
        }

        /// <summary>A screen-space overlay canvas that scales with the screen from 1920×1080, expanding.</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>A child rect of <paramref name="size"/> at <paramref name="pos"/> from its anchor (centre by default).</summary>
        public static RectTransform Rect(
            Transform parent,
            string name,
            Vector2 pos,
            Vector2 size,
            Vector2? anchor = null
        )
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Makes <paramref name="rt"/> fill its parent.</summary>
        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static Image Box(
            Transform parent,
            string name,
            Vector2 pos,
            Vector2 size,
            Color color,
            Vector2? anchor = null
        )
        {
            var image = Rect(parent, name, pos, size, anchor).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>A label in the theme's font and text colour, with a drop shadow. It takes no clicks.</summary>
        public static Text Label(
            Transform parent,
            string text,
            int fontSize,
            Vector2 pos,
            Vector2 size,
            TextAnchor align = TextAnchor.MiddleCenter,
            Vector2? anchor = null
        )
        {
            var theme = Theme;
            var label = Rect(parent, "Label", pos, size, anchor).gameObject.AddComponent<Text>();
            label.font = theme.ResolvedFont;
            label.fontSize = fontSize;
            label.alignment = align;
            label.color = theme.TextColor;
            label.text = text;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = theme.ShadowColor;
            shadow.effectDistance = theme.ShadowDistance;
            return label;
        }

        /// <summary>
        /// Draws <paramref name="image"/> with a 9-sliced <paramref name="sprite"/> at the theme's pixel scale.
        /// With no sprite the image stays a plain box.
        /// </summary>
        public static Image Skin(Image image, Sprite? sprite)
        {
            if (sprite == null)
            {
                return image;
            }

            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1 / Theme.PixelScale;
            return image;
        }

        /// <summary>A box in the theme's panel colour, skinned with its panel sprite.</summary>
        public static Image Panel(
            Transform parent,
            string name,
            Vector2 pos,
            Vector2 size,
            Vector2? anchor = null
        ) => Skin(Box(parent, name, pos, size, Theme.PanelColor, anchor), Theme.PanelSprite);

        /// <summary>
        /// A button skinned with the theme's button sprite and tinted <paramref name="tint"/>, with uGUI
        /// colour feedback. With <paramref name="fx"/> it also grows and squashes (<see cref="ButtonFx"/>)
        /// and plays the theme's click sound; pass false for a button another script scales.
        /// </summary>
        public static Button Button(
            Transform parent,
            string name,
            Vector2 pos,
            Vector2 size,
            Color tint,
            UnityAction onClick,
            Vector2? anchor = null,
            bool fx = true
        )
        {
            var image = Skin(Box(parent, name, pos, size, tint, anchor), Theme.ButtonSprite);
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color(0.88f, 0.88f, 0.88f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.7f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.onClick.AddListener(onClick);
            if (fx)
            {
                button.gameObject.AddComponent<ButtonFx>();
                button.onClick.AddListener(() =>
                    SoundPlayer.Play(Theme.ClickSound, 1, Theme.ClickVolume)
                );
            }

            return button;
        }
    }
}
