using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Arman.PrototypeKit.Tests.PlayMode
{
    public class UiCaptureTests
    {
        private Canvas _canvas = null!;
        private Camera _camera = null!;
        private string _folder = null!;

        [SetUp]
        public void SetUp()
        {
            _canvas = UiKit.CreateCanvas("CaptureCanvas");
            _camera = new GameObject("CaptureCamera", typeof(Camera)).GetComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _folder = Path.Combine(
                Path.GetTempPath(),
                "prototype-kit-capture-" + Guid.NewGuid().ToString("N")
            );
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvas.gameObject);
            Object.DestroyImmediate(_camera.gameObject);
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }

            UiKit.Theme = null;
        }

        private static void NeedsAGraphicsDevice()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device (-nographics): nothing can be rendered.");
            }
        }

        [Test]
        public void OutputDirectory_ReadsCAPOUT()
        {
            var before = Environment.GetEnvironmentVariable(UiCapture.OutputVariable);
            try
            {
                Assert.That(UiCapture.OutputVariable, Is.EqualTo("CAPOUT"));
                Environment.SetEnvironmentVariable("CAPOUT", _folder);
                Assert.That(UiCapture.OutputDirectory, Is.EqualTo(_folder));
                Environment.SetEnvironmentVariable("CAPOUT", "");
                Assert.That(UiCapture.OutputDirectory, Is.Null);
                Environment.SetEnvironmentVariable("CAPOUT", null);
                Assert.That(UiCapture.OutputDirectory, Is.Null);
            }
            finally
            {
                Environment.SetEnvironmentVariable(UiCapture.OutputVariable, before);
            }
        }

        [Test]
        public void CapturePng_WritesTheCanvasAtTheRequestedSize()
        {
            NeedsAGraphicsDevice();
            var backdrop = UiKit.Box(
                _canvas.transform,
                "Backdrop",
                Vector2.zero,
                Vector2.zero,
                new Color(0.1f, 0.1f, 0.1f)
            );
            UiKit.Stretch(backdrop.rectTransform);
            UiKit.Box(
                _canvas.transform,
                "LeftHalf",
                new Vector2(-480, 0),
                new Vector2(960, 1080),
                Color.red
            );
            var path = Path.Combine(_folder, "shot.png");

            UiCapture.CapturePng(_canvas, _camera, path);

            var png = new Texture2D(2, 2);
            Assert.That(png.LoadImage(File.ReadAllBytes(path)), Is.True);
            Assert.That(png.width, Is.EqualTo(1920));
            Assert.That(png.height, Is.EqualTo(1080));
            var left = png.GetPixel(480, 540);
            var right = png.GetPixel(1440, 540);
            Assert.That(
                left.r > 0.8f && left.g < 0.2f && left.b < 0.2f,
                Is.True,
                "left half is " + left
            );
            Assert.That(right.r, Is.LessThan(0.5f), "right half is " + right);
            Object.DestroyImmediate(png);
        }

        [Test]
        public void CapturePng_WhenTheFileCannotBeWritten_Throws_AndStillRestoresTheCanvas()
        {
            NeedsAGraphicsDevice();
            Directory.CreateDirectory(_folder);
            var blocker = Path.Combine(_folder, "blocker");
            File.WriteAllText(blocker, "a file where the folder should be");
            var scaler = _canvas.GetComponent<CanvasScaler>();
            var before = (_canvas.renderMode, scaler.uiScaleMode, _camera.targetTexture);

            Assert.That(
                () => UiCapture.CapturePng(_canvas, _camera, Path.Combine(blocker, "shot.png")),
                Throws.InstanceOf<IOException>()
            );

            Assert.That(
                (_canvas.renderMode, scaler.uiScaleMode, _camera.targetTexture),
                Is.EqualTo(before)
            );
        }

        [Test]
        public void CapturePng_CreatesTheFolder_AndRestoresTheCanvas()
        {
            NeedsAGraphicsDevice();
            var scaler = _canvas.GetComponent<CanvasScaler>();
            var before = (
                _canvas.renderMode,
                _canvas.worldCamera,
                _canvas.planeDistance,
                scaler.uiScaleMode,
                scaler.scaleFactor,
                _camera.targetTexture
            );
            var path = Path.Combine(_folder, "nested", "deeper", "shot.png");

            UiCapture.CapturePng(_canvas, _camera, path, 640, 360);

            Assert.That(File.Exists(path), Is.True);
            var png = new Texture2D(2, 2);
            png.LoadImage(File.ReadAllBytes(path));
            Assert.That((png.width, png.height), Is.EqualTo((640, 360)));
            Object.DestroyImmediate(png);
            Assert.That(
                (
                    _canvas.renderMode,
                    _canvas.worldCamera,
                    _canvas.planeDistance,
                    scaler.uiScaleMode,
                    scaler.scaleFactor,
                    _camera.targetTexture
                ),
                Is.EqualTo(before)
            );
        }
    }
}
