using UnityEngine;

namespace GameHackathon.Core
{
    // Marks invisible collision walls around water; no renderer or trigger required.
    public sealed class WaterBoundary : MonoBehaviour
    {
        public string waterBodyId;
    }
}
