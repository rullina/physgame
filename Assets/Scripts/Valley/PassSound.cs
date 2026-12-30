using Meadow.Vehicle;
using UnityEngine;

namespace Meadow.Movement
{
    // Read the current suspension contacts after TruckController has probed the road.
    [DefaultExecutionOrder(110), DisallowMultipleComponent]
    internal sealed class PassSound : MonoBehaviour
    {
        internal int DeckKnocks { get; private set; }
        readonly Rigidbody[] previous = new Rigidbody[4];
        TruckController truck;
        TimberDeck deck;
        AudioSource engine, dirt, timber;
        AudioClip motor, grit, board;
        float nextKnock;

        internal void Begin(TruckController vehicle, TimberDeck bridge)
        {
            truck = vehicle;
            deck = bridge;
            motor = Bake("Pickup exhaust", 2f, .006f, .048f, (t, air) =>
            {
                float pulse = Mathf.Sin(2 * Mathf.PI * 46 * t + .54f * Mathf.Sin(4 * Mathf.PI * t));
                return air * (.68f + .46f * pulse) + .022f * pulse;
            });
            grit = Bake("Tyres on gravel", 2.7f, .04f, .25f, (t, air) => air);
            board = Bake("Timber joint", .18f, .022f, .18f, (t, air) =>
            {
                float phase = 2 * Mathf.PI * t;
                float wood = .41f * Mathf.Sin(phase * (111 - 95 * t)) + .16f * Mathf.Sin(phase * 263);
                return (wood + air * Mathf.Exp(-40 * t)) * Mathf.Min(1, t * 500) * Mathf.Exp(-34 * t);
            }, false);
            engine = Channel(motor);
            dirt = Channel(grit);
            timber = Channel(null);
        }

        AudioSource Channel(AudioClip loop)
        {
            var voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = voice.dopplerLevel = 0;
            if (loop)
            {
                voice.clip = loop;
                voice.loop = true;
                voice.volume = 0;
                voice.Play();
            }
            return voice;
        }

        void FixedUpdate()
        {
            if (!truck || !deck) return;
            float speed = Mathf.Abs(truck.Speed);
            float pace = Mathf.InverseLerp(.25f, 16, speed);
            float pedal = speed > .6f && truck.Speed * truck.Throttle < 0 ? 0 : Mathf.Abs(truck.Throttle);
            float load = pedal * truck.GroundedWheels * .25f;
            float dirtShare = 0;
            for (int i = 0; i < truck.Wheels.Count; i++)
            {
                var wheel = truck.Wheels[i];
                bool contact = wheel.Grounded && wheel.Load > 0;
                var bay = contact && deck.Carries(wheel.Ground) ? wheel.Ground : null;
                if (contact && (wheel.Contact.z < 0 || wheel.Contact.z > 22)) dirtShare += .25f;
                // Merge near-simultaneous left/right hits and suppress chatter at a seam.
                if (bay && bay != previous[i] && speed > .6f && Time.fixedTime >= nextKnock)
                {
                    nextKnock = Time.fixedTime + .075f;
                    timber.PlayOneShot(board, (.06f + .08f * pace) * Mathf.Clamp01(wheel.Load / 3400f));
                    DeckKnocks++;
                }
                previous[i] = bay;
            }
            float blend = 1 - Mathf.Exp(-12 * Time.fixedDeltaTime);
            engine.pitch = Mathf.Lerp(engine.pitch, .84f + .78f * pace + .20f * load, blend);
            engine.volume = Mathf.Lerp(engine.volume, .025f + .023f * pace + .036f * load, blend);
            dirt.pitch = .76f + .52f * pace;
            dirt.volume = Mathf.Lerp(dirt.volume, .07f * dirtShare * Mathf.Sqrt(pace), blend);
        }

        // Filter seeded noise once on scene entry. Crossfade the loop seam into the next quarter second.
        static AudioClip Bake(string label, float seconds, float bottom, float top,
            System.Func<float, float, float> shape, bool loop = true)
        {
            const int rate = 24000;
            int count = Mathf.RoundToInt(rate * seconds), overlap = loop ? rate / 4 : 0;
            var noise = new System.Random(count);
            var samples = new float[count];
            float low = 0, high = 0, peak = .0001f;
            for (int i = 0; i < count + overlap; i++)
            {
                float x = 2 * (float)noise.NextDouble() - 1;
                low += bottom * (x - low);
                high += top * (x - high);
                float value = shape((float)i / rate, high - low);
                if (i >= count) value = Mathf.Lerp(value, samples[i - count], (float)(i - count) / overlap);
                else if (!loop) value *= Mathf.Clamp01((count - 1 - i) / 160f);
                samples[i % count] = value;
                peak = Mathf.Max(peak, Mathf.Abs(value));
            }
            for (int i = 0; i < count; i++) samples[i] *= .85f / peak;
            var clip = AudioClip.Create(label, count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void OnDestroy()
        {
            if (motor) Destroy(motor);
            if (grit) Destroy(grit);
            if (board) Destroy(board);
        }
    }
}
