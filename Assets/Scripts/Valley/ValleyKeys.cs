using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Meadow.Movement
{
    // Only these three chapters opt in. Winter and benchmarks keep their own boot path.
    internal static class ValleyKeys
    {
        // Keep the opt-in check independent of the operator's keyboard and gamepad.
        internal static Keyboard TestDevice { get; set; }
        internal static Keyboard Keys => TestDevice ?? Keyboard.current;

        internal static bool Switch()
        {
            var k = Keys;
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
            int size = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .024f), 15, 38);
            if (caption.text != text || style.fontSize != size)
            {
                caption.text = text;
                style.fontSize = size;
                captionWidth = style.CalcSize(caption).x + 1.9f * size;
            }
            var r = new Rect(0, Screen.height * .9f, Screen.width, Screen.height * .07f);
            var saved = GUI.color;
            float w = Mathf.Min(Screen.width, captionWidth);
            float h = 1.83f * style.fontSize;
            var backdrop = new Color(.025f, .035f, .047f, opacity * .62f);
            GUI.DrawTexture(new Rect((Screen.width - w) * .5f, r.center.y - h * .5f, w, h),
                Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, backdrop, 0, .24f * h);
            GUI.color = new Color(1,1,1,opacity);
            style.normal.textColor = new Color(.03f,.06f,.08f,.92f);
            r.y += 2;
            GUI.Label(r, caption, style);
            r.y -= 2;
            style.normal.textColor = new Color(.99f,.99f,.95f);
            GUI.Label(r, caption, style);
            GUI.color = saved;
        }

        static readonly GUIContent caption = new();
        static float captionWidth;
        static GUIStyle style;
    }
}
