using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Meadow.Movement
{
    /// <summary>Boots the playable Meadow without changing the saved art or the winter scene.</summary>
    public sealed class MeadowMovementTest : MonoBehaviour
    {
        const string SceneName = "Meadow", HeroName = "25+  |  Alpine rescue";

        struct Spot
        {
            public string Name;
            public float X, Z, Facing, CameraYaw, CameraPitch;
        }

        // Positions use the existing terrain. No test geometry is added.
        static readonly Spot[] Spots =
        {
            new Spot { Name = "Meadow", X = -.84f, Z = 0, Facing = 12, CameraYaw = 0, CameraPitch = 8 },
            new Spot { Name = "Gentle slope", X = 7, Z = -.5f, Facing = -90, CameraYaw = -90, CameraPitch = 28 },
            new Spot { Name = "Steep slope", X = -6.5f, Z = 0, Facing = 90, CameraYaw = 90, CameraPitch = 38 }
        };

        ExplorerRagdoll explorer;
        OrbitCamera orbit;
        MeadowGrip grip;
        Collider terrain;
        ValleyPlay valley;
        int spot;
        float previousStepLimit;

#if !MEADOW_BENCH // The frame-time capture measures the static scene with its own camera.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= Play;
            SceneManager.sceneLoaded += Play;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Enter() => Play(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        static void Play(Scene scene, LoadSceneMode load)
        {
            if (scene.name != SceneName) return;
            if (load == LoadSceneMode.Additive && !SceneManager.GetSceneByName("FirstKick").isLoaded) return;
            foreach (var controller in FindObjectsByType<MeadowMovementTest>())
                if (controller.gameObject.scene == scene) return;
            SceneManager.SetActiveScene(scene);
            new GameObject("Meadow play").AddComponent<MeadowMovementTest>();
        }
#endif

        void Start()
        {
            var hero = GameObject.Find(HeroName);
            var view = Camera.main;
            var pasture = GameObject.Find("Pasture");
            if (!hero || !view || !pasture)
            {
                Debug.LogError("Movement test needs the hero, the main camera and the Pasture mesh in Meadow.");
                enabled = false;
                return;
            }

            previousStepLimit = Time.maximumDeltaTime;
            Time.maximumDeltaTime = Mathf.Min(previousStepLimit, .10f);
            MeadowPair.LevelLane(pasture);
            terrain = MakeSolid(pasture);
            var solid = new HashSet<Collider> { terrain };
            foreach (var name in new[] { "Granite", "Valley walls" })
            {
                var rocks = GameObject.Find(name);
                if (rocks) solid.Add(MakeSolid(rocks));
            }
            var trees = GameObject.Find("Norway spruce");
            if (trees) solid.Add(Trunks(trees));
            RemoveStartingShade(pasture.GetComponent<MeshFilter>());
            solid.Add(ContinueRidge(pasture));

            Physics.SyncTransforms();
            var feet = Ground(Spots[0]);
            hero.transform.SetPositionAndRotation(feet, Quaternion.identity);
            explorer = new GameObject("Explorer").AddComponent<ExplorerRagdoll>();
            explorer.Meadow = true;
            explorer.Build(hero.transform, feet);
            explorer.Teleport(feet, Spots[0].Facing);
            orbit = view.gameObject.AddComponent<OrbitCamera>();
            orbit.Meadow = true;
            orbit.Follow(explorer, solid);
            if (trees) orbit.Foliage = trees.GetComponent<MeshRenderer>();
            grip = gameObject.AddComponent<MeadowGrip>();
            grip.Initialise(explorer, orbit, terrain);
            gameObject.AddComponent<MeadowSound>().Begin(explorer, view, grip);
            gameObject.AddComponent<MeadowPair>().Begin(grip, explorer, orbit, terrain);
            valley = gameObject.AddComponent<ValleyPlay>();
            valley.Begin(explorer, orbit, grip, terrain);
            gameObject.AddComponent<MeadowReplay>().Begin(grip, explorer, orbit);
            Go(0);
        }

        void OnDestroy()
        {
            if (previousStepLimit > 0) Time.maximumDeltaTime = previousStepLimit;
        }

        static Collider MakeSolid(GameObject item)
        {
            var collider = item.AddComponent<MeshCollider>();
            collider.sharedMesh = item.GetComponent<MeshFilter>().sharedMesh;
            return collider;
        }

        // MeadowStudio.Fir paints the bark brown and the crowns green. Needles yield to
        // the player and the camera. The trunk mesh still stops both bodies and sight lines.
        static Collider Trunks(GameObject grove)
        {
            var source = grove.GetComponent<MeshFilter>().sharedMesh;
            var colors = source.colors;
            var faces = source.triangles;
            var bark = new List<int>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                var c = colors[faces[i]];
                if (c.g > c.r) continue;
                bark.Add(faces[i]);
                bark.Add(faces[i + 1]);
                bark.Add(faces[i + 2]);
            }
            if (bark.Count == 0) return MakeSolid(grove);
            var mesh = new Mesh { name = "Spruce trunks", indexFormat = source.indexFormat };
            mesh.vertices = source.vertices;
            mesh.SetTriangles(bark, 0);
            var trunks = grove.AddComponent<MeshCollider>();
            trunks.sharedMesh = mesh;
            return trunks;
        }

        // The camera can look past the last grass triangle behind the start. Continue the three
        // dry edges, matching the height and colour of the authored mesh. Keep the lake open.
        Collider ContinueRidge(GameObject pasture)
        {
            const int columns = 116, rows = 16;
            var points = new List<Vector3>();
            var colors = new List<Color>();
            var indices = new List<int>();
            var source = ((MeshCollider)terrain).sharedMesh;
            var triangles = source.triangles;
            var shades = source.colors;
            var ridge = new GameObject("Meadow ridgeline");
            ridge.transform.SetParent(transform, false);
            for (int side = -1; side <= 1; ++side)
            {
                var outwards = side == 0 ? Vector3.back : Vector3.right * side;
                var across = Vector3.Cross(outwards, Vector3.up);
                bool connected = false;
                for (int i = 0; i <= columns; ++i)
                {
                    float f = i * 2f / columns - 1;
                    var edge = (side == 0 ? Vector3.zero : Vector3.forward * 1.6f) +
                        outwards * (side == 0 ? 13.47f : 18.46f) + across * (f * (side == 0 ? 18.5f : 15.1f));
                    var ray = new Ray(edge + Vector3.up * 30, Vector3.down);
                    if (!terrain.Raycast(ray, out var contact, 60))
                    {
                        connected = false;
                        continue;
                    }
                    var color = shades[triangles[contact.triangleIndex * 3]];
                    for (int row = 0; row <= rows; ++row)
                    {
                        float d = row * .68f;
                        var v = contact.point + (outwards + across * f) * d;
                        float noise = Mathf.PerlinNoise(31 + v.x * .23f, 12 + v.z * .18f);
                        v.y += d * (.16f + noise * .31f) - .09f;
                        points.Add(v);
                        var shade = Color.Lerp(color, new Color(.072f, .26f, .059f, .55f), Mathf.Min(1, d * .23f));
                        shade.a = .55f;
                        colors.Add(shade);
                        if (row == 0 || !connected) continue;
                        int a = points.Count - 1, b = a - rows - 1;
                        indices.Add(b - 1); indices.Add(a - 1); indices.Add(a);
                        indices.Add(b - 1); indices.Add(a); indices.Add(b);
                    }
                    connected = true;
                }
            }
            var mesh = new Mesh { name = "Pasture extension" };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            ridge.AddComponent<MeshFilter>().sharedMesh = mesh;
            ridge.AddComponent<MeshRenderer>().sharedMaterial = pasture.GetComponent<MeshRenderer>().sharedMaterial;
            return MakeSolid(ridge);
        }

        // MeadowStudio bakes a contact shadow where the explorer stood. Undo it on a runtime copy.
        static void RemoveStartingShade(MeshFilter filter)
        {
            var mesh = filter.mesh;
            var points = mesh.vertices;
            var colors = mesh.colors;
            if (colors.Length != points.Length) return;
            var rocks = new[] { new Vector3(4.68f, 0, 2.7f), new Vector3(-4.68f, 0, 2.7f) };
            var stones = new[] { new Vector3(3.83f, 0, 1.8f), new Vector3(-3.83f, 0, 1.8f) };
            for (int i = 0; i < points.Length; i++)
            {
                var v = points[i];
                float hero = .3f * Mathf.Exp(-2.7f * (v + Vector3.right * .84f).sqrMagnitude);
                for (int s = -1; s <= 1; s += 2)
                    hero += .64f * Mathf.Exp(-21 * (v - new Vector3(-.84f + .185f * s, 0, .025f)).sqrMagnitude);
                if (hero < .001f) continue;
                float shade = 1 - hero;
                foreach (var p in rocks) shade -= .33f * Mathf.Exp(-.39f * (v - p).sqrMagnitude);
                foreach (var p in stones) shade -= .35f * Mathf.Exp(-1.3f * (v - p).sqrMagnitude);
                if (shade < .02f) continue;
                float gain = (shade + hero) / shade;
                var c = colors[i];
                colors[i] = new Color(c.r * gain, c.g * gain, c.b * gain, c.a);
            }
            mesh.colors = colors;
        }

        // Only the terrain counts. A tree or rock overhead must not become the start.
        Vector3 Ground(Spot at)
        {
            var origin = new Vector3(at.X, 20, at.Z);
            return terrain.Raycast(new Ray(origin, Vector3.down), out var hit, 40)
                ? hit.point
                : new Vector3(at.X, 0, at.Z);
        }

        void Go(int index)
        {
            if (grip) grip.ResetProps();
            spot = index;
            explorer.Teleport(Ground(Spots[spot]), Spots[spot].Facing);
            orbit.Snap(Spots[spot].CameraYaw, Spots[spot].CameraPitch);
            valley?.ResetView(index);
        }

        void Update()
        {
            var keys = orbit.Keys;
            var pad = orbit.Pad;
            if (grip && grip.InReplay)
            {
                if (keys != null && keys.rKey.wasPressedThisFrame || pad != null && pad.selectButton.wasPressedThisFrame)
                    Go(spot);
                return;
            }
            var move = Vector2.zero;
            bool sprint = false, jump = false, flop = false, swap = false, reset = false;
            if (keys != null)
            {
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y += 1;
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y -= 1;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x += 1;
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x -= 1;
                move = Vector2.ClampMagnitude(move, 1);
                sprint = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
                jump = keys.spaceKey.wasPressedThisFrame;
                flop = keys.qKey.wasPressedThisFrame;
                swap = keys.tabKey.wasPressedThisFrame;
                reset = keys.rKey.wasPressedThisFrame;
                if (keys.digit1Key.wasPressedThisFrame) Go(0);
                if (keys.digit2Key.wasPressedThisFrame) Go(1);
                if (keys.digit3Key.wasPressedThisFrame) Go(2);
                if (keys.fKey.wasPressedThisFrame) orbit.AutoFollow = !orbit.AutoFollow;
                if (keys.lKey.wasPressedThisFrame) explorer.Lean = !explorer.Lean;
                if (keys.cKey.wasPressedThisFrame && !valley.Inspecting) explorer.NextExplorer();
                if (keys.xKey.wasPressedThisFrame) explorer.NextOutfit();
            }
            if (pad != null)
            {
                var stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > move.sqrMagnitude) move = stick;
                sprint |= pad.rightTrigger.isPressed || pad.leftStickButton.isPressed;
                jump |= pad.buttonSouth.wasPressedThisFrame;
                flop |= pad.buttonEast.wasPressedThisFrame;
                swap |= pad.buttonNorth.wasPressedThisFrame;
                reset |= pad.selectButton.wasPressedThisFrame;
                if (pad.dpad.left.wasPressedThisFrame) explorer.NextExplorer();
                if (pad.dpad.right.wasPressedThisFrame) explorer.NextOutfit();
            }

            explorer.Wish = Quaternion.Euler(0, orbit.Yaw, 0) * new Vector3(move.x, 0, move.y);
            explorer.Sprint = sprint;
            if (jump) explorer.RequestJump();
            if (flop) explorer.Trip();
            if (swap)
                explorer.Use(explorer.Profile.Name == "Nimble" ? MovementProfile.Heavy() : MovementProfile.Nimble());

            // Water below, or past the edge of the terrain.
            var at = explorer.Feet;
            if (reset || at.y < -2.8f || Mathf.Abs(at.x) > 18.5f || at.z < -13.5f || at.z > 17) Go(spot);
        }
    }
}
