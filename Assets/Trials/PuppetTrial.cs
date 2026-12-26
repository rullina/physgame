#if PHYSGAME_TRIALS
#if PHYS_PM
using System.Collections.Generic;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using RootMotion.Dynamics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // A second explorer stands across the crate from Meadow's native player.
    // PuppetMaster drives the partner. Our contact rule selects when to release the pins.
    [DefaultExecutionOrder(180)]
    public sealed class PuppetTrial : MonoBehaviour
    {
        static readonly string[] Parts = {
            "Torso", "Head", "Arm L", "Forearm L", "Leg L", "Shin L",
            "Arm R", "Forearm R", "Leg R", "Shin R"
        };
        static readonly string[] Bones = {
            "Hips", "Head", "LeftUpperArm", "LeftLowerArm", "LeftUpperLeg", "LeftLowerLeg",
            "RightUpperArm", "RightLowerArm", "RightUpperLeg", "RightLowerLeg"
        };
        readonly Transform[] skin = new Transform[Parts.Length];
        readonly Quaternion[] rest = new Quaternion[Parts.Length];
        readonly Rigidbody[] bodies = new Rigidbody[Parts.Length];
        ExplorerRagdoll player, partner;
        BoxDemo demo;
        OrbitCamera orbit;
        Collider floor;
        Rigidbody crate;
        PuppetMaster puppet;
        Vector3 home, hipOffset, shot;
        bool firm, released, ready, fell;
        float contactSpeed, peakLean, timeSinceHit, retryHint;
        string previous = "";
        float Threshold => firm ? 5f : 1.6f;

        Vector3 Ground(Vector3 at)
        {
            at.y = 20;
            return floor.Raycast(new Ray(at, Vector3.down), out var hit, 40)
                ? hit.point : new Vector3(at.x, 0, at.z);
        }

        void Start()
        {
            player = FindAnyObjectByType<ExplorerRagdoll>();
            demo = FindAnyObjectByType<BoxDemo>();
            orbit = FindAnyObjectByType<OrbitCamera>();
            floor = GameObject.Find("Pasture")?.GetComponent<Collider>();
            if (!player || !player.Rigged || !demo || !demo.Box || !orbit || !floor)
            {
                Debug.LogError("[Puppet] Meadow needs the native explorer, pasture, orbit and crate.");
                enabled = false;
                return;
            }

            home = Ground(new Vector3(1.85f, 0, .2f));
            if (!BuildPartner())
            {
                Debug.LogError("[Puppet] Could not activate the ten Explorer muscles.");
                if (partner) Destroy(partner.gameObject);
                enabled = false;
                return;
            }
            crate = demo.Box;
            // Keep the original crate and native reset routine. Hide the box lesson and arrows.
            crate.transform.SetParent(null, true);
            demo.gameObject.SetActive(false);
            crate.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            ready = true;
            ResetPair();
            Debug.Log($"[Puppet] Active {puppet.muscles.Length} muscles, partner {partner.Look}, crate {crate.mass} kg");
        }

        static Transform Child(Transform parent, string label)
        {
            var item = new GameObject(label).transform;
            item.SetParent(parent, false);
            return item;
        }

        bool BuildPartner()
        {
            // Use the project's actual collider sizes, masses, joint limits, skeleton and costume.
            // The partner never runs native locomotion, upright assist or animation.
            partner = new GameObject("Puppet partner").AddComponent<ExplorerRagdoll>();
            partner.enabled = false;
            var seed = Child(partner.transform, "Palette");
            seed.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                player.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
            partner.Build(seed, home);
            if (!partner.Rigged) return false;
            partner.NextExplorer();
            partner.NextOutfit();
            var model = partner.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!model) return false;
            Transform root = model.transform;
            while (root.parent != partner.transform) root = root.parent;
            var lookup = new Dictionary<string, Transform>();
            foreach (var bone in root.GetComponentsInChildren<Transform>(true)) lookup[bone.name] = bone;
            for (int i = 0; i < Parts.Length; i++)
            {
                var part = partner.transform.Find(Parts[i]);
                if (!part || !lookup.TryGetValue(Bones[i], out skin[i])) return false;
                bodies[i] = part.GetComponent<Rigidbody>();
                rest[i] = skin[i].rotation;
                // Discard the original torso/head hit listeners before installing ours.
                foreach (var listener in part.GetComponents<MonoBehaviour>()) Destroy(listener);
            }
            // NextExplorer creates the replacement model at its unrotated local origin.
            hipOffset = skin[0].position - root.position - (bodies[0].position - home);
            partner.Teleport(home, -90);
            var physical = Child(partner.transform, "PuppetMaster");
            var target = Child(partner.transform, "Standing pose");
            physical.position = target.position = home;
            puppet = physical.gameObject.AddComponent<PuppetMaster>();
            puppet.targetRoot = target;
            puppet.mode = PuppetMaster.Mode.Active;
            puppet.fixTargetTransforms = false;
            puppet.mappingWeight = 0; // Skin reads the interpolated bodies. The standing pose stays separate.
            puppet.angularPinning = true;
            puppet.angularLimits = true;
            puppet.internalCollisions = false;
            puppet.updateJointAnchors = false;
            puppet.pinPow = 1;
            puppet.pinDistanceFalloff = 4;
            puppet.muscleSpring = 16;
            puppet.solverIterationCount = 18;
            puppet.visualizeTargetPose = false;
            puppet.muscles = new Muscle[Parts.Length];
            var parents = new Dictionary<Rigidbody, Transform>();
            for (int i = 0; i < Parts.Length; i++)
            {
                var rb = bodies[i];
                rb.transform.SetParent(physical, true);
                var joint = rb.GetComponent<ConfigurableJoint>();
                if (i == 0)
                {
                    joint = rb.gameObject.AddComponent<ConfigurableJoint>();
                    joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Free;
                    joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Free;
                }
                Transform parent = target;
                if (!joint || (i > 0 && !parents.TryGetValue(joint.connectedBody, out parent))) return false;
                var pose = Child(parent, Parts[i]);
                pose.SetPositionAndRotation(rb.position, rb.rotation);
                parents.Add(rb, pose);
                puppet.muscles[i] = new Muscle { joint = joint, target = pose, ignoreTargetVelocity = true };
                rb.gameObject.AddComponent<Impact>().owner = this;
            }
            Physics.SyncTransforms();
            SetStrength(1);
            puppet.Start();
            if (!puppet.initiated || !puppet.isActive) return false;
            foreach (var rb in bodies) if (rb.isKinematic) return false;
            return true;
        }

        void SetStrength(float t)
        {
            puppet.pinWeight = .17f * t * t;
            puppet.muscleWeight = Mathf.Lerp(.015f, 1, t);
            puppet.muscleDamper = Mathf.Lerp(.6f, 7, t);
        }

        void ResetPair()
        {
            demo.Place(0);
            puppet.targetRoot.position = home;
            partner.Teleport(home, -90);
            SetStrength(1);
            orbit.Subject = bodies[0].transform;
            orbit.Distance = 3.45f;
            orbit.Snap(0, 12);
            peakLean = contactSpeed = retryHint = 0;
            timeSinceHit = 10;
            released = fell = false;
            shot = Vector3.zero;
        }

        void Update()
        {
            if (!ready) return;
            var key = Keyboard.current;
            var pad = Gamepad.current;
            bool compare = key != null && key.bKey.wasPressedThisFrame;
            if (compare || (key != null && (key.rKey.wasPressedThisFrame || key.digit1Key.wasPressedThisFrame ||
                    key.digit2Key.wasPressedThisFrame || key.digit3Key.wasPressedThisFrame)) ||
                (pad != null && pad.selectButton.wasPressedThisFrame))
            {
                if (contactSpeed > 0)
                    previous = $"Last {(firm ? "firm" : "soft")}   {contactSpeed:0.0} m/s   {peakLean:0}°";
                if (compare) firm = !firm;
                ResetPair();
                return;
            }
            if ((key != null && key.gKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame))
            {
                var gap = crate.position - player.Feet;
                var direction = Vector3.ProjectOnPlane(gap, Vector3.up);
                if (direction.magnitude < 1.8f && Mathf.Abs(gap.y) < 1.45f && !player.Limp)
                    shot = direction.normalized * 3.5f + Vector3.up * 2.9f;
                else retryHint = Time.time + 1.5f;
            }
        }

        sealed class Impact : MonoBehaviour
        {
            public PuppetTrial owner;
            void OnCollisionEnter(Collision hit)
            {
                if (owner && hit.rigidbody && hit.contactCount > 0) owner.Contact(hit);
            }
        }

        void Contact(Collision hit)
        {
            if (!ready || released || (hit.rigidbody != crate && !hit.rigidbody.transform.IsChildOf(player.transform)))
                return;
            float speed = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, hit.GetContact(0).normal));
            if (speed < .35f || (timeSinceHit < .45f && speed <= contactSpeed)) return;
            if (timeSinceHit >= .45f) peakLean = 0;
            timeSinceHit = 0;
            contactSpeed = speed;
            released = speed >= Threshold;
            fell = false;
            SetStrength(released ? 0 : .4f);
            Debug.Log($"[Puppet] {hit.rigidbody.name} {speed:0.00} m/s, threshold {Threshold}, release {released}");
        }

        void FixedUpdate()
        {
            if (!ready) return;
            if (shot != Vector3.zero)
            {
                crate.AddForce(shot, ForceMode.VelocityChange);
                shot = Vector3.zero;
            }
            float before = timeSinceHit;
            timeSinceHit += Time.fixedDeltaTime;
            var hips = bodies[0];
            if (hips.position.y < -2.8f || crate.position.y < -2.8f || (hips.position - home).sqrMagnitude > 49)
            {
                ResetPair();
                return;
            }
            if (contactSpeed <= 0) return;
            float tilt = Vector3.Angle(hips.rotation * Vector3.up, Vector3.up);
            peakLean = Mathf.Max(peakLean, tilt);
            if (tilt >= 60) fell = true;
            if (!released)
            {
                SetStrength(Mathf.Lerp(.4f, 1, timeSinceHit / .35f));
                return;
            }

            // Leave a full second for the fall. Rise at the landing point rather than pulling
            // the partner across the ground to the starting mark.
            if (before < 1 && timeSinceHit >= 1)
                puppet.targetRoot.position = Ground(hips.position);
            float t = Mathf.InverseLerp(1.15f, 2.15f, timeSinceHit);
            SetStrength(Mathf.SmoothStep(0, 1, t));
            if (t >= 1 && tilt < 22)
            {
                released = false;
                Debug.Log($"[Puppet] Upright after {timeSinceHit:0.00} s, peak {peakLean:0} degrees");
            }
            else if (timeSinceHit > 4) ResetPair();
        }

        void LateUpdate()
        {
            if (!ready) return;
            var hips = bodies[0].transform;
            skin[0].position = hips.position + hips.rotation * hipOffset;
            for (int i = 0; i < skin.Length; i++)
                skin[i].rotation = bodies[i].transform.rotation * rest[i];
        }

        void OnGUI()
        {
            if (!ready || Event.current.type != EventType.Repaint) return;
            var saved = GUI.matrix;
            MeadowUi.Begin(out float w, out float h);
            float x = w - 304;
            var color = released ? new Color(1, .55f, .4f) : MeadowUi.Green;
            string state = released ? (timeSinceHit >= 1.15f ? "RISING" : fell ? "DOWN" : "YIELDING")
                : contactSpeed <= 0 ? "READY" : fell ? "BACK UP" : "HELD";
            MeadowUi.Plate(new Rect(x, 16, 288, 122));
            MeadowUi.Head(new Rect(x + 12, 23, 260, 28), $"PUPPETMASTER   /   {state}", 22, color);
            MeadowUi.Text(new Rect(x + 12, 54, 264, 20),
                $"{(firm ? "Firm" : "Soft")} stance   ·   Release at {Threshold:0.0} m/s", 16, MeadowUi.Paper);
            MeadowUi.Text(new Rect(x + 12, 81, 264, 21),
                $"Hit   {contactSpeed:0.0} m/s       Peak lean   {peakLean:0}°", 16, MeadowUi.Paper);
            MeadowUi.Text(new Rect(x + 12, 106, 264, 21),
                previous.Length > 0 ? previous : "Try the same kick in both stances", 15, MeadowUi.Muted);
            string hint = retryHint > Time.time ? "Move closer to the crate or press R" :
                "G  Kick crate      B  Switch stance + reset      R  Retry";
            float width = Mathf.Min(490, w - 16);
            var area = new Rect((w - width) / 2, h - 78, width, 60);
            MeadowUi.Fill(area, MeadowUi.Ink);
            MeadowUi.Text(new Rect(area.x, area.y + 6, width, 25), hint, 18, MeadowUi.Paper, TextAnchor.MiddleCenter);
            MeadowUi.Text(new Rect(area.x, area.y + 31, width, 23), "WASD  Move      Shift  Sprint into your partner",
                15, MeadowUi.Muted, TextAnchor.MiddleCenter);
            GUI.matrix = saved;
        }

        void OnDestroy()
        {
            if (partner) Destroy(partner.gameObject);
            if (demo && crate)
            {
                crate.transform.SetParent(demo.transform, true);
                demo.gameObject.SetActive(true);
                demo.Place(0);
            }
        }
    }
}
#endif

#endif
