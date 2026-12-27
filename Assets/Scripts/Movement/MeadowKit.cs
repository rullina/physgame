using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Movement
{
    // Use the kit's original scale, painted materials, collision shapes and mass.
    public sealed class MeadowKit : ScriptableObject
    {
        public GameObject ball, crate, plank, barrel, stone;

        public void Place(List<CarryProp> props, Collider pasture)
        {
            PlaceOne(ball, "Trail ball", PropKind.Ball, .12f, .48f, 0, .38f, .74f, .38f, .32f);
            PlaceOne(crate, "Packing crate", PropKind.Crate, -2.44f, 1.04f, -18, .315f, .06f, .62f, 1.02f);
            PlaceOne(plank, "Pine plank", PropKind.Plank, -2.12f, -1.65f, -8, .15f, .03f, .46f, 1.45f);
            PlaceOne(barrel, "Oak barrel", PropKind.Barrel, 1.82f, 1.65f, 22, .38f, .14f, .52f, .56f);
            PlaceOne(stone, "Counterweight", PropKind.Stone, 1.62f, -1.68f, -21, .32f, 0, .94f, 2.10f);

            void PlaceOne(GameObject source, string label, PropKind kind, float x, float z, float yaw,
                float radius, float bounce, float friction, float rolling)
            {
                var home = new Vector3(x, 0, z);
                if (!source || !pasture.Raycast(new Ray(home + Vector3.up * 12, Vector3.down), out var hit, 24))
                {
                    Debug.LogError("Check Meadow prop placement for " + label);
                    return;
                }
                var obj = Instantiate(source, hit.point + Vector3.up * .025f, Quaternion.Euler(0, yaw, 0));
                obj.name = label;
                var prop = obj.AddComponent<CarryProp>();
                prop.Prepare(kind, radius, bounce, friction, rolling);
                props.Add(prop);
            }
        }
    }
}
