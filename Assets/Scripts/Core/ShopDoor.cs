using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class ShopDoor : MonoBehaviour
    {
        public Transform leaf;
        public ThirdPersonPlayer player;
        public bool IsOpen { get; private set; }
        private float angle;
        public bool IsNearby => player != null && Vector3.Distance(player.transform.position, transform.position) < 3f;
        public void Toggle() { IsOpen = !IsOpen; }
        public bool automatic;
        private void Update()
        {
            if (InGameMenu.IsOpen || !player) { return; }
            if (automatic)
            {
                // Start early enough for a sprint. Keep the leaf recessed until the player clears the threshold.
                Vector3 p = transform.InverseTransformPoint(player.transform.position);
                IsOpen = Mathf.Abs(p.x) < (IsOpen ? 3f : 2.4f) && Mathf.Abs(p.z) < (IsOpen ? 5f : 4.3f);
            }
            else if (IsNearby && GameSettings.Pressed(GameAction.Interact)) { Toggle(); }
            Tick(Time.deltaTime);
        }
        public void Tick(float deltaTime)
        {
            angle = Mathf.MoveTowards(angle, IsOpen ? -96 : 0, deltaTime * (IsOpen ? 265 : 120));
            leaf.localRotation = Quaternion.Euler(0, angle, 0);
        }
        private void OnGUI()
        {
            if (automatic || !IsNearby || InGameMenu.IsOpen) { return; }
            Rect rect = ParkUI.ActionRect(); ParkUI.Panel(rect);
            if (ParkUI.ButtonAt(rect, "[" + GameSettings.KeyLabel(GameAction.Interact) + "] " + (IsOpen ? "Закрыть дверь" : "Открыть дверь"))) { Toggle(); }
        }
    }
}
