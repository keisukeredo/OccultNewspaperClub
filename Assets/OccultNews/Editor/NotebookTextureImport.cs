using UnityEditor;
using UnityEngine;

namespace OccultNews.Editor
{
    class NotebookTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            // The logo must keep its aspect ratio, so it skips the default power-of-two scaling too.
            if (!assetPath.StartsWith("Assets/OccultNews/Resources/OccultUI/") &&
                !assetPath.StartsWith("Assets/OccultNews/Resources/OccultCredits/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
