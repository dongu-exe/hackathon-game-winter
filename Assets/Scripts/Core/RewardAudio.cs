using UnityEngine;

namespace GameHackathon.Core
{
    public static class RewardAudio
    {
        private static readonly string[] Clips = { "keyring", "football", "mammoth", "circus-club" };

        public static void Play(GameObject owner, int reward)
        {
            if ((uint)reward >= Clips.Length) { return; }
            var clip = Resources.Load<AudioClip>("RewardSounds/" + Clips[reward]);
            if (clip == null) { Debug.LogWarning("Missing reward sound: " + Clips[reward]); return; }
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0; source.volume = .45f;
            source.PlayOneShot(clip);
            Object.Destroy(source, clip.length + .1f);
        }
    }
}
