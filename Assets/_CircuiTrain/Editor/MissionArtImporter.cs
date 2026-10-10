using UnityEditor;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Mission card pictures under Resources/MissionArt are imported as sprites, so the map's
    /// mission cards and the briefing's boss panel can load them by mission id. The board
    /// walkthrough renders them from Main's own cameras.
    /// </summary>
    public sealed class MissionArtImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_CircuiTrain/Resources/MissionArt";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder + "/", System.StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
