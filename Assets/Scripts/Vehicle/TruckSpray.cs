using UnityEngine;

namespace Meadow.Vehicle
{
    /// <summary>Snow or dust thrown up by the rear tyres. Set TruckController.SprayColor to change it.</summary>
    public sealed class TruckSpray : MonoBehaviour
    {
        TruckController truck;
        ParticleSystem flakes;
        Material material;
        readonly float[] owed = new float[2];

        public void Build(TruckController owner)
        {
            truck = owner;
            var shader = Resources.Load<Shader>("TruckSpray");
            if (!shader) return;
            var holder = new GameObject("Spray");
            holder.transform.SetParent(transform, false);
            flakes = holder.AddComponent<ParticleSystem>();
            flakes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = flakes.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = 500;
            main.gravityModifier = .6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = flakes.emission;
            emission.enabled = false; // Particles come from Emit only.
            var shape = flakes.shape;
            shape.enabled = false;
            var fade = flakes.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .5f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            material = new Material(shader);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            flakes.Play();
        }

        void FixedUpdate()
        {
            if (!flakes) return;
            for (int i = 0; i < 2; i++)
            {
                var wheel = truck.Wheels[2 + i];
                float speed = Mathf.Abs(truck.Speed);
                float rate = wheel.Grounded ? Mathf.Max(0, speed - 2.5f) * 3 + Mathf.Max(0, wheel.Slip - .6f) * 9 : 0;
                owed[i] = Mathf.Min(6, owed[i] + Mathf.Min(70, rate) * Time.fixedDeltaTime);
                while (owed[i] >= 1)
                {
                    owed[i] -= 1;
                    var back = transform.forward * (-Mathf.Sign(truck.Speed) * (.6f + speed * .12f));
                    var scatter = new Vector3(Random.Range(-.8f, .8f), Random.Range(.6f, 2.2f), Random.Range(-.8f, .8f));
                    var flake = new ParticleSystem.EmitParams
                    {
                        position = wheel.Contact + new Vector3(Random.Range(-.18f, .18f), .08f, Random.Range(-.18f, .18f)),
                        velocity = back + scatter,
                        startSize = Random.Range(.07f, .24f),
                        startLifetime = Random.Range(.4f, 1.1f),
                        startColor = truck.SprayColor
                    };
                    flakes.Emit(flake, 1);
                }
            }
        }

        void OnDestroy()
        {
            if (material) Destroy(material);
        }
    }
}
