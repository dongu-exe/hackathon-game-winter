using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class OutdoorSnow : MonoBehaviour
    {
        public Transform target;
        public ParticleSystem flakes;
        public bool startIndoors;
        public bool IsIndoor { get; private set; }

        private void Start() { SetIndoors(startIndoors); }

        private void LateUpdate()
        {
            if (target != null) { transform.position = target.position + Vector3.up * 15f; }
        }

        public void SetIndoors(bool indoors)
        {
            IsIndoor = indoors;
            if (flakes == null) { return; }
            if (indoors) { flakes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
            else if (!flakes.isPlaying) { flakes.Play(true); }
        }
    }
}
