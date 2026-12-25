using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for the rigged explorers built by ArtSource/Characters.
/// They are drawn by the same vertex-colour material as the rest of the Meadow.
/// </summary>
sealed class ExplorerModelImport : AssetPostprocessor
{
    const string Folder = "Assets/Art/Characters/Explorer/Resources/";
    const string MaterialPath = "Assets/MeadowArt/Alpine.mat";

    bool Ours => assetPath == Folder + "Explorer.fbx" || assetPath == Folder + "Explorer40.fbx";

    void OnPreprocessModel()
    {
        if (!Ours) return;
        var model = (ModelImporter)assetImporter;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.None;
        model.importBlendShapes = false;
        model.importCameras = false;
        model.importLights = false;
        model.importAnimation = false;
        model.animationType = ModelImporterAnimationType.Generic;
        model.optimizeGameObjects = false; // Ragdoll bodies need the bone transforms.
        context.DependsOnArtifact(MaterialPath);
    }

    void OnPostprocessModel(GameObject root)
    {
        if (!Ours) return;
        var paint = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!paint)
        {
            context.LogImportWarning("Explorer material not found: " + MaterialPath);
            return;
        }
        foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var materials = new Material[renderer.sharedMesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = paint;
            renderer.sharedMaterials = materials;
        }
    }
}
