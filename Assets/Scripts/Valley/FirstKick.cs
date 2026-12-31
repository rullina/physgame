using UnityEngine;
using UnityEngine.SceneManagement;

namespace Meadow.Movement
{
    // The prologue reuses the real Meadow. No second copy of the valley or player.
    public sealed class FirstKick : MonoBehaviour
    {
        void Start()
        {
            if (!SceneManager.GetSceneByName("Meadow").isLoaded)
                SceneManager.LoadSceneAsync("Meadow", LoadSceneMode.Additive);
        }
    }
}
