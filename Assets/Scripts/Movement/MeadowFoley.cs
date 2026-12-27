using System;
using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Movement
{
    // Meadow's earlier CatapultSound used filtered air and decaying resonances.
    // Keep that workflow. Build once at scene load, outside the audio callback.
    internal sealed class MeadowFoley : IDisposable
    {
        const int Rate = 24000;
        readonly List<AudioClip> made = new();
        readonly System.Random source = new(1729);
        internal readonly AudioClip Wind, Grab, Throw, Landing, Sole;
        internal readonly AudioClip[] Steps = new AudioClip[4], Hits = new AudioClip[5];

        float Noise() => (float)source.NextDouble() * 2 - 1;

        struct Air
        {
            float low, high;
            public float Band(float x, float bottom, float top)
            {
                low += bottom * (x - low);
                high += top * (x - high);
                return high - low;
            }
        }

        static float Shape(float t, float at, float attack, float fade)
        {
            float x = t - at;
            return x <= 0 ? 0 : Mathf.Min(1, x / attack) * Mathf.Exp(-x * fade);
        }

        AudioClip Make(string label, float duration, Func<float, float> sample, bool loop = false)
        {
            int n = Mathf.RoundToInt(duration * Rate);
            int overlap = loop ? Rate / 2 : 0;
            var data = new float[n];
            float peak = .0001f;
            for (int i = 0; i < n + overlap; i++)
            {
                float value = sample((float)i / Rate);
                if (i >= n)
                {
                    float x = (float)(i - n) / overlap;
                    value = Mathf.Lerp(value, data[i - n], x);
                }
                else if (!loop) value *= Mathf.Clamp01((n - 1 - i) / 320f);
                data[i % n] = value;
                peak = Mathf.Max(peak, Mathf.Abs(value));
            }
            for (int i = 0; i < n; ++i) data[i] *= .90f / peak;
            var clip = AudioClip.Create(label, n, 1, Rate, false);
            clip.SetData(data, 0);
            made.Add(clip);
            return clip;
        }

        internal MeadowFoley()
        {
            for (int i = 0; i < Steps.Length; ++i)
                Steps[i] = Resources.Load<AudioClip>("MeadowAudio/step_grass" + i);
            Air pine = default, water = default, leather = default, sleeve = default, boot = default, sole = default;
            float gust = 0, low = 0, band = 0;
            Wind = Make("Fir branches over water", 13.7f, t =>
            {
                gust += (Noise() - gust) * .00014f;
                var flutter = Mathf.Clamp01(.52f + gust * 36);
                return pine.Band(Noise(), .011f, .060f + flutter * .060f) * (.58f + flutter)
                    + water.Band(Noise(), .016f, .32f) * .16f;
            }, true);
            Grab = Make("Glove grip", .24f, t =>
            {
                float close = Shape(t, 0, .019f, 40), squeeze = Shape(t, .055f, .022f, 25);
                return leather.Band(Noise(), .020f, .28f) * (.31f * close + .26f * squeeze)
                    + Mathf.Sin(t * (970 - 1180 * t)) * close * .36f
                    + Mathf.Sin(t * (1405 + 3100 * t)) * squeeze * .13f;
            });
            Throw = Make("Sleeve rush", .41f, t =>
            {
                // Move the air band down as the glove sweeps past the camera.
                float q = t / .41f;
                float cutoff = 2 * Mathf.Sin(Mathf.PI * (225 + 660 * Mathf.Exp(-9 * t)) / Rate);
                low += cutoff * band;
                band += cutoff * (Noise() - low - .47f * band);
                float rush = Mathf.Sin(Mathf.PI * q) * Mathf.Exp(-6.2f * t);
                return (band + .52f * sleeve.Band(Noise(), .017f, .09f)) * rush;
            });
            Sole = Make("Boot roll", .23f, t =>
            {
                var tread = Shape(t, 0, .017f, 30) + Shape(t, .045f, .016f, 24) * .51f;
                return (sole.Band(Noise(), .012f, .09f) + .175f * Mathf.Sin(t * (613 - 774 * t))) * tread;
            });
            Landing = Make("Double boot landing", .42f, t =>
            {
                float pressure = Shape(t, 0, .011f, 24) + Shape(t, .044f, .005f, 21) * .68f;
                return (boot.Band(Noise(), .01f, .121f) + .32f * Mathf.Sin(t * (540 - 525 * t))) * pressure;
            });
            Hits[(int)PropKind.Ball] = Impact("Rubber skin", 165, 361, 677, 15, .055f);
            Hits[(int)PropKind.Crate] = Impact("Crate joints", 114, 272, 575, 32, .49f);
            Hits[(int)PropKind.Plank] = Impact("Pine flex", 176, 458, 982, 23, .38f);
            Hits[(int)PropKind.Barrel] = Impact("Oak and hoops", 93, 229, 765, 15, .38f);
            Hits[(int)PropKind.Stone] = Impact("Stone and grit", 68, 126, 355, 22, .39f);
        }

        AudioClip Impact(string name, float body, float edge, float shell, float decay, float grit)
        {
            Air ground = default, grain = default;
            return Make(name, .50f, t =>
            {
                float phase = 2 * Mathf.PI * t;
                var contact = Shape(t, 0, .001f, decay);
                float material = Mathf.Sin(phase * body * (1.08f - .65f * t))
                    + (.46f * Mathf.Sin(phase * edge) + .22f * Mathf.Sin(phase * shell)) * Mathf.Exp(-17 * t);
                float grass = ground.Band(Noise(), .011f, .075f) * Shape(t, .002f, .005f, 21);
                float crack = grain.Band(Noise(), .04f, .86f) * Shape(t, 0, .0004f, 51);
                return .43f * material * contact + grass * 1.2f + crack * grit;
            });
        }

        public void Dispose()
        {
            foreach (var clip in made) UnityEngine.Object.Destroy(clip);
        }
    }
}
