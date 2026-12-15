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
            if (InGameMenu.IsOpen) { return; }
            if (automatic) { IsOpen = IsNearby; }
            else if (IsNearby && GameSettings.Pressed(GameAction.Interact)) { Toggle(); }
            Tick(Time.deltaTime);
        }
        public void Tick(float deltaTime)
        {
            angle = Mathf.MoveTowards(angle, IsOpen ? 108 : 0, deltaTime * 110);
            leaf.localRotation = Quaternion.Euler(0, angle, 0);
        }
        private void OnGUI()
        {
            if (automatic || !IsNearby || InGameMenu.IsOpen) { return; }
            Rect rect = ParkUI.ActionRect(); ParkUI.Panel(rect);
            if (GUI.Button(rect, "[" + GameSettings.KeyLabel(GameAction.Interact) + "] " + (IsOpen ? "Закрыть дверь" : "Открыть дверь"), ParkUI.Button)) { Toggle(); }
        }
    }
}
