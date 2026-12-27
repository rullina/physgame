#if PHYSGAME_TRIALS
#if PHYS_SNOW
using Meadow.Ui;
using Meadow.Vehicle;
using Meadow.Winter;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Physgame.Trials
{
    // Winter's forward-only surface draws these ribbons without a renderer feature.
    [DefaultExecutionOrder(300), DisallowMultipleComponent]
    public sealed class SnowTrial : MonoBehaviour
    {
        const int Capacity = 768;
        const int Row = 4, Vertices = 2 * Row, Indices = 18;
        const float Spacing = .18f, BreakDistance = 1.6f;

        struct Sample
        {
            public Vector3 point, normal, side;
            public float slip;
            public bool valid;
        }

        readonly Sample[] previous = new Sample[2];
        readonly Vector3[] positions = new Vector3[Capacity * Vertices];
        readonly Vector3[] normals = new Vector3[Capacity * Vertices];
        readonly Color32[] colors = new Color32[Capacity * Vertices];
        readonly Vector2[] uv = new Vector2[Capacity * Vertices];
        readonly Vector2[] detail = new Vector2[Capacity * Vertices];
        readonly int[] indices = new int[Capacity * Indices];

        TruckController truck;
        Transform ground, road;
        Material paint;
        Texture2D localNoise;
        Mesh tracks;
        MeshRenderer display;
        bool dirty;
        int next, count;

        void Start()
        {
            var map = FindAnyObjectByType<WinterMap>();
            truck = FindAnyObjectByType<TruckController>();
            if (!truck || !map || !map.surface || !map.Ground || truck.Wheels.Count < 4)
            {
                Debug.LogWarning("Snow tracks need the Winter map and truck.");
                enabled = false;
                return;
            }
            ground = map.Ground.Find("Snow and rock");
            road = map.Ground.Find("Road");
            if (!ground || !road)
            {
                Debug.LogWarning("Snow tracks could not identify Winter's terrain and road.");
                enabled = false;
                return;
            }

            var noise = Resources.Load<Texture2D>("GlobalSnow/Textures/Noise5");
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "TrialData", "Noise5.jpg");
            if (!noise && System.IO.File.Exists(path))
            {
                localNoise = new Texture2D(2, 2, TextureFormat.RGB24, true, true);
                if (ImageConversion.LoadImage(localNoise, System.IO.File.ReadAllBytes(path), true))
                {
                    localNoise.wrapMode = TextureWrapMode.Repeat;
                    noise = localNoise;
                }
            }
            paint = new Material(map.surface) { name = "Packed snow" };
            paint.SetTexture("_Detail", noise ? noise : map.detail);
            paint.SetFloat("_Bump", .004f);
            Debug.Log(noise ? "Snow tracks: Global Snow noise texture, native mesh."
                            : "Snow tracks: Winter detail texture, native mesh.");

            tracks = new Mesh { name = "Rear tyre tracks" };
            tracks.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = tracks;
            display = gameObject.AddComponent<MeshRenderer>();
            display.sharedMaterial = paint;
            display.shadowCastingMode = ShadowCastingMode.Off;
            for (int segment = 0; segment < Capacity; segment++)
            {
                // Two pale edges and a compressed centre. Winter.shader samples red for channel 0.
                for (int j = 0; j < Vertices; j++)
                    detail[segment * Vertices + j] = new Vector2(noise ? 0 : 1, .24f);
                for (int j = 0; j < Row - 1; j++)
                {
                    int at = segment * Indices + j * 6, v = segment * Vertices + j;
                    indices[at] = v;
                    indices[at + 1] = v + Row;
                    indices[at + 2] = v + 1;
                    indices[at + 3] = v + 1;
                    indices[at + 4] = v + Row;
                    indices[at + 5] = v + Row + 1;
                }
            }
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.bKey.wasPressedThisFrame)
            {
                display.enabled = !display.enabled;
                BreakTracks();
            }
            if (keys.kKey.wasPressedThisFrame)
            {
                count = next = 0;
                dirty = false;
                tracks.Clear();
                BreakTracks();
            }
            if (keys.rKey.wasPressedThisFrame || keys.digit1Key.wasPressedThisFrame ||
                keys.digit2Key.wasPressedThisFrame || keys.digit3Key.wasPressedThisFrame ||
                keys.digit4Key.wasPressedThisFrame || keys.digit5Key.wasPressedThisFrame)
                BreakTracks();
        }

        void BreakTracks() => previous[0] = previous[1] = default;

        void FixedUpdate()
        {
            if (!display || !display.enabled || !truck || truck.ExternalControl || truck.Tipped)
            {
                BreakTracks();
                return;
            }
            // TruckController has already probed this physics step. Skip the front pair to avoid
            // layering nearly coplanar tracks when the rear tyres roll over them.
            for (int i = 0; i < 2; i++)
                SampleWheel(truck.Wheels[i + 2], ref previous[i]);
        }

        void SampleWheel(TruckWheel wheel, ref Sample last)
        {
            if (!wheel.Grounded || wheel.Load <= 0 || wheel.Normal.y < .75f)
            {
                last = default;
                return;
            }

            Vector3 delta = wheel.Contact - last.point;
            if (last.valid && delta.sqrMagnitude < Spacing * Spacing) return;

            // The wheel exposes its contact but no collider. Exclude timber, lake ice and props.
            if (!Physics.Raycast(wheel.Contact + wheel.Normal * .08f, -wheel.Normal, out var hit,
                    .16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                (hit.collider.transform.parent != ground && hit.collider.transform.parent != road))
            {
                last = default;
                return;
            }

            var current = new Sample
            {
                point = wheel.Contact, normal = wheel.Normal, valid = true,
                slip = Mathf.Clamp01(wheel.Slip / 5f)
            };
            if (last.valid && delta.sqrMagnitude <= BreakDistance * BreakDistance)
            {
                current.side = Vector3.Cross(current.normal, delta).normalized;
                if (last.side == Vector3.zero) last.side = current.side;
                if (Vector3.Dot(last.side, current.side) < 0) current.side = -current.side;
                int start = next * Vertices;
                WriteRow(start, last);
                WriteRow(start + Row, current);
                next = (next + 1) % Capacity;
                count = Mathf.Min(count + 1, Capacity);
                dirty = true;
            }
            last = current;
        }

        void WriteRow(int start, Sample sample)
        {
            float width = Mathf.Lerp(.175f, .235f, sample.slip);
            Color packed = Color.Lerp(new Color(.14f, .23f, .38f), new Color(.055f, .095f, .19f), sample.slip);
            for (int j = 0; j < Row; j++)
            {
                bool edge = j == 0 || j == Row - 1;
                float offset = (j < 2 ? -1 : 1) * width * (edge ? 1 : .65f);
                var p = sample.point + sample.side * offset + sample.normal * (edge ? .026f : .014f);
                int i = start + j;
                positions[i] = p;
                normals[i] = sample.normal;
                colors[i] = edge ? new Color(.75f, .84f, .99f) : packed;
                uv[i] = new Vector2(p.x, p.z) * .35f;
            }
        }

        void LateUpdate()
        {
            if (!dirty) return;
            dirty = false;
            int size = count * Vertices;
            tracks.SetVertices(positions, 0, size);
            tracks.SetNormals(normals, 0, size);
            tracks.SetColors(colors, 0, size);
            tracks.SetUVs(0, uv, 0, size);
            tracks.SetUVs(1, detail, 0, size);
            tracks.SetTriangles(indices, 0, count * Indices, 0);
        }

        void OnGUI()
        {
            if (!display) return;
            var panel = new Rect(Screen.width - 254, 12, 242, 60);
            MeadowUi.Plate(panel);
            MeadowUi.Head(new Rect(panel.x + 12, 17, 218, 24),
                display.enabled ? "TYRE TRACKS" : "TRACKS OFF", 20, MeadowUi.Paper);
            MeadowUi.Text(new Rect(panel.x + 12, 43, 218, 22),
                display.enabled ? "B  Hide tracks      K  Clear" : "B  Show tracks      K  Clear", 16, MeadowUi.Amber);
        }

        void OnDestroy()
        {
            if (tracks) Destroy(tracks);
            if (paint) Destroy(paint);
            if (localNoise) Destroy(localNoise);
        }
    }
}
#endif

#endif
