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

        private void Start()
        {
            if (settings != null)
            { music.clip = settings.instrumental; music.loop = settings.loop; }
            outsideDistance = followCamera.distance;
            outsideFieldOfView = followCamera.GetComponent<Camera>().fieldOfView;
            Refresh(0f);
        }

        private void Update() { Refresh(Time.deltaTime); }

        public void Refresh(float deltaTime)
        {
            music.pitch = 1.12f;
            bool indoors = weather.IsIndoor;
            if (interior.activeSelf != indoors) { interior.SetActive(indoors); }
            if (wasIndoor != indoors)
            {
                followCamera.distance = indoors ? 2.5f : outsideDistance;
                followCamera.GetComponent<Camera>().fieldOfView = indoors ? 76f : outsideFieldOfView;
                followCamera.Place(); wasIndoor = indoors;
            }
            OnArena = indoors && new Vector2(player.transform.position.x, player.transform.position.z).magnitude < arenaRadius;
            float volume = OnArena ? (settings != null ? settings.volume : .10f) : 0f;
            music.volume = Mathf.MoveTowards(music.volume, volume, deltaTime * .15f);
            if (OnArena && !music.isPlaying && music.clip != null) { music.Play(); }
            if (!OnArena && music.volume <= .001f && music.isPlaying) { music.Pause(); }
            if (!indoors) { return; }
            AnimateLights(Time.time);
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
