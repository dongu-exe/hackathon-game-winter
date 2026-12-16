using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class MainMenuController : MonoBehaviour
    {
        public Texture2D background;
        public Texture2D[] slides;
        private float carouselStarted;
        private AdventureSave saved;
        public bool SettingsOpen { get; private set; }
        private bool starting;

        private void Awake()
        {
            carouselStarted = Time.unscaledTime;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameSettings.Load();
            AdventureSave.Leave();
            saved = AdventureSave.Read();
            if (saved != null && saved.Complete) { saved = null; }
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
            if (starting || SceneTransition.IsRunning) { return; }
            starting = true;
            adventure.Play();
        }

        public void ToggleSettings() { GameSettings.CancelCapture(); SettingsOpen = !SettingsOpen; }

        private void OnGUI()
        {
            GUI.color = new Color(GameSettings.Brightness, GameSettings.Brightness, GameSettings.Brightness);
            Rect screen = new Rect(0, 0, Screen.width, Screen.height);
            if (slides != null && slides.Length > 0)
            {
                float time = Time.unscaledTime - carouselStarted;
                int current = Mathf.FloorToInt(time / 9) % slides.Length;
                GUI.DrawTexture(screen, slides[current], ScaleMode.ScaleAndCrop);
                float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01((time % 9 - 7) / 2));
                GUI.color = new Color(GameSettings.Brightness, GameSettings.Brightness, GameSettings.Brightness, blend);
                GUI.DrawTexture(screen, slides[(current + 1) % slides.Length], ScaleMode.ScaleAndCrop);
            }
            else if (background != null) { GUI.DrawTexture(screen, background, ScaleMode.ScaleAndCrop); }
            GUI.color = Color.white;
            float h = Screen.safeArea.height;
            float left = Screen.safeArea.xMin + Screen.safeArea.width * .065f;
            float w = Mathf.Min(Screen.safeArea.width * .47f, h * .61f);
            float top = (Screen.height - h * (saved == null ? .53f : .66f)) * .5f;
            GUI.contentColor = Color.white;
            if (!SettingsOpen)
            {
                GUI.enabled = !starting && !SceneTransition.IsRunning;
                ParkUI.Panel(new Rect(left - .035f*h, top - .03f*h, w + .07f*h, h * (saved == null ? .56f : .69f)));
                var title = ParkUI.Title; title.fontSize = Mathf.RoundToInt(h*.036f);
                GUI.Label(new Rect(left, top, w, h*.085f), "Донецк в деталях", title);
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
                    InGameMenu.Quit();
                }
                GUI.enabled = true;
            }
            else
            {
                float width = Mathf.Min(Screen.width * .85f, Screen.height * .75f);
                Rect settings = Application.isMobilePlatform ? ParkUI.TouchSettingsRect
                    : new Rect((Screen.width - width) * .5f, Screen.height * .06f, width, Screen.height * .88f);
                GameSettings.Draw(settings, ToggleSettings);
            }
            GUI.backgroundColor = Color.white;
        }
    }
}
