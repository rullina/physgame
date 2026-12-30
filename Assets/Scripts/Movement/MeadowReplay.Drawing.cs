using UnityEngine;

namespace Meadow.Movement
{
    public sealed partial class MeadowReplay
    {
        static readonly Color Along = new(1f, .80f, .39f), Rise = new(.38f, 1f, .91f);

        Vector2 ScreenPoint(Vector3 point)
        {
            var p = view.WorldToScreenPoint(point);
            return new Vector2(p.x, Screen.height - p.y);
        }

        void OnGUI()
        {
            if (!Playing || Event.current.type != EventType.Repaint) return;
            var right = view.transform.right;
            SideGrid.Draw(view, Location, Vector3.zero, right, prop.Radius, .75f);
            var at = ScreenPoint(Location);
            float scale = Mathf.Clamp(Screen.height / 820f, .85f, 2f);
            int latest = Mathf.Min((int)(Playhead / tick), Samples - 2);
            Trace(path, at, new Color(1f, .94f, .77f, .9f));
            if (twin)
            {
                var drop = ScreenPoint(Partner);
                Trace(second, drop, new Color(.78f, .89f, 1f, .73f));
                // Only link equal heights before first contact. Never draw the future arc.
                if (latest < Impact && Mathf.Abs(Partner.y - Location.y) < .025f)
                {
                    var delta = at - drop;
                    float length = delta.magnitude;
                    var axis = delta.normalized;
                    for (float x = 8 * scale; x < length - 10 * scale; x += 14 * scale)
                        Ink.Line(drop + axis * x, drop + axis * (x + 6 * scale), 1.4f * scale,
                            new Color(.93f, .97f, 1f, .68f));
                }
            }
            Component(Horizontal, Along, "vx");
            Component(Vertical, Rise, "vy");
            ValleyKeys.Caption(grip.PadPrompt ? "Повтор броска          Вниз   Вернуться" :
                "Повтор броска          T   Вернуться", .94f);

            void Trace(Frame[] track, Vector2 end, Color tint)
            {
                var a = ScreenPoint(track[0].Centre);
                for (int i = 1; i <= latest; ++i)
                {
                    var b = ScreenPoint(track[i].Centre);
                    var faint = tint;
                    faint.a *= Mathf.Lerp(.28f, 1f, (float)i / (latest + 1));
                    Ink.Line(a, b, 2.5f * scale, faint);
                    // A mark every 80 ms of simulation time. Equal horizontal steps need no legend.
                    if (i % 4 == 0 && (Impact < 0 || i < Impact) && track == path)
                    {
                        float r = 3.2f * scale;
                        GUI.DrawTexture(new Rect(b.x-r, b.y-r, 2*r, 2*r), Texture2D.whiteTexture,
                            ScaleMode.StretchToFill, true, 0, tint, 0, r);
                    }
                    a = b;
                }
                Ink.Line(a, end, 2.4f * scale, tint);
            }

            void Component(Vector3 velocity, Color tint, string glyph)
            {
                var delta = ScreenPoint(Location + velocity * arrowSeconds) - at;
                if (delta.sqrMagnitude > 64 * scale * scale)
                    Ink.Arrow(at, delta, tint, delta.magnitude > 22 * scale ? glyph : "", 1);
            }
        }
    }
}
