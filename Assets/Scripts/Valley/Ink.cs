using UnityEngine;

namespace Meadow.Movement
{
    // Full-screen OnGUI coordinates, in pixels. Only Repaint touches the atlas.
    internal static class Ink
    {
        enum Tile { Arrow, V, A, Weight, Normal, Friction, Force, Buoyancy, Vx, Vy, Origin }
        const int W = 64, H = 48, Samples = 2, Rows = 11;
        static Texture2D atlas;

        // Build the masks on scene load, outside the first study or replay frame.
        internal static void Prepare()
        {
            if (!atlas) atlas = MakeAtlas();
        }

        internal static void Release()
        {
            if (atlas) Object.Destroy(atlas);
            atlas = null;
        }

        internal static void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            if (Event.current.type != EventType.Repaint || !(width > 0 && color.a > 0)) return;
            Vector2 d = b - a;
            float length = d.magnitude;
            if (!(length > 0) || float.IsInfinity(length)) return;

            // Preserve coverage below one pixel. The transparent edges filter diagonals.
            color.a *= Mathf.Min(1, width);
            float r = Mathf.Max(1, width);
            using var state = new Paint(a, d / length, color);
            Blit(new Rect(0, -r, length, 2 * r), Tile.Arrow, 2, 42.5f, 1, 2);
        }

        internal static void Arrow(Vector2 start, Vector2 delta, Color tone, string label, float alpha)
        {
            if (Event.current.type != EventType.Repaint) return;
            tone.a *= Mathf.Clamp01(alpha);
            float length = delta.magnitude;
            if (!(tone.a > 0 && length > 0) || float.IsInfinity(length)) return;

            Vector2 end = start + delta;
            if (Mathf.Max(start.x, end.x) < 0 || Mathf.Min(start.x, end.x) > Screen.width ||
                Mathf.Max(start.y, end.y) < 0 || Mathf.Min(start.y, end.y) > Screen.height) return;
            Vector2 dir = delta / length;
            float ui = Mathf.Clamp(Mathf.Min(Screen.width / 1340f, Screen.height / 754f), .88f, 2.25f);
            float s = Mathf.Min(ui, length / 30f);
            using var state = new Paint(start, dir, tone);
            // Stretch only the shaft. The ring centre stays at start and the point at start + delta.
            Blit(new Rect(-10*s, -14*s, 18*s, 28*s), Tile.Arrow, 0, 10, 18, 28);
            if (length - 30*s > .0001f)
                Blit(new Rect(8*s, -14*s, length-30*s, 28*s), Tile.Arrow, 18, 10, 18, 28);
            Blit(new Rect(length-22*s, -14*s, 28*s, 28*s), Tile.Arrow, 36, 10, 28, 28);

            Tile glyph = label switch
            {
                "v" => Tile.V, "a" => Tile.A, "mg" => Tile.Weight, "N" => Tile.Normal,
                "Fтр" => Tile.Friction, "F" => Tile.Force, "FА" or "FA" => Tile.Buoyancy,
                _ => Tile.Arrow
            };
            if (glyph == Tile.Arrow) return;

            Vector2 half = new Vector2(W, H) * (.5f * ui);
            Vector2 limit = new Vector2(Screen.width, Screen.height) - half;
            if (limit.x < half.x || limit.y < half.y) return;
            Vector2 anchor = start + .68f * delta;
            Vector2 side = new Vector2(dir.y, -dir.x);
            if (Mathf.Abs(dir.x) < .3f ? side.x < 0 : side.y > 0) side = -side;
            Vector2 offset = side * (ui * (29f + 7f * Mathf.Abs(side.x*side.y)) + 4f * s);
            Vector2 p = anchor + offset, q = anchor - offset;
            Vector2 fit = Vector2.Min(limit, Vector2.Max(half, p));
            Vector2 other = Vector2.Min(limit, Vector2.Max(half, q));
            if ((other - q).sqrMagnitude < (fit - p).sqrMagnitude) fit = other;
            GUI.matrix = Matrix4x4.identity;
            Blit(new Rect(fit - half, 2f * half), glyph, 0, 0, W, H);
        }

