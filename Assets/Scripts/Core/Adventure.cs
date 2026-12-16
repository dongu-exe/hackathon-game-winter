using System;
using UnityEngine;

namespace GameHackathon.Core
{
    public interface IExhibitGuide
    {
        Transform FindFigure(string title);
        string Target { get; set; }
        bool Reading { get; }
        bool Suppress { get; set; }
        event Action<string> Opened;
    }

    [DefaultExecutionOrder(100)]
    public sealed partial class Adventure : MonoBehaviour
    {
        private AdventureSave save;
        private AdventureKit kit;
        private ThirdPersonPlayer player;
        private ThirdPersonCamera orbit;
        private Camera view;
        private OutdoorSnow weather;
        private ArenaEntrance entrance;
        private MascotRig child;
        private Transform target;
        private string prompt, hint;
        private bool tapped, loading, waitingForGame;
        private float clock;
        private float startHeld;
        private int startFinger = -1;
        public float GameStartProgress => Mathf.Clamp01(startHeld / 1.2f);
        public bool CircusMusicPlaying => save != null && save.chapter == 3 && !save.reward && juggling && dropTime <= 0;
        public float CircusMusicPitch => CircusMusicPlaying ? 1.9f / Pass : 1f;
        private Vector3 Position => player.transform.position;
        internal bool ActivityMusic => save != null && !save.reward && (save.chapter == 1 && !waitingForGame
            || save.chapter == 2 && save.step > 0 && !save.meat);
        private bool Walking => save.chapter == 0 || save.chapter == 2 || save.chapter == 4;

        private void Start()
        {
            save = AdventureSave.Current;
            kit = Resources.Load<AdventureKit>("AdventureKit");
            var arrival = GetComponent<LocationArrival>();
            player = arrival.player;
            orbit = arrival.followCamera;
            view = orbit.GetComponent<Camera>();
            weather = FindAnyObjectByType<OutdoorSnow>();
            if (save.chapter == 1) { entrance = FindAnyObjectByType<ArenaEntrance>(); }
            DressAssistant();
            foreach (var interaction in FindObjectsByType<HoldInteraction>())
            {
                if (interaction is LocationPortal) { interaction.gameObject.SetActive(false); }
                else { interaction.enabled = interaction is InteriorDoor || interaction is ArenaEntrance; }
            }

            if (save.chapter == 0 && !save.checkpoint)
            {
                player.transform.rotation = Quaternion.Euler(0, 90, 0);
                orbit.yaw = 90;
                orbit.Place();
            }
            if (Walking && save.checkpoint)
            {
                player.Teleport(save.position, Quaternion.Euler(0, save.yaw, 0));
                orbit.yaw = save.yaw;
                orbit.Place();
            }
            if (save.chapter < 4) { child = Child(save.chapter, Position - player.transform.forward * 1.5f); }
            waitingForGame = !Walking && save.step == 0 && !save.reward;
            if (!Walking && !waitingForGame)
            {
                SetControls(false);
                weather.SetIndoors(true);
            }
            switch (save.chapter)
            {
                case 0: StartTour(); break;
                case 1: if (!waitingForGame) { StartArena(); } break;
                case 2: StartChase(); break;
                case 3: if (!waitingForGame) { StartCircus(); } break;
                case 4: StartFinale(); break;
            }
            if (save.reward) { ShowPrize(); }
            else if (!save.checkpoint && save.step == 0) { StartFlyover(); }
        }

        private void SetControls(bool active)
        {
            player.enabled = orbit.enabled = active;
        }

        public void SaveWalk()
        {
            if (save != null && save == AdventureSave.Current && Walking && !flying && !loading && !save.reward)
            {
                Checkpoint();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) { SaveWalk(); }
        }

        private void Checkpoint()
        {
            if (Walking)
            {
                RememberChase();
                save.checkpoint = true;
                save.position = Position + Vector3.up * .06f;
                save.yaw = orbit.yaw;
            }
            save.Write();
        }

        private void Win()
        {
            save.reward = true;
            Checkpoint();
            ShowPrize(true);
        }

