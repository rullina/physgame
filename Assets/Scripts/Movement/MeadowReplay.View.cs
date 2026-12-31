using UnityEngine;

namespace Meadow.Movement
{
    public sealed partial class MeadowReplay
    {
        // One visual copy per reusable prop. Keep colliders and rigidbodies exclusively
        // on the live object, even if a manual replay happens after a water reset.
        sealed class Display
        {
            readonly Renderer[] live;
            readonly bool[] hidden;
            readonly Transform copy;

            internal Display(CarryProp item, Transform parent)
            {
                live = item.GetComponentsInChildren<Renderer>(true);
                hidden = new bool[live.Length];
                copy = new GameObject(item.name + " | playback").transform;
                copy.SetParent(parent, false);
                copy.gameObject.SetActive(false);
                var lod = item.GetComponent<LODGroup>();
                var surfaces = lod ? lod.GetLODs()[0].renderers : live;
                foreach (var surface in surfaces)
                {
                    var source = surface.GetComponent<MeshFilter>();
                    if (!source || !source.sharedMesh) continue;
                    var part = new GameObject(source.name).transform;
                    part.SetParent(copy, false);
                    part.localPosition = Quaternion.Inverse(item.transform.rotation) *
                        (source.transform.position - item.transform.position);
                    part.localRotation = Quaternion.Inverse(item.transform.rotation) * source.transform.rotation;
                    part.localScale = source.transform.lossyScale;
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = surface.sharedMaterials;
                }
            }

            internal void Show(bool show)
            {
                if (copy) copy.gameObject.SetActive(show);
                for (int i = 0; i < live.Length; ++i)
                {
                    if (!live[i]) continue;
                    if (show) hidden[i] = live[i].forceRenderingOff;
                    live[i].forceRenderingOff = show || hidden[i];
                }
            }

            internal Vector3 At(Frame a, Frame b, float blend)
            {
                copy.SetPositionAndRotation(Vector3.Lerp(a.Pose.position, b.Pose.position, blend),
                    Quaternion.Slerp(a.Pose.rotation, b.Pose.rotation, blend));
                return Vector3.Lerp(a.Centre, b.Centre, blend);
            }
        }

        float arrowSeconds;

        // A fixed orthographic frame keeps equal distances equal throughout the throw.
        Pose ChooseView()
        {
            // Both components use the same scale. Reserve room for short, heavy throws.
            arrowSeconds = Mathf.Clamp(1.45f / Mathf.Max(1, path[0].Velocity.magnitude), .14f, .24f);
            var right = Vector3.ProjectOnPlane(path[0].Velocity, Vector3.up);
            if (right.sqrMagnitude < .0625f) right = orbit.transform.right;
            return Fit(Quaternion.LookRotation(Vector3.Cross(right.normalized, Vector3.up)));
        }

        Pose Fit(Quaternion turn)
        {
            var inverse = Quaternion.Inverse(turn);
            var bounds = new Bounds(inverse * hips[0], Vector3.zero);
            float radius = prop.Kind == PropKind.Plank ? 1.08f : Mathf.Max(.5f, prop.Radius);
            for (int i = 0; i < Samples; i++)
            {
                Include(hips[i], .79f);
                Include(hips[i] + Vector3.up * .65f, .47f);
                Include(path[i].Centre, radius);
                if (twin) Include(second[i].Centre, .51f);
                Vector3 down = Vector3.up * path[i].Velocity.y;
                Include(path[i].Centre + arrowSeconds * down, .13f);
                Include(path[i].Centre + arrowSeconds * (path[i].Velocity - down), .16f);
            }
            var extent = bounds.extents;
            halfHeight = Mathf.Max(1.97f, Mathf.Max(extent.y / .78f, extent.x / (.86f * shotAspect)));
            float distance = Mathf.Max(6, extent.z + 4);
            return new Pose(turn * (bounds.center + Vector3.back * distance), turn);

            void Include(Vector3 point, float padding)
            {
                var at = inverse * point;
                bounds.Encapsulate(at - Vector3.one * padding);
                bounds.Encapsulate(at + Vector3.one * padding);
            }
        }
    }
}