        // The two replay components share one origin and one pixels-per-metre scale.
        // Their labels stay on opposite sides of the vertical, even through a zero crossing.
        internal static void Components(Vector2 at, Vector2 delta, Color horizontal, Color vertical)
        {
            if (Event.current.type != EventType.Repaint || !float.IsFinite(delta.sqrMagnitude)) return;
            float ui = Mathf.Clamp(Mathf.Min(Screen.width / 1340f, Screen.height / 754f), .88f, 2.25f);
            float hand = Mathf.Sign(delta.x);
            Axis(new Vector2(hand, 0), Mathf.Abs(delta.x), horizontal);
            Axis(new Vector2(0, Mathf.Sign(delta.y)), Mathf.Abs(delta.y), vertical);
            using var state = new Paint(at, Vector2.right, Color.white);
            Blit(new Rect(-9*ui, -9*ui, 18*ui, 18*ui), Tile.Origin, 1, 15, 18, 18);
            Label(Tile.Vx, horizontal, new Vector2(hand * Mathf.Max(46*ui, .68f*Mathf.Abs(delta.x)), -36*ui));
            Label(Tile.Vy, vertical, new Vector2(-hand * 46*ui, .68f*delta.y));

            void Axis(Vector2 direction, float length, Color tone)
            {
                if (length <= 0) return;
                using var stroke = new Paint(at, direction, tone);
                // Compress the dart along its axis first. Never move the tip beyond measured speed.
                float sx = Mathf.Min(ui, length / 22);
                float sy = Mathf.Min(ui, length / 11);
                float stem = length - 22*sx;
                if (stem > .001f)
                    Blit(new Rect(0, -14*ui, stem, 28*ui), Tile.Arrow, 18, 10, 18, 28);
                Blit(new Rect(stem, -14*sy, 28*sx, 28*sy), Tile.Arrow, 36, 10, 28, 28);
            }

            void Label(Tile glyph, Color tone, Vector2 offset)
            {
                Vector2 half = new Vector2(W, H) * (.5f * ui);
                Vector2 limit = new Vector2(Screen.width, Screen.height * .9f) - half;
                var centre = Vector2.Min(limit, Vector2.Max(half, at + offset));
                GUI.color = tone;
                Blit(new Rect(centre - at - half, 2*half), glyph, 0, 0, W, H);
            }
        }

        readonly struct Paint : System.IDisposable
        {
            readonly Matrix4x4 matrix;
            readonly Color color;

            internal Paint(Vector2 origin, Vector2 dir, Color tint)
            {
                Prepare();
                matrix = GUI.matrix;
                color = GUI.color;
                var m = Matrix4x4.identity;
                m.m00 = m.m11 = dir.x;
                m.m01 = -dir.y;
                m.m10 = dir.y;
                m.m03 = origin.x;
                m.m13 = origin.y;
                GUI.matrix = m;
                GUI.color = tint;
            }

            public void Dispose()
            {
                GUI.matrix = matrix;
                GUI.color = color;
            }
        }

        static void Blit(Rect dest, Tile tile, float x, float y, float w, float h)
        {
            var uv = new Rect(x/W, 1f - ((int)tile*H + y + h)/(Rows*H), w/W, h/(Rows*H));
            GUI.DrawTextureWithTexCoords(dest, atlas, uv);
        }

