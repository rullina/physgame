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
        readonly int[] cues = new int[6];
        readonly int[] knocks = new int[5];
        int missedSupport, listeners, wrongGain;
        float smallestForce = float.PositiveInfinity, largestForce;
        readonly StringBuilder cueTimes = new("elapsed,cue,source,impulse,gain\n");

        void MonitorSound()
        {
            if (module < 4 || mix) return;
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
                knocks[(int)type]++;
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
            results.Add(mix.Finish(folder));
            results.Add($"Sound listeners {listeners}, wind {sound.WindPlaying}, steps {cues[(int)Cue.Step]} unsupported {missedSupport}, boots {cues[(int)Cue.Landing]}, effort {sound.Pulses}/{cues[(int)Cue.Effort]} peak {F(sound.Peak)}, grab {cues[(int)Cue.Grip]}/{hands.Grabs}, toss {cues[(int)Cue.Toss]}/{hands.Throws}");
            results.Add($"Sound hits by kind {string.Join("/", knocks)}, impulse {F(smallestForce)}..{F(largestForce)} N s, gain {F(MeadowSound.ImpactGain(smallestForce))}..{F(MeadowSound.ImpactGain(largestForce))}, incorrect {wrongGain}");
        }
    }
}
