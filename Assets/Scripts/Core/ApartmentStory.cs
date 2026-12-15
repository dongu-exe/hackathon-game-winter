using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class ApartmentStory : MonoBehaviour
    {
        public GameObject[] rooms;
        public Transform[] gifts, children;
        public ThirdPersonPlayer player;
        public ThirdPersonCamera followCamera;
        public LocationPortal[] exits;
        public int Room { get; private set; }
        public bool Finished { get; private set; }
        public float Elapsed { get; private set; }
        private Vector3 origin;
        private readonly string[] wishes = {
            "Я хочу увидеть парк кованых фигур!", "Мечтаю побывать на Донбасс Арене!",
            "Хочу увидеть мамонтов в Югорском парке!", "Я хочу попасть в цирк «Космос»!" };
        private void Awake()
        {
            string anchor = LocationPortal.PendingAnchor;
            Room = !string.IsNullOrEmpty(anchor) && anchor.StartsWith("Room") && int.TryParse(anchor.Substring(4), out int n) ? Mathf.Clamp(n - 1, 0, 3) : 0;
        }
        private void Start()
        {
            for (int i = 0; i < rooms.Length; i++) { rooms[i].SetActive(i == Room); exits[i].enabled = false; }
            origin = rooms[Room].transform.position;
            player.enabled = false; followCamera.enabled = false;
            Pose(0);
        }
        public void Pose(float elapsed)
        {
            Elapsed = elapsed;
            if (Finished) { return; }
            float close = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - 2) / 4));
            Camera.main.transform.position = origin + Vector3.Lerp(new Vector3(1.9f, 1.9f, 1.4f), new Vector3(1.7f, 1.65f, -1.65f), close);
            Camera.main.transform.LookAt(origin + Vector3.Lerp(new Vector3(-.6f, 1.4f, -.9f), new Vector3(0, 1.3f, .5f), close));
            var childRig = children[Room].GetComponent<MascotRig>();
            childRig.gesture = elapsed > 3 ? .65f : .1f;
            foreach (var actor in rooms[Room].GetComponentsInChildren<MascotRig>())
            { if (actor.actorId == "ded-moroz") { actor.gesture = elapsed < 4 ? .8f : .25f; } }
            gifts[Room].position = origin + Vector3.Lerp(new Vector3(-1.0f, 1.0f, -.55f), new Vector3(0, 1.25f, .18f), Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 3)));
            if (elapsed < 9) { return; }
            var save = AdventureSave.Current;
            if (save != null && save.chapter == Room) { save.introductionSeen = true; save.Write(); }
            Finished = true; player.enabled = true; followCamera.enabled = true;
            followCamera.distance = 2.2f; followCamera.pitch = 9; followCamera.Place(); exits[Room].enabled = true;
        }
        private void Update()
        {
            if (InGameMenu.IsOpen) { return; }
            Pose(Elapsed + Time.deltaTime);
            if (Finished && GameSettings.Pressed(GameAction.Continue)) { Continue(); }
        }
        private void Continue() => LocationPortal.Load(exits[Room].destinationScene, exits[Room].destinationAnchor);
        private void OnGUI()
        {
            if (InGameMenu.IsOpen) { return; }
            if (Finished)
            {
                string key = Application.isMobilePlatform ? "" : " [" + GameSettings.KeyLabel(GameAction.Continue) + "]";
                if (ParkUI.ButtonAt(ParkUI.ActionRect(), "Продолжить" + key, true)) { Continue(); }
                return;
            }
            float h = Screen.height * .14f;
            Rect rect = new Rect(Screen.width * .18f, Screen.height - h - 24, Screen.width * .64f, h);
            ParkUI.Panel(rect);
            GUI.Label(new Rect(rect.x + 18, rect.y + 10, rect.width - 36, h - 20),
                !Finished && Elapsed < 3 ? "Дед Мороз: С праздником! Этот подарок — тебе.\nКакое место Донецка ты мечтаешь увидеть?" : wishes[Room], ParkUI.Body);
        }
    }
}
