using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class CircusShow : MonoBehaviour
    {
        public ThirdPersonPlayer player;
        public ThirdPersonCamera followCamera;
        public OutdoorSnow weather;
        public GameObject interior;
        public Transform[] spotlights;
        public AudioSource music;
        public LocationMusicSettings settings;
        public float arenaRadius = 9f;
        public bool OnArena { get; private set; }
        private bool wasIndoor;
        private float outsideDistance = 5f;
        private float outsideFieldOfView = 60f;
        private Renderer[] exteriorRenderers;
        private Light[] exteriorLights;
        private bool[] rendererState, lightState;
        private AudioSource performance;
        private Adventure adventure;

        private void Start()
        {
            exteriorRenderers = System.Array.FindAll(FindObjectsByType<Renderer>(), x => x.gameObject.scene == gameObject.scene
                && !x.transform.IsChildOf(interior.transform) && !x.transform.IsChildOf(player.transform));
            exteriorLights = System.Array.FindAll(FindObjectsByType<Light>(), x => x.gameObject.scene == gameObject.scene
                && !x.transform.IsChildOf(interior.transform));
            rendererState = System.Array.ConvertAll(exteriorRenderers, x => x.enabled);
            lightState = System.Array.ConvertAll(exteriorLights, x => x.enabled);
            if (settings != null)
            { music.clip = settings.instrumental; music.loop = settings.loop; }
            music.volume = 0; music.playOnAwake = false; music.ignoreListenerPause = true;
            performance = gameObject.AddComponent<AudioSource>();
            performance.clip = settings != null ? settings.minigame : null;
            performance.playOnAwake = false; performance.loop = true; performance.volume = 0; performance.spatialBlend = 0;
            outsideDistance = followCamera.distance;
            outsideFieldOfView = followCamera.GetComponent<Camera>().fieldOfView;
            Refresh(0f);
        }

        private void Update() { Refresh(Time.unscaledDeltaTime); }

        public void Refresh(float deltaTime)
        {
            bool indoors = weather.IsIndoor;
            if (interior.activeSelf != indoors) { interior.SetActive(indoors); }
            if (wasIndoor != indoors)
            {
                SetExteriorVisible(!indoors);
                followCamera.distance = indoors ? 2.5f : outsideDistance;
                followCamera.GetComponent<Camera>().fieldOfView = indoors ? 76f : outsideFieldOfView;
                followCamera.Place(); wasIndoor = indoors;
            }
            OnArena = indoors && new Vector2(player.transform.position.x, player.transform.position.z).magnitude < arenaRadius;
            float volume = OnArena ? (settings != null ? settings.volume : .10f) : 0f;
            if (adventure == null) { adventure = FindAnyObjectByType<Adventure>(); }
            bool playing = adventure != null && adventure.CircusMusicPlaying && performance != null && performance.clip != null;
            MusicFade.Drive(music, playing ? 0 : volume, deltaTime);
            if (performance != null)
            {
                // Tempo follows the same period as the pointer: 1.00x -> 1.58x in twenty seconds.
                float pitch = playing ? adventure.CircusMusicPitch : performance.pitch;
                performance.pitch = pitch;
                MusicFade.Drive(performance, playing && OnArena ? .11f : 0, deltaTime);
            }
            if (!indoors) { return; }
            AnimateLights(Time.time);
        }

        private void SetExteriorVisible(bool visible)
        {
            if (exteriorRenderers == null) { return; }
            for (int i = 0; i < exteriorRenderers.Length; i++)
            { if (exteriorRenderers[i] != null) { exteriorRenderers[i].enabled = visible && rendererState[i]; } }
            for (int i = 0; i < exteriorLights.Length; i++)
            { if (exteriorLights[i] != null) { exteriorLights[i].enabled = visible && lightState[i]; } }
        }

        public void AnimateLights(float elapsed)
        {
            for (int i = 0; i < spotlights.Length; i++)
            {
                float phase = elapsed * (.30f + i % 3 * .035f) + i * Mathf.PI * .71f;
                Vector3 target = new Vector3(Mathf.Sin(phase) * 5f, .22f, Mathf.Cos(phase * .81f) * 5f);
                spotlights[i].rotation = Quaternion.LookRotation(target - spotlights[i].position);
            }
        }
    }
}
