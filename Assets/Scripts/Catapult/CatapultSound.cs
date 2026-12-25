using System;
using UnityEngine;

namespace Meadow.Catapult
{
    /// <summary>Every sound is synthesized here when the level opens, so no audio files are imported.</summary>
    public sealed class CatapultSound
    {
        const int Rate = 44100;
        readonly AudioSource one, wind;
        public readonly AudioClip Creak, Launch, Thud, Splash, Bell, Chime, Knock;

        public CatapultSound(Camera view)
        {
            if (!UnityEngine.Object.FindAnyObjectByType<AudioListener>()) view.gameObject.AddComponent<AudioListener>();
            var holder = view.gameObject;
            one = holder.AddComponent<AudioSource>();
            wind = holder.AddComponent<AudioSource>();
            one.playOnAwake = wind.playOnAwake = false;
            one.spatialBlend = wind.spatialBlend = 0;

            var random = new System.Random(11);
            float Noise() => (float)random.NextDouble() * 2 - 1;
            float low = 0;
            float Soft(float amount) => low += (Noise() - low) * amount;
            float Tone(float t, float hz) => Mathf.Sin(2 * Mathf.PI * hz * t);

            Creak = Make("Creak", .5f, t => (Tone(t, 63 + 30 * t) > .6f ? .35f : 0) * Soft(.5f) * 1.4f * (1 - 2 * t));
            Launch = Make("Launch", .7f, t =>
                Soft(.03f + .3f * t) * Mathf.Sin(Mathf.PI * t / .7f) * 1.6f + Tone(t, 80 - 50 * t) * Mathf.Exp(-9 * t) * .8f);
            Thud = Make("Thud", .35f, t => (Tone(t, 90 - 120 * t) * .9f + Soft(.08f) * 1.5f) * Mathf.Exp(-14 * t));
            Splash = Make("Splash", 1.1f, t => (Noise() * .25f + Soft(.2f)) * Mathf.Exp(-3.5f * t));
            Bell = Make("Bell", 3.5f, t =>
                (Tone(t, 392) * Mathf.Exp(-1.1f * t) + .6f * Tone(t, 1082) * Mathf.Exp(-1.9f * t) +
                 .35f * Tone(t, 2117) * Mathf.Exp(-3.2f * t) + .25f * Tone(t, 3499) * Mathf.Exp(-5 * t)) * .42f);
            Chime = Make("Chime", 1.4f, t =>
            {
                float sum = 0;
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float since = t - .11f * i;
                    if (since > 0) sum += Tone(since, notes[i]) * Mathf.Exp(-4 * since);
                }
                return sum * .22f;
            });
            Knock = Make("Knock", .18f, t => (Tone(t, 210) + Soft(.4f)) * Mathf.Exp(-30 * t) * .7f);

            float breeze = 0;
            wind.clip = Make("Wind", 2, t =>
            {
                breeze += (Noise() - breeze) * .06f;
                // Fade the ends so the loop does not click.
                return breeze * 1.6f * Mathf.Min(1, Mathf.Min(t, 2 - t) * 20);
            });
            wind.loop = true;
            wind.volume = 0;
            wind.Play();
        }

        static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1, 1);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Play(AudioClip clip, float volume = 1) => one.PlayOneShot(clip, volume);

        /// <summary>Wind grows with the explorer's speed. There is always a light breeze.</summary>
        public void Wind(float speed, float dt) =>
            wind.volume = Mathf.MoveTowards(wind.volume, .06f + .6f * Mathf.InverseLerp(3, 15, speed), 1.5f * dt);
    }
}
