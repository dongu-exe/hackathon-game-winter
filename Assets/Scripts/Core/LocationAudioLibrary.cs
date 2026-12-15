using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class LocationAudioLibrary : ScriptableObject
    {
        public LocationMusicSettings[] walks;
        public AudioClip crowd;
        [Range(0, 1)] public float crowdVolume = .18f;
    }
}
