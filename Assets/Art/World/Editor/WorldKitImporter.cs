using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

#pragma warning disable 0649 // JsonUtility fills these fields.

namespace Meadow.Art
{
    /// <summary>
    /// Sets up the world kit as Unity imports it, so a model can be dragged into a scene as it is:
    /// the shared material, a LODGroup from the _LOD0/1/2 meshes, colliders from the COL_ meshes and,
    /// for loose props, a Rigidbody with the mass listed in catalog.json. Touches only Assets/Art/World.
    /// </summary>
    public sealed class WorldKitImporter : AssetPostprocessor
    {
        const string Folder = "Assets/Art/World/";
        const string Models = Folder + "Models/";
        const string MaterialPath = Folder + "Materials/WorldKit.mat";
        const string CatalogPath = Folder + "catalog.json";

        /// <summary>Screen height at which LOD1 and LOD2 take over, and below which a model is dropped.</summary>
        static readonly float[] Switch = { .3f, .1f, .012f };

        [Serializable]
        class Entry
        {
            public string name;
            public bool dynamic;
            public float mass;
        }

        [Serializable]
        class Catalog
        {
            public Entry[] models;
        }

        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder + "Textures/", StringComparison.Ordinal)) return;
            var texture = (TextureImporter)assetImporter;
            // Four separate height maps, not a colour picture.
            texture.sRGBTexture = false;
            texture.alphaSource = TextureImporterAlphaSource.FromInput;
            texture.alphaIsTransparency = false;
            texture.mipmapEnabled = true;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.anisoLevel = 8;
            texture.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Models, StringComparison.Ordinal)) return;
            var model = (ModelImporter)assetImporter;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.animationType = ModelImporterAnimationType.None;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            model.importNormals = ModelImporterNormals.Import;
            model.importTangents = ModelImporterTangents.None;
            // UV1 carries the surface channel. Generated lightmap UVs would overwrite it.
            model.generateSecondaryUV = false;
            model.meshCompression = ModelImporterMeshCompression.Off;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Models, StringComparison.Ordinal)) return;
            context.DependsOnArtifact(MaterialPath);
            context.DependsOnSourceAsset(CatalogPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) context.LogImportWarning("World kit material missing: " + MaterialPath);

            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
                UnityEngine.Object.DestroyImmediate(group);

            var levels = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
            foreach (var item in root.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if (item.name.StartsWith("COL_", StringComparison.Ordinal))
                {
                    AddCollider(item.gameObject);
                    continue;
                }
                var renderer = item.GetComponent<MeshRenderer>();
                if (renderer == null) continue;
                if (material != null) renderer.sharedMaterial = material;
                for (int level = 0; level < 3; level++)
                    if (item.name.EndsWith("_LOD" + level, StringComparison.Ordinal))
                        levels[level].Add(renderer);
            }

            if (levels[0].Count > 0)
            {
                var lods = new LOD[3];
                for (int level = 0; level < 3; level++)
                    lods[level] = new LOD(Switch[level], levels[level].ToArray());
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
            }

            var entry = ReadEntry(Path.GetFileNameWithoutExtension(assetPath));
            if (entry != null && entry.dynamic)
            {
                var body = root.AddComponent<Rigidbody>();
                body.mass = entry.mass;
                body.interpolation = RigidbodyInterpolation.Interpolate;
            }
        }

        static Entry ReadEntry(string name)
        {
            if (!File.Exists(CatalogPath)) return null;
            var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(CatalogPath));
            return catalog?.models?.FirstOrDefault(model => model.name == name);
        }

        /// <summary>COL_Box, COL_Sphere, COL_Capsule, COL_Hull (convex) or COL_Mesh (static only).</summary>
        static void AddCollider(GameObject item)
        {
            var filter = item.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            var mesh = filter.sharedMesh;
            var bounds = mesh.bounds;
            var kind = item.name.Split('_')[1];
            var renderer = item.GetComponent<MeshRenderer>();
            if (renderer != null) UnityEngine.Object.DestroyImmediate(renderer);
            UnityEngine.Object.DestroyImmediate(filter);

            switch (kind)
            {
                case "Box":
                    var box = item.AddComponent<BoxCollider>();
                    box.center = bounds.center;
                    box.size = bounds.size;
                    break;
                case "Sphere":
                    var sphere = item.AddComponent<SphereCollider>();
                    sphere.center = bounds.center;
                    sphere.radius = bounds.extents.x;
                    break;
                case "Capsule":
                    var size = bounds.size;
                    var axis = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
                    var capsule = item.AddComponent<CapsuleCollider>();
                    capsule.center = bounds.center;
                    capsule.direction = axis;
                    capsule.height = size[axis];
                    capsule.radius = bounds.extents[(axis + 1) % 3];
                    break;
                default:
                    var collider = item.AddComponent<MeshCollider>();
                    collider.convex = kind == "Hull";
                    mesh.SetPreBakeCollisionMesh(collider.convex, true);
                    collider.sharedMesh = mesh;
                    break;
            }
        }
    }
}
