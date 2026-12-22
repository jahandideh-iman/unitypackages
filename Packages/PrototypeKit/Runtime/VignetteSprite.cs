using UnityEngine;

namespace Arman.PrototypeKit
{
    /// <summary>A soft dark frame for the edges of the screen, generated in code (no art file).</summary>
    public static class VignetteSprite
    {
        /// <summary>
        /// A 192×108 sprite, clear in the centre and up to <paramref name="strength"/> alpha of
        /// <paramref name="color"/> (its own alpha is ignored) at the corners. Each call makes a new
        /// texture; keep the sprite rather than calling this every frame. Stretch an Image with it over
        /// the screen.
        /// </summary>
        public static Sprite Create(Color color, float strength = 0.62f)
        {
            const int w = 192;
            const int h = 108;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Vignette",
            };
            var pixels = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var dx = (x + 0.5f) / w * 2 - 1;
                    var dy = (y + 0.5f) / h * 2 - 1;
                    var d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                    var a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1.35f, d)) * strength;
                    pixels[y * w + x] = new Color(color.r, color.g, color.b, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
        }
    }
}
