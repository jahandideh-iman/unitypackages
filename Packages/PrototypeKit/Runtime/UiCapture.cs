using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// Renders a uGUI canvas to a PNG, including in batchmode, where a Screen Space - Overlay canvas never
    /// reaches a camera. Typical use is a PlayMode test fixture run with
    /// <c>-runTests -testPlatform PlayMode -testFilter &lt;fixture&gt;</c> and <c>CAPOUT</c> set to the
    /// folder for the shots.
    /// </summary>
    public static class UiCapture
    {
        /// <summary>The environment variable naming the folder captures go to.</summary>
        public const string OutputVariable = "CAPOUT";

        /// <summary>The folder in <c>CAPOUT</c>, or null when it is unset or empty.</summary>
        public static string? OutputDirectory
        {
            get
            {
                var value = Environment.GetEnvironmentVariable(OutputVariable);
                return string.IsNullOrEmpty(value) ? null : value;
            }
        }

        /// <summary>
        /// Draws <paramref name="canvas"/> through <paramref name="camera"/> at
        /// <paramref name="width"/>×<paramref name="height"/> and writes the PNG to <paramref name="path"/>,
        /// creating its folder. The canvas is laid out at 1920×1080 scaled to the width, as on a 1080p
        /// screen. The canvas, its scaler and the camera are restored afterwards, even on failure.
        /// </summary>
        public static void CapturePng(
            Canvas canvas,
            Camera camera,
            string path,
            int width = 1920,
            int height = 1080
        )
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            var renderMode = canvas.renderMode;
            var worldCamera = canvas.worldCamera;
            var planeDistance = canvas.planeDistance;
            var scaleMode = scaler != null ? scaler.uiScaleMode : default;
            var scaleFactor = scaler != null ? scaler.scaleFactor : 1;
            var targetTexture = camera.targetTexture;
            var active = RenderTexture.active;
            var rt = new RenderTexture(width, height, 24);
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5;
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                    scaler.scaleFactor = width / 1920f;
                }

                camera.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = rt;
                shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                shot.Apply();
                var folder = Path.GetDirectoryName(Path.GetFullPath(path));
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                File.WriteAllBytes(path, shot.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = active;
                camera.targetTexture = targetTexture;
                canvas.renderMode = renderMode;
                canvas.worldCamera = worldCamera;
                canvas.planeDistance = planeDistance;
                if (scaler != null)
                {
                    scaler.uiScaleMode = scaleMode;
                    scaler.scaleFactor = scaleFactor;
                }

                UnityEngine.Object.DestroyImmediate(shot);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }
    }
}
