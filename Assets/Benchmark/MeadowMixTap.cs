#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using UnityEngine;

namespace Meadow.Benchmark
{
    // Only attached to the active game listener during an explicit movie capture.
    public sealed class MeadowMixTap : MonoBehaviour
    {
        internal volatile MeadowMovie Movie;
        void OnAudioFilterRead(float[] data, int channels) => Movie?.ReadMix(data, channels);
    }
}
#endif
