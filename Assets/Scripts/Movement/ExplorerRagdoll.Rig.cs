using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Movement
{
    /// <summary>
    /// The rigged models built by ArtSource/Characters: ten bodies, with elbows and knees. The bodies do the
    /// physics and the skeleton follows them, so the skinned meshes bend at the joints. Both explorers share
    /// the bodies and the main bones, so only the model changes when the player switches.
    /// </summary>
    public sealed partial class ExplorerRagdoll
    {
        // Models are loaded from a Resources folder. Meshes named "<outfit>_..." belong to one outfit.
        static readonly string[] Models = { "Explorer", "Explorer40" };
        static readonly string[] People = { "Him", "Her" };
        static readonly string[] Outfits = { "Alpine", "Field", "Winter", "Workshop" };
        static readonly string[] OutfitNames = { "alpine", "field naturalist", "winter trekker", "workshop" };
        static readonly float[] HeadTilt = { 4, -5 }; // Degrees, so neither explorer stands to attention.
        static readonly string[] TailBones = { "Ponytail1", "Ponytail2", "Ponytail3" }; // Hers only.

        class Follower
        {
            public string Name;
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
        GameObject shown;
        Transform hips, headBone;
        Vector3 hipsOffset; // Hips bone seen from the torso body.
        int person, outfit;
        Transform[] tail;
        Quaternion[] tailRest;
        Vector3 tailTip, tailSpeed, tailTarget;

        /// <summary>True when the explorer is the rigged model.</summary>
        public bool Rigged => followers.Count > 0;
        /// <summary>Who is shown and in which outfit, for the screen.</summary>
        public string Look => Rigged ? People[person] + ", " + OutfitNames[outfit] : "";

        /// <summary>Changes to the other explorer. The bodies stay, so this is safe at any moment.</summary>
        public void NextExplorer()
        {
            if (!Rigged) return;
            int next = (person + 1) % Models.Length;
            var model = Spawn(transform, next, out var bones);
            if (!model) return;
            shown.SetActive(false);
            Destroy(shown);
            person = next;
            Adopt(model, bones);
        }

        public void NextOutfit()
        {
            if (!Rigged) return;
            outfit = (outfit + 1) % Outfits.Length;
            Wear(shown);
        }

        bool BuildRigged(Transform hero, Vector3 feet)
        {
            var saved = hero.GetComponentInChildren<MeshRenderer>(true);
            paint = saved ? saved.sharedMaterial : null;
            var model = Spawn(transform, person, out var bones);
            if (!model) return false;
            model.transform.position = feet;
            hero.gameObject.SetActive(false);

            var none = new string[0];
            BuildTrunk(hero, feet, none, none);
            Follow(torso, "Hips");
            Follow(head, "Head");

            Vector3 At(string bone) => bones[bone].position - feet;
            for (int side = -1; side <= 1; side += 2)
            {
                string name = side < 0 ? "Left" : "Right", letter = side < 0 ? "L" : "R";

                var arm = Add(hero, feet, "Arm " + letter, At(name + "UpperArm"), 2.2f, side);
                var reach = At(name + "LowerArm") - arm.Rest;
                Capsule(arm, reach * .5f, Quaternion.FromToRotation(Vector3.up, reach), .1f, reach.magnitude + .2f);
                Join(arm, 30, 2.5f, 150, 45, 100);
                Follow(arm, name + "UpperArm");

                var forearm = Add(hero, feet, "Forearm " + letter, At(name + "LowerArm"), 1.3f, side);
                forearm.Lower = true;
                reach = (At(name + "Hand") - forearm.Rest) * 1.5f; // Past the wrist, over the hand.
                Capsule(forearm, reach * .5f, Quaternion.FromToRotation(Vector3.up, reach), .09f, reach.magnitude + .14f);
                Join(forearm, arm, 14, 1.2f, -15, 135, 4, 4);
                BindHand(arm, forearm, reach);
                Follow(forearm, name + "LowerArm");

                var leg = Add(hero, feet, "Leg " + letter, At(name + "UpperLeg"), 5, side);
                leg.Leg = true;
                reach = At(name + "LowerLeg") - leg.Rest;
                Capsule(leg, reach * .5f, Quaternion.FromToRotation(Vector3.down, reach), .12f, reach.magnitude + .16f);
                Join(leg, 600, 28, 70, 20, 30);
                Follow(leg, name + "UpperLeg");

                var shin = Add(hero, feet, "Shin " + letter, At(name + "LowerLeg"), 3, side);
                shin.Leg = shin.Lower = true;
                float knee = shin.Rest.y, sole = .02f;
                Capsule(shin, new Vector3(0, (sole - knee) * .5f, .02f), Quaternion.identity, .12f, knee - sole);
                Join(shin, leg, 220, 11, -135, 10, 4, 4);
                Follow(shin, name + "LowerLeg");
            }
            Adopt(model, bones);
            return true;
        }

        // Binds the skeleton of a model standing unrotated, in the same pose the bodies were built in.
        void Adopt(GameObject model, Dictionary<string, Transform> bones)
        {
            shown = model;
            hips = bones["Hips"];
            headBone = bones["Head"];
            hipsOffset = hips.position - model.transform.position - torso.Rest;
            foreach (var follower in followers)
            {
                follower.Bone = bones[follower.Name];
                follower.Rotation = follower.Bone.rotation;
            }
            tail = null;
            var found = new Transform[TailBones.Length];
            for (int i = 0; i < found.Length; i++)
                if (!bones.TryGetValue(TailBones[i], out found[i])) return;
            tail = found;
            tailRest = System.Array.ConvertAll(tail, bone => bone.localRotation);
            tailTip = Vector3.one * 1000; // Far away, so the first frame settles it in place.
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

        // Some FBX imports keep the source Z-up armature under an identity root.
        // Correct it before measuring joint anchors or binding the rendered skeleton.
        internal static void AlignRestPose(Transform root, Transform pelvis, Transform head)
        {
            var axis = (head.position - pelvis.position).normalized;
            if (root.parent) axis = root.parent.InverseTransformDirection(axis);
            if (Vector3.Dot(axis, Vector3.forward) > .999f)
                root.localRotation = Quaternion.Euler(-90, 0, 0) * root.localRotation;
        }

        // A fresh copy of the model, or null when it is missing or its skeleton does not match.
        GameObject Spawn(Transform parent, int who, out Dictionary<string, Transform> bones)
        {
            bones = new Dictionary<string, Transform>();
            var prefab = Resources.Load<GameObject>(Models[who]);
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
            AlignRestPose(model.transform, bones["Hips"], bones["Head"]);
            foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (paint) renderer.sharedMaterial = paint;
                renderer.updateWhenOffscreen = true; // Bones travel far from where the model was placed.
            }
            Wear(model);
            return model;
        }

        void Wear(GameObject model)
        {
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int cut = renderer.name.IndexOf('_'); // Skin and hair have no prefix and always show.
                if (cut > 0) renderer.enabled = renderer.name.Substring(0, cut) == Outfits[outfit];
            }
        }

        // Bodies are unrotated while building, so a bone's rest rotation is already relative to its body.
        void Follow(Part part, string bone) =>
            followers.Add(new Follower { Name = bone, Body = part.Body.transform });

        // Only the hips are moved. The other bones only turn, so a joint that gives way under a hard hit
        // never stretches the mesh. Parents come first in the list and the transforms are interpolated.
        // Sample the rigid pose. Playback writes only the skinned skeleton in LateUpdate.
        internal Quaternion[] ReplayRotations(int frames) => new Quaternion[frames * followers.Count];

        internal Vector3 RecordGesture(Quaternion[] rotations, int index)
        {
            int start = index * followers.Count;
            for (int i = 0; i < followers.Count; i++)
            {
                var f = followers[i];
                var rotation = f.Body.rotation * f.Rotation;
                if (f.Bone == headBone)
                    rotation = Quaternion.AngleAxis(HeadTilt[person], f.Body.forward) * rotation;
                rotations[start + i] = rotation;
            }
            return torso.Body.position + torso.Body.rotation * hipsOffset;
        }

        internal void ShowGesture(Vector3 waist, Quaternion[] rotations, int index, float blend)
        {
            if (!hips) return;
            hips.position = waist;
            int count = followers.Count;
            for (int i = 0; i < count; i++)
            {
                int k = index * count + i;
                followers[i].Bone.rotation = Quaternion.Slerp(rotations[k], rotations[k + count], blend);
            }
        }

        void LateUpdate()
        {
            if (!hips) return;
            hips.position = torso.Body.transform.position + torso.Body.transform.rotation * hipsOffset;
            foreach (var follower in followers) follower.Bone.rotation = follower.Body.rotation * follower.Rotation;
            headBone.rotation = Quaternion.AngleAxis(HeadTilt[person], head.Body.transform.forward) * headBone.rotation;
            SwingTail();
        }

        // Her ponytail is not a physics body. Its end trails behind on a soft spring and the bones curl after it.
        void SwingTail()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30);
            if (tail == null || dt <= 0) return;
            for (int i = 0; i < tail.Length; i++) tail[i].localRotation = tailRest[i];
            var root = tail[0].position;
            var rest = tail[tail.Length - 1].position - root;
            var target = root + rest;
            if ((tailTip - target).sqrMagnitude > 1) // A new model or a teleport.
            {
                tailTip = tailTarget = target;
                tailSpeed = Vector3.zero;
            }
            var carried = (target - tailTarget) / dt;
            tailTarget = target;
            tailSpeed += ((target - tailTip) * 90 - (tailSpeed - carried) * 6 - tailSpeed) * dt;
            tailTip = root + (tailTip + tailSpeed * dt - root).normalized * rest.magnitude;

            var bend = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(rest, tailTip - root), 35);
            var share = Quaternion.Slerp(Quaternion.identity, bend, 1f / tail.Length);
            foreach (var bone in tail) bone.rotation = share * bone.rotation; // Each adds to its parent's turn.
        }
    }
}
