using UnityEngine;

namespace GameHackathon.Core
{
    public static class ParkUI
    {
        private static Texture2D gear;

        public static bool GearButton(Rect rect, bool touch = false)
        {
            if (gear == null)
            {
                const int size = 96;
                gear = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Menu gear", hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + .5f - size * .5f) / (size * .5f), dy = (y + .5f - size * .5f) / (size * .5f);
                        float radius = Mathf.Sqrt(dx * dx + dy * dy);
                        float tooth = Mathf.Cos(Mathf.Atan2(dy, dx) * 10);
                        float edge = tooth > .1f ? .94f : .76f;
                        float alpha = Mathf.Clamp01((edge - radius) * 48) * Mathf.Clamp01((radius - .34f) * 48);
                        gear.SetPixel(x, y, new Color(1, 1, 1, alpha));
                    }
                }
                gear.Apply(false, true);
            }
            bool pressed = false;
            if (touch) { DrawButton(rect, "", false, false); }
            else { pressed = ButtonAt(rect, ""); }
            float margin = rect.width * .19f;
            GUI.DrawTexture(new Rect(rect.x + margin, rect.y + margin, rect.width - margin * 2, rect.height - margin * 2), gear);
            return pressed;
        }

        public static Color PanelColor => new Color(.05f, .09f, .11f, .92f);
        public static int FontSize => Mathf.RoundToInt(Screen.height * .035f);
        public static GUIStyle Title => new GUIStyle(GUI.skin.label) {
            alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = FontSize, wordWrap = true
        };
        public static GUIStyle Body => new GUIStyle(GUI.skin.label) {
            alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = Mathf.RoundToInt(FontSize * .88f)
        };
        public static Rect SafeScreen
        {
            get
            {
                Rect safe = Screen.safeArea;
                safe.y = Screen.height - safe.yMax;
                return safe;
            }
        }

        public static Rect TouchSettingsRect
        {
            get
            {
                Rect safe = SafeScreen;
                float width = Mathf.Min(safe.width * .9f, safe.height * 1.15f);
                return new Rect(safe.center.x - width * .5f, safe.y + safe.height * .05f, width, safe.height * .90f);
            }
        }

        public static Vector2 GuiPoint(Vector2 touch) => new Vector2(touch.x, Screen.height - touch.y);

        public static bool TouchBegan(Rect area)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && area.Contains(GuiPoint(touch.position))) { return true; }
            }
            return false;
        }

        public static Rect ActionRect()
        {
            if (Application.isMobilePlatform) { return TouchLayout.Action(SafeScreen); }
            float height = Screen.height * .09f;
            return new Rect((Screen.width - height * 5f) * .5f, Screen.height - 1.65f * height, height * 5f, height);
        }
        public static Color Gold => new Color(1f, .79f, .36f);

        public static void Fill(Rect rect, Color color, float radius = 0)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        public static bool ButtonAt(Rect rect, string text, bool primary = false, bool onPress = false)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            DrawButton(rect, text, primary, hover);
            if (onPress)
            {
                var input = Event.current;
                if (!GUI.enabled || !hover || input.type != EventType.MouseDown || input.button != 0) { return false; }
                input.Use();
                return true;
            }
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        public static void DrawButton(Rect rect, string text, bool primary, bool highlighted)
        {
            Color color = primary ? Gold : new Color(.13f, .27f, .32f);
            if (!GUI.enabled) { color *= new Color(.65f, .65f, .65f, .7f); }
            Fill(rect, highlighted ? color * new Color(1.16f, 1.16f, 1.16f) : color, rect.height * .19f);
            var style = Title;
            style.fontSize = Mathf.Min(style.fontSize, Mathf.RoundToInt(rect.height * .32f));
            style.normal.textColor = primary ? PanelColor : Color.white;
            GUI.Label(rect, text, style);
        }

        public static void Panel(Rect rect)
        {
            Fill(rect, PanelColor, FontSize * .56f);
        }
    }
}
