using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class OutdoorSnow : MonoBehaviour
    {
        public Transform target;
        public ParticleSystem flakes;
        public bool startIndoors;
        public bool IsIndoor { get; private set; }

        private void Start()
        {
            if (flakes)
            {
                var main = flakes.main;
                main.maxParticles = 3800;
                var emission = flakes.emission;
                emission.rateOverTime = 255f;
                var wind = flakes.velocityOverLifetime;
                wind.y = new ParticleSystem.MinMaxCurve(-2.2f, -1.35f);
                wind.x = new ParticleSystem.MinMaxCurve(-.65f, .4f);
            }
            SetIndoors(startIndoors);
        }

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
