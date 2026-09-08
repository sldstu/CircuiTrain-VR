using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// One-shot importer pass for the mission-map location art. Every texture under
    /// Assets/Art/Environments/MissionMap/Locations is imported as a full-rect sprite pivoted at
    /// the bottom centre, so map pins can be positioned by the point where the building meets the
    /// ground rather than by the middle of its bounding box.
    /// </summary>
    public static class ConfigureMapSprites
    {
        private const string LocationsFolder = "Assets/Art/Environments/MissionMap/Locations";

        [MenuItem("CircuiTrain/Configure Map Sprites")]
        public static void ConfigureAll()
        {
            if (!AssetDatabase.IsValidFolder(LocationsFolder))
            {
                Debug.LogError($"[ConfigureMapSprites] Folder '{LocationsFolder}' does not exist — nothing to configure.");
                return;
            }

            var guids = AssetDatabase.FindAssets("t:Texture", new[] { LocationsFolder });
            int configured = 0;

            try
            {
                AssetDatabase.StartAssetEditing();

                foreach (var guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer)
                    {
                        Debug.LogWarning($"[ConfigureMapSprites] '{assetPath}' has no TextureImporter — skipping.");
                        continue;
                    }

                    // spriteMeshType and spriteAlignment are only reachable through
                    // TextureImporterSettings, so route the whole sprite block through it.
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);

                    settings.textureType = TextureImporterType.Sprite;
                    settings.spriteMode = (int)SpriteImportMode.Single;
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.alphaIsTransparency = true;
                    settings.mipmapEnabled = false;
                    settings.filterMode = FilterMode.Bilinear;

                    // MapLocationNode sets alphaHitTestMinimumThreshold on this art so hover follows
                    // the building silhouette. That test reads pixels on the CPU and throws on the
                    // first raycast if the texture is not readable, so the flag is maintained here
                    // rather than left to survive by luck through a reimport.
                    settings.readable = true;

                    importer.SetTextureSettings(settings);
                    importer.maxTextureSize = 2048;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;

                    importer.SaveAndReimport();
                    configured++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            Debug.Log($"[ConfigureMapSprites] Configured {configured} map sprite(s) under '{LocationsFolder}'.");
        }
    }
}
