using UnityEngine;
using UnityEngine.UI;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// One shared hover tooltip that sizes itself to its rich text. The text wraps at a fixed width and the
    /// box grows downward to fit every line, padded clear of the theme sprite's 9-slice border. It sits
    /// <see cref="Offset"/> above the point it is shown at and stays inside its layer.
    /// </summary>
    public class Tooltip : MonoBehaviour
    {
        private float _width;
        private Vector4 _padding;

        /// <summary>Canvas units between the point and the tooltip's bottom edge.</summary>
        public float Offset { get; set; } = 75;

        /// <summary>Room kept clear at the top of the layer, such as a top bar.</summary>
        public float TopInset { get; set; }

        /// <summary>Space between the sprite's border and the text, split across both sides of each axis.</summary>
        public float Margin { get; set; } = 18;

        public Text Text { get; private set; } = null!;

        public bool IsShowing => gameObject.activeSelf;

        /// <summary>Builds a hidden tooltip in <paramref name="layer"/>, which it stays inside.</summary>
        public static Tooltip Create(RectTransform layer, float width = 420, int fontSize = 30)
        {
            var theme = UiKit.Theme;
            var background = UiKit.Skin(
                UiKit.Box(
                    layer,
                    "Tooltip",
                    Vector2.zero,
                    new Vector2(width, 100),
                    theme.PanelColor
                ),
                theme.TooltipSprite
            );
            background.raycastTarget = false;
            var tip = background.gameObject.AddComponent<Tooltip>();
            tip._width = width;
            var border = theme.TooltipSprite != null ? theme.TooltipSprite.border : Vector4.zero;
            tip._padding = border * theme.PixelScale;
            tip.Text = UiKit.Label(background.transform, "", fontSize, Vector2.zero, Vector2.zero);
            tip.Text.name = "TooltipText";
            tip.Text.color = theme.TooltipTextColor;
            tip.Text.supportRichText = true;
            tip.Text.horizontalOverflow = HorizontalWrapMode.Wrap;
            tip.Text.verticalOverflow = VerticalWrapMode.Truncate;
            DestroyImmediate(tip.Text.GetComponent<Shadow>());
            background.gameObject.SetActive(false);
            return tip;
        }

        /// <summary>Shows <paramref name="richText"/> above <paramref name="at"/>, a point in the layer's space.</summary>
        public void Show(string richText, Vector2 at)
        {
            var padX = _padding.x + _padding.z + Margin;
            var padY = _padding.y + _padding.w + Margin;
            var textRect = Text.rectTransform;
            Text.text = richText;
            textRect.sizeDelta = new Vector2(_width - padX, textRect.sizeDelta.y);
            // Ceil plus 2: uGUI drops a last line that only just fits.
            var textHeight = Mathf.Ceil(Text.preferredHeight) + 2;
            textRect.sizeDelta = new Vector2(_width - padX, textHeight);
            textRect.anchoredPosition = new Vector2(
                (_padding.x - _padding.z) / 2,
                (_padding.y - _padding.w) / 2
            );

            var size = new Vector2(_width, textHeight + padY);
            var rt = (RectTransform)transform;
            rt.sizeDelta = size;
            var half = ((RectTransform)rt.parent).rect.size / 2;
            var pos = at + new Vector2(0, Offset + size.y / 2);
            pos.x = Mathf.Min(Mathf.Max(pos.x, -half.x + size.x / 2), half.x - size.x / 2);
            // Bottom first, then top: a tooltip taller than the layer keeps its top edge on screen.
            pos.y = Mathf.Min(
                Mathf.Max(pos.y, -half.y + size.y / 2),
                half.y - TopInset - size.y / 2
            );
            rt.anchoredPosition = pos;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
