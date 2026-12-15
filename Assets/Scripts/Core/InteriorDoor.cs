using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class InteriorDoor : HoldInteraction
    {
        public Vector3 destination;
        public float destinationYaw;
        public bool enterIndoor = true;
        public OutdoorSnow weather;
        public override bool IsAvailable => weather == null || weather.IsIndoor != enterIndoor;

        protected override void Complete()
        {
            SceneTransition.Teleport(() =>
            {
            weather?.SetIndoors(enterIndoor);
            var show = FindAnyObjectByType<CircusShow>();
            if (show != null) { show.Refresh(0f); }
            player.Teleport(destination, Quaternion.Euler(0f, destinationYaw, 0f));
            followCamera.yaw = destinationYaw;
            followCamera.Place();
            if (enterIndoor && show != null) { FindAnyObjectByType<Adventure>()?.BeginCircusPerformance(); }
            });
        }
    }
}
