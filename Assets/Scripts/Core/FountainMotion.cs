using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class FountainMotion : MonoBehaviour
    {
        public Transform[] jets;
        public void Animate(float time)
        {
            for (int i = 0; i < jets.Length; i++)
            {
                float height = 1.15f + .55f * Mathf.Sin(time * 1.8f + i * .65f);
                jets[i].localScale = new Vector3(.075f, height * .5f, .075f);
                Vector3 position = jets[i].localPosition; position.y = height * .5f; jets[i].localPosition = position;
                jets[i].localRotation = Quaternion.Euler(Mathf.Sin(time * 1.3f + i) * 3, 0, Mathf.Cos(time * 1.1f + i) * 3);
            }
        }
        private void Update() { Animate(Time.time); }
    }
}
