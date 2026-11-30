#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace FarmingSystem.Editor
{
    /// <summary>
    /// Ensures all NPC directional sprites under Assets/Sprites/NPCs and Assets/Resources/NPCs
    /// are imported with pixelsPerUnit = 64 and Point filtering to match the Player's exact scale.
    /// </summary>
    public class NPCSpriteImportPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/NPCs/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
#endif
