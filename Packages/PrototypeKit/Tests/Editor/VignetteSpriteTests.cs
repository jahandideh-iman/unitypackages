using NUnit.Framework;
using UnityEngine;

namespace Arman.PrototypeKit.Tests.Editor
{
    public class VignetteSpriteTests
    {
        [Test]
        public void Vignette_IsClearInTheCentre_AndDarkAtTheCorners()
        {
            var color = new Color(0.1f, 0.04f, 0.02f);

            var sprite = VignetteSprite.Create(color, 0.62f);

            var tex = sprite.texture;
            var centre = tex.GetPixel(tex.width / 2, tex.height / 2);
            var corner = tex.GetPixel(0, 0);
            Assert.That(centre.a, Is.LessThan(0.01f));
            Assert.That(corner.a, Is.GreaterThan(0.4f).And.LessThanOrEqualTo(0.63f));
            Assert.That(corner.r, Is.EqualTo(color.r).Within(0.01f));
            Assert.That(corner.g, Is.EqualTo(color.g).Within(0.01f));
            Assert.That(tex.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(tex);
        }

        [Test]
        public void Strength_ScalesTheDarkness()
        {
            var weak = VignetteSprite.Create(Color.black, 0.2f);
            var strong = VignetteSprite.Create(Color.black, 0.9f);

            Assert.That(
                weak.texture.GetPixel(0, 0).a,
                Is.LessThan(strong.texture.GetPixel(0, 0).a)
            );
            Assert.That(strong.texture.GetPixel(0, 0).a, Is.LessThanOrEqualTo(0.91f));
            foreach (var sprite in new[] { weak, strong })
            {
                Object.DestroyImmediate(sprite.texture);
                Object.DestroyImmediate(sprite);
            }
        }
    }
}
