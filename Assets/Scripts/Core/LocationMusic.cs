using UnityEngine;

namespace GameHackathon.Core
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class LocationMusic : MonoBehaviour
    {
        public LocationMusicSettings settings;

        private void Start()
        {
            if (settings == null || settings.instrumental == null)
            {
                return;
            }

            var source = GetComponent<AudioSource>();
            source.clip = settings.instrumental;
            source.volume = settings.volume;
            source.loop = settings.loop;
            source.spatialBlend = 0f;
            source.Play();
        }
    }
}
