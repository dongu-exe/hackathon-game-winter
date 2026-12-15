using UnityEngine;

namespace GameHackathon.Core
{
    // Restores the pre-merge marker GUID without editing the author's park scene.
    [AddComponentMenu("")]
    public sealed class LegacyGroundAnchor : MonoBehaviour
    {
        public float originalHeight;
    }
}
