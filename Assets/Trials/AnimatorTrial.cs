#if PHYSGAME_TRIALS
#if PHYS_RA
using System;
using System.Collections.Generic;
using FIMSpace.FProceduralAnimation;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;
using Bone = FIMSpace.FProceduralAnimation.ERagdollBoneID;
using Chain = FIMSpace.FProceduralAnimation.ERagdollChainType;
using Shape = FIMSpace.FProceduralAnimation.RagdollChainBone.EColliderType;

namespace Physgame.Trials
{
    [DefaultExecutionOrder(180)]
    public sealed class AnimatorTrial : MonoBehaviour
    {
        const float Mass = 56f;
        static readonly float[] Speeds = { .8f, 1.65f, 2.65f };
        readonly Dictionary<string, Transform> rig = new();
        readonly List<Collider> shapes = new();
        GameObject subject;
        Collider pasture;
        Rigidbody crate, pelvis, chest;
        Transform player;
        RagdollAnimator2 animator;
        OrbitCamera orbit;
        Vector3 upright;
        float peakLean;
        bool firm;
        float Threshold => firm ? 5f : 1.6f;
        int level = 1;
        float readyAt, riseAt, queuedSpeed;
        bool down, hidden, contactFall, blocked;
        string last, error;

        sealed class Contact : MonoBehaviour
        {
            public AnimatorTrial Owner;
            void OnCollisionEnter(Collision hit)
            {
                if (Owner && Owner.isActiveAndEnabled) Owner.Hit(hit);
            }
        }

        void Start() => Restart();

        Vector3 Feet(float x, float z)
        {
            if (!pasture.Raycast(new Ray(new Vector3(x, 20, z), Vector3.down), out var hit, 40))
                throw new InvalidOperationException("No Pasture beneath the explorer");
            return hit.point + Vector3.up * .018f;
        }