        public void BeginCircusPerformance()
        {
            if (save == null || save.chapter != 3 || !waitingForGame) { return; }
            waitingForGame = false; SetControls(false); StartCircus();
        }

        private void Update()
        {
            if (SceneTransition.IsRunning || loading || InGameMenu.IsOpen || save == null || AdventureSave.Current != save)
            { startHeld = 0; startFinger = -1; return; }
            if (flying) { Flyover(Time.deltaTime); return; }
            clock += Time.deltaTime;
            bool canTouch = save.reward ? clock > .8f : dancers != null ? clock > StepBackTime + 1f : prompt != null;
            bool pointerPressed = tapped || Application.isMobilePlatform && canTouch && ParkUI.TouchBegan(ParkUI.ActionRect());
            bool pressed = pointerPressed || GameSettings.Pressed(GameAction.Interact);
            bool hit = pointerPressed || GameSettings.Pressed(GameAction.Hit);
            bool advance = pointerPressed || GameSettings.Pressed(GameAction.Continue);
            tapped = false;
            if (save.reward)
            {
                AnimatePrize();
                if (clock > .8f && advance) { loading = true; save.Next(); }
                return;
            }

            prompt = null;
            if (waitingForGame)
            {
                Follow();
                bool near = weather.IsIndoor && new Vector2(Position.x, Position.z).magnitude < (save.chapter == 3 ? 9f : 60f);
                hint = near ? "Осмотритесь. Когда будете готовы, начните задание."
                    : save.chapter == 3 ? "Войдите в цирк и пройдите через фойе к манежу."
                    : entrance && entrance.IsNearby ? null : "Подойдите к входу на стадион.";
                if (near)
                {
                    prompt = save.chapter == 3 ? "Начать представление" : "Сыграть в футбол";
                    if (save.chapter == 1)
                    { AdvanceGameStart(GameSettings.Held(GameAction.Interact) || ParkUI.PointerHeld(ActionButtonRect(), ref startFinger), Time.deltaTime); }
                    else if (pressed)
                    {
                        waitingForGame = false; SetControls(false);
                        if (save.chapter == 3) { StartCircus(); } else { StartArena(); }
                    }
                }
                else { startHeld = 0; startFinger = -1; }
                return;
            }
            switch (save.chapter)
            {
                case 0: Tour(pressed); break;
                case 1: Penalties(hit); break;
                case 2: Chase(pressed); break;
                case 3: Juggle(hit); break;
                case 4: Finale(dancers != null ? advance : pressed); break;
            }
        }

        public void AdvanceGameStart(bool held, float deltaTime)
        {
            if (save == null || save.chapter != 1 || !waitingForGame || !weather.IsIndoor || InGameMenu.IsOpen || SceneTransition.IsRunning
                || new Vector2(Position.x, Position.z).magnitude >= 60 || !held)
            { startHeld = 0; return; }
            startHeld += Mathf.Max(0, deltaTime);
            if (GameStartProgress < 1) { return; }
            startHeld = 0; startFinger = -1; waitingForGame = false; SetControls(false); StartArena();
        }

        private void OnGUI()
        {
            if (save == null || flying || loading || InGameMenu.IsOpen || AdventureSave.Current != save) { return; }
            if (save.reward) { PrizeUI(); return; }
            if (dancers != null) { FinaleUI(); return; }

            float h = Screen.height, top = h - Screen.safeArea.yMax + .022f * h;
            var label = TouchLayout.Location(ParkUI.SafeScreen);
            ParkUI.Panel(label);
            var locationStyle = ParkUI.Title;
            locationStyle.fontSize = Mathf.RoundToInt(h * .026f);
            GUI.Label(label, AdventureSave.Places[save.chapter], locationStyle);
            if (target != null) { Compass(top); }
            if (save.chapter == 0 || save.chapter == 4) { Checklist(top); }
            if (save.chapter == 1 && !waitingForGame) { PenaltyUI(top); }
            if (save.chapter == 3 && !waitingForGame) { CircusUI(top); }
            if (hint != null)
            {
                Rect safe = ParkUI.SafeScreen;
                float width = Mathf.Min(h * .94f, safe.width * .9f);
                float y = Application.isMobilePlatform ? ParkUI.ActionRect().y - h * .15f : .687f * h;
                var rect = new Rect(safe.center.x - width * .5f, y, width, .136f*h);
                ParkUI.Panel(rect);
                GUI.Label(rect, hint, ParkUI.Body);
            }
            if (prompt != null) { ActionButton(prompt); }
        }

