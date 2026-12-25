using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for the rigged explorer built by ArtSource/Characters/build_explorer.py.
/// It is drawn by the same vertex-colour material as the rest of the Meadow.
/// </summary>
sealed class ExplorerModelImport : AssetPostprocessor
{
    const string ModelPath = "Assets/Art/Characters/Explorer/Resources/Explorer.fbx";
    const string MaterialPath = "Assets/MeadowArt/Alpine.mat";

    void OnPreprocessModel()
    {
        if (assetPath != ModelPath) return;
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
        if (assetPath != ModelPath) return;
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
