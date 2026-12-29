using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Meadow.Movement
{
    // Only these three chapters opt in. Winter and benchmarks keep their own boot path.
    internal static class ValleyKeys
    {
        internal static bool Switch()
        {
            var k = Keyboard.current;
            if (k == null) return false;
            if (k.f1Key.wasPressedThisFrame) SceneManager.LoadScene("FirstKick");
            else if (k.f2Key.wasPressedThisFrame) SceneManager.LoadScene("Meadow");
            else if (k.f3Key.wasPressedThisFrame && Application.CanStreamedLevelBeLoaded("RopePass")) SceneManager.LoadScene("RopePass");
            else return false;
            return true;
        }

        internal static void Caption(string text, float opacity)
        {
            if (Event.current.type != EventType.Repaint || opacity <= .01f) return;
            style ??= new GUIStyle(GUI.skin.label) {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),
                alignment = TextAnchor.MiddleCenter
            };
            style.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .021f), 14, 30);
            var r = new Rect(0, Screen.height * .9f, Screen.width, Screen.height * .07f);
            var saved = GUI.color;
            GUI.color = new Color(1,1,1,opacity);
            style.normal.textColor = new Color(.03f,.06f,.08f,.92f);
            r.y += 2;
            GUI.Label(r, text, style);
            r.y -= 2;
            style.normal.textColor = new Color(.99f,.99f,.95f);
            GUI.Label(r, text, style);
            GUI.color = saved;
        }

        static GUIStyle style;
    }
}
