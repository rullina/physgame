#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Meadow.Benchmark
{
    // A Windows playtest can request -meadowMovie <empty directory> <seconds>. No desktop capture.
    public sealed class MeadowMovie : MonoBehaviour
    {
        const int Rate = 30;
        readonly BlockingCollection<(int slot, byte[] pixels)> pending = new(6);
        readonly ConcurrentQueue<byte[]> free = new();
        int width, height, lastSlot = -1, frames, samples, seconds, channels, hz;
        double anchor;
        string directory, fault;
        float[] audioData;
        volatile bool recording;
        Thread writer;
        RenderTexture target;
        bool touring;
        MeadowMixTap listener;

        // Unlike the fixed-scene benchmark, a Valley route replaces Camera.main and
        // its AudioListener at every chapter. Keep the recorder on the test runner.
        internal static MeadowMovie Tour(GameObject runner, string output)
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-valleyFilm") < 0) return null;
            var path = Path.Combine(output, "film");
            if (Directory.Exists(path)) throw new IOException("Use a new recording directory.");
            Directory.CreateDirectory(path);
            var movie = runner.AddComponent<MeadowMovie>();
            movie.touring = true;
            movie.directory = path;
            movie.seconds = 50;
            return movie;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartRequested()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-meadowMovie");
            if (index < 0 || index + 2 >= args.Length || !Camera.main) return;
            string path = args[index + 1];
            if (Directory.Exists(path)) throw new IOException("Use a new recording directory.");
            Directory.CreateDirectory(path);
            var film = Camera.main.gameObject.AddComponent<MeadowMovie>();
            film.directory = path;
            film.seconds = Mathf.Clamp(int.Parse(args[index + 2]), 1, 90);
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(touring ? .10f : 1.5f);
            width = Screen.width;
            height = Screen.height;
            hz = AudioSettings.outputSampleRate;
            audioData = new float[hz * 2 * seconds];
            target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            target.Create();
            for (int i = 0; i < 6; ++i) free.Enqueue(new byte[width * height * 4]);
            writer = new Thread(Compress) { IsBackground = true, Name = "Meadow video" };
            writer.Start();
            var end = new WaitForEndOfFrame();
            yield return end;
            double start = Time.realtimeSinceStartupAsDouble;
            anchor = AudioSettings.dspTime;
            recording = true;
            while (true)
            {
                if (!listener && Camera.main && Camera.main.TryGetComponent<AudioListener>(out var ear))
                {
                    listener = ear.gameObject.AddComponent<MeadowMixTap>();
                    listener.Movie = this;
                }
                int slot = (int)((Time.realtimeSinceStartupAsDouble - start) * Rate);
                if (slot >= seconds * Rate || fault != null) break;
                if (slot > lastSlot && free.TryDequeue(out var buffer))
                {
                    lastSlot = slot;
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(target);
                    AsyncGPUReadback.Request(target, 0, TextureFormat.RGBA32, result =>
                    {
                        if (result.hasError) { free.Enqueue(buffer); return; }
                        result.GetData<byte>().CopyTo(buffer);
                        pending.Add((slot, buffer));
                    });
                }
                yield return end;
            }
            Flush();
        }

        internal void Flush()
        {
            if (!recording) return;
            recording = false;
            if (listener) Destroy(listener);
            AsyncGPUReadback.WaitAllRequests();
            pending.CompleteAdding();
            writer.Join();
            target.Release();
            Destroy(target);
            int count = Math.Min(samples, audioData.Length) * sizeof(float);
            if (count > 0)
            {
                byte[] pcm = new byte[count];
                Buffer.BlockCopy(audioData, 0, pcm, 0, count);
                File.WriteAllBytes(Path.Combine(directory, "mix.f32le"), pcm);
            }
            File.WriteAllText(Path.Combine(directory, "movie.txt"),
                $"{width}x{height} | {Rate} fps | {frames}/{(touring ? lastSlot + 1 : seconds * Rate)} frames | {hz} Hz | {channels} channels | {samples} samples | {fault}");
            Destroy(this);
        }

        void Compress()
        {
            try
            {
                foreach (var frame in pending.GetConsumingEnumerable())
                {
                    var jpeg = ImageConversion.EncodeArrayToJPG(frame.pixels,
                        GraphicsFormat.R8G8B8A8_UNorm, (uint)width, (uint)height, 0, 95);
                    File.WriteAllBytes(Path.Combine(directory, $"{frame.slot:D4}.jpg"), jpeg);
                    free.Enqueue(frame.pixels);
                    frames++;
                }
            }
            catch (Exception error) { fault = error.Message; }
        }

        internal void ReadMix(float[] data, int channelCount)
        {
            if (!recording || channelCount != 2) return;
            channels = channelCount;
            int dest = Math.Max(0, (int)Math.Round((AudioSettings.dspTime - anchor) * hz) * channels);
            int length = Math.Min(data.Length, audioData.Length - dest);
            if (length <= 0) return;
            Array.Copy(data, 0, audioData, dest, length);
            samples = Math.Max(samples, dest + length);
        }
    }
}
#endif
