using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Core
{
    public sealed class SceneAmbience : MonoBehaviour
    {
        private AudioSource outdoors, stands, finale, activity;
        private Adventure adventure;
        private OutdoorSnow weather;
        private ThirdPersonPlayer player;
        private CircusShow circus;
        private LocationAudioLibrary library;
        private LocationMusicSettings theme;
        private bool arena;
        private bool dancing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (System.Array.IndexOf(AdventureSave.Scenes, scene.name) < 0) { return; }
            if (FindAnyObjectByType<SceneAmbience>() != null) { return; }
            new GameObject("Location background audio").AddComponent<SceneAmbience>();
        }

        private void Start()
        {
            library = Resources.Load<LocationAudioLibrary>("LocationAudio");
            if (library == null) { enabled = false; return; }
            weather = FindAnyObjectByType<OutdoorSnow>(); player = FindAnyObjectByType<ThirdPersonPlayer>();
            circus = FindAnyObjectByType<CircusShow>(); arena = gameObject.scene.name == "donbass-arena-base";
            foreach (var music in FindObjectsByType<LocationMusic>())
            { music.enabled = false; music.GetComponent<AudioSource>().Stop(); }
            int index = System.Array.IndexOf(AdventureSave.Scenes, gameObject.scene.name);
            theme = library.walks[index];
            if (index == 1 || index == 2)
            {
                adventure = FindAnyObjectByType<Adventure>();
                activity = Loop(Resources.Load<AudioClip>(index == 1
                    ? "WalkMusic/arena-penalties" : "WalkMusic/mammoth-trail"));
            }
            outdoors = Loop(theme.instrumental);
            outdoors.loop = theme.loop;
            stands = Loop(library.crowd);
            finale = Loop(Resources.Load<AudioClip>("FinaleMusic/yolochka-instrumental"));
            Refresh(0);
        }

        private AudioSource Loop(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = true; source.spatialBlend = 0;
            source.clip = clip; source.volume = 0; return source;
        }

        public void Refresh(float deltaTime)
        {
            if (library == null) { return; }
            bool insideArena = arena && weather != null && weather.IsIndoor && player != null
                && Mathf.Abs(player.transform.position.x) < 105 && Mathf.Abs(player.transform.position.z) < 75;
            bool insideCircus = circus != null && weather != null && weather.IsIndoor;
            bool activityPlaying = activity && activity.clip && adventure && adventure.ActivityMusic
                && (arena ? insideArena : weather == null || !weather.IsIndoor);
            float walkVolume = insideCircus || dancing || activityPlaying ? 0 : theme.volume * (insideArena ? .58f : 1f);
            Fade(outdoors, walkVolume, deltaTime);
            if (activity) { Fade(activity, activityPlaying ? theme.volume * (arena ? .81f : .91f) : 0, deltaTime); }
            Fade(stands, insideArena ? library.crowdVolume : 0, deltaTime);
            Fade(finale, dancing ? .08f : 0, deltaTime);
        }

        public void StartRoundDance() { dancing = true; }

        private static void Fade(AudioSource source, float volume, float deltaTime)
        {
            source.volume = deltaTime <= 0 ? volume : Mathf.MoveTowards(source.volume, volume, deltaTime * .15f);
            if (source.volume > .001f && !source.isPlaying && source.clip != null) { source.Play(); }
            else if (source.volume <= .001f && source.isPlaying) { source.Pause(); }
        }

        private void Update() { Refresh(Time.deltaTime); }
    }
}
