using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class SpinDecoration : MonoBehaviour
    {
        public float degreesPerSecond = 18f;

        private void Update() => Advance(Time.deltaTime);

        public void Advance(float deltaTime) =>
            transform.Rotate(Vector3.up, degreesPerSecond * deltaTime, Space.Self);
    }
}
