using UnityEngine;
using UnityEngine.Rendering;
using Meadow.Vehicle;

namespace Meadow.Movement
{
    // A short out-and-back road. The same suspension, wheel contact and engine as Winter.
    [DefaultExecutionOrder(100)]
    public sealed class RopePass : MonoBehaviour
    {
        [SerializeField] GameObject truck;
        [SerializeField] GameObject[] dressing;
        PassDriver driver;
        TimberDeck deck;
        SpanRopes ropes;
        Mesh sky;
        Material atmosphere;
        float age, message;
        bool departed, crossedMiddle;
        internal bool ArrivalVisible => message > 0;
        internal float Sag => -deck.Surface(11);
        // Metres at midspan. Positive when the +X edge is lower.
        internal float EdgeDrop => deck.MidspanEdgeDrop;

        void Start()
        {
            var eye = new GameObject("Pass camera") { tag = "MainCamera" };
            var cam = eye.AddComponent<Camera>();
            eye.AddComponent<AudioListener>();
            cam.nearClipPlane = .1f;
            cam.farClipPlane = 470;
            cam.fieldOfView = 50;
            cam.allowHDR = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.77f, .88f, 1);
            Daylight();
            GorgeTerrain.Build(transform);
            Dress();
            deck = gameObject.AddComponent<TimberDeck>();
            deck.Build();
            ropes = gameObject.AddComponent<SpanRopes>();
            ropes.Build();
            driver = gameObject.AddComponent<PassDriver>();
            driver.BuildFromPrefab(cam, truck);
        }

        void Daylight()
        {
            var light = new GameObject("Afternoon").AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1, .93f, .81f);
            light.intensity = 1.75f;
            light.shadows = LightShadows.Soft;
            light.shadowBias = .2f;
            light.shadowNormalBias = .27f;
            light.transform.rotation = Quaternion.Euler(41, -48, 0);
            RenderSettings.sun = light;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.61f, .70f, .88f);
            RenderSettings.ambientEquatorColor = new Color(.54f, .53f, .52f);
            RenderSettings.ambientGroundColor = new Color(.37f, .28f, .21f);
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Mountain sky";
            dome.transform.SetParent(transform, false);
            dome.transform.localScale = Vector3.one * 680;
            dome.GetComponent<Collider>().enabled = false;
            sky = dome.GetComponent<MeshFilter>().mesh;
            sky.colors32 = new Color32[sky.vertexCount];
            var renderer = dome.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = atmosphere = new Material(Shader.Find("Meadow/Alpine"));
        }

        void Dress()
        {
            var rng = new System.Random(17);
            float Range(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());
            void Place(int index, float x, float z, float size)
            {
                float y = GorgeTerrain.Height(x, z);
                if (y <= -9 || !dressing[index]) return;
                var art = Instantiate(dressing[index], new Vector3(x, y - .035f, z),
                    Quaternion.Euler(0, Range(0, 360), 0), transform);
                art.transform.localScale *= size;
                foreach (var body in art.GetComponentsInChildren<Rigidbody>())
                    body.isKinematic = true;
                foreach (var shape in art.GetComponentsInChildren<Collider>()) shape.enabled = false;
                if (index <= 1)
                {
                    var trunk = new GameObject("Trunk");
                    trunk.transform.SetParent(transform, false);
                    trunk.transform.position = new Vector3(x, y, z);
                    var collider = trunk.AddComponent<CapsuleCollider>();
                    collider.center = Vector3.up * 2;
                    collider.height = 5;
                    collider.radius = .18f * size;
                }
            }

            // Vary the density in patches. Keep both approaches and the sightline over the gorge open.
            for (int bank = -1; bank <= 1; bank += 2)
            for (int side = -1; side <= 1; side += 2)
            {
                float rim = bank == 1 ? 22 : 0;
                for (int i = 0; i < 22; i++)
                {
                    float t = Range(1, 46);
                    float bend = Mathf.Max(0, t - (bank > 0 ? 12 : 26));
                    float centre = bank * .0055f * bend * bend;
                    float z = rim + bank * t;
                    float x = centre + side * Range(6, 28);
                    Place(i % 2, x, z, Range(.89f, 1.72f));
                    if (i % 3 == 0) Place(1, x + side * 2.8f, z + 1, Range(.65f, .97f));
                    Place(2, x - side, z - 1.2f, Range(.48f, 1.6f));
                    float shoulder = centre + side * Range(3.95f, 7.5f);
                    Place(i % 5 == 0 ? 2 : 3, shoulder, z, Range(.6f, 1.22f));
                    for (int j = 0; j < 3; j++)
                        Place(j == 0 && i % 3 == 0 ? 5 : 4, centre + side * Range(2.65f, 4.7f), z + j * .4f, Range(.6f, 1.7f));
                }
            }
        }

        void FixedUpdate()
        {
            if (!driver || !driver.Truck) return;
            var vehicle = driver.Truck;
            // The stock truck throws bright snow. Leave the timber clean and use light dust on dirt.
            float rear = vehicle.Body.position.z - (vehicle.Body.rotation * Vector3.forward).z * 1.35f;
            vehicle.SprayColor = rear >= 0 && rear <= 22 ? Color.clear : new Color(.67f, .47f, .27f, .27f);
            float load = 0, moment = 0;
            for (int i = 0; i < vehicle.Wheels.Count; ++i)
            {
                var w = vehicle.Wheels[i];
                if (!w.Grounded || !deck.Carries(w.Ground)) continue;
                load += w.Load;
                moment += w.Load * w.Contact.x;
            }
            float weight = TruckController.Mass * Mathf.Max(1, -Physics.gravity.y);
            float loadX = load > 0 ? moment / load : 0;
            if (departed && load > 0 && Mathf.Abs(vehicle.Body.position.z - 11) < 2) crossedMiddle = true;
            deck.Load(vehicle.Body.position, vehicle.Speed, Mathf.Clamp01(load / weight), loadX);
            ropes.Deflect(deck);
        }

        void Update()
        {
            if (ValleyKeys.Switch() || !driver || !driver.Truck) return;
            age += Time.deltaTime;
            message -= Time.deltaTime;
            var vehicle = driver.Truck;
            var p = vehicle.Body.position;
            if (p.z < -4)
            {
                departed = true;
                crossedMiddle = false;
            }
            if (p.z < 22) message = 0;
            if (crossedMiddle && p.z > 24 && vehicle.GroundedWheels == 4 && Mathf.Abs(p.x) < 3)
            {
                departed = crossedMiddle = false;
                message = 3;
            }
        }

        void OnGUI()
        {
            if (message > 0) ValleyKeys.Caption("Переправа пройдена         R   Ещё раз         F2   На луг", Mathf.Clamp01(message));
            else if (age < 6) ValleyKeys.Caption("WASD   Вождение         Пробел   Ручник         R   Сначала", Mathf.Clamp01(6 - age));
        }

        void OnDestroy()
        {
            if (sky) Destroy(sky);
            if (atmosphere) Destroy(atmosphere);
        }
    }
}
