using UnityEngine;

namespace GameHackathon.Core
{
    public static class RewardAudio
    {
        private static readonly string[] Clips = { "keyring", "football", "mammoth", "circus-club" };

        internal static AudioClip Load(string name)
        {
            var clip = Resources.Load<AudioClip>("RewardSounds/" + name);
            if (!clip) { Debug.LogWarning("Missing sound: " + name); }
            return clip;
        }

        public static void Play(GameObject owner, int reward)
        {
            if ((uint)reward >= Clips.Length) { return; }
            var clip = Load(Clips[reward]);
            if (!clip) { return; }
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0; source.volume = .45f;
            source.PlayOneShot(clip);
            Object.Destroy(source, clip.length + .1f);
        }
    }
}
