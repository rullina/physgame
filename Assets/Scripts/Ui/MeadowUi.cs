using UnityEngine;

namespace Meadow.Ui
{
    /// <summary>The game's fonts and on-screen panels, drawn with IMGUI. Fonts are Barlow (SIL OFL 1.1).</summary>
    public static class MeadowUi
    {
        public static readonly Color Ink = new Color(.055f, .075f, .11f, .86f);
        public static readonly Color Paper = new Color(.96f, .95f, .91f);
        public static readonly Color Muted = new Color(.66f, .72f, .8f);
        public static readonly Color Amber = new Color(1f, .72f, .2f);
        public static readonly Color Green = new Color(.55f, .87f, .45f);

        static Font body, title;

        public static Font Body => body ? body : body = Resources.Load<Font>("Fonts/Barlow-Medium");
        public static Font Title => title ? title : title = Resources.Load<Font>("Fonts/BarlowCondensed-Bold");

        /// <summary>Call first in OnGUI. Scales with the window and returns the scaled size.</summary>
        public static float Begin(out float width, out float height)
        {
            float scale = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.skin.font = Body;
            width = Screen.width / scale;
            height = Screen.height / scale;
            return scale;
        }

        public static void Fill(Rect area, Color color)
        {
            var before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = before;
        }

        /// <summary>A dark plate with a thin accent line along the top.</summary>
        public static void Plate(Rect area)
        {
            Fill(area, Ink);
            Fill(new Rect(area.x, area.y, area.width, 2), Amber);
        }

        public static GUIStyle Style(Font font, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var style = new GUIStyle
            {
                font = font, fontSize = size, alignment = anchor, wordWrap = true, clipping = TextClipping.Overflow
            };
            style.normal.textColor = color;
            return style;
        }

        public static void Text(Rect area, string text, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft) =>
            GUI.Label(area, text, Style(Body, size, color, anchor));

        public static void Head(Rect area, string text, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft) =>
            GUI.Label(area, text, Style(Title, size, color, anchor));

        /// <summary>A key cap followed by what the key does, centered on x.</summary>
        public static void Prompt(float x, float y, string key, string action)
        {
            var cap = Style(Title, 22, Ink, TextAnchor.MiddleCenter);
            var words = Style(Body, 19, Paper, TextAnchor.MiddleLeft);
            words.wordWrap = false;
            float keyWidth = Mathf.Max(34, cap.CalcSize(new GUIContent(key)).x + 18);
            float textWidth = words.CalcSize(new GUIContent(action)).x;
            float width = keyWidth + textWidth + 46;
            float left = x - width / 2;
            Fill(new Rect(left, y, width, 50), Ink);
            Fill(new Rect(left + 10, y + 9, keyWidth, 32), Amber);
            GUI.Label(new Rect(left + 10, y + 9, keyWidth, 32), key, cap);
            GUI.Label(new Rect(left + keyWidth + 24, y, textWidth + 12, 50), action, words);
        }
    }
}
