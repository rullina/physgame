using System;
using UnityEngine;

namespace Meadow.Movement
{
    public sealed class MeadowSound : MonoBehaviour
    {
        internal enum Cue { Step, Grip, Toss, Landing, Impact, Effort, Sole }
        internal event Action<Cue, PropKind, float, float, CarryProp> Played;
        internal bool WindPlaying => air && air.isPlaying;
        readonly AudioSource[] channels = new AudioSource[12];
        readonly System.Random varies = new(2203);
        AudioSource air;
        MeadowFoley foley;
        ExplorerRagdoll hero;
        Transform ear;
        MeadowBellows lungs;
        internal int Pulses => lungs.Pulses;
        internal float Peak => lungs.Peak;
        int cursor, boot;
        float quietUntil, nextVoice, fallAt = float.PositiveInfinity;

        internal void Begin(ExplorerRagdoll player, Camera cameraRig, MeadowGrip grip)
        {
            hero = player;
            ear = cameraRig.transform;
            if (!FindAnyObjectByType<AudioListener>()) cameraRig.gameObject.AddComponent<AudioListener>();
            foley = new MeadowFoley();
            for (int i = 0; i < channels.Length; ++i) channels[i] = Channel();
            air = Channel();
            air.clip = foley.Wind;
            air.loop = true;
            air.volume = .028f;
            air.Play();
            var chamber = new GameObject("Explorer | air");
            chamber.transform.SetParent(hero.transform, false);
            lungs = chamber.AddComponent<MeadowBellows>();
            chamber.GetComponent<AudioSource>().Play();
            player.Sound = grip.Sound = this;
            foreach (var prop in grip.Props) prop.Sound = this;
        }

        AudioSource Channel()
        {
            var channel = gameObject.AddComponent<AudioSource>();
            channel.spatialBlend = 0;
            channel.playOnAwake = false;
            channel.dopplerLevel = 0;
            return channel;
        }

        void Update()
        {
            var velocity = hero.Velocity;
            lungs.Load(velocity.y);
            velocity.y = 0;
            float breeze = .028f + .030f * Mathf.InverseLerp(2, 7, velocity.magnitude);
            air.panStereo = Mathf.Sin(Time.time * .53f) * .21f;
            if (Time.time >= fallAt)
            {
                if (hero.Limp && hero.Grounded) Land(3.15f);
                fallAt = float.PositiveInfinity;
            }
            air.volume = Mathf.MoveTowards(air.volume, breeze, .055f * Time.deltaTime);
        }

        void Play(Cue cue, AudioClip clip, Vector3 position, float gain, float pitch = 1,
            PropKind kind = PropKind.Ball, float impulse = 0, CarryProp source = null)
        {
            if (!clip) return;
            var track = channels[cursor];
            cursor = (cursor + 1) % channels.Length;
            var delta = position - hero.Feet;
            float pan = Vector3.Dot(ear.right, delta) / Mathf.Max(2.6f, delta.magnitude);
            track.clip = clip;
            track.panStereo = Mathf.Clamp(pan, -.84f, .84f);
            track.volume = gain / (1 + .012f * delta.sqrMagnitude);
            track.pitch = pitch * (float)(.966 + .068 * varies.NextDouble());
            track.Play();
            Played?.Invoke(cue, kind, impulse, gain, source);
        }

        internal void Step(float speed, int side)
        {
            if (!hero.Grounded || hero.Limp || hero.Rising || Time.fixedTime < quietUntil || speed < .68f) return;
            var point = hero.Feet + Quaternion.Euler(0, hero.Facing, 0) * Vector3.right * (side * .31f);
            float run = Mathf.InverseLerp(.6f, 6.5f, speed);
            float stride = (side < 0 ? .96f : 1.04f) * (.9f + .2f * (float)varies.NextDouble());
            Play(Cue.Step, foley.Steps[boot], point, (.070f + run * .048f) * stride, (.71f + .12f * run) * stride);
            Play(Cue.Sole, foley.Sole, point, (.044f + .063f * run) / stride, stride);
            boot = (boot + 1 + varies.Next(3)) % foley.Steps.Length;
        }

        internal void Land(float speed)
        {
            if (speed < 1.35f) return;
            quietUntil = Time.fixedTime + .14f;
            Play(Cue.Landing, foley.Landing, hero.Feet, Mathf.Lerp(.095f, .355f, Mathf.InverseLerp(1.35f, 6, speed)));
        }

        internal void Effort(float pitch)
        {
            if (hero.Limp) fallAt = Time.time + .34f;
            if (Time.fixedTime < nextVoice) return;
            nextVoice = Time.fixedTime + .82f;
            lungs.Squeeze((hero.Limp ? 1.32f : pitch) * (.96f + .08f * (float)varies.NextDouble()));
            Played?.Invoke(Cue.Effort, PropKind.Ball, 0, 3600f / AudioSettings.outputSampleRate, null);
        }

        internal void Grip(CarryProp prop)
        {
            float weight = Mathf.InverseLerp(6, 65, prop.Body.mass);
            Play(Cue.Grip, foley.Grab, prop.Centre, .242f, 1.04f - .3f * weight, prop.Kind);
            if (weight > .35f) Effort(.92f);
        }

        internal void Toss(CarryProp prop, float charge)
        {
            Play(Cue.Toss, foley.Throw, prop.Centre, .142f + .117f * charge, .79f + .22f * charge, prop.Kind);
        }

        internal static float ImpactGain(float impulse) =>
            Mathf.Lerp(.075f, .62f, Mathf.Sqrt(Mathf.InverseLerp(.75f, 132, impulse)));

        internal void Impact(CarryProp source, Vector3 at, float impulse)
        {
            var kind = source.Kind;
            Play(Cue.Impact, foley.Hits[(int)kind], at, ImpactGain(impulse), source.ImpactPitch, kind, impulse, source);
        }

        void OnDestroy() => foley?.Dispose();
    }
}