        private void ActionButton(string caption)
        {
            var action = save.reward || dancers != null ? GameAction.Continue
                : !waitingForGame && !Walking ? GameAction.Hit : GameAction.Interact;
            Rect rect = ActionButtonRect();
            if (waitingForGame && save.chapter == 1)
            {
                caption = Application.isMobilePlatform ? "Футбол · держите" : "Футбол · зажмите [" + GameSettings.KeyLabel(GameAction.Interact) + "]";
                ParkUI.HoldButton(rect, caption, GameStartProgress, GameStartProgress > 0);
                return;
            }
            if (Application.isMobilePlatform)
            {
                ParkUI.DrawButton(rect, caption, true, false);
                return;
            }
            caption += "  [" + GameSettings.KeyLabel(action) + "]";
            if (ParkUI.ButtonAt(rect, caption, true, !save.reward && !Walking)) { tapped = true; }
        }

        private Rect ActionButtonRect()
        {
            Rect rect = ParkUI.ActionRect();
            if (!Application.isMobilePlatform && !save.reward && !Walking)
            { rect.x = Screen.safeArea.xMax - rect.width - .035f * Screen.height; }
            return rect;
        }

        private static Texture2D compassArrow;
        private static Texture2D CompassArrow
        {
            get
            {
                if (compassArrow != null) { return compassArrow; }
                const int width = 64, height = 96;
                compassArrow = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "Solid compass arrow", filterMode = FilterMode.Bilinear };
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs(x - (width-1)*.5f);
                    bool inside = y < 48 ? dx < 10 : dx < (height-y)*.65f;
                    compassArrow.SetPixel(x, y, inside ? ParkUI.Gold : Color.clear);
                }
                compassArrow.Apply(false, true); return compassArrow;
            }
        }

        private void Compass(float top)
        {
            Vector3 delta = Vector3.ProjectOnPlane(target.position - Position, Vector3.up);
            Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
            float angle = Vector3.SignedAngle(forward, delta, Vector3.up);
            float r = Screen.height * .056f;
            Vector2 center = new Vector2(Screen.width * .5f, top + r);
            ParkUI.Fill(new Rect(center.x-r, top, 2*r, 2*r), ParkUI.PanelColor, r);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, center);
            GUI.DrawTexture(new Rect(center.x-r*.50f, center.y-r*.72f, r, r*1.44f), CompassArrow);
            GUI.matrix = matrix;
            var distance = new Rect(center.x-r, top+2.03f*r, r*2, .82f*r);
            ParkUI.Panel(distance);
            GUI.Label(distance, Mathf.RoundToInt(delta.magnitude) + " м", ParkUI.Body);
        }

        private void Checklist(float top)
        {
            string[] tasks = save.chapter == 0 ? Route : AdventureSave.Items;
            float h = Screen.height, row = h * .053f, width = h * .445f;
            var panel = new Rect(Screen.safeArea.xMax - width - h*.022f, top, width, row * (tasks.Length + 1.5f));
            ParkUI.Panel(panel);
            GUI.Label(new Rect(panel.x, top + row*.15f, width, row),
                save.chapter == 0 ? "Прогулка с Варей" : "Подарки под ёлкой", ParkUI.Title);
            var style = ParkUI.Body;
            style.alignment = TextAnchor.MiddleLeft;
            style.fontSize = Mathf.RoundToInt(h * .028f);
            for (int i = 0; i < tasks.Length; i++)
            {
                bool done = i < save.step;
                style.normal.textColor = done ? new Color(.55f, .94f, .78f) : i == save.step ? ParkUI.Gold : Color.white;
                var rect = new Rect(panel.x + row*.28f, top + (i+1.25f)*row, width - row*.4f, row);
                GUI.Label(rect, (done ? "[+]  " : (i + 1) + ".   ") + tasks[i], style);
            }
        }

        private void DressAssistant()
        {
            if (player.transform.Find("Traveller visual") != null)
            {
                FillPortrait(player.transform);
                return;
            }
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_EmissionColor", Color.black);
            tint.SetColor("_AmbientColor", new Color(.73f, .76f, .85f));
            foreach (var part in player.GetComponentsInChildren<MeshRenderer>())
            {
                Color color = part.name switch
                {
                    "Куртка" or "Рукав" => new Color(.1f, .53f, .58f),
                    "Кепка" or "Рюкзак" => new Color(.78f,.12f,.17f),
                    "Козырёк" => new Color(1,.81f,.44f),
                    "Голова" or "Ладонь" => new Color(.91f,.66f,.5f),
                    "Брюки" => new Color(.16f,.24f,.35f),
                    _ => new Color(.22f,.14f,.12f)
                };
                part.sharedMaterial = kit.accent;
                tint.SetColor("_BaseColor", color);
                part.SetPropertyBlock(tint);
            }
        }

        private static void FillPortrait(Transform actor)
        {
            var light = new MaterialPropertyBlock();
            foreach (var renderer in actor.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || !mats[i].HasProperty("_AmbientColor")) { continue; }
                    renderer.GetPropertyBlock(light, i);
                    light.SetColor("_AmbientColor", mats[i].name.EndsWith("_skin")
                        ? new Color(.8f, .74f, .71f) : new Color(.65f, .68f, .74f));
                    renderer.SetPropertyBlock(light, i);
                }
            }
        }

        private static readonly int[] Sides = { -1, 1 };
        private static readonly Color[] Coats = {
            new Color(.14f,.61f,.31f), new Color(.72f,.14f,.17f), new Color(.95f,.73f,.16f),
            new Color(.16f,.28f,.44f), new Color(.38f,.34f,.78f)
        };

        private MascotRig Child(int index, Vector3 position)
        {
            var prefab = index == 4 ? kit.boy : kit.children != null && index < kit.children.Length
                ? kit.children[index] : index % 2 == 0 ? kit.girl : kit.boy;
            var actor = Instantiate(prefab, position, Quaternion.identity);
            actor.name = AdventureSave.Names[index];
            actor.transform.localScale = Vector3.one * (.59f + .026f * index);
            actor.GetComponent<Collider>().enabled = false;
            var colors = new MaterialPropertyBlock();
            foreach (Renderer part in actor.GetComponentsInChildren<Renderer>())
            {
                var mats = part.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i].name.EndsWith("coat")) { continue; }
                    colors.SetColor("_BaseColor", Coats[index]);
                    part.SetPropertyBlock(colors, i);
                }
            }
            FillPortrait(actor.transform);
            return actor;
        }

        private GameObject Prize(int index, Vector3 position)
        {
            GameObject item = Instantiate(kit.prizes[index], position, Quaternion.identity);
            if (item.TryGetComponent(out Collider collider)) { collider.enabled = false; }
            if (index == 2)
            {
                var bow = new MaterialPropertyBlock();
                bow.SetColor("_BaseColor", new Color(.88f,.09f,.18f));
                bow.SetColor("_EmissionColor", Color.black);
                foreach (int side in Sides)
                {
                    var loop = Decoration(PrimitiveType.Sphere, new Vector3(side*.23f, 3.54f, -1.7f),
                        new Vector3(.62f,.34f,.32f), item.transform);
                    loop.transform.localRotation = Quaternion.Euler(0, 0, side * 21);
                    loop.GetComponent<Renderer>().SetPropertyBlock(bow);
                }
            }
            return item;
        }

        private GameObject Decoration(PrimitiveType shape, Vector3 position, Vector3 size, Transform parent = null)
        {
            var obj = GameObject.CreatePrimitive(shape);
            obj.GetComponent<Collider>().enabled = false;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = kit.accent;
            return obj;
        }
    }
}
