using System.IO;
using Arman.PrototypeKit.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Arman.PrototypeKit.Tests.Editor
{
    /// <summary>The importer under test: only <c>Assets/PrototypeKitImporterTest</c>, so it touches nothing else.</summary>
    public class TestPixelArtImporter : PixelArtImporter
    {
        protected override string? Folder => PixelArtImporterTests.Inside;

        protected override Vector4 Border(string fileName) =>
            fileName == "Panel.png" ? new Vector4(5, 5, 5, 5) : Vector4.zero;
    }

    public class PixelArtImporterTests
    {
        public const string Inside = "Assets/PrototypeKitImporterTest";
        private const string Outside = "Assets/PrototypeKitImporterOutside";

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Inside);
            AssetDatabase.DeleteAsset(Outside);
        }

        private static TextureImporter ImportPng(string folder, string name)
        {
            Directory.CreateDirectory(folder);
            var tex = new Texture2D(16, 16);
            File.WriteAllBytes(Path.Combine(folder, name), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            var path = folder + "/" + name;
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return (TextureImporter)AssetImporter.GetAtPath(path);
        }

        [Test]
        public void PixelArt_UnderTheFolder_ImportsAsAPointFilteredSlicedSprite()
        {
            var importer = ImportPng(Inside, "Panel.png");
            var plain = ImportPng(Inside, "Icon.png");

            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(
                importer.textureCompression,
                Is.EqualTo(TextureImporterCompression.Uncompressed)
            );
            Assert.That(importer.spriteBorder, Is.EqualTo(new Vector4(5, 5, 5, 5)));
            Assert.That(plain.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(plain.spriteBorder, Is.EqualTo(Vector4.zero));
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
        }

        [Test]
        public void PixelArt_OutsideTheFolder_IsLeftAlone()
        {
            var importer = ImportPng(Outside, "Panel.png");

            Assert.That(importer.filterMode, Is.Not.EqualTo(FilterMode.Point));
            Assert.That(importer.spriteBorder, Is.EqualTo(Vector4.zero));
        }
    }
}
