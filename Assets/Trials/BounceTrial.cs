#if PHYSGAME_TRIALS
using System.Collections.Generic;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Run after Meadow has handled its reset and written this step's ragdoll poses.
    [DefaultExecutionOrder(150)]
    public sealed class BounceTrial : MonoBehaviour
    {
        const float Radius = .36f, Windup = .78f;
        ExplorerRagdoll hero;
        OrbitCamera orbit;
        Collider ground;
        BoxDemo demo;
        Rigidbody ball, torso;
        ConfigurableJoint thigh, knee, arm;
        PhysicsMaterial rubber;
        Transform squash;
        MeshFilter cover;
        Mesh gold, teal;
        bool soft, winding;
        float charge, buffered, swing, pulse, squeeze, retry;
        Vector3 axis = Vector3.up;
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Start()
        {
            demo = FindAnyObjectByType<BoxDemo>();
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            orbit = FindAnyObjectByType<OrbitCamera>();
            ground = GameObject.Find("Pasture")?.GetComponent<Collider>();
            if (!hero || !orbit || !ground || !demo || !demo.Box)
            {
                Debug.LogError("Bounce needs the Meadow movement test and its starting crate.");
                enabled = false;
                return;
            }
            torso = hero.transform.Find("Torso").GetComponent<Rigidbody>();
            thigh = hero.transform.Find("Leg R")?.GetComponent<ConfigurableJoint>();
            knee = hero.transform.Find("Shin R")?.GetComponent<ConfigurableJoint>();
            arm = hero.transform.Find("Arm L")?.GetComponent<ConfigurableJoint>();

            // The movement test suppresses its own help while it still has the demo reference.
            demo.gameObject.SetActive(false);
            var item = new GameObject("Meadow ball");
            rubber = new PhysicsMaterial("Ball rubber")
            {
                staticFriction = .55f, dynamicFriction = .38f,
                bounceCombine = PhysicsMaterialCombine.Maximum
            };
            var shape = item.AddComponent<SphereCollider>();
            shape.radius = Radius;
            shape.sharedMaterial = rubber;
            ball = item.AddComponent<Rigidbody>();
            ball.mass = 2.4f;
            ball.interpolation = RigidbodyInterpolation.Interpolate;
            ball.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            ball.maxAngularVelocity = 38;
            ball.angularDamping = 1.6f;
            ball.solverIterations = 12;
            ball.solverVelocityIterations = 6;
            item.AddComponent<BallImpact>().Owner = this;

            squash = new GameObject("Compression").transform;
            squash.SetParent(item.transform, false);
            cover = new GameObject("Stitched panels").AddComponent<MeshFilter>();
            cover.transform.SetParent(squash, false);
            cover.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                ground.GetComponent<MeshRenderer>().sharedMaterial;
            gold = Panels(false);
            teal = Panels(true);
            SetBounce(false);
            ResetPair();
        }

        void SetBounce(bool low)
        {
            soft = low;
            rubber.bounciness = low ? .23f : .84f;
            cover.sharedMesh = low ? teal : gold;
            ball.WakeUp();
        }

        void ResetPair()
        {
            orbit.Subject = ball.transform;
            orbit.Distance = 4.7f;
            orbit.Snap(hero.Facing - 48, 15);
            Recall(false);
        }

        // Try successive patches of grass around the explorer. Never spawn inside another collider.
        void Recall(bool drop)
        {
            CancelKick();
            swing = pulse = 0;
            ball.gameObject.SetActive(false);
            for (int i = 0; i < 12; i++)
            {
                int step = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
                var direction = Quaternion.Euler(0, hero.Facing + 30 * step, 0) * Vector3.forward;
                var at = hero.Feet + direction * 1.18f;
                var ray = new Ray(new Vector3(at.x, 20, at.z), Vector3.down);
                if (!ground.Raycast(ray, out var hit, 40) || hit.normal.y < .65f ||
                    Mathf.Abs(hit.point.y - hero.Feet.y) > 2f) continue;
                var rest = hit.point + hit.normal * (Radius + .025f);
                var start = rest + Vector3.up * (drop ? 1.12f : 0);
                if (Physics.CheckCapsule(rest, start, Radius, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) continue;
                ball.transform.SetPositionAndRotation(start, Quaternion.Euler(22, 10, 47));
                ball.gameObject.SetActive(true);
                ball.linearVelocity = ball.angularVelocity = Vector3.zero;
                ball.WakeUp();
                return;
            }
            retry = .35f;
        }

        void CancelKick()
        {
            winding = false;
            buffered = charge = 0;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelKick();
        }

        void Update()
        {
            if (!ball || !hero) return;
            // MeadowMovementTest.Go also calls Place on the hidden crate after a fall or reset.
            if (orbit.Subject == demo.Box.transform) ResetPair();
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            if ((keys != null && keys.bKey.wasPressedThisFrame) ||
                (pad != null && pad.leftShoulder.wasPressedThisFrame)) SetBounce(!soft);
            if ((keys != null && keys.eKey.wasPressedThisFrame) ||
                (pad != null && pad.buttonWest.wasPressedThisFrame)) Recall(true);
            if (!ball.gameObject.activeSelf)
            {
                retry -= Time.deltaTime;
                if (retry <= 0) Recall(false);
                return;
            }
            var p = ball.position;
            if (p.y < -2.8f || Mathf.Abs(p.x) > 18.5f || p.z < -13.5f || p.z > 17)
            {
                Recall(false);
                return;
            }
            if (hero.Limp || hero.Rising)
            {
                CancelKick();
                return;
            }
            bool pressed = (keys != null && keys.gKey.wasPressedThisFrame) ||
                           (pad != null && pad.rightShoulder.wasPressedThisFrame);
            bool held = (keys != null && keys.gKey.isPressed) || (pad != null && pad.rightShoulder.isPressed);
            if (pressed && swing <= 0)
            {
                winding = true;
                buffered = charge = 0;
            }
            if (!winding) return;
            if (held) charge = Mathf.Min(1, charge + Time.deltaTime / Windup);
            else
            {
                winding = false;
                buffered = .14f;
            }
        }

        bool Reach(out Vector3 direction)
        {
            var gap = ball.position - hero.Feet;
            direction = new Vector3(gap.x, 0, gap.z);
            if (direction.sqrMagnitude < .04f || direction.sqrMagnitude > 1.45f * 1.45f ||
                gap.y < -.16f || gap.y > 1.1f) return false;
            var ray = ball.position - torso.worldCenterOfMass;
            int count = Physics.RaycastNonAlloc(torso.worldCenterOfMass, ray.normalized, hits,
                ray.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!hits[i].rigidbody) return false;
            return true;
        }

        void FixedUpdate()
        {
            if (!ball || !ball.gameObject.activeSelf || hero.Limp || hero.Rising) return;
            if (buffered > 0)
            {
                buffered -= Time.fixedDeltaTime;
                if (Reach(out var away))
                {
                    away.Normalize();
                    float run = Mathf.Clamp(Vector3.Dot(hero.Velocity, away), 0, 6);
                    float forward = 2.55f + 3.15f * charge + .4f * run;
                    float loft = 1.7f + 4.35f * charge;
                    var impulse = ball.mass * (away * forward + Vector3.up * loft);
                    ball.AddForceAtPosition(impulse, ball.worldCenterOfMass - Vector3.up * .06f, ForceMode.Impulse);
                    torso.AddForce(-impulse, ForceMode.Impulse);
                    Compress(away, forward);
                    swing = .23f;
                    buffered = 0;
                }
            }

            // Blend into the active ragdoll's own pose. Its joints and contact limits still apply.
            if (winding || swing > 0)
            {
                float blend = winding ? charge : Mathf.SmoothStep(0, 1, swing / .18f);
                if (thigh) thigh.targetRotation = Quaternion.Slerp(thigh.targetRotation,
                    Quaternion.Euler(winding ? -31 : 62, 0, 0), blend);
                if (knee) knee.targetRotation = Quaternion.Slerp(knee.targetRotation,
                    Quaternion.Euler(winding ? -65 : 0, 0, 0), blend);
                if (arm) arm.targetRotation = Quaternion.Slerp(arm.targetRotation,
                    Quaternion.Euler(winding ? -30 : 38, 0, 40), blend);
                swing -= Time.fixedDeltaTime;
            }
        }

        sealed class BallImpact : MonoBehaviour
        {
            public BounceTrial Owner;
            void OnCollisionEnter(Collision hit)
            {
                if (!Owner || hit.contactCount == 0) return;
                var normal = hit.GetContact(0).normal;
                Owner.Compress(normal, Mathf.Abs(Vector3.Dot(normal, hit.relativeVelocity)));
            }
        }

        void Compress(Vector3 normal, float speed)
        {
            if (speed < 1.15f) return;
            axis = normal;
            squeeze = Mathf.Min(.22f, speed * .031f);
            pulse = .18f;
        }

        // Deform the mesh along the actual impact normal. The collider stays spherical.
        void LateUpdate()
        {
            if (!ball) return;
            pulse = Mathf.Max(0, pulse - Time.deltaTime);
            float t = pulse / .18f;
            float y = 1 - squeeze * t * Mathf.Cos((1 - t) * Mathf.PI * 2.5f);
            float width = 1 / Mathf.Sqrt(y);
            squash.rotation = Quaternion.FromToRotation(Vector3.up, axis);
            squash.localScale = new Vector3(width, y, width);
            cover.transform.rotation = ball.transform.rotation;
        }

        void OnGUI()
        {
            if (!ball || !hero || Event.current.type != EventType.Repaint) return;
            MeadowUi.Begin(out float width, out float height);
            float x = (width - 596) * .5f, y = height - 66;
            MeadowUi.Plate(new Rect(x, y, 596, 50));
            MeadowUi.Head(new Rect(x + 15, y, 92, 50), soft ? "SOFT" : "SPRINGY",
                23, soft ? new Color(.32f, .93f, .88f) : MeadowUi.Amber, TextAnchor.MiddleLeft);
            string kick = winding ? "Release G to kick" : "Tap or hold G to kick";
            MeadowUi.Text(new Rect(x + 112, y, 482, 50),
                kick + "     B  bounce     E  recall     Space  jump",
                17, MeadowUi.Paper, TextAnchor.MiddleLeft);
        }

        void OnDestroy()
        {
            if (ball) Destroy(ball.gameObject);
            if (gold) Destroy(gold);
            if (teal) Destroy(teal);
            if (rubber) Destroy(rubber);
            if (demo && demo.Box && orbit)
            {
                demo.gameObject.SetActive(true);
                orbit.Subject = demo.Box.transform;
            }
        }

        // Sunlit cloth panels, narrow piping and concentric valve caps. Use Meadow's vertex colors.
        static Mesh Panels(bool low)
        {
            Color Dye(int rgb) => new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f,
                (rgb & 255) / 255f).linear;
            Color main = Dye(low ? 0x20DCC6 : 0xFFCF19), edge = Dye(low ? 0x066C95 : 0xF05836);
            Color cream = Dye(0xFFF6DA), ink = Dye(0x13364B);
            var points = new List<Vector3>();
            var colors = new List<Color>();
            var indices = new List<int>();
            Vector3 Point(float longitude, float latitude)
            {
                float a = longitude * Mathf.Deg2Rad, b = latitude * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b),
                    Mathf.Cos(a) * Mathf.Cos(b)) * Radius;
            }
            float[] meridians = { 0, 2, 16, 30, 44, 58, 60 };
            float[] latitudes = { -90, -82, -75, -71, -60, -48, -36, -24, -12, 0,
                12, 24, 36, 48, 60, 71, 75, 82, 90 };
            for (int panel = 0; panel < 6; panel++)
            for (int i = 0; i < meridians.Length - 1; i++)
            for (int j = 0; j < latitudes.Length - 1; j++)
            {
                float a = panel * 60 + meridians[i], b = panel * 60 + meridians[i + 1];
                float c = latitudes[j], d = latitudes[j + 1];
                float latitude = Mathf.Abs((c + d) * .5f);
                var dye = latitude > 82 ? ink : latitude > 75 ? cream : latitude > 71 ? edge :
                    i == 0 || i == 5 ? edge : panel % 3 == 1 ? cream : main;
                int first = points.Count;
                points.Add(Point(a, c));
                points.Add(Point(b, c));
                points.Add(Point(b, d));
                points.Add(Point(a, d));
                for (int k = 0; k < 4; k++) colors.Add(dye);
                if (c > -90) { indices.Add(first); indices.Add(first + 1); indices.Add(first + 2); }
                if (d < 90) { indices.Add(first); indices.Add(first + 2); indices.Add(first + 3); }
            }
            var mesh = new Mesh { name = low ? "Lagoon" : "Sunflower" };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}

#endif
