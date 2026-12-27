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
        Collider terrain;
        int spot;
        float previousStepLimit;

#if !MEADOW_BENCH // The frame-time capture measures the static scene with its own camera.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().name == SceneName)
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
            terrain = MakeSolid(pasture);
            var solid = new HashSet<Collider> { terrain };
            foreach (var name in new[] { "Granite", "Valley walls" })
            {
                var rocks = GameObject.Find(name);
                if (rocks) solid.Add(MakeSolid(rocks));
            }
            var trees = GameObject.Find("Norway spruce");
            if (trees) solid.Add(MakeSolid(trees));
            RemoveStartingShade(pasture.GetComponent<MeshFilter>());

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
            spot = index;
            explorer.Teleport(Ground(Spots[spot]), Spots[spot].Facing);
            orbit.Snap(Spots[spot].CameraYaw, Spots[spot].CameraPitch);
        }

        void Update()
        {
            var keys = Keyboard.current;
            var pad = Gamepad.current;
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
                if (keys.cKey.wasPressedThisFrame) explorer.NextExplorer();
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
