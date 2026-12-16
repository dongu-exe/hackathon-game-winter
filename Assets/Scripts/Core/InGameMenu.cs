using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Core
{
    public sealed class InGameMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public bool SettingsOpen { get; private set; }
        private float previousScale = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() { IsOpen = false; AudioListener.pause = false; Time.timeScale = 1f; }

        private void Update()
        {
            if (!IsOpen && !SceneTransition.IsRunning && Application.isMobilePlatform
                && ParkUI.TouchBegan(TouchLayout.Pause(ParkUI.SafeScreen)))
            {
                SetOpen(true);
                return;
            }
            if (IsOpen && !SettingsOpen && GameSettings.Pressed(GameAction.Continue)) { SetOpen(false); return; }
            if (Input.GetKeyDown(KeyCode.Escape))
            { if (GameSettings.IsCapturing) { GameSettings.CancelCapture(); } else { SetOpen(!IsOpen); } }
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) { return; }
            IsOpen = open; SettingsOpen = false; GameSettings.CancelCapture();
            if (open)
            {
                previousScale = Time.timeScale;
                FindAnyObjectByType<Adventure>()?.SaveWalk();
            }
            Time.timeScale = open ? 0f : previousScale;
            AudioListener.pause = open;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Load(string scene)
        {
            SetOpen(false); Time.timeScale = 1f;
            LocationPortal.Arrived();
            AdventureSave.Leave();
            SceneTransition.Load(scene);
        }

        private void OnDestroy() { if (IsOpen) { SetOpen(false); } }

        private void OnGUI()
        {
            if (!IsOpen)
            {
                if (SceneTransition.IsRunning) { return; }
                if (Application.isMobilePlatform)
                {
                    ParkUI.GearButton(TouchLayout.Pause(ParkUI.SafeScreen), true);
                    return;
                }
                float size = Screen.height * .075f;
                if (ParkUI.GearButton(new Rect(Screen.safeArea.xMin + size * .3f,
                    Screen.height - Screen.safeArea.yMax + size * .3f, size, size))) { SetOpen(true); }
                return;
            }
            GUI.depth = -100;
            float margin = Screen.height * .035f, row = Screen.height * .09f;
            float width = Mathf.Min(Screen.width * .42f, row * 5.2f);
            Rect safe = ParkUI.SafeScreen;
            float left = Screen.width - margin - width, top = Screen.height * .23f;
            if (Application.isMobilePlatform)
            {
                row = safe.height * .112f;
                width = Mathf.Min(safe.width * .52f, row * 5.2f);
                left = safe.center.x - width * .5f;
                top = safe.y + safe.height * .17f;
            }
            if (!SettingsOpen)
            {
                ParkUI.Panel(new Rect(left - margin, top - margin, width + margin * 2, row * 6.2f + margin * 2));
                if (ParkUI.ButtonAt(new Rect(left, top, width, row * .88f), "Продолжить", true)) { SetOpen(false); }
                if (ParkUI.ButtonAt(new Rect(left, top + row, width, row), "Начать новую игру"))
                {
                    SetOpen(false);
                    new AdventureSave().Play();
                }
                if (ParkUI.ButtonAt(new Rect(left, top + row * 2.2f, width, row), "Настройки")) { SettingsOpen = true; }
                if (ParkUI.ButtonAt(new Rect(left, top + row * 3.4f, width, row), "Начальный экран")) { Load("MainMenu"); }
                if (ParkUI.ButtonAt(new Rect(left, top + row * 4.6f, width, row), "Выйти из игры")) { Quit(); }
                if (!Application.isMobilePlatform)
                {
                    GUI.Label(new Rect(left, top + row * 5.7f, width, row * .5f), "Esc — продолжить", ParkUI.Body);
                }
            }
            else
            {
                width = Mathf.Min(Screen.safeArea.width * .85f, Screen.height * .75f);
                Rect settings = Application.isMobilePlatform ? ParkUI.TouchSettingsRect
                    : new Rect(Screen.safeArea.center.x - width * .5f, Screen.height * .06f, width, Screen.height * .88f);
                GameSettings.Draw(settings, () => SettingsOpen = false);
            }
        }
    }
}
