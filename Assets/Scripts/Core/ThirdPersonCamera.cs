using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 5f;
        public float yaw;
        public float pitch = 14f;

        private void LateUpdate()
        {
            if (InGameMenu.IsOpen) { return; }
            if (GameSettings.Held(GameAction.Look))
            {
                yaw += Input.GetAxis("Mouse X") * 3f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2f, -40f, 55f);
            }

            Place();
        }

        public void Place()
        {
            if (target == null)
            {
                return;
            }

            Vector3 focus = target.position + Vector3.up * 1.45f;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 direction = rotation * Vector3.back;
            float cameraDistance = distance;

            if (Physics.SphereCast(focus, .18f, direction, out RaycastHit hit, distance,
                ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                cameraDistance = Mathf.Max(.35f, hit.distance - .1f);
            }

            transform.SetPositionAndRotation(focus + direction * cameraDistance, rotation);
        }
    }
}
