#if PHYSGAME_TRIALS
#if PHYS_FEEL
using Meadow.Ui;
using MoreMountains.Tools;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Physgame.Trials
{
    // Bounce creates the ball at order 150. Keep its collider and squash untouched.
    [DefaultExecutionOrder(160)]
    public sealed class FeelTrial : MonoBehaviour
    {
        const int Sides = 24;
        const float Duration = .19f;
        readonly Vector3[] directions = new Vector3[Sides];
        readonly Vector3[] vertices = new Vector3[2 * Sides];
        BounceTrial bounce;
        ContactListener listener;
        Collider pasture;
        Mesh ring;
        MeshRenderer visual;
        bool show = true;
        float started, strength;

        void Start()
        {
            bounce = GetComponent<BounceTrial>();
            pasture = GameObject.Find("Pasture")?.GetComponent<Collider>();
            if (!bounce || !bounce.isActiveAndEnabled || !pasture)
            {
                enabled = false;
                return;
            }

            var obj = new GameObject("Bounce impact ring");
            obj.transform.SetParent(transform, false);
            ring = new Mesh { name = "Feel impact" };
            ring.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh = ring;
            visual = obj.AddComponent<MeshRenderer>();
            visual.enabled = false;
            visual.shadowCastingMode = ShadowCastingMode.Off;
            visual.sharedMaterial = pasture.GetComponent<MeshRenderer>().sharedMaterial;

            var colors = new Color[vertices.Length];
            var normals = new Vector3[vertices.Length];
            var indices = new int[Sides * 6];
            for (int i = 0; i < Sides; ++i)
            {
                directions[i] = Quaternion.Euler(0, 360f * i / Sides, 0) * Vector3.forward;
                int a = i * 2, b = (a + 2) % vertices.Length, k = i * 6;
                // Meadow/Alpine uses this alpha range for unlit vertex colors.
                colors[a] = colors[a + 1] = new Color(1f, .88f, .58f, .2f);
                normals[a] = normals[a + 1] = Vector3.up;
                indices[k] = a; indices[k + 1] = a + 1; indices[k + 2] = b;
                indices[k + 3] = b; indices[k + 4] = a + 1; indices[k + 5] = b + 1;
            }
            ring.vertices = vertices;
            ring.colors = colors;
            ring.normals = normals;
            ring.triangles = indices;
            BindBall();
        }

        void BindBall()
        {
            var ball = GameObject.Find("Meadow ball");
            if (!ball) return; // Bounce can retry a blocked spawn.
            listener = ball.AddComponent<ContactListener>();
            listener.Owner = this;
        }

        sealed class ContactListener : MonoBehaviour
        {
            public FeelTrial Owner;

            void OnCollisionEnter(Collision hit)
            {
                if (!Owner || !Owner.isActiveAndEnabled || !Owner.show ||
                    hit.collider != Owner.pasture || hit.contactCount == 0) return;
                var contact = hit.GetContact(0);
                float speed = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, contact.normal));
                if (speed < 1.8f) return;
                Owner.started = Time.time;
                Owner.strength = Mathf.InverseLerp(1.8f, 7f, speed);
                Owner.visual.transform.SetPositionAndRotation(contact.point + contact.normal * .018f,
                    Quaternion.FromToRotation(Vector3.up, contact.normal));
                Owner.visual.enabled = true;
#if TRIAL_CHECK
                Debug.Log($"[Feel] Ring at {speed:F2} m/s");
#endif
            }

            void OnDisable()
            {
                // Bounce deactivates the ball on recall, even within one frame.
                if (Owner && Owner.visual) Owner.visual.enabled = false;
            }
        }

        void Update()
        {
            if (!bounce || !bounce.isActiveAndEnabled)
            {
                enabled = false;
                return;
            }
            if (!listener) BindBall();
            if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame)
            {
                show = !show;
                visual.enabled = false;
            }
        }

        void LateUpdate()
        {
            if (!visual.enabled) return;
            float t = Mathf.Clamp01((Time.time - started) / Duration);
            if (t >= 1f)
            {
                visual.enabled = false;
                return;
            }
            float radius = Mathf.Lerp(.26f, .52f + .26f * strength, MMTweenDefinitions.EaseOut_Cubic(t));
            float width = (.036f + .026f * strength) * (1f - MMTweenDefinitions.EaseIn_Quadratic(t));
            for (int i = 0; i < Sides; ++i)
            {
                vertices[2 * i] = directions[i] * (radius - width);
                vertices[2 * i + 1] = directions[i] * radius;
            }
            ring.vertices = vertices;
        }

        void OnGUI()
        {
            if (!visual || Event.current.type != EventType.Repaint) return;
            MeadowUi.Begin(out float w, out float h);
            var rect = new Rect((w - 186) * .5f, h - 104, 186, 32);
            MeadowUi.Fill(rect, MeadowUi.Ink);
            MeadowUi.Text(rect, show ? "J    Impact ring   ON" : "J    Impact ring   OFF",
                17, show ? MeadowUi.Amber : MeadowUi.Paper, TextAnchor.MiddleCenter);
        }

        void OnDisable()
        {
            if (visual) visual.enabled = false;
        }

        void OnDestroy()
        {
            if (listener) Destroy(listener);
            if (visual) Destroy(visual.gameObject);
            if (ring) Destroy(ring);
        }
    }
}
#endif

#endif
