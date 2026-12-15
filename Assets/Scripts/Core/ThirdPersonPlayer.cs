using UnityEngine;

namespace GameHackathon.Core
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonPlayer : MonoBehaviour
    {
        public Transform view;
        public Transform leftArm, rightArm, leftLeg, rightLeg;
        public float speed = 4f;
        public float sprintSpeed = 7f;
        public float jumpHeight = 1.2f;
        private CharacterController controller;
        private float verticalSpeed, stride, walkBlend;

        private void Awake() => controller = GetComponent<CharacterController>();

        public void Teleport(Vector3 destination, Quaternion rotation)
        {
            if (controller == null) { controller = GetComponent<CharacterController>(); }
            controller.enabled = false;
            transform.SetPositionAndRotation(destination, rotation);
            verticalSpeed = stride = walkBlend = 0f;
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (InGameMenu.IsOpen) { return; }
            Vector2 input = new Vector2(
                (GameSettings.Held(GameAction.Right) ? 1f : 0f) - (GameSettings.Held(GameAction.Left) ? 1f : 0f),
                (GameSettings.Held(GameAction.Forward) ? 1f : 0f) - (GameSettings.Held(GameAction.Backward) ? 1f : 0f));
            Move(input, Time.deltaTime,
                GameSettings.Held(GameAction.Sprint),
                GameSettings.Pressed(GameAction.Jump));
        }

        public void Move(Vector2 input, float deltaTime, bool sprint = false, bool jump = false)
        {
            if (controller == null) { controller = GetComponent<CharacterController>(); }
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float currentSpeed = sprint ? sprintSpeed : speed;
            Vector3 motion = (forward * input.y + right * input.x) * currentSpeed;

            if (controller.isGrounded && verticalSpeed < 0f)
            {
                verticalSpeed = -2f;
            }

            if (jump && controller.isGrounded)
            {
                verticalSpeed = Mathf.Sqrt(2f * -Physics.gravity.y * jumpHeight);
            }

            verticalSpeed += Physics.gravity.y * deltaTime;
            controller.Move((motion + Vector3.up * verticalSpeed) * deltaTime);

            if (motion.sqrMagnitude > .01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(motion), 12f * deltaTime);
            }

            walkBlend = Mathf.MoveTowards(walkBlend, input.magnitude, 5f * deltaTime);
            stride += deltaTime * currentSpeed * 2.8f * input.magnitude;
            float angle = Mathf.Sin(stride) * (sprint ? 38f : 25f) * walkBlend;
            leftLeg.localRotation = rightArm.localRotation = Quaternion.Euler(angle, 0f, 0f);
            rightLeg.localRotation = leftArm.localRotation = Quaternion.Euler(-angle, 0f, 0f);
        }
    }
}
