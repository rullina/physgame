using System;
using UnityEngine;

namespace Meadow.Movement
{
    public sealed class MeadowSound : MonoBehaviour
    {
        internal enum Cue { Step, Grip, Toss, Landing, Impact, Effort }
        internal event Action<Cue, PropKind, float, float> Played;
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
        float quietUntil, nextVoice;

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
            air.volume = .043f;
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
            float breeze = .043f + .041f * Mathf.InverseLerp(2, 7, velocity.magnitude);
            air.volume = Mathf.MoveTowards(air.volume, breeze, .055f * Time.deltaTime);
        }

        void Play(Cue cue, AudioClip clip, Vector3 position, float gain, float pitch = 1,
            PropKind kind = PropKind.Ball, float impulse = 0)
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
            Played?.Invoke(cue, kind, impulse, gain);
        }

        internal void Step(float speed, int side)
        {
            if (!hero.Grounded || hero.Limp || hero.Rising || Time.fixedTime < quietUntil || speed < .68f) return;
            var point = hero.Feet + Quaternion.Euler(0, hero.Facing, 0) * Vector3.right * (side * .31f);
            float run = Mathf.InverseLerp(.6f, 6.5f, speed);
            Play(Cue.Step, foley.Steps[boot], point, .105f + run * .089f, .80f + .12f * run);
            boot = (boot + 1 + varies.Next(3)) % foley.Steps.Length;
        }

        internal void Land(float speed)
        {
            if (speed < 1.35f) return;
            quietUntil = Time.fixedTime + .14f;
            Play(Cue.Landing, foley.Landing, hero.Feet, Mathf.Lerp(.10f, .47f, Mathf.InverseLerp(1.35f, 6, speed)));
        }

        internal void Effort(float pitch)
        {
            if (Time.fixedTime < nextVoice) return;
            nextVoice = Time.fixedTime + .82f;
            lungs.Squeeze(pitch * (.96f + .08f * (float)varies.NextDouble()));
            Played?.Invoke(Cue.Effort, PropKind.Ball, 0, 3600f / AudioSettings.outputSampleRate);
        }

        internal void Grip(CarryProp prop)
        {
            float weight = Mathf.InverseLerp(6, 65, prop.Body.mass);
            Play(Cue.Grip, foley.Grab, prop.Centre, .34f, 1.04f - .3f * weight);
            if (weight > .35f) Effort(.92f);
        }

        internal void Toss(CarryProp prop, float charge)
        {
            Play(Cue.Toss, foley.Throw, prop.Centre, .26f + .18f * charge, .92f + .19f * charge);
        }

        internal static float ImpactGain(float impulse) =>
            Mathf.Lerp(.075f, .62f, Mathf.Sqrt(Mathf.InverseLerp(.75f, 132, impulse)));

        internal void Impact(CarryProp source, Vector3 at, float impulse)
        {
            var kind = source.Kind;
            Play(Cue.Impact, foley.Hits[(int)kind], at, ImpactGain(impulse), 1, kind, impulse);
        }

        void OnDestroy() => foley?.Dispose();
    }
}
