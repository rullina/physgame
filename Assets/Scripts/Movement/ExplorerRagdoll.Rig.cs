using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Movement
{
    /// <summary>
    /// The rigged model built by ArtSource/Characters: ten bodies, with elbows and knees. The bodies do the
    /// physics and the skeleton follows them, so the skinned meshes bend at the joints.
    /// </summary>
    public sealed partial class ExplorerRagdoll
    {
        const string ModelName = "Explorer"; // Loaded from a Resources folder.

        struct Follower
        {
            public Transform Bone, Body;
            public Quaternion Rotation; // Bone rotation relative to its body in the standing pose.
        }

        static readonly string[] Needed =
        {
            "Hips", "Head",
            "LeftUpperArm", "LeftLowerArm", "LeftHand", "LeftUpperLeg", "LeftLowerLeg",
            "RightUpperArm", "RightLowerArm", "RightHand", "RightUpperLeg", "RightLowerLeg"
        };

        readonly List<Follower> followers = new List<Follower>();
        Material paint;
        Transform hips;
        Vector3 hipsOffset; // Hips bone seen from the torso body.

        /// <summary>True when the explorer is the rigged model.</summary>
        public bool Rigged => followers.Count > 0;

        bool BuildRigged(Transform hero, Vector3 feet)
        {
            var saved = hero.GetComponentInChildren<MeshRenderer>(true);
            paint = saved ? saved.sharedMaterial : null;
            var model = Spawn(transform, out var bones);
            if (!model) return false;
            model.transform.SetPositionAndRotation(feet, Quaternion.identity);
            hero.gameObject.SetActive(false);

            var none = new string[0];
            BuildTrunk(hero, feet, none, none);
            hips = bones["Hips"];
            hipsOffset = hips.position - torso.Body.transform.position;
            Follow(torso, hips);
            Follow(head, bones["Head"]);

            Vector3 At(string bone) => bones[bone].position - feet;
            for (int side = -1; side <= 1; side += 2)
            {
                string name = side < 0 ? "Left" : "Right", letter = side < 0 ? "L" : "R";

                var arm = Add(hero, feet, "Arm " + letter, At(name + "UpperArm"), 2.2f, side);
                var reach = At(name + "LowerArm") - arm.Rest;
                Capsule(arm, reach * .5f, Quaternion.FromToRotation(Vector3.up, reach), .1f, reach.magnitude + .2f);
                Join(arm, 30, 2.5f, 150, 45, 100);
                Follow(arm, bones[name + "UpperArm"]);

                var forearm = Add(hero, feet, "Forearm " + letter, At(name + "LowerArm"), 1.3f, side);
                forearm.Lower = true;
                reach = (At(name + "Hand") - forearm.Rest) * 1.5f; // Past the wrist, over the hand.
                Capsule(forearm, reach * .5f, Quaternion.FromToRotation(Vector3.up, reach), .09f, reach.magnitude + .14f);
                Join(forearm, arm, 14, 1.2f, -15, 135, 4, 4);
                Follow(forearm, bones[name + "LowerArm"]);

                var leg = Add(hero, feet, "Leg " + letter, At(name + "UpperLeg"), 5, side);
                leg.Leg = true;
                reach = At(name + "LowerLeg") - leg.Rest;
                Capsule(leg, reach * .5f, Quaternion.FromToRotation(Vector3.down, reach), .12f, reach.magnitude + .16f);
                Join(leg, 600, 28, 70, 20, 30);
                Follow(leg, bones[name + "UpperLeg"]);

                var shin = Add(hero, feet, "Shin " + letter, At(name + "LowerLeg"), 3, side);
                shin.Leg = shin.Lower = true;
                float knee = shin.Rest.y, sole = .02f;
                Capsule(shin, new Vector3(0, (sole - knee) * .5f, .02f), Quaternion.identity, .12f, knee - sole);
                Join(shin, leg, 220, 11, -135, 10, 4, 4);
                Follow(shin, bones[name + "LowerLeg"]);
            }
            return true;
        }

        // A light forearm or shin can catch behind the terrain in a hard throw and hang far from its joint,
        // dragging the body. Put such a part back.
        void Reattach()
        {
            const float limit = .2f;
            foreach (var part in parts)
            {
                if (!part.Joint) continue;
                var parent = part.Parent.Body;
                var socket = parent.position + parent.rotation * (part.Rest - part.Parent.Rest);
                if ((part.Body.position - socket).sqrMagnitude < limit * limit) continue;
                part.Body.position = socket;
                part.Body.linearVelocity = parent.linearVelocity;
            }
        }

        // A fresh copy of the model, or null when it is missing or its skeleton does not match.
        GameObject Spawn(Transform parent, out Dictionary<string, Transform> bones)
        {
            bones = new Dictionary<string, Transform>();
            var prefab = Resources.Load<GameObject>(ModelName);
            if (!prefab)
            {
                Debug.LogWarning("Rigged explorer not found, using the saved one.");
                return null;
            }
            var model = Instantiate(prefab, parent, false);
            foreach (var item in model.GetComponentsInChildren<Transform>(true)) bones[item.name] = item;
            foreach (var name in Needed)
                if (!bones.ContainsKey(name))
                {
                    Debug.LogError("Rigged explorer has no bone " + name + ", using the saved one.");
                    Destroy(model);
                    return null;
                }
            foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (paint) renderer.sharedMaterial = paint;
                renderer.updateWhenOffscreen = true; // Bones travel far from where the model was placed.
            }
            return model;
        }

        // Bodies are unrotated while building, so the bone's rotation is already relative to its body.
        void Follow(Part part, Transform bone) =>
            followers.Add(new Follower { Bone = bone, Body = part.Body.transform, Rotation = bone.rotation });

        // Only the hips are moved. The other bones only turn, so a joint that gives way under a hard hit
        // never stretches the mesh. Parents come first in the list and the transforms are interpolated.
        void LateUpdate()
        {
            if (!hips) return;
            hips.position = torso.Body.transform.position + torso.Body.transform.rotation * hipsOffset;
            foreach (var follower in followers) follower.Bone.rotation = follower.Body.rotation * follower.Rotation;
        }

        /// <summary>A still copy with both hands raised to grips .3 m to each side, 1.3 m above the boots.</summary>
        public void HangingFigure(Transform parent)
        {
            var model = Spawn(parent, out var bones);
            if (!model) return;
            for (int side = -1; side <= 1; side += 2)
            {
                string name = side < 0 ? "Left" : "Right";
                void Aim(string bone, string child, Vector3 direction)
                {
                    var joint = bones[name + bone];
                    var from = bones[name + child].position - joint.position;
                    joint.rotation = Quaternion.FromToRotation(from, parent.TransformDirection(direction)) * joint.rotation;
                }
                Aim("UpperArm", "LowerArm", new Vector3(.42f * side, 1, 0));
                Aim("LowerArm", "Hand", new Vector3(-.3f * side, 1, 0));
            }
        }
    }
}
