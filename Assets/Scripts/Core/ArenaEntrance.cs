using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class ArenaEntrance : HoldInteraction
    {
        public Vector3 fieldCenter = new Vector3(0f, .15f, 0f);
        protected override string ActionTitle => "Войти на стадион";
        public override bool IsAvailable => FindAnyObjectByType<OutdoorSnow>()?.IsIndoor != true;

        protected override void Complete()
        {
            SceneTransition.Teleport(() =>
            {
            FindAnyObjectByType<OutdoorSnow>()?.SetIndoors(true);
            player.Teleport(fieldCenter, Quaternion.Euler(0f, 90f, 0f));
            followCamera.yaw = 90f;
            followCamera.Place();
            });
        }
    }
}
