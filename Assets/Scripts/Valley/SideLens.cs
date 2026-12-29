using UnityEngine;

namespace Meadow.Movement
{
    internal static class SideLens
    {
        // Apply once to the fresh OrbitCamera pose. Restore the pose and reset projection before Update.
        internal static void Apply(Camera cam, Vector3 target, Vector3 forward, Vector3 hero, float blend)
        {
            const float SideDistance = 6f;
            float t = Mathf.SmoothStep(0f, 1f, blend);
            if (t <= 0f) return;

            var eye = cam.transform;
            var angles = eye.eulerAngles;
            // Looking along forward x up puts horizontal travel on camera right. Keep the horizon level.
            var side = Vector3.Cross(forward, Vector3.up);
            float yaw = side.sqrMagnitude > 1e-8f ? Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg : angles.y;
            var rotation = Quaternion.Euler(Mathf.LerpAngle(angles.x, 0f, t),
                Mathf.LerpAngle(angles.y, yaw, t), 0f);

            // Rotate around the pair without cutting across them. Limit the hero's pull on the target.
            var gap = Vector3.ClampMagnitude(hero - target, 22f);
            var focus = target + .4f * gap;
            var start = Quaternion.Inverse(eye.rotation) * (focus - eye.position);
            float distance = SideDistance + Mathf.Abs(Vector3.Dot(gap,side));
            var offset = Vector3.Lerp(start, Vector3.forward * distance, t);
            eye.SetPositionAndRotation(focus - rotation * offset, rotation);

            // Hold scale across a 6 m horizontal pass. Widen gradually for vertical separation.
            float aspect = cam.aspect;
            float minimum = Mathf.Max(2.4f, 4.6f / aspect);
            float size = Mathf.Max(Mathf.Sqrt(minimum * minimum + .49f * gap.y * gap.y),
                (1.55f + .64f * Mathf.Abs(Vector3.Dot(gap,forward))) / aspect);
            var source = cam.projectionMatrix;
            float initialDepth = Mathf.Max(cam.nearClipPlane, start.z);
            float height = Mathf.Lerp(initialDepth / source.m11, size, t);
            float width = height * aspect;
            var lens = Matrix4x4.Ortho(-width, width, -height, height, cam.nearClipPlane, cam.farClipPlane);

            // w = (1 - t) * depth / focusDepth + t. Blend clip Z in the same units to keep both planes.
            float k = (1f - t) / Mathf.Lerp(initialDepth, distance, t);
            lens.m22 = k * source.m22 + t * lens.m22;
            lens.m23 = k * source.m23 + t * lens.m23;
            lens.m32 = -k;
            lens.m33 = t;
            cam.projectionMatrix = lens;
        }
    }
}
