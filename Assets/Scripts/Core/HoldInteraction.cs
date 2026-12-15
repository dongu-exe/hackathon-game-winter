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
        private float held;
        private bool pointerHeld;

        public float Progress => Mathf.Clamp01(held / Mathf.Max(.1f, holdSeconds));
        public virtual bool IsAvailable => true;
        protected virtual string ActionTitle => prompt.Replace("E", GameSettings.KeyLabel(GameAction.Interact));
        public bool IsNearby => player != null && player.enabled && IsAvailable
            && Vector3.Distance(player.transform.position, transform.position) <= radius;

        protected virtual void OnEnable() { if (!active.Contains(this)) { active.Add(this); } }
        protected virtual void OnDisable() { active.Remove(this); held = 0f; }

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
            if (SceneTransition.IsRunning || InGameMenu.IsOpen) { held = 0f; pointerHeld = false; return; }
            bool pressed = GameSettings.Held(GameAction.Interact) || pointerHeld;
            if (!pressed) { waitForRelease = false; }
            Advance(pressed && !waitForRelease && Nearest() == this, Time.deltaTime);
        }

        public void Advance(bool pressed, float deltaTime)
        {
            if (!IsNearby || !pressed) { held = 0f; return; }
            held += Mathf.Max(0f, deltaTime);
            if (held < holdSeconds) { return; }
            held = 0f;
            waitForRelease = true;
            Complete();
        }

        protected abstract void Complete();

        protected virtual void OnGUI()
        {
            if (InGameMenu.IsOpen || !IsNearby || Nearest() != this) { pointerHeld = false; return; }
            Rect action = ParkUI.ActionRect();
            float size = ParkUI.FontSize;
            ParkUI.Panel(new Rect(action.x - size, action.y - size * 2.4f, action.width + size * 2, action.height + size * 3));
            GUI.Label(new Rect(action.x, action.y - size * 2.2f, action.width, size * 2), ActionTitle, ParkUI.Body);
            ParkUI.ButtonAt(action, "");
            GUI.color = new Color(.22f, .52f, .58f, .8f);
            GUI.DrawTexture(new Rect(action.x + 3, action.y + 3, (action.width - 6) * Progress, action.height - 6), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(action, Application.isMobilePlatform ? "Удерживайте кнопку" : "Зажмите  [" + GameSettings.KeyLabel(GameAction.Interact) + "]", ParkUI.Title);
            Vector2 pointer = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            pointerHeld = Input.GetMouseButton(0) && action.Contains(pointer);
            foreach (Touch touch in Input.touches)
            {
                if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled
                    && action.Contains(new Vector2(touch.position.x, Screen.height - touch.position.y))) { pointerHeld = true; }
            }
        }

    }
}
