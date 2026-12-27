using System;
using System.IO;
using UnityEngine;

namespace Meadow.Benchmark
{
    // The playback check samples the game's AudioListener. It never touches the microphone
    // or the desktop mix. Save just the first three laps for offline listening.
    public sealed class MeadowMixProbe : MonoBehaviour
    {
        float[] opening = Array.Empty<float>();
        int count, rate, channels, clipped, invalid;
        float peak;
        double energy;
        volatile bool reading;

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
#if UNITY_EDITOR
            opening = new float[rate * 2 * 73];
#endif
            reading = true;
        }

        void OnAudioFilterRead(float[] data, int channelCount)
        {
            if (!reading) return;
            channels = channelCount;
            int index = count;
            if (index < opening.Length)
                Array.Copy(data, 0, opening, index, Math.Min(data.Length, opening.Length - index));
            double sum = 0;
            float highest = 0;
            foreach (float value in data)
            {
                if (!float.IsFinite(value)) { invalid++; continue; }
                float a = Math.Abs(value);
                if (a >= 1) clipped++;
                highest = Math.Max(highest, a);
                sum += value * value;
            }
            energy += sum;
            peak = Math.Max(peak, highest);
            count += data.Length;
        }

        internal string Finish(string path)
        {
            reading = false;
            int n = count;
            if (opening.Length > 0 && n > 0)
            {
                int bytes = Math.Min(opening.Length, n) * sizeof(float);
                var pcm = new byte[bytes];
                Buffer.BlockCopy(opening, 0, pcm, 0, bytes);
                File.WriteAllBytes(Path.Combine(path, "listener.f32le"), pcm);
            }
            double rms = Math.Sqrt(energy / Math.Max(1, n));
            return FormattableString.Invariant($"Sound listener {rate} Hz, {channels} channels, {n} samples, peak {peak:F4}, RMS {rms:F5}, clipped {clipped}, invalid {invalid}");
        }
    }
}
