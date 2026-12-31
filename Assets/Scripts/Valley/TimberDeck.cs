using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Movement
{
    // Identity parent. One rigid top per bay, independent of the visible plank joints.
    [DisallowMultipleComponent]
    internal sealed class TimberDeck : MonoBehaviour
    {
        const int Bays = 11;
        const float Pitch = 2f, Length = Bays * Pitch, Width = 5.2f;
        internal const float HalfWidth = Width * .5f;
        readonly Rigidbody[] spans = new Rigidbody[Bays];
        readonly Mesh[] meshes = new Mesh[Bays];
        readonly float[] height = new float[Bays + 1];
        readonly float[] edgeDrop = new float[Bays + 1];
        GameObject root;
        Material material;

        internal void Build()
        {
            if (root) return;
            root = new GameObject("Timber crossing");
            root.transform.SetParent(transform, false);
            var shader = Shader.Find("Meadow/Alpine") ?? Shader.Find("Meadow/WorldKit");
            if (shader) material = new Material(shader) { name = "Weathered pine" };
            else
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", new Color(.59f, .46f, .32f));
                material.SetFloat("_Smoothness", .08f);
            }

            var timber = new Joinery();
            for (int i = 0; i < Bays; i++)
            {
                var bay = new GameObject("Timber bay " + (i + 1));
                bay.transform.SetParent(root.transform, false);
                bay.transform.localPosition = Vector3.forward * ((i + .5f) * Pitch);
                meshes[i] = timber.Make(i);
                bay.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                var renderer = bay.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;

                bool bank = i == 0 || i == Bays - 1;
                var floor = bay.AddComponent<BoxCollider>();
                floor.center = new Vector3(0, -.075f, 0);
                // 4 mm at each moving end covers the loss of horizontal reach when pitched.
                floor.size = new Vector3(Width, .15f, bank ? Pitch : Pitch + .008f);
                if (bank) continue;
                var body = bay.AddComponent<Rigidbody>();
                body.useGravity = false;
                body.isKinematic = true;
                spans[i] = body;
            }
        }

        // Measure the simulated rigid bay independently of the target profile.
        internal float MidspanEdgeDrop => -Width * (spans[Bays / 2].rotation * Vector3.right).y;

        // The height commanded for this physics step. Sample after Load for rail anchors.
        internal float Surface(float z, float x = 0)
        {
            if (z <= Pitch || z >= Length - Pitch) return 0f;
            float bay = z / Pitch;
            int i = Mathf.FloorToInt(bay);
            float centre = Mathf.Lerp(height[i], height[i + 1], bay - i);
            float drop = Mathf.Lerp(edgeDrop[i], edgeDrop[i + 1], bay - i);
            return centre - drop * x / Width;
        }

        // The truck origin is at road level between axles. Load either way, release off deck.
        internal bool Carries(Rigidbody body) => body && System.Array.IndexOf(spans, body) >= 0;

        internal void Load(Vector3 truckPos, float speed, float load, float loadX)
        {
            if (!root) return;
            float z = truckPos.z;
            float onSpan = Mathf.SmoothStep(0f, 1f, Mathf.Min(z, Length - z) / 5f);
            float across = Mathf.SmoothStep(0f, 1f, (Width * .5f + .88f - Mathf.Abs(truckPos.x)) / 1.76f);
            float near = Mathf.SmoothStep(0f, 1f, (1.2f - Mathf.Abs(truckPos.y)) / .8f);
            float sag = load * onSpan * across * near * (.112f + .018f * Mathf.Clamp01(Mathf.Abs(speed) / 14f));
            // The crossbeams resist twist. Limit the difference between edges to 30% of local sag.
            float bias = Mathf.Clamp(loadX / Width, -.3f, .3f);
            float response = 1f - Mathf.Exp(-10f * Time.fixedDeltaTime);
            bool changed = false;
            for (int i = 2; i < Bays - 1; i++)
            {
                float t = (i - 1f) / (Bays - 2);
                float shape = 4f * t * (1f - t);
                float dz = i * Pitch - z;
                float target = -sag * shape * shape * (.5f + .5f / (1f + .04f * dz * dz));
                changed |= Follow(ref height[i], target, response);
                changed |= Follow(ref edgeDrop[i], -target * bias, response);
            }
            if (!changed) return;

            // Move kinematically so TruckController sees the support velocity in its dampers.
            for (int i = 1; i < Bays - 1; i++)
            {
                float a = height[i], b = height[i + 1];
                spans[i].MovePosition(new Vector3(0, (a + b) * .5f, (i + .5f) * Pitch));
                // Each rigid bay uses the mean roll of its two suspended ends.
                float drop = (edgeDrop[i] + edgeDrop[i + 1]) * .5f;
                float roll = Mathf.Atan2(-drop, Width) * Mathf.Rad2Deg;
                spans[i].MoveRotation(Quaternion.Euler(Mathf.Atan2(a - b, Pitch) * Mathf.Rad2Deg, 0, roll));
            }
        }

        static bool Follow(ref float current, float target, float response)
        {
            float next = Mathf.Lerp(current, target, response);
            if (Mathf.Abs(next - target) < .00001f) next = target;
            if (current == next) return false;
            current = next;
            return true;
        }

        void OnDestroy()
        {
            if (root)
            {
                root.SetActive(false);
                Destroy(root);
            }
            foreach (var mesh in meshes) if (mesh) Destroy(mesh);
            if (material) Destroy(material);
        }

        // Reuse the builder across bays. Alpine reads linear albedo and treats alpha .55 as matte.
        sealed class Joinery
        {
            const int Boards = 7;
            const float Half = Pitch * .5f;
            readonly List<Vector3> points = new List<Vector3>(1152);
            readonly List<Color> colors = new List<Color>(1152);
            readonly List<int> indices = new List<int>(1728);
            readonly System.Random random = new System.Random(2941);
            readonly Color iron = new Color(.09f, .094f, .089f, 1f);

            float Range(float lo, float hi) => Mathf.Lerp(lo, hi, (float)random.NextDouble());

            static Color Tone(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

            public Mesh Make(int index)
            {
                points.Clear();
                colors.Clear();
                indices.Clear();
                for (int j = 0; j < Boards; j++)
                {
                    float start = -Half + j * Pitch / Boards;
                    float end = -Half + (j + 1) * Pitch / Boards;
                    bool first = index == 0 && j == 0, last = index == Bays - 1 && j == Boards - 1;
                    Board(first ? -Half : start + Range(.004f, .010f),
                          last ? Half : end - Range(.004f, .010f), first, last);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 2.44f;
                    var oak = Tone(new Color(.205f, .113f, .061f, .55f), Range(.82f, 1.14f));
                    Box(x, -.276f, 0, .31f, .252f, Pitch, oak);
                    Box(side * .88f, -.255f, 0, .23f, .21f, Pitch, Tone(oak, .74f));
                    // Iron straps on the exposed fascia, clear of the driving surface.
                    Box(x, -.281f, -.68f, .326f, .254f, .112f, iron);
                    Box(side * 2.61f, -.263f, -.68f, .018f, .05f, .05f, Tone(iron, 1.65f));
                }
                var mesh = new Mesh { name = "Pine, runners and iron " + (index + 1) };
                mesh.SetVertices(points);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                return mesh;
            }

            void Board(float start, float end, bool first, bool last)
            {
                float w = Width * .5f;
                float a = first ? start : start + Range(.009f, .019f);
                float b = last ? end : end - Range(.009f, .019f);
                var pine = new Color(.358f, .214f, .108f, .55f);
                var grey = new Color(.319f, .261f, .195f, .55f);
                var wood = Tone(Color.Lerp(pine, grey, Range(0, 1)), Range(.77f, 1.19f));
                Box(0, -.083f, (start + end) * .5f, Width, .134f, end - start, Tone(wood, .69f));

                // Rounded-over arrises and a pair of faded tyre paths, without a raised tyre lip.
                Quad(new Vector3(-w,-.016f,start), new Vector3(-w,0,a), new Vector3(w,0,a),
                     new Vector3(w,-.016f,start), Tone(wood, 1.23f));
                Quad(new Vector3(-w,0,b), new Vector3(-w,-.016f,end), new Vector3(w,-.016f,end),
                     new Vector3(w,0,b), Tone(wood, .86f));
                var worn = Color.Lerp(wood, new Color(.51f, .378f, .245f, .55f), Range(.26f, .65f));
                float lane = Range(.84f, .92f), r = Range(.12f, .21f);
                Strip(-w, -lane-r-.14f, wood, wood);
                Strip(-lane-r-.14f, -lane-r, wood, worn);
                Strip(-lane-r, -lane+r, worn, worn);
                Strip(-lane+r, -lane+r+.14f, worn, wood);
                Strip(-lane+r+.14f, lane-r-.14f, wood, wood);
                Strip(lane-r-.14f, lane-r, wood, worn);
                Strip(lane-r, lane+r, worn, worn);
                Strip(lane+r, lane+r+.14f, worn, wood);
                Strip(lane+r+.14f, w, wood, wood);

                void Strip(float l, float h, Color left, Color right) =>
                    Quad(new Vector3(l,0,a), new Vector3(l,0,b), new Vector3(h,0,b), new Vector3(h,0,a), left, right);

                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * w;
                    Quad(new Vector3(x,-.016f,start), new Vector3(x,-.016f,end),
                         new Vector3(x,0,b), new Vector3(x,0,a), Tone(wood, .77f), flip: side > 0);
                    Box(side * 2.44f, .001f, (a + b) * .5f, .045f, .008f, .045f, iron);
                }

                // Narrow, tapered grain checks. Keep each in its own band to avoid overlap.
                for (int k = 0; k < 6; k++)
                {
                    float z = Mathf.Lerp(a, b, (k + Range(.36f, .64f)) / 6f);
                    float x = Range(-2.55f, 1.55f), tip = x + Range(.16f, .92f);
                    float d = Range(.004f, .013f);
                    var grain = Tone(wood, k % 3 == 0 ? 1.36f : Range(.49f, .82f));
                    Quad(new Vector3(x,.0015f,z-d), new Vector3(x+.06f,.0015f,z+d),
                         new Vector3(tip,.0015f,z+.003f), new Vector3(tip-.05f,.0015f,z-.002f), grain);
                }
            }

            void Box(float x, float y, float z, float width, float depth, float length, Color c)
            {
                var centre = new Vector3(x, y, z);
                var half = new Vector3(width, depth, length) * .5f;
                for (int axis = 0; axis < 3; axis++)
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        var face = centre;
                        face[axis] += sign * half[axis];
                        Vector3 u = Vector3.zero, v = Vector3.zero;
                        int i = (axis + 1) % 3, j = (axis + 2) % 3;
                        u[i] = half[i];
                        v[j] = sign * half[j];
                        Quad(face-u-v, face+u-v, face+u+v, face-u+v, c);
                    }
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color left, Color? right = null, bool flip = false)
            {
                int i = points.Count;
                points.Add(a); points.Add(b); points.Add(c); points.Add(d);
                colors.Add(left); colors.Add(left); colors.Add(right ?? left); colors.Add(right ?? left);
                int j = flip ? i + 3 : i + 1, k = flip ? i + 1 : i + 3;
                indices.Add(i); indices.Add(j); indices.Add(i + 2);
                indices.Add(i); indices.Add(i + 2); indices.Add(k);
            }
        }
    }
}
