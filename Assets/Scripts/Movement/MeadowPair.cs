using UnityEngine;

namespace Meadow.Movement
{
    // Two equal striped balls. Only the flower holds the second ball, and only before
    // release. From that step on both rigidbodies are free to hit the actual pasture.
    [DefaultExecutionOrder(30)]
    public sealed class MeadowPair : MonoBehaviour
    {
        internal static readonly Vector3 CloseMark = new(-.42f, 0, -1.11f);
        internal static readonly Vector3 FarMark = new(-.46f, 0, 4.79f);
        const float SweetSpot = .68f;
        internal CarryProp Twin { get; private set; }
        internal CarryProp Flyer { get; private set; }
        internal int Releases { get; private set; }
        internal int Finished { get; private set; }
        internal int Matches { get; private set; }
        internal float StartTime { get; private set; }
        internal Vector3 LaunchPoint { get; private set; }
        internal Vector3 DropPoint { get; private set; }
        internal float FlyTime { get; private set; }
        internal float DropTime { get; private set; }
        internal Vector3 FirstHit { get; private set; }
        internal Vector3 SecondHit { get; private set; }
        internal bool InFlight { get; private set; }
        internal bool LastMatch { get; private set; }
        internal bool Framing => offered || (Twin && Twin.gameObject.activeSelf && Time.fixedTime - StartTime < .86f);

        MeadowGrip grip;
        ExplorerRagdoll player;
        OrbitCamera cameraRig;
        Collider grass;
        LandingFlowers near, far;
        readonly Collider[] occupants = new Collider[8];
        int flyHits, dropHits;
        bool offered, onMark, onHome;
        float raised, retract;

        // Grade a narrow strip of grass, feathering the edges into the slope. Build the
        // visible surface and the collider from the same vertices. Leave all hills intact.
        internal static void LevelLane(GameObject pasture)
        {
            var meadow = pasture.GetComponent<MeshFilter>().mesh;
            var cover = GameObject.Find("Buttercups and grass");
            static float Weight(Vector3 v)
            {
                float edge = Mathf.Max(Mathf.Abs(v.x + .15f) - 1.65f, Mathf.Abs(v.z - 2.8f) - 2.7f);
                float cup = Mathf.Max(Mathf.Abs(v.x - CloseMark.x), Mathf.Abs(v.z - CloseMark.z)) - .42f;
                edge = Mathf.Min(edge, cup * 2);
                return 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(edge / 1.25f));
            }
            if (cover)
            {
                var blades = cover.GetComponent<MeshFilter>().mesh;
                var positions = blades.vertices;
                for (int i = 0; i < positions.Length; i++)
                {
                    var v = positions[i];
                    float weight = Weight(v);
                    if (weight == 0) continue;
                    // MeadowStudio.Ht on the flat center, before the hills and lake.
                    float d = Mathf.Sqrt(v.x * v.x * .53f + v.z * v.z);
                    float h = Mathf.SmoothStep(0, 1, (d - 1.3f) / 5) *
                        (.23f * Mathf.Sin(v.x * .56f + v.z * .38f) + .18f * Mathf.Sin(v.z * .62f) - .049f * v.z);
                    positions[i].y -= weight * h;
                }
                blades.vertices = positions;
            }
            var points = meadow.vertices;
            for (int i = 0; i < points.Length; i++) points[i].y *= 1 - Weight(points[i]);
            meadow.vertices = points;
            meadow.RecalculateBounds();
        }

        internal void Begin(MeadowGrip hands, ExplorerRagdoll body, OrbitCamera orbit, Collider pasture)
        {
            grip = hands;
            grip.Pair = this;
            player = body;
            cameraRig = orbit;
            grass = pasture;
            Flyer = grip.Props[0];
            var seed = Resources.Load<MeadowKit>("MeadowKit").ball;
            var item = Instantiate(seed, CloseMark, Quaternion.identity);
            item.name = "Flower ball";
            Twin = item.AddComponent<CarryProp>();
            var surface = Flyer.Shape.sharedMaterial;
            Twin.Prepare(PropKind.Ball, Flyer.Radius, surface.bounciness, surface.dynamicFriction, Flyer.Body.angularDamping);
            Twin.Sound = player.Sound;
            Twin.ImpactPitch = 1.23f;
            var paint = grass.GetComponent<Renderer>().sharedMaterial;
            near = LandingFlowers.Plant(CloseMark, paint, 8);
            far = LandingFlowers.Plant(FarMark, paint, 17);
            ResetPair();
        }

        internal void HideSpray(bool hide)
        {
            if (near) near.HideSpray(hide);
            if (far) far.HideSpray(hide);
        }

        internal void ResetPair()
        {
            if (!Twin) return;
            InFlight = offered = false;
            StartTime = -10;
            Twin.Held = true;
            Twin.Body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            Twin.Body.isKinematic = true;
            Twin.Body.detectCollisions = false;
            Twin.Body.rotation = Quaternion.identity;
            Twin.Body.position = CloseMark - Vector3.up;
            Twin.gameObject.SetActive(false);
            raised = -Twin.Radius;
            retract = -1;
            near.Clear();
            far.Clear();
        }

