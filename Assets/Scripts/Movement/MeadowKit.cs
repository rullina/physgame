using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Movement
{
    // References point to the imported world kit, retaining its meshes, LODs and painted materials.
    public sealed class MeadowKit : ScriptableObject
    {
        public GameObject ball;

        public void Place(List<CarryProp> props, Collider pasture)
        {
            var home = new Vector3(.12f, 0, .48f);
            if (pasture.Raycast(new Ray(home + Vector3.up * 12, Vector3.down), out var hit, 24))
                home = hit.point;
            var item = Instantiate(ball, home + Vector3.up * .025f, Quaternion.identity);
            item.name = "Trail ball";
            var prop = item.AddComponent<CarryProp>();
            prop.Prepare(.38f, .74f, .38f, .32f);
            props.Add(prop);
        }
    }
}
