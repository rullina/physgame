using System.Collections.Generic;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Meadow.Movement
{
    /// <summary>
    /// Turns the saved Meadow scene into the first ragdoll movement test when Play starts.
    /// The scene, prefab and mesh assets are not edited.
    /// </summary>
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
            new Spot { Name = "Meadow", X = -.84f, Z = 0, Facing = 16, CameraYaw = 0, CameraPitch = 10 },
            new Spot { Name = "Gentle slope", X = 7, Z = -.5f, Facing = -90, CameraYaw = -90, CameraPitch = 28 },
            new Spot { Name = "Steep slope", X = -6.5f, Z = 0, Facing = 90, CameraYaw = 90, CameraPitch = 38 }
        };

        ExplorerRagdoll explorer;
        OrbitCamera orbit;
        Collider terrain;
        int spot;
        bool help = true;

        /// <summary>Set by a level that handles restarts and draws its own screen. Movement input stays here.</summary>
        public bool Guided { get; set; }
        public ExplorerRagdoll Explorer => explorer;
        public OrbitCamera Orbit => orbit;
        /// <summary>Colliders that the camera does not pass through.</summary>
        public HashSet<Collider> Solid => blockers;
        HashSet<Collider> blockers;

#if !MEADOW_BENCH // The frame-time capture measures the static scene with its own camera.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().name == SceneName)
                new GameObject("Movement test").AddComponent<MeadowMovementTest>();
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

            terrain = MakeSolid(pasture);
            var solid = blockers = new HashSet<Collider> { terrain };
            foreach (var name in new[] { "Granite", "Valley walls" })
            {
                var rocks = GameObject.Find(name);
                if (rocks) solid.Add(MakeSolid(rocks));
            }
            // Trees stop the explorer but not the camera, so foliage does not make it jump.
            var trees = GameObject.Find("Norway spruce");
            if (trees) MakeSolid(trees);
            RemoveStartingShade(pasture.GetComponent<MeshFilter>());

            Physics.SyncTransforms();
            var feet = Ground(Spots[0]);
            hero.transform.SetPositionAndRotation(feet, Quaternion.identity);
            explorer = new GameObject("Explorer").AddComponent<ExplorerRagdoll>();
            explorer.Build(hero.transform, feet);
            explorer.Teleport(feet, Spots[0].Facing);
            orbit = view.gameObject.AddComponent<OrbitCamera>();
            orbit.Follow(explorer, solid);
            orbit.Snap(Spots[0].CameraYaw, Spots[0].CameraPitch);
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
                if (!Guided && keys.digit1Key.wasPressedThisFrame) Go(0);
                if (!Guided && keys.digit2Key.wasPressedThisFrame) Go(1);
                if (!Guided && keys.digit3Key.wasPressedThisFrame) Go(2);
                if (keys.fKey.wasPressedThisFrame) orbit.AutoFollow = !orbit.AutoFollow;
                if (keys.lKey.wasPressedThisFrame) explorer.Lean = !explorer.Lean;
                if (keys.hKey.wasPressedThisFrame) help = !help;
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
            if (flop) explorer.Flop();
            if (swap)
                explorer.Use(explorer.Profile.Name == "Nimble" ? MovementProfile.Heavy() : MovementProfile.Nimble());

            // Water below, or past the edge of the terrain.
            var at = explorer.Feet;
            if (!Guided && (reset || at.y < -2.8f || Mathf.Abs(at.x) > 18.5f || at.z < -13.5f || at.z > 17)) Go(spot);
        }

        void OnGUI()
        {
            if (!explorer || Guided) return;
            GUI.skin.font = MeadowUi.Body;
            var velocity = explorer.Velocity;
            velocity.y = 0;
            string state = explorer.Limp ? "flopped"
                : explorer.Rising ? "getting up"
                : explorer.Grounded ? $"slope {explorer.SlopeAngle:0}°"
                : "in the air";
            string text = $"{explorer.Profile.Name}   {velocity.magnitude:0.0} m/s   {state}" +
                          $"   last landing {explorer.LastImpact:0.0} m/s   {Spots[spot].Name}";
            if (help)
                text += "\nWASD move, Shift sprint, Space jump, Q flop" +
                        "\nClick to look with the mouse, Esc to release, wheel to zoom" +
                        "\nTab nimble or heavy.  1 meadow, 2 gentle slope, 3 steep slope, R restart" +
                        (explorer.Rigged ? $"\nC him or her, X outfit ({explorer.Look})" : "") +
                        $"\nF camera follow ({(orbit.AutoFollow ? "on" : "off")}), " +
                        $"L lean ({(explorer.Lean ? "on" : "off")}), H hide this";
            var style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft, fontSize = 15, padding = new RectOffset(10, 10, 8, 8)
            };
            var content = new GUIContent(text);
            var size = style.CalcSize(content);
            GUI.Box(new Rect(12, 12, size.x, size.y), content, style);
        }
    }
}
