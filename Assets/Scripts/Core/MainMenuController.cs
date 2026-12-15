using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class MainMenuController : MonoBehaviour
    {
        public Texture2D background;
        private Texture2D gameIcon;
        private AdventureSave saved;
        public bool SettingsOpen { get; private set; }
        private bool starting;

        private void Awake()
        {
            gameIcon = Resources.Load<Texture2D>("GameIcon");
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameSettings.Load();
            AdventureSave.Leave();
            saved = AdventureSave.Read();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (!SettingsOpen && !GameSettings.IsCapturing && GameSettings.Pressed(GameAction.Continue))
            { StartAdventure(saved ?? new AdventureSave()); }
        }

        public void StartGame() => StartAdventure(new AdventureSave());

        private void StartAdventure(AdventureSave adventure)
        {
            if (starting) { return; }
            starting = true;
            adventure.Play();
        }

        public void ToggleSettings() { GameSettings.CancelCapture(); SettingsOpen = !SettingsOpen; }

        private void OnGUI()
        {
            if (background != null)
            {
                GUI.color = new Color(GameSettings.Brightness, GameSettings.Brightness, GameSettings.Brightness);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), background, ScaleMode.ScaleAndCrop);
                GUI.color = Color.white;
            }
            float h = Screen.safeArea.height;
            float left = Screen.safeArea.xMin + Screen.safeArea.width * .065f;
            float w = Mathf.Min(Screen.safeArea.width * .47f, h * .61f);
            float top = (Screen.height - h * (saved == null ? .53f : .66f)) * .5f;
            GUI.contentColor = Color.white;
            if (!SettingsOpen)
            {
                GUI.enabled = !starting;
                ParkUI.Panel(new Rect(left - .035f*h, top - .03f*h, w + .07f*h, h * (saved == null ? .56f : .69f)));
                if (gameIcon != null) { GUI.DrawTexture(new Rect(left, top, h*.085f, h*.085f), gameIcon, ScaleMode.ScaleToFit); }
                var title = ParkUI.Title; title.fontSize = Mathf.RoundToInt(h*.036f);
                GUI.Label(new Rect(left + h*.10f, top, w-h*.10f, h*.085f), "Донбасс в деталях", title);
                top += .11f*h;
                if (saved != null)
                {
                    if (ParkUI.ButtonAt(new Rect(left, top, w, .115f*h),
                        "Продолжить приключение\n" + AdventureSave.Places[saved.chapter], true)) { StartAdventure(saved); }
                    top += .135f*h;
                }
                if (ParkUI.ButtonAt(new Rect(left, top, w, .11f*h), starting ? "Загрузка…" : "Новая игра", saved == null)) { StartGame(); }
                if (ParkUI.ButtonAt(new Rect(left, top + .13f*h, w, .11f*h), "Настройки")) { ToggleSettings(); }
                if (ParkUI.ButtonAt(new Rect(left, top + .26f*h, w, .11f*h), "Выход"))
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
                GUI.enabled = true;
            }
            else
            {
                float width = Mathf.Min(Screen.width * .85f, Screen.height * .75f);
                GameSettings.Draw(new Rect((Screen.width - width) * .5f, Screen.height * .06f, width, Screen.height * .88f), ToggleSettings);
            }
            GUI.backgroundColor = Color.white;
        }
    }
}
