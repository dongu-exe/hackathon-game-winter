using System;
using UnityEngine;

namespace GameHackathon.Core
{
    public enum GameAction { Forward, Backward, Left, Right, Sprint, Interact, Hit, Continue }

    public static class GameSettings
    {
        private static readonly KeyCode[] defaults = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.E, KeyCode.Space, KeyCode.Return };
        private static readonly string[] labels = { "Вперёд", "Назад", "Влево", "Вправо", "Бег", "Взаимодействие / осмотр", "Попадание в зону", "Продолжить" };
        private static readonly KeyCode[] keys = (KeyCode[])defaults.Clone();
        private static Vector2 scroll;
        private static int capturing = -1;
        public static float Brightness { get; private set; } = 1f;
        public static bool IsCapturing => capturing >= 0;
        public static event Action Changed;
        private static string Pref(string key) => Application.isBatchMode ? "qa-" + key : key;

        public static void ResetBindings()
        {
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = defaults[i];
                PlayerPrefs.DeleteKey(Pref("key-" + (GameAction)i));
            }
            PlayerPrefs.DeleteKey(Pref("key-Jump"));
            PlayerPrefs.Save(); capturing = -1; Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
#if UNITY_EDITOR
            const string resetRequest = "UserSettings/reset-controls.request";
            if (!Application.isBatchMode && System.IO.File.Exists(resetRequest))
            { ResetBindings(); System.IO.File.Delete(resetRequest); }
#endif
            for (int i = 0; i < keys.Length; i++)
            {
                var saved = (KeyCode)PlayerPrefs.GetInt(Pref("key-" + (GameAction)i), (int)defaults[i]);
                keys[i] = Enum.IsDefined(typeof(KeyCode), saved) && saved != KeyCode.None && saved != KeyCode.Escape ? saved : defaults[i];
            }
            Brightness = Mathf.Clamp(PlayerPrefs.GetFloat(Pref("brightness"), 1f), .5f, 1.75f);
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(Pref("master-volume"), 1f));
            capturing = -1; Changed?.Invoke();
        }

        public static KeyCode Key(GameAction action) => keys[(int)action];
        public static bool Held(GameAction action) => Input.GetKey(Key(action))
            || (action == GameAction.Sprint && Key(action) == KeyCode.LeftShift && Input.GetKey(KeyCode.RightShift));
        public static bool Pressed(GameAction action) => Input.GetKeyDown(Key(action));
        public static string KeyLabel(GameAction action) => Key(action).ToString().Replace("LeftShift", "Shift").Replace("Space", "Пробел").Replace("Mouse1", "ПКМ").Replace("Return", "Enter");
        public static void CancelCapture() { capturing = -1; }

        public static bool Bind(GameAction action, KeyCode key)
        {
            if (key == KeyCode.None || key == KeyCode.Escape || !Enum.IsDefined(typeof(KeyCode), key)) { return false; }
            int index = (int)action;
            for (int i = 0; i < keys.Length; i++)
            { if (i != index && keys[i] == key) { keys[i] = keys[index]; PlayerPrefs.SetInt(Pref("key-" + (GameAction)i), (int)keys[i]); } }
            keys[index] = key; PlayerPrefs.SetInt(Pref("key-" + action), (int)key); PlayerPrefs.Save(); Changed?.Invoke();
            return true;
        }

        public static void SetDisplay(float volume, float brightness)
        {
            AudioListener.volume = Mathf.Clamp01(volume); Brightness = Mathf.Clamp(brightness, .5f, 1.75f);
            PlayerPrefs.SetFloat(Pref("master-volume"), AudioListener.volume); PlayerPrefs.SetFloat(Pref("brightness"), Brightness);
            PlayerPrefs.Save(); Changed?.Invoke();
        }

        private static void DrawTouchSettings(Rect rect, Action close)
        {
            ParkUI.Panel(rect);
            float h = rect.height, padding = h * .06f;
            float x = rect.x + padding, w = rect.width - 2 * padding;
            GUI.Label(new Rect(x, rect.y + .035f*h, w, .10f*h), "Настройки", ParkUI.Title);

            float Adjust(string title, float value, float y, float minimum, float maximum)
            {
                float button = h * .085f;
                GUI.Label(new Rect(x, y, w, h * .055f),
                    title + "  " + Mathf.RoundToInt(value * 100) + "%", ParkUI.Title);
                y += h * .06f;
                if (ParkUI.ButtonAt(new Rect(x, y, button, button), "−")) { value -= .05f; }
                if (ParkUI.ButtonAt(new Rect(x + w - button, y, button, button), "+")) { value += .05f; }
                value = ParkUI.Slider(new Rect(x + button * 1.3f, y, w - button * 2.6f, button), value, minimum, maximum);
                return Mathf.Clamp(value, minimum, maximum);
            }

            float volume = Adjust("Громкость", AudioListener.volume, rect.y + h * .17f, 0, 1);
            float brightness = Adjust("Яркость", Brightness, rect.y + h * .37f, .5f, 1.75f);
            if (!Mathf.Approximately(volume, AudioListener.volume) || !Mathf.Approximately(brightness, Brightness))
            {
                SetDisplay(volume, brightness);
            }
            GUI.Label(new Rect(x, rect.y + .55f*h, w, .20f*h),
                "Джойстик слева — движение. Тяните к краю, чтобы бежать.\n" +
                "Свайп по свободному месту — камера. Кнопка справа — действие.", ParkUI.Body);
            var credit = ParkUI.Body; credit.fontSize = Mathf.RoundToInt(h * .027f);
            GUI.Label(new Rect(x, rect.y + .75f*h, w, .05f*h), "Super Circus / Circus Tent · Kevin MacLeod · CC BY 4.0", credit);
            if (ParkUI.ButtonAt(new Rect(x, rect.yMax - h*.18f, w, h*.13f), "Назад", true)) { close(); }
        }

        public static void Draw(Rect rect, Action close)
        {
            if (Application.isMobilePlatform)
            {
                DrawTouchSettings(rect, close);
                return;
            }
            ParkUI.Panel(rect);
            float pad = Screen.height * .025f, row = Screen.height * .052f;
            var body = ParkUI.Body; body.fontSize = Mathf.RoundToInt(Screen.height * .025f);
            GUI.Label(new Rect(rect.x, rect.y + pad * .3f, rect.width, row), "Настройки", ParkUI.Title);
            Rect view = new Rect(rect.x + pad, rect.y + row + pad, rect.width - pad * 2, rect.height - row * 2.4f - pad * 2);

            float width = view.width - Mathf.Max(14, Screen.height * .023f) - 12;
            float Height(string label) => Mathf.Max(row, body.CalcHeight(new GUIContent(label), width * .56f) + row * .25f);
            float y = row * 4.5f;
            float contentHeight = y + row * 5.5f;
            foreach (string label in labels) { contentHeight += Height(label); }
            var previousSkin = GUI.skin; GUI.skin = ParkUI.MenuSkin;
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, width + 6, contentHeight));
            GUI.Label(new Rect(0, 0, width, row), "Громкость: " + Mathf.RoundToInt(AudioListener.volume * 100) + "%", body);
            float volume = ParkUI.Slider(new Rect(0, row, width, row * .55f), AudioListener.volume, 0, 1);
            GUI.Label(new Rect(0, row * 1.6f, width, row), "Яркость: " + Mathf.RoundToInt(Brightness * 100) + "%", body);
            float brightness = ParkUI.Slider(new Rect(0, row * 2.6f, width, row * .55f), Brightness, .5f, 1.75f);
            if (!Mathf.Approximately(volume, AudioListener.volume) || !Mathf.Approximately(brightness, Brightness)) { SetDisplay(volume, brightness); }
            GUI.Label(new Rect(0, row * 3.2f, width, row), "Управление · Esc — отмена назначения", body);
            for (int i = 0; i < keys.Length; i++)
            {
                float height = Height(labels[i]);
                GUI.Label(new Rect(0, y, width * .56f, height), labels[i], body);
                var key = new Rect(width * .58f, y + (height - row * .88f) * .5f, width * .42f, row * .88f);
                if (ParkUI.ButtonAt(key, capturing == i ? "Нажмите клавишу…" : KeyLabel((GameAction)i))) { capturing = i; }
                y += height;
            }
            GUI.Label(new Rect(0, y, width, row), Application.isMobilePlatform ? "Камера — свайп" : "Камера — движение мыши", body);
            if (ParkUI.ButtonAt(new Rect(0, y + row * 1.2f, width, row), "Клавиши по умолчанию"))
            {
                ResetBindings();
            }
            GUI.Label(new Rect(0, y + row * 2.5f, width, row * 2.5f), "Super Circus / Circus Tent — Kevin MacLeod\nincompetech.com · CC BY 4.0", body);
            GUI.EndScrollView();
            GUI.skin = previousSkin;
            if (ParkUI.ButtonAt(new Rect(rect.x + pad, rect.yMax - row - pad, rect.width - pad * 2, row), "Назад"))
            { CancelCapture(); close(); }
            Event e = Event.current;
            if (capturing >= 0 && e.type == EventType.MouseDown && e.button > 0)
            { if (Bind((GameAction)capturing, (KeyCode)((int)KeyCode.Mouse0 + e.button))) { CancelCapture(); } e.Use(); }
            if (capturing >= 0 && e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Escape) { CancelCapture(); }
                else if (Bind((GameAction)capturing, e.keyCode)) { CancelCapture(); }
                e.Use();
            }
        }
    }
}
