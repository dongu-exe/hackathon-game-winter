using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public const float WalkingDistance = 3.38f;
        public float distance = WalkingDistance;
        public float yaw;
        public float pitch = 14f;

        private void Awake()
        {
            distance = WalkingDistance;
            var camera = GetComponent<Camera>();
            camera.fieldOfView = 61f;
            camera.nearClipPlane = .07f;
            if (gameObject.scene.name == "forged-figures-park") { camera.farClipPlane = Mathf.Max(camera.farClipPlane, 800f); }
        }

        private void OnDisable()
        {
            if (Application.isMobilePlatform) { return; }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void LateUpdate()
        {
            if (InGameMenu.IsOpen) { return; }
            if (!Application.isMobilePlatform && Application.isFocused && Input.touchCount == 0)
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    Place();
                    return;
                }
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

            if (Physics.SphereCast(focus, .28f, direction, out RaycastHit hit, distance,
                ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                cameraDistance = Mathf.Max(.35f, hit.distance - .1f);
            }

            transform.SetPositionAndRotation(focus + direction * cameraDistance, rotation);
        }
    }
}
