using UnityEngine;

namespace GameHackathon.Core
{
    [CreateAssetMenu(menuName = "Game Hackathon/Location music")]
    public sealed class LocationMusicSettings : ScriptableObject
    {
        public AudioClip instrumental;
        public AudioClip minigame;
        [Range(0f, 1f)] public float volume = .1f;
        public bool loop = true;
    }
}
