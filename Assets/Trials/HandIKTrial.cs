#if PHYSGAME_TRIALS
#if PHYS_FIK
using RootMotion.FinalIK;
using UnityEngine;

namespace Physgame.Trials
{
    // Render-only pass after ExplorerRagdoll.LateUpdate. Never writes to the physical limbs.
    internal sealed class HandIKTrial
    {
        sealed class Arm
        {
            public Transform Upper, Lower, Hand;
            Quaternion wristRest;
            Vector3 pad;
            float minReach, maxReach;

            public bool Bind(Transform[] bones, string side)
            {
                Transform knuckle = null;
                foreach (var bone in bones)
                {
                    if (bone.name == side + "UpperArm") Upper = bone;
                    if (bone.name == side + "LowerArm") Lower = bone;
                    if (bone.name == side + "Hand") Hand = bone;
                    if (bone.name == side + "Fingers2") knuckle = bone;
                }
                if (!Upper || !Lower || !Hand || !knuckle || !Lower.IsChildOf(Upper) ||
                    !Hand.IsChildOf(Lower) || !knuckle.IsChildOf(Hand)) return false;
                float a = Vector3.Distance(Upper.position, Lower.position);
                float b = Vector3.Distance(Lower.position, Hand.position);
                minReach = Mathf.Abs(a - b) + .006f;
                maxReach = a + b - .001f;
                wristRest = Hand.localRotation;
                // The fused finger mesh extends ~44 mm past the last knuckle.
                var fingers = knuckle.position - Hand.position;
                pad = Hand.InverseTransformDirection(fingers + fingers.normalized * .044f);
                return minReach < maxReach && pad.sqrMagnitude > .001f;
            }

            public void Restore()
            {
                // The native rig rewrites both arm bones each frame, but leaves the wrist alone.
                if (Hand) Hand.localRotation = wristRest;
            }

            public float Solve(Transform crate, Vector3 outward)
            {
                Restore();
                var shoulder = Upper.position;
                // Work in the rendered crate's frame, including its interpolation and tumble.
                // Aim a little in from a sharp corner, then project back onto the actual face.
                var local = crate.InverseTransformPoint(shoulder);
                const float half = .35f, inset = half - .055f;
                var inner = new Vector3(Mathf.Clamp(local.x, -inset, inset),
                    Mathf.Clamp(local.y, -inset, inset), Mathf.Clamp(local.z, -inset, inset));
                int face = Mathf.Abs(local.x) > Mathf.Abs(local.z) ? 0 : 2;
                if (Mathf.Abs(local.y) > Mathf.Abs(local[face])) face = 1;
                inner[face] = Mathf.Sign(local[face]) * half;
                var contact = crate.TransformPoint(inner);
                var delta = contact - shoulder;
                var axis = delta.normalized;
                if (axis == Vector3.zero) return pad.magnitude;
                var pole = outward * .78f + Vector3.down;
                var normal = Vector3.Cross(pole, axis);
                if (normal.sqrMagnitude < .0001f) normal = Vector3.Cross(Vector3.up, axis);
                if (normal.sqrMagnitude < .0001f) normal = Vector3.Cross(Vector3.right, axis);
                float reach = Mathf.Clamp(delta.magnitude - pad.magnitude, minReach, maxReach);
                IKSolverTrigonometric.Solve(Upper, Lower, Hand, shoulder + axis * reach, normal.normalized, 1f);
                Hand.rotation = Quaternion.FromToRotation(Hand.TransformDirection(pad), axis) * Hand.rotation;
                return Vector3.Distance(Hand.position + Hand.TransformDirection(pad), contact);
            }
        }

        Transform bound;
        Arm left, right;
        bool attempted, ready, solved;
        public string Status { get; private set; } = "Ready";

        public void Restore()
        {
            if (!ready) return;
            left.Restore();
            right.Restore();
            Status = "Ready";
        }

        public void Pose(Transform model, Transform crate, bool gripping)
        {
            // C replaces the displayed FBX without changing the physical joints.
            if (!attempted || !ReferenceEquals(bound, model))
            {
                Restore();
                attempted = true;
                bound = model;
                left = new Arm();
                right = new Arm();
                var bones = model ? model.GetComponentsInChildren<Transform>(true) : null;
                ready = model && left.Bind(bones, "Left") && right.Bind(bones, "Right");
                solved = false;
                if (!ready)
                {
                    Status = "Rig unavailable";
                    Debug.LogError("[Grip] Final IK requires both rendered arm, hand and finger chains.");
                    return;
                }
            }
            if (!ready) return;
            if (!gripping)
            {
                Restore();
                return;
            }
            var across = (right.Upper.position - left.Upper.position).normalized;
            float gap = Mathf.Max(left.Solve(crate, -across), right.Solve(crate, across));
            Status = $"Est. max fingertip gap  {gap * 100:0} cm";
            if (!solved)
            {
                Debug.Log("[Grip] Final IK solved both arms on " + model.name + ". " + Status);
                solved = true;
            }
        }
    }
}
#endif

#endif
