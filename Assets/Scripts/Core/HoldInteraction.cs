using System.Collections.Generic;
using UnityEngine;

namespace GameHackathon.Core
{
    public abstract class HoldInteraction : MonoBehaviour
    {
        public ThirdPersonPlayer player;
        public ThirdPersonCamera followCamera;
        public float radius = 3.2f;
        public float holdSeconds = 1.2f;
        public string prompt = "Для перехода зажмите E";
        private static readonly List<HoldInteraction> active = new List<HoldInteraction>();
        private static bool waitForRelease;
        private static int completedTouch = -1;
        private float held;
        private bool pointerHeld;
        private int holdFinger = -1;

        public float Progress => Mathf.Clamp01(held / Mathf.Max(.1f, holdSeconds));
        public virtual bool IsAvailable => true;
        protected virtual string ActionTitle => prompt.Replace("E", GameSettings.KeyLabel(GameAction.Interact));
        public bool IsNearby => player != null && player.enabled && IsAvailable
            && Vector3.Distance(player.transform.position, transform.position) <= radius;

        protected virtual void OnEnable() { if (!active.Contains(this)) { active.Add(this); } }
        protected virtual void OnDisable() { active.Remove(this); held = 0f; holdFinger = -1; pointerHeld = false; }

        private HoldInteraction Nearest()
        {
            HoldInteraction closest = null;
            float distance = float.PositiveInfinity;
            foreach (var target in active)
            {
                if (target == null || !target.IsNearby || target.player != player) { continue; }
                float candidate = (target.transform.position - player.transform.position).sqrMagnitude;
                if (candidate < distance) { distance = candidate; closest = target; }
            }
            return closest;
        }

        protected virtual void Update()
        {
            if (SceneTransition.IsRunning || InGameMenu.IsOpen)
            {
                held = 0f;
                holdFinger = -1;
                pointerHeld = false;
                return;
            }
            bool nearest = Nearest() == this;
            bool mobile = Application.isMobilePlatform;
            if (mobile && nearest) { pointerHeld = HoldTouch(ParkUI.ActionRect()); }
            else if (!nearest) { pointerHeld = false; holdFinger = -1; }
            bool pressed = GameSettings.Held(GameAction.Interact) || pointerHeld;
            if (mobile && waitForRelease) { waitForRelease = TouchStillDown(completedTouch); }
            else if (!pressed) { waitForRelease = false; }
            Advance(pressed && !waitForRelease && nearest, Time.deltaTime);
        }

        private static bool TouchStillDown(int fingerId)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.fingerId == fingerId)
                {
                    return touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary;
                }
            }
            return false;
        }

        private bool HoldTouch(Rect area)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && area.Contains(ParkUI.GuiPoint(touch.position)))
                {
                    if (holdFinger < 0) { holdFinger = touch.fingerId; }
                }
                if (touch.fingerId == holdFinger && touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled
                    && area.Contains(ParkUI.GuiPoint(touch.position))) { return true; }
            }
            holdFinger = -1;
            return false;
        }

        public void Advance(bool pressed, float deltaTime)
        {
            if (!IsNearby || !pressed) { held = 0f; return; }
            held += Mathf.Max(0f, deltaTime);
            if (held < holdSeconds) { return; }
            held = 0f;
            waitForRelease = true;
            completedTouch = holdFinger;
            Complete();
        }

        protected abstract void Complete();

        protected virtual void OnGUI()
        {
            if (InGameMenu.IsOpen || SceneTransition.IsRunning || !IsNearby || Nearest() != this) { return; }
            bool mobile = Application.isMobilePlatform;
            Rect action = ParkUI.ActionRect();
            float size = ParkUI.FontSize;
            ParkUI.Panel(new Rect(action.x - size, action.y - size * 2.4f, action.width + size * 2, action.height + size * 3));
            GUI.Label(new Rect(action.x, action.y - size * 2.2f, action.width, size * 2), ActionTitle, ParkUI.Body);
            if (mobile) { ParkUI.DrawButton(action, "", true, pointerHeld); }
            else { ParkUI.ButtonAt(action, ""); }
            GUI.color = new Color(.22f, .52f, .58f, .8f);
            GUI.DrawTexture(new Rect(action.x + 3, action.y + 3, (action.width - 6) * Progress, action.height - 6), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var label = ParkUI.Title;
            if (mobile) { label.normal.textColor = ParkUI.PanelColor; }
            GUI.Label(action, mobile ? "Нажмите и держите" : "Зажмите  [" + GameSettings.KeyLabel(GameAction.Interact) + "]", label);
            if (!mobile) { pointerHeld = Input.GetMouseButton(0) && action.Contains(ParkUI.GuiPoint(Input.mousePosition)); }
        }

    }
}
