using UnityEngine;
using UnityEditor;
using System.Linq;

class CayImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (assetPath.StartsWith("Assets/Cay/Resources/Arenas/"))
        {
            var prop = (ModelImporter)assetImporter;
            prop.importLights = prop.importCameras = prop.importAnimation = false;
            prop.animationType = ModelImporterAnimationType.None;
            prop.addCollider = false;
            // SoftCover builds colliders from intact meshes and reads broken pieces for ground contact.
            prop.isReadable = assetPath.EndsWith("/Bags.fbx") || assetPath.EndsWith("/Hay.fbx")
                || assetPath.EndsWith("/BagsPieces.fbx") || assetPath.EndsWith("/HayPieces.fbx");
            return;
        }
        if (!assetPath.StartsWith("Assets/Cay/Source/")) return;
        var m = (ModelImporter)assetImporter;
        m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.importCameras = m.importLights = false;
        bool clip = assetPath.Contains("/Motions/"), rig = assetPath.Contains("/Cast/");
        m.animationType = clip || rig ? ModelImporterAnimationType.Human : ModelImporterAnimationType.None;
        m.importAnimation = clip;
        m.isReadable = true;
        if (!clip && !rig) return;
        m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        if (!clip || m.clipAnimations.Length > 0) return;
        var list = m.defaultClipAnimations;
        foreach (var c in list)
        {
            c.loopTime = new[] { "Idle", "Run", "Strafe", "Walking" }.Any(assetPath.Contains);
            c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = c.keepOriginalPositionXZ = true;
            c.heightFromFeet = true;
        }
        m.clipAnimations = list;
    }
    [MenuItem("Cay/Set motion loops")]
    static void Loops()
    {
        foreach (var id in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Cay/Source/Motions" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(id);
            var m = (ModelImporter)AssetImporter.GetAtPath(path);
            var clips = m.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = new[] { "Idle", "Run", "Strafe", "Walking" }.Any(path.Contains);
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionXZ = true;
                c.heightFromFeet = true;
            }
            m.clipAnimations = clips; m.SaveAndReimport();
        }
    }
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Cay/")) return;
        var t = (TextureImporter)assetImporter;
        if (assetPath.StartsWith("Assets/Cay/Resources/Arenas/"))
        {
            bool home = assetPath.Contains("/Home");
            t.maxTextureSize = home ? 2048 : assetPath.EndsWith(".jpg") && !assetPath.Contains("/Preview") ? 512 : 1024;
            t.mipmapEnabled = !home;
            t.wrapMode = home ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.textureCompression = TextureImporterCompression.Compressed;
            if (assetPath.EndsWith("/texture.png")) { t.filterMode = FilterMode.Point; t.mipmapEnabled = false; }
            return;
        }
        bool ui = assetPath.Contains("/Art/") || assetPath.Contains("/Resources/Operative");
        t.maxTextureSize = assetPath.Contains("/Cast/") || assetPath.Contains("/Backdrop") ? 2048 : ui || assetPath.Contains("Sand") || assetPath.Contains("Wave") ? 1024 : 512;
        t.alphaIsTransparency = ui;
        t.mipmapEnabled = !ui;
        t.wrapMode = ui ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        if (assetPath.Contains("colormap")) t.filterMode = FilterMode.Point;
        if (ui) t.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
