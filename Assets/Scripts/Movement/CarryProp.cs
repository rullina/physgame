using UnityEngine;

namespace Meadow.Movement
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CarryProp : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public Collider Shape { get; private set; }
        public float Radius { get; private set; }
        public bool Held { get; internal set; }
        public Vector3 Centre => Body.worldCenterOfMass;
        public Vector3 Home { get; private set; }
        Quaternion homeTurn;
        PhysicsMaterial surface;

        public void Prepare(float radius, float bounce, float friction, float rolling)
        {
            Body = GetComponent<Rigidbody>();
            Shape = GetComponentInChildren<Collider>();
            Radius = radius;
            Home = Body.position;
            homeTurn = Body.rotation;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.linearDamping = 0;
            Body.angularDamping = rolling;
            Body.maxDepenetrationVelocity = 5;
            Body.solverIterations = 12;
            surface = new PhysicsMaterial(name)
            {
                bounciness = bounce,
                dynamicFriction = friction,
                staticFriction = Mathf.Min(1, friction * 1.2f),
                bounceCombine = PhysicsMaterialCombine.Maximum,
                frictionCombine = PhysicsMaterialCombine.Average
            };
            Shape.sharedMaterial = surface;
        }

        public void ReturnHome()
        {
            Body.position = Home;
            Body.rotation = homeTurn;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.WakeUp();
        }

        void FixedUpdate()
        {
            if (Held) return;
            var at = Body.position;
            if (at.y < -3.1f || Mathf.Abs(at.x) > 17.6f || at.z < -13 || at.z > 15) ReturnHome();
        }

        void OnDestroy()
        {
            if (surface) Destroy(surface);
        }
    }
}
