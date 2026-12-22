using UnityEditor;
using UnityEngine;

namespace Arman.PrototypeKit.Editor
{
    /// <summary>
    /// Imports every texture under <see cref="Folder"/> as a point-filtered, uncompressed sprite with no
    /// mipmaps, and gives the files <see cref="Border"/> names a 9-slice border. Subclass it once per game:
    /// <code>
    /// class UiArt : PixelArtImporter
    /// {
    ///     protected override string Folder => "Assets/Game/Art/UI";
    ///     protected override Vector4 Border(string fileName) =>
    ///         fileName == "Panel.png" ? new Vector4(5, 5, 5, 5) : Vector4.zero;
    /// }
    /// </code>
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        /// <summary>
        /// The folder, such as <c>Assets/Game/Art</c>; its subfolders count too. Null (this base class)
        /// touches nothing: Unity creates every postprocessor class, so the base cannot be abstract.
        /// </summary>
        protected virtual string? Folder => null;

        /// <summary>Bump when the settings change, so Unity re-imports the art.</summary>
        protected virtual uint Version => 1;

        /// <summary>The 9-slice border in art pixels (left, bottom, right, top) for a file in the folder.</summary>
        protected virtual Vector4 Border(string fileName) => Vector4.zero;

        public override uint GetVersion() => Version;

        // Protected, not private: Unity finds this by reflection on the subclass, which cannot see a private base method.
        protected void OnPreprocessTexture()
        {
            if (Folder == null)
            {
                return;
            }

            var folder = Folder.TrimEnd('/') + "/";
            if (!assetPath.StartsWith(folder))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = Border(assetPath.Substring(folder.Length));
        }
    }
}
