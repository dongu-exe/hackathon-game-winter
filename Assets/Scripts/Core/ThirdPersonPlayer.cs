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
        private int moveFinger = -1, lookFinger = -1;
        private Vector2 origin;
        private ThirdPersonCamera orbit;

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
            bool sprint = GameSettings.Held(GameAction.Sprint);
            bool jump = GameSettings.Pressed(GameAction.Jump);
            if (Input.touchSupported) { TouchControls(ref input, ref sprint, ref jump); }
            Move(input, Time.deltaTime, sprint, jump);
        }

        private static Rect JumpButton => new Rect(Screen.safeArea.xMax - Screen.height * .21f,
            Screen.height * .79f, Screen.height * .19f, Screen.height * .1f);

        private void OnGUI()
        {
            if (InGameMenu.IsOpen || !Application.isMobilePlatform) { return; }
            ParkUI.Panel(JumpButton);
            GUI.Label(JumpButton, "Прыжок", ParkUI.Body);
        }

        private void TouchControls(ref Vector2 input, ref bool sprint, ref bool jump)
        {
            if (!orbit) { orbit = view.GetComponent<ThirdPersonCamera>(); }
            bool moving = false, looking = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) { continue; }
                if (touch.phase == TouchPhase.Began)
                {
                    Vector2 point = new Vector2(touch.position.x, Screen.height - touch.position.y);
                    if (JumpButton.Contains(point)) { jump = true; continue; }
                    if (ParkUI.ActionRect().Contains(point) || point.y < Screen.height * .14f) { continue; }
                    if (point.x < Screen.width * .5f && moveFinger < 0)
                    {
                        moveFinger = touch.fingerId;
                        origin = touch.position;
                    }
                    else if (lookFinger < 0) { lookFinger = touch.fingerId; }
                }
                if (moveFinger == touch.fingerId)
                {
                    input = (touch.position - origin) / (Screen.height * .12f);
                    sprint |= input.magnitude > 1.45f;
                    moving = true;
                }
                if (lookFinger == touch.fingerId && orbit)
                {
                    Vector2 delta = touch.deltaPosition * (110f / Screen.height);
                    orbit.yaw += delta.x;
                    orbit.pitch = Mathf.Clamp(orbit.pitch - delta.y, -35f, 50f);
                    looking = true;
                }
            }
            if (!moving) { moveFinger = -1; }
            if (!looking) { lookFinger = -1; }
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
