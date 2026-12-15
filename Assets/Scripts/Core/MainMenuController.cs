using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Core
{
    public sealed class MainMenuController : MonoBehaviour
    {
        public Texture2D background;
        public string firstScene = "children-apartments";
        public bool SettingsOpen { get; private set; }
        private bool starting;

        private void Awake()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameSettings.Load();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void StartGame()
        {
            if (starting) { return; }
            starting = true;
            SceneManager.LoadSceneAsync(firstScene);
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
            float scale = Mathf.Clamp(Screen.height / 900f, .5f, 2f);
            float left = Screen.width * .075f, top = (Screen.height - 160 * scale) * .5f;
            var button = ParkUI.Button;
            var label = ParkUI.Body;
            GUI.contentColor = Color.white;
            if (!SettingsOpen)
            {
                GUI.enabled = !starting;
                if (GUI.Button(new Rect(left, top, 340 * scale, 70 * scale), starting ? "Загрузка…" : "Начать игру", button)) { StartGame(); }
                if (GUI.Button(new Rect(left, top + 90 * scale, 340 * scale, 70 * scale), "Настройки", button)) { ToggleSettings(); }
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
