using UnityEngine;

namespace GameHackathon.Core
{
    public static class ParkUI
    {
        public static Color PanelColor => new Color(.05f, .09f, .11f, .92f);
        public static int FontSize => Mathf.RoundToInt(Screen.height * .035f);
        public static GUIStyle Button => new GUIStyle(GUI.skin.button) { fontSize = FontSize };
        public static GUIStyle Title => new GUIStyle(GUI.skin.label) {
            alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = FontSize, wordWrap = true
        };
        public static GUIStyle Body => new GUIStyle(GUI.skin.label) {
            alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = Mathf.RoundToInt(FontSize * .88f)
        };
        public static Rect ActionRect()
        {
            float height = Screen.height * .09f;
            return new Rect((Screen.width - height * 5f) * .5f, Screen.height - 1.65f * height, height * 5f, height);
        }
        public static void Panel(Rect rect)
        {
            Color previous = GUI.color;
            GUI.color = PanelColor;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
