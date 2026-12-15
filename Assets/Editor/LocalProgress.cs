using System.IO;
using GameHackathon.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Editor
{
    public static class LocalProgress
    {
        private const string Request = "UserSettings/reset-adventure.request";

        [InitializeOnLoadMethod]
        private static void ApplyRequestedReset()
        {
            if (File.Exists(Request)) { EditorApplication.delayCall += Reset; }
            if (File.Exists("UserSettings/reset-controls.request")) { EditorApplication.delayCall += ResetControls; }
        }

        [MenuItem("Game Hackathon/Reset local controls to defaults")]
        public static void ResetControls()
        {
            GameSettings.ResetBindings();
            const string request = "UserSettings/reset-controls.request";
            if (File.Exists(request)) { File.Delete(request); }
            Debug.Log("LOCAL_CONTROLS_RESET: WASD, Shift, E, Space, Enter, RMB; no jumping");
        }

        [MenuItem("Game Hackathon/Reset local adventure progress")]
        public static void Reset()
        {
            PlayerPrefs.DeleteKey("winter-adventure-v1");
            PlayerPrefs.DeleteKey("winter-adventure-qa");
            PlayerPrefs.Save(); AdventureSave.Leave();
            if (File.Exists(Request)) { File.Delete(Request); }
            if (EditorApplication.isPlaying) { SceneManager.LoadSceneAsync("MainMenu"); }
            Debug.Log("LOCAL_PROGRESS_RESET: settings preserved");
        }
    }
}
