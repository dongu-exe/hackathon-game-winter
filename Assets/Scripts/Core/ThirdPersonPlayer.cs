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
        private CharacterController controller;
        private float verticalSpeed, stride, walkBlend;
        private int moveFinger = -1, lookFinger = -1;
        private Vector2 origin, stick;
        private ThirdPersonCamera orbit;
        private TravellerMotion animationDriver;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            animationDriver = GetComponent<TravellerMotion>();
            if (!animationDriver) { animationDriver = gameObject.AddComponent<TravellerMotion>(); }
        }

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
            if (SceneTransition.IsRunning || InGameMenu.IsOpen) { return; }
            Vector2 input = new Vector2(
                (GameSettings.Held(GameAction.Right) ? 1f : 0f) - (GameSettings.Held(GameAction.Left) ? 1f : 0f),
                (GameSettings.Held(GameAction.Forward) ? 1f : 0f) - (GameSettings.Held(GameAction.Backward) ? 1f : 0f));
            bool sprint = GameSettings.Held(GameAction.Sprint);
            if (Input.touchSupported) { TouchControls(ref input, ref sprint); }
            Move(input, Time.deltaTime, sprint);
        }

        public static Rect JoystickRect => new Rect(Screen.safeArea.xMin + Screen.height * .045f,
            Screen.height - Screen.safeArea.yMin - Screen.height * .29f, Screen.height * .235f, Screen.height * .235f);

        private void OnDisable() { moveFinger = lookFinger = -1; stick = Vector2.zero; }

        private void OnGUI()
        {
            if (InGameMenu.IsOpen || !Application.isMobilePlatform) { return; }
            Rect pad = JoystickRect;
            ParkUI.Fill(pad, new Color(.07f,.10f,.14f,.65f), pad.width * .5f);
            Vector2 center = pad.center + new Vector2(stick.x, -stick.y) * pad.width * .29f;
            float knob = pad.width * .36f;
            ParkUI.Fill(new Rect(center.x-knob*.5f, center.y-knob*.5f, knob, knob), ParkUI.Gold, knob*.5f);
            GUI.Label(new Rect(pad.x, pad.y - Screen.height*.04f, pad.width, Screen.height*.04f), "Движение", ParkUI.Body);
        }

        private void TouchControls(ref Vector2 input, ref bool sprint)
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
                    if (ParkUI.ActionRect().Contains(point) || point.y < Screen.height * .14f) { continue; }
                    if (JoystickRect.Contains(point) && moveFinger < 0)
                    {
                        moveFinger = touch.fingerId;
                        origin = new Vector2(JoystickRect.center.x, Screen.height - JoystickRect.center.y);
                    }
                    else if (lookFinger < 0) { lookFinger = touch.fingerId; }
                }
                if (moveFinger == touch.fingerId)
                {
                    Vector2 drag = (touch.position - origin) / (JoystickRect.width * .35f);
                    sprint |= drag.magnitude > 1.2f;
                    stick = Vector2.ClampMagnitude(drag, 1f);
                    input = stick.magnitude < .12f ? Vector2.zero : stick;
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
            if (!moving) { moveFinger = -1; stick = Vector2.zero; }
            if (!looking) { lookFinger = -1; }
        }

        public void Move(Vector2 input, float deltaTime, bool sprint = false)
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

            verticalSpeed += Physics.gravity.y * deltaTime;
            controller.Move((motion + Vector3.up * verticalSpeed) * deltaTime);

            if (motion.sqrMagnitude > .01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(motion), 1f - Mathf.Exp(-14f * deltaTime));
            }

            if (animationDriver && animationDriver.Articulated) { return; }
            walkBlend = Mathf.MoveTowards(walkBlend, input.magnitude, 5f * deltaTime);
            stride += deltaTime * currentSpeed * 2.8f * input.magnitude;
            float angle = Mathf.Sin(stride) * (sprint ? 26f : 17f) * walkBlend;
            leftLeg.localRotation = Quaternion.Euler(angle, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-angle, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-angle * .6f, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(angle * .6f, 0f, 0f);
        }
    }
}
