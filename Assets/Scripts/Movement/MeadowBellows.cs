using System;
using System.Threading;
using UnityEngine;

namespace Meadow.Movement
{
    // A small air chamber in the character. Pressure follows the body and the lift.
    // The resonators run on the audio thread without frame callbacks, clips or allocations.
    [RequireComponent(typeof(AudioSource))]
    public sealed class MeadowBellows : MonoBehaviour
    {
        struct Chamber
        {
            float a, b, c, decay;
            public void Tune(float frequency, float width, float seconds)
            {
                float r = (float)Math.Exp(-Math.PI * width * seconds);
                c = 2 * r * (float)Math.Cos(2 * Math.PI * frequency * seconds);
                decay = r * r;
            }

            public float Tick(float p)
            {
                float value = p * (1 - decay) + c * a - decay * b;
                b = a;
                a = value;
                return value;
            }
        }

        Chamber throat, mask, nose;
        float delta, decay, pressure, opening, phase, stress;
        int trigger;
        internal volatile int Pulses;
        internal volatile float Peak;
        uint random = 141;
        volatile float motion;

        internal void Load(float bodyVelocity) => motion = Mathf.Clamp(bodyVelocity * .017f, -.125f, .125f);
        internal void Squeeze(float tension) => Interlocked.Exchange(ref trigger, (int)(1000 * tension));

        void Awake()
        {
            delta = 1f / Math.Max(16000, AudioSettings.outputSampleRate);
            decay = (float)Math.Exp(-delta * 10.4f);
            throat.Tune(491, 124, delta);
            mask.Tune(1130, 173, delta);
            nose.Tune(2420, 310, delta);
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            int kick = Interlocked.Exchange(ref trigger, 0);
            if (kick > 0)
            {
                stress = kick * .001f;
                pressure = 1;
                Pulses++;
            }
            if (pressure < .001f && opening < .001f) return;
            float shift = motion;
            for (int i = 0; i < data.Length; i += channels)
            {
                pressure *= decay;
                opening += (pressure - opening) * delta * 68;
                random = unchecked(random * 1664525u + 1013904223u);
                float air = (random >> 9) * (2f / 8388608f) - 1;
                float breath = 115 + 68 * opening + 25 * shift;
                if (stress > 1.2f) breath += 71 * pressure - 22;
                phase += delta * breath * (stress + shift + air * .034f);
                if (phase >= 1) phase -= 1;
                // Pulse of air as the airway opens, then the muffled closing edge.
                float x = phase * 1.84f;
                float pulse = x < 1 ? 4 * x * (1 - x) * (1.5f - 3 * x) : 0;
                float source = pulse + air * (.085f - .06f * opening);
                float voice = throat.Tick(source) + .62f * mask.Tick(source) + .32f * nose.Tick(source);
                // Keep the resonator gain steady when the device sample rate changes.
                float level = opening * (3600 * delta) * voice;
                level /= 1 + Math.Abs(level) * 1.2f;
                if (Math.Abs(level) > Peak) Peak = Math.Abs(level);
                for (int ch = 0; ch < channels; ch++) data[i + ch] = level;
            }
        }
    }
}
