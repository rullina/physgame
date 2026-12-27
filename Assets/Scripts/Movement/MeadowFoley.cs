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
        internal readonly AudioClip Wind, Grab, Throw, Landing;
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
            Air pine = default, water = default, leather = default, sleeve = default, boot = default;
            float gust = 0;
            Wind = Make("Fir branches over water", 13.7f, t =>
            {
                gust += (Noise() - gust) * .00014f;
                var flutter = Mathf.Clamp01(.52f + gust * 36);
                return pine.Band(Noise(), .011f, .060f + flutter * .060f) * (.58f + flutter)
                    + water.Band(Noise(), .016f, .32f) * .16f;
            }, true);
            Grab = Make("Glove grip", .24f, t =>
            {
                float close = Shape(t, 0, .007f, 40), squeeze = Shape(t, .047f, .012f, 23);
                return leather.Band(Noise(), .033f, .49f) * (.47f * close + .21f * squeeze)
                    + Mathf.Sin(t * (1160 - 1720 * t)) * close * .32f
                    + Mathf.Sin(t * (1590 + 2100 * t)) * squeeze * .063f;
            });
            Throw = Make("Sleeve rush", .36f, t =>
            {
                float fold = Shape(t, 0, .009f, 60), rush = Shape(t, .01f, .036f, 16);
                return sleeve.Band(Noise(), .034f, .12f + .22f * rush) * (fold + 2.4f * rush)
                    + Mathf.Sin(t * (770 - 980 * t)) * rush * .21f;
            });
            Landing = Make("Double boot landing", .42f, t =>
            {
                float pressure = Shape(t, 0, .003f, 24) + Shape(t, .044f, .005f, 21) * .68f;
                return (boot.Band(Noise(), .01f, .15f) + .43f * Mathf.Sin(t * (540 - 525 * t))) * pressure;
            });
            Hits[(int)PropKind.Ball] = Impact("Rubber skin", 141, 241, 488, 19, .11f);
            Hits[(int)PropKind.Crate] = Impact("Crate joints", 114, 272, 575, 32, .49f);
            Hits[(int)PropKind.Plank] = Impact("Pine flex", 176, 458, 982, 23, .38f);
            Hits[(int)PropKind.Barrel] = Impact("Oak and hoops", 86, 231, 719, 14, .26f);
            Hits[(int)PropKind.Stone] = Impact("Stone and grit", 63, 131, 390, 33, .71f);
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
