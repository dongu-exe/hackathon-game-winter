using System;
using System.IO;
using GameHackathon.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GameHackathon.Editor
{
    public sealed class InterfaceReviewOverlay : MonoBehaviour
    {
        public int stage;
        private void OnGUI()
        {
            GUI.depth = -500;
            ParkUI.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.035f, .065f, .08f));
            if (stage == 0)
            {
                float height = Screen.height * .88f, width = Mathf.Min(Screen.width * .7f, height * .8f);
                GameSettings.Draw(new Rect((Screen.width - width) * .5f, Screen.height * .06f, width, height), () => { });
                return;
            }
            float w = Screen.height * .72f, h = Screen.height * .09f, x = (Screen.width - w) * .5f;
            GUI.Label(new Rect(x, h, w, h), "Удержание действия", ParkUI.Title);
            for (int i = 0; i < 3; i++)
            { ParkUI.HoldButton(new Rect(x, h * (2.3f + i * 1.5f), w, h), "Футбол · зажмите [E]", new[] { .25f, .65f, 1f }[i], true); }
            ParkUI.Slider(new Rect(x, h * 7.2f, w, h * .65f), .65f, 0, 1);
        }
    }

    public static class InterfaceReview
    {
        // Graphics Editor run without -batchmode/-quit; captures include runtime OnGUI controls.
        public static void Run()
        {
            MobileFixReview.Check();
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            Application.runInBackground = true;
            var view = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
            view.position = new Rect(0, 0, 1280, 800); view.Show(); view.Focus();
            string folder = Path.GetFullPath("docs/previews"); Directory.CreateDirectory(folder);
            double deadline = EditorApplication.timeSinceStartup + 180;
            int frames = 0, last = -1; InterfaceReviewOverlay overlay = null;
            void Tick()
            {
                if (!EditorApplication.isPlaying || last == Time.frameCount) { return; }
                last = Time.frameCount;
                if (EditorApplication.timeSinceStartup > deadline)
                { EditorApplication.update -= Tick; Debug.LogError("Interface capture timeout"); EditorApplication.Exit(1); return; }
                if (overlay == null) { overlay = new GameObject("UI review only").AddComponent<InterfaceReviewOverlay>(); }
                frames++;
                if (frames == 20) { ScreenCapture.CaptureScreenshot(Path.Combine(folder, "interface-settings.png")); }
                if (frames == 35) { overlay.stage = 1; }
                if (frames == 50) { ScreenCapture.CaptureScreenshot(Path.Combine(folder, "interface-holding.png")); }
                if (frames < 75) { return; }
                foreach (string file in new[] { "interface-settings.png", "interface-holding.png" })
                { if (!File.Exists(Path.Combine(folder, file))) { EditorApplication.update -= Tick; Debug.LogError("Missing UI capture: " + file); EditorApplication.Exit(1); return; } }
                Debug.Log("INTERFACE_VISUAL_REVIEW_OK");
                EditorApplication.update -= Tick;
                EditorApplication.Exit(0);
            }
            EditorApplication.update += Tick; EditorApplication.isPlaying = true;
        }
    }
}
