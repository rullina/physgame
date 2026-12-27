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
        // A second knock in the frame that closes the observation window must not
        // erase the first. Keep the last few physics timestamps for both striped balls.
        readonly float[,] recentImpacts = new float[5, 8];
        readonly StringBuilder contacts = new("kind,contact,nearestCue,delta\n");
        float awaiting;
        PropKind firstKind;
        float smallestForce = float.PositiveInfinity, largestForce;
        readonly StringBuilder cueTimes = new("elapsed,cue,source,impulse,gain\n");

        void MonitorSound()
        {
            if (module < 4) return;
            if (awaiting > 0 && Time.fixedTime > awaiting + .14f)
            {
                timedContacts++;
                float nearest = 0;
                for (int i = 0; i < recentImpacts.GetLength(1); i++)
                {
                    float when = recentImpacts[(int)firstKind, i];
                    if (Mathf.Abs(when - awaiting) < Mathf.Abs(nearest - awaiting)) nearest = when;
                }
                contacts.AppendLine($"{firstKind},{F(awaiting)},{F(nearest)},{F(nearest - awaiting)}");
                if (Mathf.Abs(nearest - awaiting) > .15f)
                {
                    quietContacts++;
                    cueTimes.AppendLine($"{F(elapsed)},NoSound,{firstKind},0,0");
                }
                awaiting = 0;
            }
            if (mix) return;
            sound = hero.Sound;
            if (!sound) return;
            listeners = FindObjectsByType<AudioListener>().Length;
            mix = view.gameObject.AddComponent<MeadowMixProbe>();
            sound.Played += OnCue;
        }

        void OnCue(Cue cue, PropKind type, float impulse, float gain)
        {
            cues[(int)cue]++;
            if (cue == Cue.Step && (!hero.Grounded || hero.Limp || hero.Rising)) missedSupport++;
            if (cue == Cue.Impact)
            {
                recentImpacts[(int)type, knocks[(int)type]++ % recentImpacts.GetLength(1)] = Time.fixedTime;
                smallestForce = Mathf.Min(smallestForce, impulse);
                largestForce = Mathf.Max(largestForce, impulse);
                if (!Mathf.Approximately(gain, MeadowSound.ImpactGain(impulse))) wrongGain++;
            }
            cueTimes.AppendLine(System.FormattableString.Invariant($"{elapsed:F3},{cue},{type},{impulse:F3},{gain:F4}"));
        }

        void SoundResults()
        {
            if (!sound || !mix) return;
            sound.Played -= OnCue;
            File.WriteAllText(Path.Combine(folder, "cues.csv"), cueTimes.ToString());
            File.WriteAllText(Path.Combine(folder, "contacts.csv"), contacts.ToString());
            results.Add(mix.Finish(folder));
            results.Add($"Sound listeners {listeners}, wind {sound.WindPlaying}, steps {cues[(int)Cue.Step]} unsupported {missedSupport}, boots {cues[(int)Cue.Landing]}, effort {sound.Pulses}/{cues[(int)Cue.Effort]} peak {F(sound.Peak)}, grab {cues[(int)Cue.Grip]}/{hands.Grabs}, toss {cues[(int)Cue.Toss]}/{hands.Throws}");
            results.Add($"Sound hits by kind {string.Join("/", knocks)}, impulse {F(smallestForce)}..{F(largestForce)} N s, gain {F(MeadowSound.ImpactGain(smallestForce))}..{F(MeadowSound.ImpactGain(largestForce))}, incorrect {wrongGain}, silent contacts {quietContacts}/{timedContacts}");
        }
    }
}
