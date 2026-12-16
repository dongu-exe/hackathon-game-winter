using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Core
{
    public sealed class SceneTransition : MonoBehaviour
    {
        private static SceneTransition instance;
        private float alpha;
        public static bool IsRunning { get; private set; }
        public static float MusicLevel => instance != null ? 1 - instance.alpha : 1;
        private static SceneTransition Get()
        {
            if (instance != null) { return instance; }
            instance = new GameObject("Scene fades").AddComponent<SceneTransition>(); DontDestroyOnLoad(instance.gameObject); return instance;
        }
        public static void Load(string scene) { if (!IsRunning) { Get().StartCoroutine(Get().Travel(scene, null)); } }
        public static void Teleport(Action action) { if (!IsRunning) { Get().StartCoroutine(Get().Travel(null, action)); } }
        private IEnumerator Travel(string scene, Action action)
        {
            IsRunning = true;
            for (float t = 0; t < .3f; t += Time.unscaledDeltaTime) { alpha = Mathf.SmoothStep(0, 1, t / .3f); yield return null; }
            alpha = 1; yield return null;
            if (scene != null) { yield return SceneManager.LoadSceneAsync(scene); } else { action(); }
            yield return null;
            for (float t = 0; t < .4f; t += Time.unscaledDeltaTime) { alpha = 1 - Mathf.SmoothStep(0, 1, t / .4f); yield return null; }
            alpha = 0; IsRunning = false;
        }
        private void OnGUI()
        {
            if (alpha <= 0) { return; }
            GUI.depth = -10000; Color before = GUI.color; GUI.color = new Color(0, 0, 0, alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = before;
        }
        private void OnDestroy() { if (instance == this) { instance = null; IsRunning = false; } }
    }
}
