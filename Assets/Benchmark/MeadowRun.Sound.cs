using System.IO;
using System.Text;
using Meadow.Movement;
using UnityEngine;
using Cue = Meadow.Movement.MeadowSound.Cue;

namespace Meadow.Benchmark
{
    public sealed partial class MeadowRun
    {
        MeadowMixProbe mix;
        MeadowSound sound;
        readonly int[] cues = new int[7];
        readonly int[] knocks = new int[5];
        int missedSupport, listeners, wrongGain, timedContacts, quietContacts;
        // Distinguish the two rubber balls even when both strike within one physics tick.
        readonly System.Collections.Generic.List<(CarryProp body, int trial, float stamp)> landings = new();
        readonly System.Collections.Generic.List<(CarryProp body, int trial, float stamp)> sounds = new();
        readonly StringBuilder contacts = new("kind,contact,nearestCue,delta,source,trial\n");
        float smallestForce = float.PositiveInfinity, largestForce;
        readonly StringBuilder cueTimes = new("elapsed,cue,source,impulse,gain\n");

        void MonitorSound()
        {
            if (module < 4) return;
            if (mix) return;
            sound = hero.Sound;
            if (!sound) return;
            listeners = FindObjectsByType<AudioListener>().Length;
            mix = view.gameObject.AddComponent<MeadowMixProbe>();
            sound.Played += OnCue;
        }

        void OnCue(Cue cue, PropKind type, float impulse, float gain, CarryProp source)
        {
            cues[(int)cue]++;
            if (cue == Cue.Step && (!hero.Grounded || hero.Limp || hero.Rising)) missedSupport++;
            if (cue == Cue.Impact)
            {
                knocks[(int)type]++;
                sounds.Add((source, trial, Time.fixedTime));
                smallestForce = Mathf.Min(smallestForce, impulse);
                largestForce = Mathf.Max(largestForce, impulse);
                if (!Mathf.Approximately(gain, MeadowSound.ImpactGain(impulse))) wrongGain++;
            }
            cueTimes.AppendLine(System.FormattableString.Invariant($"{elapsed:F3},{cue},{type},{impulse:F3},{gain:F4}"));
        }

        void MarkLanding(CarryProp item, float stamp)
        {
            // The prop route and pair route may both see the same first contact.
            foreach (var hit in landings)
                if (hit.body == item && hit.trial == trial) return;
            landings.Add((item, trial, stamp));
        }

        void MatchLandings()
        {
            foreach (var hit in landings)
            {
                int closest = -1;
                float nearest = 0;
                for (int i = 0; i < sounds.Count; i++)
                {
                    var cue = sounds[i];
                    if (cue.body != hit.body || cue.trial != hit.trial) continue;
                    if (Mathf.Abs(cue.stamp - hit.stamp) >= Mathf.Abs(nearest - hit.stamp)) continue;
                    closest = i;
                    nearest = cue.stamp;
                }
                if (closest >= 0) sounds.RemoveAt(closest);
                timedContacts++;
                float delta = nearest - hit.stamp;
                contacts.AppendLine($"{hit.body.Kind},{F(hit.stamp)},{F(nearest)},{F(delta)},{hit.body.name},{hit.trial}");
                if (closest >= 0 && Mathf.Abs(delta) <= .15f) continue;
                quietContacts++;
                cueTimes.AppendLine($"{F(hit.stamp)},NoSound,{hit.body.Kind},0,0");
            }
        }

        void SoundResults()
        {
            if (!sound || !mix) return;
            sound.Played -= OnCue;
            MatchLandings();
            File.WriteAllText(Path.Combine(folder, "cues.csv"), cueTimes.ToString());
            File.WriteAllText(Path.Combine(folder, "contacts.csv"), contacts.ToString());
            results.Add(mix.Finish(folder));
            results.Add($"Sound listeners {listeners}, wind {sound.WindPlaying}, steps {cues[(int)Cue.Step]} unsupported {missedSupport}, boots {cues[(int)Cue.Landing]}, effort {sound.Pulses}/{cues[(int)Cue.Effort]} peak {F(sound.Peak)}, grab {cues[(int)Cue.Grip]}/{hands.Grabs}, toss {cues[(int)Cue.Toss]}/{hands.Throws}");
            results.Add($"Sound hits by kind {string.Join("/", knocks)}, impulse {F(smallestForce)}..{F(largestForce)} N s, gain {F(MeadowSound.ImpactGain(smallestForce))}..{F(MeadowSound.ImpactGain(largestForce))}, incorrect {wrongGain}, silent contacts {quietContacts}/{timedContacts}");
        }
    }
}
