using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class ShopInterior : MonoBehaviour
    {
        public ThirdPersonPlayer player;
        public OutdoorSnow weather;
        public ThirdPersonCamera followCamera;
        private bool inside;
        public bool Inside => inside;
        private float distance;
        private void Start() { distance = followCamera.distance; }
        public void Refresh()
        {
            Vector3 p = transform.InverseTransformPoint(player.transform.position);
            bool entered = Mathf.Abs(p.x) < 4.9f && Mathf.Abs(p.z) < 3.42f && p.y < 3.3f;
            if (entered == inside) { return; }
            inside = entered; weather.SetIndoors(inside);
            followCamera.distance = inside ? 2.2f : distance; followCamera.Place();
        }
        private void Update() { Refresh(); }
    }
}
