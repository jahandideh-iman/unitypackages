using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Arman.PrototypeKit.Tests.Editor
{
    public class UiKitTests
    {
        private GameObject _root = null!;

        [SetUp]
        public void SetUp()
        {
            UiKit.Theme = null;
            _root = new GameObject("Root", typeof(RectTransform));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            UiKit.Theme = null;
        }

        private static Sprite SlicedSprite()
        {
            var texture = new Texture2D(16, 16);
            return Sprite.Create(
                texture,
                new Rect(0, 0, 16, 16),
                new Vector2(0.5f, 0.5f),
                100,
                0,
                SpriteMeshType.FullRect,
                new Vector4(5, 5, 5, 5)
            );
        }

        [Test]
        public void DefaultTheme_UsesTheBuiltInFont_AndPixelScale4()
        {
            Assert.That(UiKit.Theme.Font, Is.Null);
            Assert.That(UiKit.Theme.ResolvedFont.name, Is.EqualTo("LegacyRuntime"));
            Assert.That(UiKit.Theme.PixelScale, Is.EqualTo(4));
        }

        [Test]
        public void Label_UsesTheThemeFont_Colour_AndAShadow_AndTakesNoRaycasts()
        {
            var theme = ScriptableObject.CreateInstance<UiTheme>();
            theme.TextColor = Color.cyan;
            theme.ShadowColor = Color.magenta;
            theme.ShadowDistance = new Vector2(2, -5);
            UiKit.Theme = theme;

            var label = UiKit.Label(
                _root.transform,
                "Hello",
                40,
                Vector2.zero,
                new Vector2(300, 60)
            );

            Assert.That(label.text, Is.EqualTo("Hello"));
            Assert.That(label.fontSize, Is.EqualTo(40));
            Assert.That(label.font, Is.SameAs(theme.ResolvedFont));
            Assert.That(label.color, Is.EqualTo(Color.cyan));
            Assert.That(label.raycastTarget, Is.False);
            var shadow = label.GetComponent<Shadow>();
            Assert.That(shadow, Is.Not.Null);
            Assert.That(shadow.effectColor, Is.EqualTo(Color.magenta));
            Assert.That(shadow.effectDistance, Is.EqualTo(new Vector2(2, -5)));
            Object.DestroyImmediate(theme);
        }

        [Test]
        public void Skin_WithASprite_SlicesItAtThePixelScale()
        {
            var image = UiKit.Box(
                _root.transform,
                "Box",
                Vector2.zero,
                new Vector2(100, 100),
                Color.white
            );
            var sprite = SlicedSprite();

            UiKit.Skin(image, sprite);

            Assert.That(image.sprite, Is.SameAs(sprite));
            Assert.That(image.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(image.pixelsPerUnitMultiplier, Is.EqualTo(1 / UiKit.Theme.PixelScale));
        }

        [Test]
        public void Skin_WithNoSprite_LeavesTheBoxPlain()
        {
            var image = UiKit.Box(
                _root.transform,
                "Box",
                Vector2.zero,
                new Vector2(100, 100),
                Color.red
            );

            UiKit.Skin(image, null);

            Assert.That(image.sprite, Is.Null);
            Assert.That(image.type, Is.EqualTo(Image.Type.Simple));
            Assert.That(image.color, Is.EqualTo(Color.red));
        }

        [Test]
        public void Panel_WithNoSprite_UsesThePanelColor()
        {
            var panel = UiKit.Panel(
                _root.transform,
                "Panel",
                new Vector2(10, 20),
                new Vector2(200, 100)
            );

            Assert.That(panel.sprite, Is.Null);
            Assert.That(panel.color, Is.EqualTo(UiKit.Theme.PanelColor));
            Assert.That(panel.rectTransform.anchoredPosition, Is.EqualTo(new Vector2(10, 20)));
            Assert.That(panel.rectTransform.sizeDelta, Is.EqualTo(new Vector2(200, 100)));
        }

        [Test]
        public void Panel_WithASprite_SkinsItWithThePanelSprite()
        {
            var theme = ScriptableObject.CreateInstance<UiTheme>();
            theme.PanelSprite = SlicedSprite();
            UiKit.Theme = theme;

            var panel = UiKit.Panel(_root.transform, "Panel", Vector2.zero, new Vector2(200, 100));

            Assert.That(panel.sprite, Is.SameAs(theme.PanelSprite));
            Assert.That(panel.type, Is.EqualTo(Image.Type.Sliced));
            Object.DestroyImmediate(theme);
        }

        [Test]
        public void Button_WithFx_HasButtonFx_AndInvokesOnClick()
        {
            var clicks = 0;

            var button = UiKit.Button(
                _root.transform,
                "Go",
                Vector2.zero,
                new Vector2(200, 80),
                Color.green,
                () => clicks++
            );
            button.onClick.Invoke();

            Assert.That(clicks, Is.EqualTo(1));
            Assert.That(button.GetComponent<ButtonFx>(), Is.Not.Null);
            Assert.That(button.GetComponent<Image>().color, Is.EqualTo(Color.green));
            Assert.That(button.name, Is.EqualTo("Go"));
            Assert.That(button.colors.pressedColor.r, Is.EqualTo(0.72f).Within(0.001f));
        }

        [Test]
        public void Button_WithoutFx_HasNoButtonFx()
        {
            var button = UiKit.Button(
                _root.transform,
                "Go",
                Vector2.zero,
                new Vector2(200, 80),
                Color.green,
                () => { },
                fx: false
            );

            Assert.That(button.GetComponent<ButtonFx>(), Is.Null);
        }

        [Test]
        public void CreateCanvas_ScalesWithScreenSize_At1920x1080_Expand()
        {
            var canvas = UiKit.CreateCanvas("TestCanvas", 7);
            try
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                Assert.That(canvas.sortingOrder, Is.EqualTo(7));
                Assert.That(
                    scaler.uiScaleMode,
                    Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize)
                );
                Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920, 1080)));
                Assert.That(
                    scaler.screenMatchMode,
                    Is.EqualTo(CanvasScaler.ScreenMatchMode.Expand)
                );
                Assert.That(canvas.GetComponent<GraphicRaycaster>(), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(canvas.gameObject);
            }
        }
    }
}
