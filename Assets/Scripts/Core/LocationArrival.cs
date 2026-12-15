using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class LocationArrival : MonoBehaviour
    {
        public ThirdPersonPlayer player;
        public ThirdPersonCamera followCamera;
        public Transform[] anchors;
        public bool indoor;

        private void Start()
        {
            string scene = gameObject.scene.name;
            if (System.Array.IndexOf(AdventureSave.Scenes, scene) > 0)
            {
                var details = Resources.Load<GameObject>("Details/" + scene);
                if (details) { Instantiate(details); }
            }
            string target = string.IsNullOrEmpty(LocationPortal.PendingAnchor) ? "Arrival" : LocationPortal.PendingAnchor;
            {
                foreach (Transform anchor in anchors)
                {
                    if (anchor.name != target) { continue; }
                    FindAnyObjectByType<OutdoorSnow>()?.SetIndoors(indoor);
                    player.Teleport(anchor.position, anchor.rotation);
                    followCamera.yaw = anchor.eulerAngles.y;
                    followCamera.Place();
                    break;
                }
            }
            LocationPortal.Arrived();
            var save = AdventureSave.Current;
            if (save != null && gameObject.scene.name == AdventureSave.Scenes[save.chapter])
            {
                gameObject.AddComponent<Adventure>();
            }
        }
    }
}
