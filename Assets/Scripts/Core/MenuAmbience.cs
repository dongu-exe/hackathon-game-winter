using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Core
{
    public sealed class MenuAmbience : MonoBehaviour
    {
        private AudioSource music;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            var host = new GameObject("Christmas menu music"); DontDestroyOnLoad(host); host.AddComponent<MenuAmbience>();
        }
        private void Awake()
        {
            music = gameObject.AddComponent<AudioSource>(); music.clip = Resources.Load<AudioClip>("MenuMusic/winter-lanterns");
            music.loop = true; music.playOnAwake = false; music.ignoreListenerPause = true; music.spatialBlend = 0; music.volume = 0;
        }
        private void Update()
        {
            bool menu = SceneManager.GetActiveScene().name == "MainMenu" || InGameMenu.IsOpen;
            music.volume = Mathf.MoveTowards(music.volume, menu ? .08f : 0, Time.unscaledDeltaTime * .15f);
            if (music.volume > .001f && !music.isPlaying && music.clip != null) { music.Play(); }
            else if (music.volume <= .001f && music.isPlaying) { music.Pause(); }
        }
    }
}