        // Small, tintable masks. The study uses drawn math letters. Keep them independent
        // of the current skin, including the Cyrillic force indices.
        static Texture2D MakeAtlas()
        {
            const int width = W * Samples, height = H * Samples * Rows;
            var pixels = new Color32[width * height];
            Tile tile = Tile.Arrow;
            void Pixel(int x, int y, float distance)
            {
                int i = (height - 1 - (int)tile*H*Samples - y) * width + x;
                float ink = Mathf.Clamp01(.5f - Samples * distance);
                float halo = Mathf.Clamp01(1 - distance / 3.4f);
                bool replay = tile is Tile.Vx or Tile.Vy or Tile.Origin;
                float opacity = ink + (1 - ink) * (replay ? .86f : .62f) * halo * halo;
                byte a = (byte)(255 * opacity);
                if (a <= pixels[i].a) return;
                byte c = (byte)(255 * (ink / opacity));
                pixels[i] = new Color32(c, c, c, a);
            }

            // Centre the grid strip on a texel in mip 1 for exact one-pixel lines.
            for (int j = 42*Samples; j < 45*Samples; ++j)
            for (int i = 0; i < 5*Samples; ++i)
                pixels[(height - 1 - j)*width+i] =
                    new Color32(255, 255, 255, (byte)(j / Samples == 43 ? 255 : 0));

            // 19 x 14.44 dart, 26% notch, radius 3.6 and stroke 2.28 at 1x.
            for (int j = 10*Samples; j < 38*Samples; ++j)
            for (int i = 0; i < width; ++i)
            {
                float x = (i + .5f)/Samples - 10, y = Mathf.Abs((j + .5f)/Samples - 24);
                float ring = Mathf.Abs(Mathf.Sqrt(x*x + y*y) - 3.6f) - 1.14f;
                float bar = Mathf.Max(y - 1.68f, Mathf.Max(3 - x, x - 36));
                float tip = Mathf.Max(.935f * (y - .38f * (48 - x)), .825f * (33.94f - x - .68421f * y));
                Pixel(i, j, Mathf.Min(ring, Mathf.Min(bar, tip)));
            }

            tile = Tile.Origin;
            for (int j = 15*Samples; j < 33*Samples; ++j)
            for (int i = Samples; i < 19*Samples; ++i)
            {
                float x = (i + .5f)/Samples - 10, y = (j + .5f)/Samples - 24;
                float radius = Mathf.Sqrt(x*x + y*y);
                Pixel(i, j, Mathf.Abs(radius - 3.35f) - 1.04f);
                if (radius < 2.1f)
                    pixels[(height - 1 - (int)tile*H*Samples - j)*width+i] = new Color32(12, 22, 24, 255);
            }

            void Stroke(float r, params float[] path)
            {
                var a = new Vector2(path[0] + 32, path[1] + 24);
                for (int k = 2; k < path.Length; k += 2)
                {
                    var b = new Vector2(path[k] + 32, path[k+1] + 24);
                    Vector2 d = b - a, pad = Vector2.one * (r + 3.5f);
                    Vector2Int lo = Vector2Int.FloorToInt(Samples * Vector2.Max(Vector2.zero, Vector2.Min(a, b) - pad));
                    Vector2Int hi = Vector2Int.CeilToInt(Samples * Vector2.Min(new Vector2(W,H), Vector2.Max(a, b) + pad));
                    for (int j = lo.y; j < hi.y; ++j)
                    for (int i = lo.x; i < hi.x; ++i)
                    {
                        Vector2 p = new Vector2(i + .5f, j + .5f) / Samples - a;
                        float t = Mathf.Clamp01(Vector2.Dot(p,d) / d.sqrMagnitude);
                        Pixel(i, j, (p - t*d).magnitude - r);
                    }
                    a = b;
                }
            }

            void Over()
            {
                Stroke(.95f, -10,-13, 11,-13);
                Stroke(.95f, 6,-17, 11,-13, 6,-9);
            }
            void Velocity(Tile glyph)
            {
                tile = glyph;
                Over();
                Stroke(1, -12,-2, -9,-5, -6,-5, -5,-2);
                Stroke(2.2f, -6,-3, -3,15);
                Stroke(1.2f, -3,16, 4,8, 9,1, 10,-3);
                Stroke(2.2f, 10,-4, 9,-2);
            }
            Velocity(Tile.V);
            Velocity(Tile.Vx);
            Stroke(1.1f, 8,8, 15,17);
            Stroke(1.1f, 17,8, 7,17);
            Velocity(Tile.Vy);
            Stroke(1.2f, 8,7, 11,15);
            Stroke(1.1f, 17,7, 10,17, 7,19, 5,18);
            tile = Tile.A;
            Over();
            Stroke(1.1f, 5,-1, 3,-5, -1,-5, -6,-2, -9,3, -10,10, -9,14, -6,16, -2,15, 3,9);
            Stroke(2.2f, -6,0, -9,5, -10,10, -9,14);
            Stroke(2.1f, 8,-4, 4,12);
            Stroke(1.1f, 4,11, 4,15, 6,16, 9,15, 12,10);

            tile = Tile.Weight;
            Stroke(1.6f, -19,-7, -23,8);
            Stroke(1.35f, -21,0, -15,-7, -12,-7, -11,-5, -14,8);
            Stroke(1.35f, -12,0, -6,-7, -3,-7, -2,-5, -5,8, -2,7);
            Stroke(1.45f, 20,-7, 15,12, 12,16, 7,17, 3,15);
            Stroke(1.35f, 18,-4, 15,-7, 10,-7, 6,-3, 4,3, 5,7, 9,8, 14,5, 18,-1);
            tile = Tile.Normal;
            Stroke(1.15f, -13,12, -8,12, -2,-12, -7,-12);
            Stroke(2, -2,-12, 6,12);
            Stroke(1.15f, 6,12, 12,-12, 7,-12, 15,-12);
            void Force(float x)
            {
                Stroke(2, x+1,-12, x-5,12);
                Stroke(1.1f, x-3,-12, x+13,-12, x+12,-8);
                Stroke(1.1f, x-2,-1, x+7,-1);
                Stroke(1, x+8,-4, x+6,2);
                Stroke(1, x-9,12, x,12);
            }
            tile = Tile.Force;
            Force(-2);
            tile = Tile.Friction;
            Force(-13);
            Stroke(1, -6,4, 5,4);
            Stroke(1.25f, 0,4, -2,14);
            Stroke(1.25f, 10,4, 7,19);
            Stroke(1, 10,7, 14,4, 18,4, 20,7, 19,11, 16,14, 12,14, 9,12);
            tile = Tile.Buoyancy;
            Force(-8);
            Stroke(1, 0,14, 11,0);
            Stroke(1.45f, 11,0, 14,14);
            Stroke(1, 4,9, 12,9);

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = "Meadow Ink", hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
