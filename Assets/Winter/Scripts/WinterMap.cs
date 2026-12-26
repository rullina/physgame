using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Winter
{
    /// <summary>
    /// Builds the winter map from code, in the editor and in play mode, so the scene file stays small and
    /// the map can be changed by changing numbers. Nothing it creates is saved into the scene.
    /// </summary>
    [ExecuteAlways]
    public sealed class WinterMap : MonoBehaviour
    {
        const string KitFolder = "Assets/Art/World/Models/";

        static readonly string[] KitNames =
        {
            "Barrel", "CrateSmall", "CrateLarge", "Sack", "Lantern", "Signpost", "LogFallen", "LogRound",
            "RockSpire", "RockLarge", "RopeCoil", "DeadTree"
        };

        public Shader surface, skyShader;
        public Texture2D detail;
        public Material explorerPaint;
        public GameObject[] kit;
        /// <summary>Parked at the camp on Play.</summary>
        public GameObject truck;

        /// <summary>Everything built for the map hangs from this object.</summary>
        public Transform Root { get; private set; }
        /// <summary>The ground, road, ice and bridge: what a camera must not pass through.</summary>
        public Transform Ground { get; private set; }

        readonly List<Material> materials = new List<Material>();
        Material ground, ice, snowy;

        void OnEnable() => Build();
        void OnDisable() => Clear();

        public void Build()
        {
            Clear();
            FindAssets();
            if (!surface || !skyShader)
            {
                Debug.LogError("Winter map needs its two shaders.");
                return;
            }

            ground = Paint(0, 0);
            ice = Paint(0, 1);
            snowy = Paint(1, 0);
            Root = Make("Winter map (generated)", null);
            Ground = Make("Ground", Root);
            WinterTerrain.Build(Ground, ground, ice);
            Forest(Make("Trees", Root));
            Rocks(Make("Rocks", Root));
            Fences(Make("Fences", Root));
            Camp(Make("Camp", Root));
            Landmarks(Make("Landmarks", Root));
            Hide(Root);
            Sky();
        }

        void Clear()
        {
            if (Root)
            {
                // Only meshes made here carry DontSave; kit meshes are assets and stay.
                foreach (var filter in Root.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh && (filter.sharedMesh.hideFlags & HideFlags.DontSave) != 0 &&
                        (filter.sharedMesh.hideFlags & HideFlags.NotEditable) == 0)
                        Remove(filter.sharedMesh);
                Remove(Root.gameObject);
                Root = null;
            }
            foreach (var material in materials)
                if (material) Remove(material);
            materials.Clear();
        }

        static void Remove(Object item)
        {
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }

        static Transform Make(string name, Transform parent)
        {
            var item = new GameObject(name);
            if (parent) item.transform.SetParent(parent, false);
            return item.transform;
        }

        static void Hide(Transform item)
        {
            item.gameObject.hideFlags = HideFlags.DontSave;
            for (int i = 0; i < item.childCount; i++) Hide(item.GetChild(i));
        }

        Material Paint(float snow, float gloss)
        {
            var material = new Material(surface) { hideFlags = HideFlags.DontSave, enableInstancing = true };
            material.SetTexture("_Detail", detail);
            material.SetFloat("_Snow", snow);
            material.SetFloat("_Gloss", gloss);
            materials.Add(material);
            return material;
        }

        // Forest: groves on a jittered grid, so there is open snow between them, then trees lining the road
        // where it runs through the forest.
        void Forest(Transform parent)
        {
            var random = new System.Random(11);
            var taken = new List<Vector2>();
            const float step = 8.5f;
            float half = WinterLayout.Half - 12;
            var forest = WinterLayout.Places[1].Position;
            for (float gx = -half; gx < half; gx += step)
                for (float gz = -half; gz < half; gz += step)
                {
                    float x = gx + Range(random, -3.5f, 3.5f), z = gz + Range(random, -3.5f, 3.5f);
                    float grove = Mathf.PerlinNoise(x * .022f + 7.3f, z * .022f + 2.1f);
                    float near = Mathf.Clamp01(1 - new Vector2(x - forest.x, z - forest.z).magnitude / 110);
                    if (grove + near * .28f < .52f) continue;
                    Tree(parent, random, taken, x, z, Range(random, .7f, 1.45f));
                }

            var road = WinterLayout.Road;
            for (int i = 0; i < road.Length; i += 3)
            {
                var here = road[i];
                bool wood = new Vector2(here.x - forest.x, here.z - forest.z).magnitude < 85;
                // A few roadside clumps elsewhere, so no stretch is bare for long.
                if (!wood && i % 33 > 8) continue;
                var along = road[(i + 1) % road.Length] - here;
                along.y = 0;
                var side = Vector3.Cross(Vector3.up, along.normalized);
                foreach (int hand in new[] { -1, 1 })
                {
                    if (!wood && hand != (i / 33 % 2 == 0 ? 1 : -1)) continue;
                    var spot = here + side * (hand * Range(random, 6.8f, 13));
                    Tree(parent, random, taken, spot.x, spot.z, Range(random, .8f, 1.5f));
                }
            }
        }

        void Tree(Transform parent, System.Random random, List<Vector2> taken, float x, float z, float scale)
        {
            if (!WinterLayout.Free(x, z, .9f * scale)) return;
            var here = new Vector2(x, z);
            foreach (var other in taken)
                if ((other - here).sqrMagnitude < 14) return;
            taken.Add(here);
            var kind = random.NextDouble() < .3 ? WinterProps.Kind.Larch : WinterProps.Kind.Pine;
            WinterProps.Spawn(kind, random.Next(3), parent, At(x, z), Range(random, 0, 360), scale, ground);
        }

        void Rocks(Transform parent)
        {
            var random = new System.Random(23);
            float half = WinterLayout.Half - 16;
            for (int i = 0, placed = 0; i < 1500 && placed < 90; i++)
            {
                float x = Range(random, -half, half), z = Range(random, -half, half);
                float scale = Range(random, .5f, 2.2f);
                if (!WinterLayout.Free(x, z, 1.6f * scale)) continue;
                WinterProps.Spawn(WinterProps.Kind.Rock, random.Next(3), parent, At(x, z), Range(random, 0, 360),
                    scale, ground);
                placed++;
            }
        }

        // Marker posts along the road near the camp, round the lake and up to the pass.
        void Fences(Transform parent)
        {
            var road = WinterLayout.Road;
            var marked = new[] { WinterLayout.Places[0], WinterLayout.Places[2], WinterLayout.Places[4] };
            float travelled = 0;
            for (int i = 0; i < road.Length; i++)
            {
                Vector3 here = road[i], next = road[(i + 1) % road.Length];
                travelled += Vector3.Distance(here, next);
                if (travelled < 6) continue;
                bool wanted = false;
                foreach (var place in marked)
                    wanted |= Vector3.Distance(place.Position, here) < 55;
                if (!wanted) continue;
                travelled = 0;
                var along = next - here;
                along.y = 0;
                var side = Vector3.Cross(Vector3.up, along.normalized);
                var spot = here + side * (WinterLayout.RoadWidth * .5f + 1.4f);
                // Where the road doubles back, or the ground drops away, a post would stand in the way or float.
                if (WinterLayout.RoadDistance(spot.x, spot.z) < WinterLayout.RoadWidth * .5f + 1) continue;
                if (Mathf.Abs(WinterLayout.Height(spot.x, spot.z) - here.y) > 2.5f) continue;
                WinterProps.Spawn(WinterProps.Kind.FencePost, 0, parent, At(spot.x, spot.z), 0, 1, ground);
            }
        }

        void Camp(Transform parent)
        {
            var camp = WinterLayout.Places[0];
            Prop(WinterProps.Kind.Cabin, parent, camp, -13, 4, 90, 1);
            Prop(WinterProps.Kind.Mailbox, parent, camp, 6, 9, -90, 1);
            Prop(WinterProps.Kind.Woodpile, parent, camp, -12, -5, 90, 1);
            Prop(WinterProps.Kind.Snowman, parent, camp, -8, 12, 140, 1);
            Kit("Lantern", parent, camp, -7.5f, 1, 90, 1.3f);
            Kit("CrateLarge", parent, camp, -9, -2, 15, 1);
            Kit("CrateSmall", parent, camp, -9.2f, -.6f, 40, 1);
            Kit("CrateSmall", parent, camp, -7.8f, -2.6f, -10, 1);
            Kit("Barrel", parent, camp, -8.6f, 8.4f, 0, 1);
            Kit("Barrel", parent, camp, -9.5f, 9.1f, 30, 1);
            Kit("Sack", parent, camp, -8.2f, 7.4f, 60, 1);
            Kit("RopeCoil", parent, camp, -7, -4, 0, 1);
            Kit("Signpost", parent, camp, 6, 16, 0, 1.25f);
        }

        void Landmarks(Transform parent)
        {
            var pass = WinterLayout.Places[4];
            Prop(WinterProps.Kind.RadioMast, parent, pass, -18, 4, 0, 1);
            Kit("Signpost", parent, pass, 6.5f, 0, 180, 1.25f);
            Kit("RockSpire", parent, pass, -24, -14, 40, 1.7f);
            Kit("RockSpire", parent, pass, -28, -6, 200, 1.1f);

            var forest = WinterLayout.Places[1];
            Kit("LogFallen", parent, forest, -7, -4, 25, 1.4f);
            Kit("LogRound", parent, forest, 7.5f, -7, 70, 1.3f);

            var lake = WinterLayout.Places[2];
            Kit("DeadTree", parent, lake, -9, 8, 0, 1.4f);
            Kit("RockLarge", parent, lake, -11, -9, 120, 1.6f);
            // Two red ice-fishing huts out on the frozen lake.
            var centre = WinterLayout.LakeCentre;
            WinterProps.Spawn(WinterProps.Kind.Cabin, 0, parent, centre + new Vector3(13, .04f, 9), 215, .42f, ground);
            WinterProps.Spawn(WinterProps.Kind.Cabin, 0, parent, centre + new Vector3(-6, .04f, -16), 20, .36f, ground);
        }

        /// <summary>A point beside a place: x to its right, z ahead, kept off the road.</summary>
        static Vector3 Beside(Place place, float right, float ahead, float clearance)
        {
            var turn = Quaternion.Euler(0, place.Facing, 0);
            var spot = place.Position + turn * new Vector3(right, 0, ahead);
            var away = turn * new Vector3(right < 0 ? -1 : 1, 0, 0);
            for (int i = 0; i < 20 && WinterLayout.RoadDistance(spot.x, spot.z) < clearance; i++)
                spot += away;
            return At(spot.x, spot.z);
        }

        void Prop(WinterProps.Kind kind, Transform parent, Place place, float right, float ahead, float turn,
            float scale)
        {
            var spot = Beside(place, right, ahead, WinterLayout.RoadWidth * .5f + WinterProps.Radius(kind) * scale);
            WinterProps.Spawn(kind, 0, parent, spot, place.Facing + turn, scale, ground);
        }

        void Kit(string name, Transform parent, Place place, float right, float ahead, float turn, float scale)
        {
            GameObject model = null;
            if (kit != null)
                foreach (var item in kit)
                    if (item && item.name == name) model = item;
            if (!model) return;
            var spot = Beside(place, right, ahead, WinterLayout.RoadWidth * .5f + 1.2f * scale);
            var copy = Instantiate(model, spot, Quaternion.Euler(0, place.Facing + turn, 0) * model.transform.rotation,
                parent);
            copy.name = name;
            copy.transform.localScale = model.transform.localScale * scale;
            foreach (var renderer in copy.GetComponentsInChildren<MeshRenderer>(true))
                renderer.sharedMaterial = snowy;
        }

        static Vector3 At(float x, float z) => new Vector3(x, WinterLayout.Height(x, z), z);

        static float Range(System.Random random, float low, float high) =>
            low + (high - low) * (float)random.NextDouble();

        // Sun, sky and camera are part of the generated map, so the scene needs nothing else.
        void Sky()
        {
            var sun = Make("Low winter sun", Root).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1, .87f, .7f);
            sun.intensity = 1;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(27, 38, 0);
            var sky = new Material(skyShader) { hideFlags = HideFlags.DontSave };
            materials.Add(sky);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = false; // The shaders draw their own haze.
            // Lit materials, such as the truck's, get the same blue fill and warm bounce as the winter shader.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.4f, .5f, .82f).gamma;
            RenderSettings.ambientEquatorColor = new Color(.32f, .33f, .48f).gamma;
            RenderSettings.ambientGroundColor = new Color(.235f, .158f, .143f).gamma;

            var view = Make("Winter camera", Root).gameObject.AddComponent<Camera>();
            view.tag = "MainCamera";
            view.fieldOfView = 55;
            view.farClipPlane = 1800;
            view.clearFlags = CameraClearFlags.Skybox;
            var camp = WinterLayout.Places[0];
            var from = camp.Position + Quaternion.Euler(0, camp.Facing, 0) * new Vector3(10, 9, -22);
            view.transform.SetPositionAndRotation(from,
                Quaternion.LookRotation(camp.Position + Vector3.up * 2 - from, Vector3.up));
            view.gameObject.AddComponent<AudioListener>();
            Hide(Root);
        }

        // In the editor, fill any missing reference from the project so the scene works as soon as it opens.
        void FindAssets()
        {
#if UNITY_EDITOR
            bool changed = false;
            if (kit == null || kit.Length != KitNames.Length)
            {
                kit = new GameObject[KitNames.Length];
                changed = true;
            }
            for (int i = 0; i < KitNames.Length; i++)
            {
                if (kit[i]) continue;
                kit[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder + KitNames[i] + ".fbx");
                changed |= kit[i];
            }
            if (!truck)
            {
                truck = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Vehicle/Truck.prefab");
                changed |= truck;
            }
            if (changed && !Application.isPlaying) UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
