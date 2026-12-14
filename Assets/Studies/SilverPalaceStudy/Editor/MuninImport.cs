using UnityEditor;

namespace SilverPalaceStudy.Editor
{
    sealed class MuninImport : AssetPostprocessor
    {
        const string Root = "Assets/Studies/SilverPalaceStudy/";

        void OnPreprocessModel()
        {
            if (assetPath != Root + "Models/MuninDetective.fbx") return;
            var model = (ModelImporter)assetImporter;
            model.importNormals = ModelImporterNormals.Import;
            model.importBlendShapes = true;
            model.importBlendShapeNormals = ModelImporterNormals.None;
            model.importAnimation = false;
            model.weldVertices = false;
            model.animationType = ModelImporterAnimationType.Generic;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root + "Textures/")) return;
            var tex = (TextureImporter)assetImporter;
            tex.sRGBTexture = assetPath.Contains("/Base/");
            tex.alphaIsTransparency = tex.sRGBTexture;
            tex.textureCompression = TextureImporterCompression.Uncompressed;
            tex.maxTextureSize = 2048;
            tex.anisoLevel = 4;
        }
    }
}
