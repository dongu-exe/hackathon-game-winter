using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class LocationAudioLibrary : ScriptableObject
    {
        public AudioClip outdoor, crowd;
        [Range(0, 1)] public float outdoorVolume = .033333f, crowdVolume = .18f;
    }
}
