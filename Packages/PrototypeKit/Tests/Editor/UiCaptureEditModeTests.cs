using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Arman.PrototypeKit.Tests.Editor
{
    public class UiCaptureEditModeTests
    {
        [Test]
        public void CapturePng_WorksOutsidePlayMode()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device (-nographics): nothing can be rendered.");
            }

            var canvas = UiKit.CreateCanvas("EditCaptureCanvas");
            var camera = new GameObject("EditCaptureCamera", typeof(Camera)).GetComponent<Camera>();
            var folder = Path.Combine(
                Path.GetTempPath(),
                "prototype-kit-capture-" + Guid.NewGuid().ToString("N")
            );
            var path = Path.Combine(folder, "shot.png");
            try
            {
                UiCapture.CapturePng(canvas, camera, path, 320, 180);

                Assert.That(File.Exists(path), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(canvas.gameObject);
                Object.DestroyImmediate(camera.gameObject);
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }

                UiKit.Theme = null;
            }
        }
    }
}