        void Restart()
        {
            RemoveSubject();
            error = last = null;
            down = contactFall = blocked = false;
            peakLean = 0;
            queuedSpeed = 0;
            try
            {
                pasture = GameObject.Find("Pasture")?.GetComponent<Collider>();
                crate = GameObject.Find("Crate")?.GetComponent<Rigidbody>();
                player = GameObject.Find("Explorer")?.transform;
                var prefab = Resources.Load<GameObject>("Explorer40");
                if (!prefab || !pasture || !player || !crate)
                    throw new InvalidOperationException("Need Explorer40 and the running Meadow box demo");

                subject = new GameObject("RA2 | Field explorer");
                subject.transform.SetPositionAndRotation(Feet(2.2f, .2f), Quaternion.Euler(0, -90, 0));
                var model = Instantiate(prefab, subject.transform, false);
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) rig[t.name] = t;
                Meadow.Movement.ExplorerRagdoll.AlignRestPose(model.transform, rig["Hips"], rig["Head"]);
                foreach (var a in model.GetComponentsInChildren<Animator>(true)) a.enabled = false;
                var paint = pasture.GetComponent<MeshRenderer>().sharedMaterial;
                int visible = 0, outfit = 0;
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    bool field = skin.name.StartsWith("Field_", StringComparison.Ordinal);
                    if (field) outfit++;
                    skin.enabled = skin.name.IndexOf('_') <= 0 || field;
                    if (!skin.enabled) continue;
                    skin.sharedMaterial = paint;
                    skin.updateWhenOffscreen = true;
                    visible++;
                }
                if (outfit == 0) throw new InvalidOperationException("Missing Field outfit");
                Bind();
                upright = Quaternion.Inverse(pelvis.rotation) * Vector3.up;
                orbit = FindAnyObjectByType<OrbitCamera>();
                if (orbit && Mathf.Abs(crate.position.x) < 4f)
                {
                    orbit.Subject = pelvis.transform;
                    orbit.Distance = 3.65f;
                }
                readyAt = Time.time + .25f;
                Debug.Log($"[AnimatorTrial] RA2 initialized, {shapes.Count} bodies, {visible} visible meshes.");
            }
            catch (Exception ex)
            {
                error = "Setup failed. Check log. K retries";
                Debug.LogException(ex, this);
                RemoveSubject();
            }
        }

        // Map the generic FBX explicitly. RA2 calibrates the rest pose before each physics blend.
        void Bind()
        {
            animator = subject.AddComponent<RagdollAnimator2>();
            var h = animator.Handler;
            h.BaseTransform = h.HelperOwnerTransform = subject.transform;
            h.Mecanim = null;
            h.Chains.Clear();
            h.ReferenceMass = Mass;
            h.Calibrate = true;
            h.SpringsValue = 580;
            h.DampingValue = 30;
            h.SpringsOnFall = 3;
            h.DampingValueOnFall = 1.4f;
            h.AnchorBoneSpring = .95f;
            h.MaxDepenetrationVelocity = 3;
            h.MaxAngularVelocity = 18;
            h.UnitySolverIterations = 16;
            h.UnityVelocitySolverIterations = 6;
            h.RigidbodiesDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var core = h.AddNewBonesChain("Core", Chain.Core);
            var hip = Part(core, Bone.Hips, 16, Vector3.up * .04f, .18f);
            var torso = Part(core, Bone.Chest, 12, Vector3.up * .046f, .187f);
            Part(core, Bone.Head, 5, Vector3.up * .206f, .217f);
            Limb(Chain.LeftArm, Bone.LeftUpperArm, Bone.LeftLowerArm, Bone.LeftHand, false);
            Limb(Chain.RightArm, Bone.RightUpperArm, Bone.RightLowerArm, Bone.RightHand, false);
            Limb(Chain.LeftLeg, Bone.LeftUpperLeg, Bone.LeftLowerLeg, Bone.LeftFoot, true);
            Limb(Chain.RightLeg, Bone.RightUpperLeg, Bone.RightLowerLeg, Bone.RightFoot, true);
            foreach (var chain in h.Chains)
            {
                chain.AutoAdjustJointsAxes();
                chain.AutoAdjustJointsLimits();
            }
            h.StoreReferenceTPose();
            h.Initialize(animator, subject);
            if (!h.WasInitialized) throw new InvalidOperationException("RA2 rejected the rig");
            pelvis = hip.GameRigidbody;
            chest = torso.GameRigidbody;
            foreach (var chain in h.Chains)
            foreach (var bone in chain.BoneSetups)
            {
                var col = bone.MainBoneCollider;
                if (!col || !bone.GameRigidbody || (bone != hip && !bone.Joint))
                    throw new InvalidOperationException("Incomplete RA2 body " + bone.BoneID);
                foreach (var other in shapes) Physics.IgnoreCollision(col, other);
                shapes.Add(col);
                bone.GameRigidbody.gameObject.AddComponent<Contact>().Owner = this;
            }
        }

        void Limb(Chain type, Bone upper, Bone lower, Bone tip, bool leg)
        {
            var chain = animator.Handler.AddNewBonesChain(type.ToString(), type);
            var a = rig[lower.ToString()].position - rig[upper.ToString()].position;
            var b = rig[tip.ToString()].position - rig[lower.ToString()].position;
            Part(chain, upper, leg ? 5 : 2.2f, a * .5f, leg ? .103f : .084f, a.magnitude + .095f);
            // Extend the distal capsule over the boot or mitten. Both remain on their parent bone.
            Part(chain, lower, leg ? 3 : 1.3f, leg ? Vector3.down * .137f + subject.transform.forward * .02f : b * .77f,
                leg ? .105f : .079f, leg ? .275f : b.magnitude * 1.55f + .12f);
        }

        RagdollChainBone Part(RagdollBonesChain chain, Bone id, float kg, Vector3 offset, float radius, float length = 0)
        {
            var t = rig[id.ToString()];
            var part = chain.AddNewBone(t, length > 0 ? Shape.Capsule : Shape.Sphere, id);
            part.MassMultiplier = kg / Mass;
            var c = part.BaseColliderSetup;
            c.ColliderCenter = t.InverseTransformVector(offset);
            float scale = Mathf.Abs(t.lossyScale.y);
            if (scale < .00001f) throw new InvalidOperationException("Invalid scale on " + id);
            c.ColliderRadius = radius / scale;
            c.ColliderLength = length / scale;
            c.CapsuleDirection = RagdollChainBone.ECapsuleDirection.Y;
            return part;
        }

        void Hit(Collision hit)
        {
            if (!animator || down || contactFall || Time.time < readyAt || !hit.rigidbody) return;
            bool box = hit.rigidbody == crate;
            if (!box && !hit.rigidbody.transform.IsChildOf(player)) return;
            if (hit.contactCount == 0) return;
            float speed = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, hit.GetContact(0).normal));
            float impulse = hit.impulse.magnitude;
            if (speed < .35f) return;
            last = $"{(box ? "Crate" : "Player")}  {speed:0.0} m/s";
            // The contact solver already supplied the impulse. Release the anchor only on a hard hit.
            contactFall = speed >= Threshold;
            Debug.Log($"[AnimatorTrial] {last}, {impulse:0.00} N s, release={contactFall}, threshold={Threshold}");
        }

        void Fall()
        {
            down = true;
            riseAt = Time.time + 2.15f;
            animator.User_SwitchFallState(RagdollHandler.EAnimatingMode.Falling);
            Debug.Log($"[AnimatorTrial] {last} -> {animator.AnimatingMode}");
        }

        void FixedUpdate()
        {
            if (!animator || down || Time.time < readyAt) return;
            // Change joint drives outside the collision callback. A real hit takes precedence.
            if (contactFall)
            {
                contactFall = false;
                queuedSpeed = 0;
                Fall();
                return;
            }
            if (queuedSpeed <= 0) return;
            float speed = queuedSpeed;
            queuedSpeed = 0;
            last = $"Shove  {speed:0.##} m/s";
            Fall();
            animator.User_AddAllBonesImpact(new Vector3(speed, speed * .13f, 0), 0, ForceMode.VelocityChange);
            animator.User_AddRigidbodyImpact(chest, Vector3.right * speed * .84f, 0, ForceMode.VelocityChange);
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.hKey.wasPressedThisFrame) hidden = !hidden;
                if (k.kKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame || k.rKey.wasPressedThisFrame)
                {
                    Restart();
                    return;
                }
                if (k.jKey.wasPressedThisFrame) level = (level + 1) % Speeds.Length;
                if (k.bKey.wasPressedThisFrame) firm = !firm;
                if (k.uKey.wasPressedThisFrame && !down) queuedSpeed = Speeds[level];
            }
            if (!animator) return;
            if (last != null) peakLean = Mathf.Max(peakLean, Vector3.Angle(pelvis.rotation * upright, Vector3.up));
            var p = pelvis.position;
            if (!float.IsFinite(p.sqrMagnitude) || p.y < -2.8f || p.sqrMagnitude > 225)
            {
                Restart();
                return;
            }
            if (!down || Time.time < riseAt) return;
            // Stand near the landing point without dragging a fallen body back across the crate.
            if (!pasture.Raycast(new Ray(new Vector3(p.x, 20, p.z), Vector3.down), out var ground, 40))
            {
                Restart();
                return;
            }
            blocked = false;
            foreach (var c in Physics.OverlapCapsule(ground.point + Vector3.up * .25f,
                         ground.point + Vector3.up * 1.22f, .285f, ~0, QueryTriggerInteraction.Ignore))
            {
                var body = c.attachedRigidbody;
                if (!body || (body != crate && !body.transform.IsChildOf(player))) continue;
                blocked = true;
                riseAt = Time.time + .25f;
                return;
            }
            subject.transform.position = ground.point + Vector3.up * .018f;
            animator.User_TransitionToStandingMode(.9f, blendToAnimatorFor: 0);
            readyAt = Time.time + 1.15f;
            down = false;
            queuedSpeed = 0;
        }

        void RemoveSubject()
        {
            if (orbit && pelvis && orbit.Subject == pelvis.transform && crate)
            {
                orbit.Subject = crate.transform;
                orbit.Distance = 5.2f;
            }
            if (animator && animator.Handler.Dummy_Container)
            {
                var dummy = animator.Handler.Dummy_Container.gameObject;
                dummy.SetActive(false);
                Destroy(dummy);
            }
            if (subject)
            {
                subject.SetActive(false);
                Destroy(subject);
            }
            animator = null;
            subject = null;
            rig.Clear();
            shapes.Clear();
        }

        void OnDestroy() => RemoveSubject();

        void OnGUI()
        {
            if (hidden && error == null) return;
            var matrix = GUI.matrix;
            var font = GUI.skin.font;
            MeadowUi.Begin(out _, out float height);
            float y = height - 161;
            MeadowUi.Plate(new Rect(14, y, 288, 83));
            string status = blocked ? "Clear space" : down ? "Down" : Time.time < readyAt ? "Balancing" : "Ready";
            MeadowUi.Head(new Rect(25, y + 6, 272, 23), error ?? $"RA2   {status}    {last}", 19, MeadowUi.Paper);
            MeadowUi.Text(new Rect(25, y + 31, 272, 22),
                $"U shove    J speed {Speeds[level]:0.##} m/s    K reset", 16, MeadowUi.Muted);
            MeadowUi.Text(new Rect(25, y + 52, 272, 22),
                $"B release at {Threshold:0.0} m/s    Peak tilt {peakLean:0}°", 16, MeadowUi.Muted);
            GUI.skin.font = font;
            GUI.matrix = matrix;
        }
    }
}
#endif

#endif
