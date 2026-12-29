using UnityEngine;

namespace Meadow.Movement
{
    internal static class SideGrid
    {
        internal static void Draw(Camera cam, Vector3 focus, Vector3 normal, Vector3 forward, float radius, float blend)
        {
            if (!cam || !(blend > 0f)) return;
            Rect view = cam.pixelRect;
            if (view.width < 1f || view.height < 1f) return;
            view.y = Screen.height - view.yMax;
            float step = Mathf.Max(44f, Mathf.Max(view.width / 28f, view.height / 16f));
            float pen = Mathf.Max(1f, step / 76f);
            float fade = Mathf.Clamp01(blend);
            Matrix4x4 matrix = GUI.matrix;
            Color color = GUI.color;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                GUI.color = Color.white;

                // Leave the centre of the shot inside a cell.
                Color grid = new Color(.68f, .81f, .95f, .054f * fade);
                for (float x = view.center.x - 13.5f * step; x < view.xMax; x += step)
                    if (x > view.xMin)
                        Ink.Line(new Vector2(x, view.yMin), new Vector2(x, view.yMax), pen, grid);
                for (float y = view.center.y - 7.5f * step; y < view.yMax; y += step)
                    if (y > view.yMin)
                        Ink.Line(new Vector2(view.xMin, y), new Vector2(view.xMax, y), pen, grid);

                // Match CarryProp's ground contact cutoff. A zero normal means airborne.
                if (normal.y < .65f) return;
                normal.Normalize();
                forward.y = 0f;
                if (forward.sqrMagnitude < .0001f)
                    forward = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up);
                forward.Normalize();

                // Intersect the ground plane with the vertical plane of travel.
                float rise = -Vector3.Dot(normal, forward) / normal.y;
                Vector3 foot = focus - normal * Mathf.Max(0f, radius);
                Vector3 a = cam.WorldToScreenPoint(foot);
                Vector3 b = cam.WorldToScreenPoint(foot + forward + Vector3.up * rise);
                if (a.z <= cam.nearClipPlane || b.z <= cam.nearClipPlane) return;
                Vector2 contact = new Vector2(a.x, Screen.height - a.y);
                Vector2 uphill = new Vector2(b.x - a.x, a.y - b.y);
                if (!view.Contains(contact) || Mathf.Abs(uphill.x) < .5f) return;
                uphill.Normalize();
                if (uphill.y > 0f) uphill = -uphill;

                Vector2 down = new Vector2(-uphill.y, uphill.x) * Mathf.Sign(uphill.x);
                float low = Reach(view, contact, -uphill, 5.25f * step);
                float high = Reach(view, contact, uphill, 5.25f * step);
                Ink.Line(contact - uphill * low, contact + uphill * high, 1.55f * pen,
                    new Color(.84f, .91f, 1f, .46f * fade));
                Color tick = new Color(.76f, .86f, .97f, .29f * fade);
                for (int i = -9; i <= 9; i++)
                {
                    float distance = i * .55f * step;
                    if (distance < -low || distance > high) continue;
                    Vector2 p = contact + uphill * distance;
                    Vector2 end = p + down * (i % 3 == 0 ? .14f : .08f) * step;
                    if (view.Contains(end)) Ink.Line(p, end, pen, tick);
                }

                // Keep the angle downhill of the prop. Skip overlapping guides below 2 degrees.
                if (Mathf.Abs(rise) < .035f || -uphill.y < .035f || low < 2f * step) return;
                Vector2 vertex = contact - uphill * Mathf.Min(low, 3.6f * step);
                float sign = Mathf.Sign(uphill.x);
                Vector2 across = Vector2.right * sign;
                float length = Reach(view, vertex, across, 2.7f * step);
                if (length < step) return;
                Color guide = new Color(.70f, .82f, .97f, .42f * fade);
                for (int i = 0; i < 9; i++)
                {
                    float start = i * .30f * step;
                    if (start >= length) break;
                    Ink.Line(vertex + across * start, vertex + across * Mathf.Min(length, start + .16f * step),
                        pen, guide);
                }

                float angle = Mathf.Atan2(-uphill.y, Mathf.Abs(uphill.x));
                float r = .66f * step;
                Vector2 last = vertex + across * r;
                Color arc = new Color(.83f, .91f, 1f, .65f * fade);
                int segments = Mathf.Clamp(Mathf.CeilToInt(angle * 10f), 2, 12);
                for (int i = 1; i <= segments; i++)
                {
                    float t = angle * i / segments;
                    Vector2 next = vertex + new Vector2(sign * Mathf.Cos(t), -Mathf.Sin(t)) * r;
                    Ink.Line(last, next, 1.25f * pen, arc);
                    last = next;
                }
            }
            finally
            {
                GUI.color = color;
                GUI.matrix = matrix;
            }
        }

        static float Reach(Rect view, Vector2 point, Vector2 dir, float limit)
        {
            if (dir.x != 0f)
                limit = Mathf.Min(limit, ((dir.x > 0f ? view.xMax : view.xMin) - point.x) / dir.x);
            if (dir.y != 0f)
                limit = Mathf.Min(limit, ((dir.y > 0f ? view.yMax : view.yMin) - point.y) / dir.y);
            return limit;
        }
    }
}
