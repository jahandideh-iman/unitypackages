using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Arman.PrototypeKit.Tests.PlayMode
{
    public class TooltipTests
    {
        private static readonly string[] Texts =
        {
            "Item",
            "<size=36>Rusty Lantern</size>\nWorth ~12   Price 14",
            "<size=36>A Very Long Name Indeed</size>\nValue ~120   Cost 999   Wear 3\nA description that goes on for quite a while and wraps onto a further line.",
            "<size=36>Heading</size>\none\ntwo\nthree\nfour\nfive words on this line to wrap if it must at some width",
            "Wmmmmmmmmmmmmmmmmmmmm WWWWWWWWWWWWWWWWWWWW iiiiiiiiiiiiiiiii lllllllll MMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMM",
        };

        private UiTheme _theme = null!;
        private Canvas _canvas = null!;
        private Camera _camera = null!;
        private RectTransform _layer = null!;

        [SetUp]
        public void SetUp()
        {
            _theme = ScriptableObject.CreateInstance<UiTheme>();
            _theme.TooltipSprite = TestArt.SlicedSprite(32, 7);
            UiKit.Theme = _theme;
            _camera = new GameObject("TestCamera", typeof(Camera)).GetComponent<Camera>();
            _canvas = UiKit.CreateCanvas("TooltipCanvas");
            // A fixed 1920x1080 layer, so the test does not depend on the batchmode screen size.
            _layer = UiKit.Rect(
                _canvas.transform,
                "Layer",
                Vector2.zero,
                UiKit.ReferenceResolution
            );
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_canvas.gameObject);
            Object.Destroy(_camera.gameObject);
            Object.Destroy(_theme);
            UiKit.Theme = null;
        }

        private static void AssertInsideTheLayer(Tooltip tip, float topInset = 0)
        {
            var rt = (RectTransform)tip.transform;
            var pos = rt.anchoredPosition;
            var half = rt.sizeDelta / 2;
            Assert.That(Mathf.Abs(pos.x) + half.x, Is.LessThanOrEqualTo(960.5f), "off the side");
            Assert.That(pos.y + half.y, Is.LessThanOrEqualTo(540.5f - topInset), "off the top");
            Assert.That(pos.y - half.y, Is.GreaterThanOrEqualTo(-540.5f), "off the bottom");
        }

        [UnityTest]
        public IEnumerator EveryText_FitsInsideTheWritableArea_AtEveryUiScale()
        {
            var tip = Tooltip.Create(_layer);
            var text = tip.Text;
            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            foreach (
                var mode in new[] { RenderMode.ScreenSpaceOverlay, RenderMode.ScreenSpaceCamera }
            )
            {
                foreach (
                    var uiScale in new[]
                    {
                        0.3333f,
                        0.4f,
                        0.5f,
                        0.5625f,
                        0.667f,
                        0.75f,
                        1f,
                        1.333f,
                        2f,
                    }
                )
                {
                    _canvas.renderMode = mode;
                    _canvas.worldCamera = _camera;
                    _canvas.planeDistance = 5;
                    scaler.scaleFactor = uiScale;
                    yield return null;
                    var scale = _layer.lossyScale.x;
                    foreach (var s in Texts)
                    {
                        tip.Show(s, new Vector2(0, 300));
                        Canvas.ForceUpdateCanvases();
                        var where = $"'{s}' at UI scale {uiScale}, {mode}";

                        Assert.That(
                            text.preferredHeight,
                            Is.LessThanOrEqualTo(text.rectTransform.rect.height + 0.5f),
                            where + ": the text spills out"
                        );
                        var full = new TextGenerator();
                        full.Populate(
                            text.text,
                            text.GetGenerationSettings(
                                new Vector2(text.rectTransform.rect.width, 10000)
                            )
                        );
                        Assert.That(
                            text.cachedTextGenerator.characterCountVisible,
                            Is.EqualTo(full.characterCountVisible),
                            where + ": the last line is dropped"
                        );
                        var box = TestArt.WorldRect((RectTransform)tip.transform);
                        var inner = TestArt.WorldRect(text.rectTransform);
                        var b = _theme.TooltipSprite!.border * _theme.PixelScale * scale;
                        Assert.That(
                            box.xMin + b.x <= inner.xMin + 0.01f
                                && inner.xMax <= box.xMax - b.z + 0.01f
                                && box.yMin + b.y <= inner.yMin + 0.01f
                                && inner.yMax <= box.yMax - b.w + 0.01f,
                            Is.True,
                            $"{where}: the text runs onto the border: box {box}, text {inner}, border {b}"
                        );
                        AssertInsideTheLayer(tip);
                    }
                }
            }
        }

        [Test]
        public void Show_SitsOffsetAboveThePoint()
        {
            var tip = Tooltip.Create(_layer);

            tip.Show("Item", new Vector2(100, -200));

            var rt = (RectTransform)tip.transform;
            Assert.That(rt.anchoredPosition.x, Is.EqualTo(100));
            Assert.That(
                rt.anchoredPosition.y - rt.sizeDelta.y / 2,
                Is.EqualTo(-200 + tip.Offset).Within(0.01f)
            );
            Assert.That(tip.Offset, Is.EqualTo(75));
        }

        [Test]
        public void Show_NearAnEdge_StaysOnScreen()
        {
            var tip = Tooltip.Create(_layer);

            foreach (
                var at in new[]
                {
                    new Vector2(950, 530),
                    new Vector2(-950, -530),
                    new Vector2(-950, 530),
                    new Vector2(950, -540),
                }
            )
            {
                tip.Show(Texts[2], at);
                AssertInsideTheLayer(tip);
            }
        }

        [Test]
        public void TopInset_KeepsTheTooltipBelowIt()
        {
            var tip = Tooltip.Create(_layer);
            tip.TopInset = 90;

            tip.Show(Texts[1], new Vector2(0, 500));

            AssertInsideTheLayer(tip, 90);
        }

        [Test]
        public void Tooltip_TallerThanTheLayer_PinsToTheTop()
        {
            var tip = Tooltip.Create(_layer);
            tip.TopInset = 40;
            var tall = "start" + new string('\n', 60) + "end";

            tip.Show(tall, new Vector2(0, -300));

            var rt = (RectTransform)tip.transform;
            Assert.That(
                rt.sizeDelta.y,
                Is.GreaterThan(1080),
                "the test text must be taller than the layer"
            );
            Assert.That(
                rt.anchoredPosition.y + rt.sizeDelta.y / 2,
                Is.EqualTo(540 - 40).Within(0.01f)
            );
        }

        [Test]
        public void Show_DrawsOnTop_And_Hide_HidesIt()
        {
            var tip = Tooltip.Create(_layer);
            Assert.That(tip.IsShowing, Is.False);
            UiKit.Box(_layer, "Later", Vector2.zero, Vector2.one, Color.white);

            tip.Show("Item", Vector2.zero);

            Assert.That(tip.IsShowing, Is.True);
            Assert.That(tip.transform.GetSiblingIndex(), Is.EqualTo(_layer.childCount - 1));
            tip.Hide();
            Assert.That(tip.IsShowing, Is.False);
        }

        [Test]
        public void TheTooltip_TakesNoClicks_AndUsesTheTooltipTextColour()
        {
            _theme.TooltipTextColor = Color.yellow;
            var tip = Tooltip.Create(_layer);

            Assert.That(tip.GetComponent<Image>().raycastTarget, Is.False);
            Assert.That(tip.Text.raycastTarget, Is.False);
            Assert.That(tip.Text.color, Is.EqualTo(Color.yellow));
            Assert.That(tip.GetComponent<Image>().sprite, Is.SameAs(_theme.TooltipSprite));
        }

        [UnityTest]
        public IEnumerator WithNoSprite_StillFits()
        {
            _theme.TooltipSprite = null;
            var tip = Tooltip.Create(_layer);
            yield return null;

            foreach (var s in Texts)
            {
                tip.Show(s, Vector2.zero);
                Canvas.ForceUpdateCanvases();
                Assert.That(
                    tip.Text.preferredHeight,
                    Is.LessThanOrEqualTo(tip.Text.rectTransform.rect.height + 0.5f)
                );
                var box = TestArt.WorldRect((RectTransform)tip.transform);
                var inner = TestArt.WorldRect(tip.Text.rectTransform);
                Assert.That(box.Contains(inner.min) && box.Contains(inner.max), Is.True, s);
            }
        }
    }
}
