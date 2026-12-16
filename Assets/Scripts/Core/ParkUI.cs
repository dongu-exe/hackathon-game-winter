using UnityEngine;

namespace GameHackathon.Core
{
    public static class ParkUI
    {
        private static Texture2D gear;
        private static GUIStyle sliderTrack, sliderThumb;
        private static GUISkin menuSkin;
        public static GUISkin MenuSkin
        {
            get
            {
                if (menuSkin == null)
                {
                    menuSkin = UnityEngine.Object.Instantiate(GUI.skin);
                    menuSkin.hideFlags = HideFlags.HideAndDontSave;
                    Texture2D track = RoundedTexture(new Color(.13f, .27f, .32f));
                    Texture2D thumb = RoundedTexture(Gold);
                    void Paint(GUIStyle style, Texture2D texture)
                    {
                        style.border = new RectOffset(7, 7, 7, 7); style.margin = new RectOffset(); style.padding = new RectOffset();
                        foreach (var state in new[] { style.normal, style.hover, style.active, style.focused,
                            style.onNormal, style.onHover, style.onActive, style.onFocused })
                        {
                            state.background = texture;
#if UNITY_EDITOR
                            state.scaledBackgrounds = null;
#endif
                        }
                    }
                    Paint(menuSkin.verticalScrollbar, track); Paint(menuSkin.verticalScrollbarThumb, thumb);
                    Paint(menuSkin.horizontalScrollbar, track); Paint(menuSkin.horizontalScrollbarThumb, thumb);
                    foreach (var style in new[] { menuSkin.verticalScrollbarUpButton, menuSkin.verticalScrollbarDownButton,
                        menuSkin.horizontalScrollbarLeftButton, menuSkin.horizontalScrollbarRightButton })
                    { Paint(style, null); style.border = new RectOffset(); style.fixedWidth = style.fixedHeight = 0; }
                    menuSkin.verticalScrollbarThumb.fixedHeight = 0;
                    menuSkin.horizontalScrollbarThumb.fixedWidth = 0;
                }
                float size = Mathf.Max(14, Screen.height * .023f);
                menuSkin.verticalScrollbar.fixedWidth = size;
                menuSkin.verticalScrollbarThumb.fixedWidth = size;
                menuSkin.horizontalScrollbar.fixedHeight = size;
                menuSkin.horizontalScrollbarThumb.fixedHeight = size;
                return menuSkin;
            }
        }

        private static Texture2D RoundedTexture(Color color)
        {
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 corner = new Vector2(Mathf.Max(0, Mathf.Abs(x - 7.5f) - 3.5f), Mathf.Max(0, Mathf.Abs(y - 7.5f) - 3.5f));
                texture.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * Mathf.Clamp01(4.5f - corner.magnitude)));
            }
            texture.Apply(false, true); return texture;
        }

        public static float Slider(Rect rect, float value, float minimum, float maximum)
        {
            sliderTrack ??= new GUIStyle(); sliderThumb ??= new GUIStyle();
            float thumb = rect.height * .82f;
            sliderTrack.fixedHeight = rect.height;
            sliderThumb.fixedWidth = thumb; sliderThumb.fixedHeight = rect.height;
            value = GUI.HorizontalSlider(rect, value, minimum, maximum, sliderTrack, sliderThumb);
            DrawSlider(rect, Mathf.InverseLerp(minimum, maximum, value));
            return value;
        }

        public static void DrawSlider(Rect rect, float progress)
        {
            float thumb = rect.height * .82f;
            var rail = new Rect(rect.x, rect.y + rect.height * .26f, rect.width, rect.height * .48f);
            Fill(rail, new Color(.13f, .27f, .32f), rail.height * .25f);
            float x = Mathf.Lerp(rect.x, rect.xMax - thumb, Mathf.Clamp01(progress));
            Fill(new Rect(rail.x, rail.y, x - rect.x + thumb * .5f, rail.height), Gold, rail.height * .25f);
            Fill(new Rect(x, rect.y + rect.height * .09f, thumb, rect.height * .82f), Gold, rect.height * .19f);
            Fill(new Rect(x + thumb * .44f, rect.y + rect.height * .32f, thumb * .12f, rect.height * .36f), PanelColor, 1);
        }

        public static void HoldButton(Rect rect, string text, float progress, bool held)
        {
            DrawButton(rect, "", true, held);
            float width = rect.width * Mathf.Clamp01(progress);
            if (width > 0)
            {
                GUI.BeginGroup(new Rect(rect.x, rect.y, width, rect.height));
                Fill(new Rect(0, 0, rect.width, rect.height), new Color(1f, .94f, .7f), rect.height * .19f);
                GUI.EndGroup();
            }
            ButtonLabel(rect, text, true);
        }

        public static bool PointerHeld(Rect rect, ref int finger)
        {
            if (!Application.isMobilePlatform) { return Input.GetMouseButton(0) && rect.Contains(GuiPoint(Input.mousePosition)); }
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (finger < 0 && touch.phase == TouchPhase.Began && rect.Contains(GuiPoint(touch.position))) { finger = touch.fingerId; }
                if (touch.fingerId == finger && touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled
                    && rect.Contains(GuiPoint(touch.position))) { return true; }
            }
            finger = -1; return false;
        }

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
            ButtonLabel(rect, text, primary);
        }

        private static void ButtonLabel(Rect rect, string text, bool primary)
        {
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