        bool InReach()
        {
            if (!player.Grounded || player.Limp || player.Rising || grip.Item != Flyer ||
                grip.State != MeadowGrip.Phase.Carrying || !Twin.Held) return false;
            var feet = player.Feet;
            return Mathf.Abs(feet.x + .52f) < .64f && Mathf.Abs(feet.z - .14f) < .63f &&
                Mathf.Abs(Mathf.DeltaAngle(cameraRig.Yaw, 0)) < 29 &&
                Vector3.ProjectOnPlane(Flyer.Centre - CloseMark, Vector3.up).sqrMagnitude > .74f;
        }

        void FixedUpdate()
        {
            if (!Twin) return;
            if (!Twin.Held)
            {
                if (InFlight) ReadContacts();
                else if (retract > 0)
                {
                    // Return the spent flower ball to its cup after the last small bounce.
                    float t = (Time.fixedTime - retract) / .32f;
                    if (t >= 1) ResetPair();
                    else Twin.Body.position = CloseMark - Vector3.up * Mathf.SmoothStep(0, .85f, t);
                }
                else if (Time.fixedTime - StartTime > 2.05f)
                {
                    if (Vector3.Distance(Twin.Centre, CloseMark + Vector3.up * Twin.Radius) > .10f)
                    {
                        ResetPair();
                        return;
                    }
                    Twin.Body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                    Twin.Body.detectCollisions = false;
                    Twin.Body.isKinematic = true;
                    retract = Time.fixedTime;
                }
                return;
            }
            offered = InReach() && player.Velocity.sqrMagnitude < (offered ? .56f : .23f);
            raised = Mathf.MoveTowards(raised, offered ? Flyer.Centre.y : -Twin.Radius, Time.fixedDeltaTime * 3.8f);
            bool visible = raised > -Twin.Radius + .001f;
            if (Twin.gameObject.activeSelf != visible) Twin.gameObject.SetActive(visible);
            if (visible) Twin.Body.position = CloseMark + Vector3.up * (raised - Twin.Radius);
            near.Lift = Mathf.Clamp(raised - Twin.Radius, 0, 1.4f);
            far.Ready = near.Ready = offered;
        }

        internal bool DropTogether(CarryProp prop)
        {
            if (!offered || prop != Flyer || !InReach() || player.Velocity.sqrMagnitude > .23f ||
                Mathf.Abs(raised - prop.Centre.y) > .09f) return false;
            LaunchPoint = prop.Centre;
            var drop = CloseMark + Vector3.up * LaunchPoint.y;
            // Never issue a drop through another prop.
            int count = Physics.OverlapSphereNonAlloc(drop, Twin.Radius - .012f, occupants,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (occupants[i] != Twin.Shape) return false;
            Twin.Body.position = drop - Vector3.up * Twin.Radius;
            Twin.Body.isKinematic = false;
            Twin.Body.detectCollisions = true;
            Twin.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Twin.Held = false;
            Twin.Body.linearVelocity = Vector3.zero;
            Twin.Body.angularVelocity = Vector3.zero;
            Twin.Body.WakeUp();
            DropPoint = Twin.Centre;
            flyHits = Flyer.GroundContacts;
            dropHits = Twin.GroundContacts;
            FlyTime = DropTime = -1;
            onHome = onMark = LastMatch = offered = false;
            InFlight = true;
            StartTime = Time.fixedTime;
            Releases++;
            near.Lift = 0;
            return true;
        }

        void ReadContacts()
        {
            if (FlyTime < 0 && Flyer.GroundContacts != flyHits)
            {
                // Contact callbacks occur in the step that just integrated the bodies.
                // An impulse and a hit on the same step are one tick apart in the trace.
                FlyTime = Flyer.GroundTime + Time.fixedDeltaTime - StartTime;
                FirstHit = Flyer.GroundPoint;
                onMark = Flyer.LandedOn == grass && Vector3.Distance(FirstHit, FarMark) <= SweetSpot;
                if (onMark) far.Touch();
            }
            if (DropTime < 0 && Twin.GroundContacts != dropHits)
            {
                DropTime = Twin.GroundTime + Time.fixedDeltaTime - StartTime;
                SecondHit = Twin.GroundPoint;
                onHome = Twin.LandedOn == grass && Vector3.Distance(SecondHit, CloseMark) <= SweetSpot;
                if (onHome) near.Touch();
            }
            if ((DropTime < 0 || FlyTime < 0) && Time.fixedTime - StartTime < 2f && !Flyer.Held) return;
            InFlight = false;
            Finished++;
            LastMatch = onMark && onHome && Mathf.Abs(FlyTime - DropTime) <= Time.fixedDeltaTime + .0001f;
            near.Ready = far.Ready = false;
            if (!LastMatch) return;
            Matches++;
            near.Burst();
            far.Burst();
        }
    }
}
