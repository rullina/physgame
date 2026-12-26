using UnityEngine;

namespace Meadow.Vehicle
{
    /// <summary>
    /// Loads the truck model, or builds a simple stand-in, and moves its wheels. Wheels hang from
    /// pivots in truck space, so odd node rotations from the model import do not matter.
    /// </summary>
    public sealed class TruckVisuals : MonoBehaviour
    {
        const float SteeringRatio = 6;
        static readonly Vector3 SteeringAxis = new Vector3(0, .643f, -.766f); // Column, toward the driver.

        sealed class Rig
        {
            public Transform Ride, Steer, Spin;
            public float Turned;
        }

        readonly Rig[] rigs = new Rig[4];
        TruckController truck;
        Transform steering;

        public void Build(TruckController owner)
        {
            truck = owner;
            var model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            var prefab = Resources.Load<GameObject>("Truck");
            if (prefab)
            {
                var copy = Instantiate(prefab, model, false);
                // The truck collides with its own shapes only.
                foreach (var shape in copy.GetComponentsInChildren<Collider>(true))
                {
                    shape.enabled = false;
                    Destroy(shape);
                }
            }
            else StandIn(model);

            // The import's axis conversion has not been seen in Unity. If the model arrives back to front, turn it.
            Transform nose = Find(model, "Wheel_FL"), tail = Find(model, "Wheel_RL");
            if (nose && tail &&
                transform.InverseTransformPoint(nose.position).z < transform.InverseTransformPoint(tail.position).z)
                model.localRotation = Quaternion.Euler(0, 180, 0);

            for (int i = 0; i < 4; i++)
            {
                var wheel = truck.Wheels[i];
                var node = Find(model, "Wheel_" + wheel.Name);
                if (!node)
                {
                    Debug.LogWarning("Truck model has no node Wheel_" + wheel.Name);
                    continue;
                }
                var rig = rigs[i] = new Rig();
                rig.Ride = Pivot("Ride " + wheel.Name, transform, wheel.Home);
                rig.Steer = Pivot("Steer", rig.Ride, Vector3.zero);
                rig.Spin = Pivot("Spin", rig.Steer, Vector3.zero);
                // Spin the mesh around its own center, wherever the model put it.
                rig.Ride.position = node.position;
                node.SetParent(rig.Spin, true);
                rig.Ride.localPosition = wheel.Home;
            }

            var rim = Find(model, "SteeringWheel");
            if (rim)
            {
                steering = Pivot("Steering", transform, Vector3.zero);
                steering.position = rim.position;
                rim.SetParent(steering, true);
            }
        }

        static Transform Pivot(string name, Transform parent, Vector3 position)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        void Update()
        {
            for (int i = 0; i < 4; i++)
            {
                var rig = rigs[i];
                if (rig == null) continue;
                var wheel = truck.Wheels[i];
                var home = wheel.Home;
                home.y = Mathf.Lerp(rig.Ride.localPosition.y, wheel.Height, 1 - Mathf.Exp(-30 * Time.deltaTime));
                rig.Ride.localPosition = home;
                rig.Steer.localRotation = Quaternion.Euler(0, wheel.SteerAngle, 0);
                rig.Turned = Mathf.Repeat(rig.Turned + wheel.SpinRate * Mathf.Rad2Deg * Time.deltaTime, 360);
                rig.Spin.localRotation = Quaternion.Euler(rig.Turned, 0, 0);
            }
            if (steering)
                steering.localRotation = Quaternion.AngleAxis(truck.SteerAngle * SteeringRatio, SteeringAxis);
        }

        // Simple shapes with the same node names, for when the model is missing.
        static void StandIn(Transform model)
        {
            var red = new Color(.8f, .16f, .11f);
            var wood = new Color(.66f, .36f, .13f);
            var dark = new Color(.13f, .12f, .15f);
            var cream = new Color(.93f, .84f, .62f);
            var snow = new Color(.93f, .95f, 1);

            var body = new GameObject("Body").transform;
            body.SetParent(model, false);
            Block(body, dark, new Vector3(0, .78f, -.05f), new Vector3(1.1f, .2f, 4.2f));
            Block(body, red, new Vector3(0, 1.62f, .3f), new Vector3(1.8f, 1.34f, 1.3f));
            Block(body, snow, new Vector3(0, 2.35f, .3f), new Vector3(1.95f, .12f, 1.45f));
            Block(body, cream, new Vector3(0, 1.25f, 1.475f), new Vector3(1.5f, .6f, 1.05f));
            Block(body, dark, new Vector3(0, .78f, 2.06f), new Vector3(1.9f, .28f, .18f));
            Block(body, wood, new Vector3(0, 1.01f, -1.275f), new Vector3(1.94f, .18f, 1.85f));
            for (int slat = 0; slat < 3; slat++)
            {
                float y = 1.19f + slat * .19f;
                for (int side = -1; side <= 1; side += 2)
                    Block(body, wood, new Vector3(.9f * side, y, -1.275f), new Vector3(.1f, .14f, 1.85f));
                Block(body, wood, new Vector3(0, y, -2.2f), new Vector3(1.9f, .14f, .1f));
            }
            for (int side = -1; side <= 1; side += 2)
                Block(body, red, new Vector3(.755f * side, 1.19f, -1.35f), new Vector3(.19f, .18f, .7f));
            for (int side = -1; side <= 1; side += 2)
                Block(body, new Color(1, .93f, .6f), new Vector3(.5f * side, 1.3f, 2.01f), new Vector3(.22f, .2f, .06f));

            var glass = new GameObject("Glass").transform;
            glass.SetParent(model, false);
            var blue = new Color(.12f, .34f, .48f);
            Block(glass, blue, new Vector3(0, 1.93f, .955f), new Vector3(1.55f, .55f, .02f));
            for (int side = -1; side <= 1; side += 2)
                Block(glass, blue, new Vector3(.905f * side, 1.93f, .3f), new Vector3(.02f, .55f, .95f));

            var rim = TruckShapes.Part(model, "SteeringWheel", TruckShapes.Drum(.24f, .05f, 12), dark,
                new Vector3(-.42f, 1.63f, .5f));
            rim.transform.localRotation = Quaternion.FromToRotation(Vector3.right, SteeringAxis);

            string[] names = { "FL", "FR", "RL", "RR" };
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3((i % 2 == 0 ? -.5f : .5f) * TruckController.Track, TruckController.WheelRadius,
                    (i < 2 ? .5f : -.5f) * TruckController.Wheelbase);
                var tyre = TruckShapes.Part(model, "Wheel_" + names[i],
                    TruckShapes.Drum(TruckController.WheelRadius, .34f, 16), dark, at).transform;
                TruckShapes.Part(tyre, "Hub", TruckShapes.Drum(.2f, .38f, 8), new Color(.62f, .32f, .2f), Vector3.zero);
                // A stripe that shows the wheel turning.
                TruckShapes.Part(tyre, "Mark", TruckShapes.Box(new Vector3(.4f, .5f, .07f)), cream, Vector3.zero);
            }
        }

        static void Block(Transform parent, Color color, Vector3 center, Vector3 size) =>
            TruckShapes.Part(parent, "Block", TruckShapes.Box(size), color, center);
    }
}
