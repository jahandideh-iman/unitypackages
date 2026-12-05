using UnityEngine;

namespace Arman.PrototypeKit.Tests.PlayMode
{
    /// <summary>Art made in code, so the tests ship no image files.</summary>
    public static class TestArt
    {
        /// <summary>A white square sprite with a uniform 9-slice <paramref name="border"/> in pixels.</summary>
        public static Sprite SlicedSprite(int size, int border)
        {
            var texture = new Texture2D(size, size) { filterMode = FilterMode.Point };
            var pixels = new Color32[size * size];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border)
            );
        }

        /// <summary>The rect's corners in world space, as a min-max rect.</summary>
        public static Rect WorldRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
}
