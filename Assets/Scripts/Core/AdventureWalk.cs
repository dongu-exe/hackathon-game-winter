using System.Collections.Generic;
using UnityEngine;

namespace GameHackathon.Core
{
    public sealed partial class Adventure
    {
        private static readonly string[] Route = {
            "Кольцо «Море»", "Георгий Победоносец", "Биг-Бен", "Купить брелок"
        };
        private IExhibitGuide guide;
        private ShopInterior shop;
        private ShopDoor door;
        private readonly Queue<Vector3> footsteps = new Queue<Vector3>();
        private Vector3 previousStep;

        private void StartTour()
        {
            guide = player.GetComponent<IExhibitGuide>();
            guide.Opened += Inspect;
            OpenShop(new Vector3(27.7f, .06f, 7.45f));
            var mat = Decoration(PrimitiveType.Cube, new Vector3(27.7f, .055f, 2.8f), new Vector3(2.1f,.035f,2.45f));
            mat.name = "Дорожка к лавке";
            NextExhibit();
        }

        private void OpenShop(Vector3 location)
        {
            shop = FindAnyObjectByType<ShopInterior>();
            if (!shop)
            {
                shop = Instantiate(kit.shop, location, Quaternion.identity).GetComponent<ShopInterior>();
            }
            shop.transform.position = location;
            shop.player = player;
            shop.followCamera = orbit;
            shop.weather = weather;
            door = shop.GetComponentInChildren<ShopDoor>();
            door.player = player;
            door.automatic = true;
            previousStep = Position;
            child.transform.position = Position - player.transform.forward * 1.2f + player.transform.right * .82f;
        }

        private void NextExhibit()
        {
            guide.Target = save.step < Route.Length - 1 ? Route[save.step] : null;
            target = guide.Target != null ? guide.FindFigure(guide.Target) : door.transform;
        }

        private void Inspect(string title)
        {
            if (title != guide.Target) { return; }
            save.step++;
            Checkpoint();
            NextExhibit();
        }

        private void Tour(bool pressed)
        {
            Follow();
            guide.Suppress = shop.Inside || door.IsNearby;
            if (shop.Inside)
            {
                hint = save.step < Route.Length - 1 ? "Сначала покажите Варе три экспоната." : "Варя выбрала брелок со снежинкой.";
                if (save.step == Route.Length - 1)
                {
                    prompt = "Купить брелок";
                    if (pressed) { Win(); }
                }
            }
            else if (save.step == Route.Length - 1) { hint = "Зайдите в парковую лавку за брелоком."; }
            else { hint = save.step == 0 ? "Варя мечтает увидеть три фигуры. Откройте их истории." : null; }
        }

        private void Follow()
        {
            if ((Position - previousStep).sqrMagnitude > 25f)
            {
                footsteps.Clear();
                previousStep = Position;
                child.transform.position = Position - player.transform.forward * 1.2f;
            }
            if ((Position - previousStep).sqrMagnitude > .09f)
            {
                footsteps.Enqueue(Position);
                previousStep = Position;
            }
            Transform follower = child.transform;
            float distance = Vector3.Distance(follower.position, Position);
            bool walking = footsteps.Count > 4;
            child.SetWalking(walking);
            if (!walking) { Face(follower, Position); return; }
            float travel = Mathf.Clamp(distance * 3, 5, 12) * Time.deltaTime;
            while (travel > 0 && footsteps.Count > 4)
            {
                var next = footsteps.Peek();
                Face(follower, next);
                float segment = Vector3.Distance(next, follower.position);
                follower.position = Vector3.MoveTowards(follower.position, next, travel);
                if (travel < segment) { break; }
                travel -= segment;
                footsteps.Dequeue();
            }
        }

        // The articulated mascots face local -Z.
        private static void Face(Transform actor, Vector3 point)
        {
            Vector3 back = Vector3.ProjectOnPlane(actor.position - point, Vector3.up);
            if (back.sqrMagnitude > .001f) { actor.rotation = Quaternion.LookRotation(back); }
        }

        private static readonly Vector3[][] Trails = {
            new[] { new Vector3(27, 0, -60), new Vector3(17, 0, -54), new Vector3(4, 0, -51.6f),
                new Vector3(0, 0, -44), new Vector3(0, 0, -25), new Vector3(-6, 0, -31), new Vector3(-16, 0, -28.8f) },
            new[] { new Vector3(-20, 0, -34), new Vector3(-21, 0, -44), new Vector3(-31, 0, -45),
                new Vector3(-31, 0, -54), new Vector3(-40, 0, -56), new Vector3(-41, 0, -60) },
            new[] { new Vector3(-31, 0, -60), new Vector3(-20, 0, -54), new Vector3(-12, 0, -54), new Vector3(-8, 0, -54),
                new Vector3(-5, 0, -60), new Vector3(12, 0, -60), new Vector3(18, 0, -56) },
            new[] { new Vector3(18, 0, -42), new Vector3(16, 0, -32), new Vector3(6, 0, -30),
                new Vector3(0, 0, -25), new Vector3(0, 0, -12), new Vector3(-14, 0, -1) },
            new[] { new Vector3(0, 0, -4), new Vector3(0, 0, -44), new Vector3(4, 0, -51.6f),
                new Vector3(17, 0, -54), new Vector3(27, 0, -60), new Vector3(41, 0, -60) }
        };
        private static Vector3 Stop(int trail) => Trails[trail][^1];
        private float FleeSpeed => 11 + 2 * save.trail;
        private int waypoint;
        private MascotRig mammoth;
        private readonly List<(Renderer mesh, int slot, Color color)> calfMaterials = new();
        private MaterialPropertyBlock stone;
        private AudioSource calfVoice;
        private AudioClip footfall, trumpet;
        private float waking, nextStep;
        private const float SearchDelay = 20f;
        private float trailDistance, viewing, searchTime;
        private readonly List<GameObject> prints = new List<GameObject>();
        private bool running;
        private const int TrackLimit = 128;
        private int printIndex;
        private Mesh trackMesh;
        private readonly RaycastHit[] groundHits = new RaycastHit[12];

        private Vector3 Ground(Vector3 pos, float maxHeight = 2f)
        {
            int count = Physics.RaycastNonAlloc(new Vector3(pos.x, 2, pos.z), Vector3.down, groundHits, 5,
                ~(1 << 2), QueryTriggerInteraction.Ignore);
            float top = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (hit.collider is CharacterController || hit.normal.y < .6f || hit.point.y > maxHeight || hit.point.y <= top) { continue; }
                top = hit.point.y;
                pos.y = top;
            }
            return pos;
        }

        private void StoneColor(Renderer mesh, int slot, Color color, float life)
        {
            if (life >= 1) { mesh.SetPropertyBlock(null, slot); return; }
            float grey = Mathf.Lerp(.34f, .78f, color.grayscale);
            stone.SetColor("_BaseColor", Color.Lerp(new Color(grey, grey, grey), color, life));
            mesh.SetPropertyBlock(stone, slot);
        }

        private void StartChase()
        {
            orbit.pitch = 21;
            orbit.distance = ThirdPersonCamera.WalkingDistance;
            orbit.Place();
            OpenShop(new Vector3(52f, .04f, -51.2f));
            stone = new MaterialPropertyBlock();
            var herd = FindObjectsByType<MascotRig>();
            foreach (var actor in herd)
            {
                if (actor.actorId != "mammoth") { continue; }
                actor.enabled = false;
                actor.SetWalking(false);
                if (!mammoth || actor.transform.localScale.x < mammoth.transform.localScale.x) { mammoth = actor; }
            }
            foreach (var actor in herd)
            {
                if (actor.actorId != "mammoth" || (actor == mammoth && save.step > 0)) { continue; }
                foreach (var mesh in actor.GetComponentsInChildren<MeshRenderer>())
                {
                    var materials = mesh.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        if (!materials[i] || !materials[i].HasProperty("_BaseColor")) { continue; }
                        Color color = materials[i].GetColor("_BaseColor");
                        StoneColor(mesh, i, color, 0);
                        if (actor == mammoth) { calfMaterials.Add((mesh, i, color)); }
                    }
                }
            }
            calfVoice = mammoth.gameObject.AddComponent<AudioSource>();
            calfVoice.playOnAwake = false;
            calfVoice.spatialBlend = 1;
            calfVoice.dopplerLevel = 0;
            calfVoice.rolloffMode = AudioRolloffMode.Linear;
            calfVoice.minDistance = 8;
            calfVoice.maxDistance = 41;
            footfall = RewardAudio.Load("calf-step");
            trumpet = RewardAudio.Load("calf-startle");
            mammoth.GetComponent<Collider>().enabled = false;
            mammoth.transform.position = Ground(Stop(save.trail));
            if (save.step == 0) { return; }
            mammoth.enabled = true;
            searchTime = save.chaseSeconds;
            var route = Trails[save.trail];
            waypoint = save.hasTrailPosition ? Mathf.Clamp(save.nextTurn, 0, route.Length - 1) : route.Length - 1;
            var from = Stop((save.trail + Trails.Length - 1) % Trails.Length);
            for (int i = 0; i < waypoint; i++)
            {
                LeaveTracks(from, route[i]);
                from = route[i];
            }
            Vector3 point = save.hasTrailPosition ? save.calfPosition : Stop(save.trail);
            LeaveTracks(from, point);
            mammoth.transform.position = Ground(point);
            if (save.meat || save.reward || point == Stop(save.trail)) { return; }
            if (point == route[waypoint]) { waypoint++; }
            mammoth.strideSpeed = 3.2f + save.trail * .3f;
            running = true;
            mammoth.SetWalking(true);
            Face(mammoth.transform, Trails[save.trail][waypoint]);
        }

        // Keep the stride length independent of frame rate, including at turns and on reload.
        private void LeaveTracks(Vector3 from, Vector3 to)
        {
            Vector3 direction = (to - from).normalized;
            float length = Vector3.Distance(from, to);
            while (trailDistance < length)
            {
                Print(from + direction * trailDistance, direction);
                trailDistance += .8f;
            }
            trailDistance -= length;
        }

        private static Mesh PawPrint()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Pad(float x, float z, float width, float depth)
            {
                int center = vertices.Count;
                vertices.Add(new Vector3(x, 0, z));
                for (int i = 0; i < 16; i++)
                {
                    float t = i * Mathf.PI / 8;
                    vertices.Add(new Vector3(x + width * Mathf.Sin(t), 0, z + depth * Mathf.Cos(t)));
                    triangles.Add(center);
                    triangles.Add(center + 1 + i);
                    triangles.Add(center + 1 + (i + 1) % 16);
                }
            }
            Pad(0, -.065f, .20f, .19f);
            foreach (int side in Sides)
            {
                Pad(.061f * side, .205f, .056f, .073f);
                Pad(.173f * side, .141f, .049f, .065f);
            }
            var mesh = new Mesh { name = "Mammoth sole and toes" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private void Print(Vector3 point, Vector3 direction)
        {
            int index = printIndex++ % TrackLimit;
            if (index == prints.Count)
            {
                if (!trackMesh) { trackMesh = PawPrint(); }
                var mark = new GameObject("След мамонтёнка");
                mark.AddComponent<MeshFilter>().sharedMesh = trackMesh;
                var surface = mark.AddComponent<MeshRenderer>();
                surface.sharedMaterial = kit.accent;
                surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", new Color(.39f, .20f, .095f));
                tint.SetColor("_EmissionColor", new Color(.075f, .026f, .006f));
                surface.SetPropertyBlock(tint);
                prints.Add(mark);
            }
            var footprint = prints[index].transform;
            point += Vector3.Cross(Vector3.up, direction) * (index % 2 == 0 ? .24f : -.24f);
            Vector3 p = Ground(point);
            Vector3 forward = Ground(point + direction * .21f) - Ground(point - direction * .21f);
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            Vector3 across = Ground(point + right * .2f) - Ground(point - right * .2f);
            footprint.SetPositionAndRotation(p + Vector3.up * .027f, Quaternion.LookRotation(forward, Vector3.Cross(forward, across)));
        }

        private void NextTrail()
        {
            if (trumpet) { calfVoice.PlayOneShot(trumpet, .51f); }
            nextStep = 0;
            save.trail = (save.trail + 1) % Trails.Length;
            waypoint = 0;
            running = true;
            mammoth.SetWalking(true);
            mammoth.strideSpeed = 3.2f + save.trail * .3f;
        }

        private void RememberChase()
        {
            if (!mammoth || save.step == 0) { return; }
            save.hasTrailPosition = true;
            save.calfPosition = Vector3.ProjectOnPlane(mammoth.transform.position, Vector3.up);
            save.nextTurn = waypoint;
            save.chaseSeconds = searchTime;
        }

        private void Chase(bool pressed)
        {
            var animal = mammoth.transform;
            if (viewing > 0)
            {
                child.SetWalking(false);
                Face(child.transform, animal.position);
                viewing -= Time.deltaTime;
                if (viewing <= 0) { Win(); }
                return;
            }
            Follow();
            if (save.step == 0)
            {
                target = animal;
                hint = "Алиса хочет рассмотреть маленького мамонта. Подойдите к нему.";
                if (waking == 0)
                {
                    if (Vector3.Distance(Position, animal.position) > 4f) { return; }
                    PlayEffect("calf-wake");
                }
                target = null;
                hint = "Мамонтёнок ожил!";
                waking = Mathf.Min(1, waking + Time.deltaTime / .95f);
                float life = Mathf.SmoothStep(0, 1, waking);
                foreach (var part in calfMaterials) { StoneColor(part.mesh, part.slot, part.color, life); }
                mammoth.enabled = waking > .3f;
                mammoth.gesture = Mathf.Sin(life * Mathf.PI);
                if (waking < 1) { return; }
                mammoth.gesture = 0;
                calfMaterials.Clear();
                save.step = 1;
                NextTrail();
                Checkpoint();
                return;
            }
            if (!running && !save.meat)
            {
                Face(animal, Position);
                if (Vector3.Distance(Position, animal.position) <= 3.6f)
                {
                    NextTrail();
                    Checkpoint();
                }
            }
            if (running && footfall)
            {
                nextStep -= Time.deltaTime;
                if (nextStep <= 0)
                {
                    calfVoice.PlayOneShot(footfall, .48f);
                    nextStep += 1 / mammoth.strideSpeed;
                }
            }
            float distance = FleeSpeed * Time.deltaTime;
            while (running && distance > 0)
            {
                Vector3 next = Trails[save.trail][waypoint];
                Vector3 previous = animal.position;
                previous.y = 0;
                Vector3 point = Vector3.MoveTowards(previous, next, distance);
                var rotation = Quaternion.LookRotation(previous - next);
                animal.rotation = Quaternion.RotateTowards(animal.rotation, rotation, 540 * Time.deltaTime);
                animal.position = Ground(point);
                LeaveTracks(previous, point);
                distance -= Vector3.Distance(point, previous);
                if (point != next) { break; }
                if (++waypoint == Trails[save.trail].Length)
                {
                    waypoint--;
                    running = false;
                    mammoth.SetWalking(false);
                    Checkpoint();
                }
            }

            searchTime = Mathf.Min(searchTime + Time.deltaTime, SearchDelay);
            bool stocked = save.meat && save.candy;
            bool searching = searchTime < SearchDelay;
            target = searching || (shop.Inside && !stocked) ? null : stocked ? animal : door.transform;
            hint = searching ? null : stocked ? "Отнесите мясо мамонтёнку, а конфеты Алисе."
                : save.meat ? "Мамонтёнок остановился. Купите конфеты для Алисы."
                : "Мамонтёнок снова убежит, если подойти. Купите в лавке мясо и конфеты.";
            if (waking > 0 && searchTime < 1.65f) { hint = "Мамонтёнок ожил!"; }
            if (!stocked)
            {
                if (!shop.Inside) { return; }
                prompt = save.meat ? "Купить конфеты" : "Купить мясо";
                if (!pressed) { return; }
                if (!save.meat)
                {
                    save.meat = true;
                    running = false;
                    mammoth.SetWalking(false);
                }
                else { save.candy = true; }
                Checkpoint();
                return;
            }
            if (Vector3.Distance(Position, animal.position) > 4f) { return; }
            Face(animal, Position);
            prompt = "Угостить обоих";
            if (!pressed) { return; }
            var near = animal.position - animal.forward * 1.6f + animal.right * .85f;
            footsteps.Clear();
            child.transform.position = Ground(near);
            child.SetWalking(false);
            prompt = null;
            hint = "Алиса рассматривает мамонтёнка. Теперь он остаётся рядом!";
            target = null;
            viewing = 3f;
        }

        private static readonly Vector3 Tree = new Vector3(0, 0, -8);
        private Transform marker;
        private int markedStep = -1;
        private MascotRig[] dancers;
        private float[] danceGround;
        private Vector3 danceStart, outward, cameraStart;
        private Quaternion cameraRotation, playerRotation;
        private const float StepBackTime = 1.15f;

        private static Vector3 GiftSpot(int index)
        {
            return Tree + Quaternion.Euler(0, 36 - 24 * index, 0) * Vector3.back * 6.8f;
        }

        private void StartFinale()
        {
            for (int i = 0; i < save.step; i++) { PutGift(i); }
            marker = Decoration(PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.25f,.024f,1.25f)).transform;
            if (save.step == 4) { Dance(); }
        }

        private void PutGift(int index)
        {
            var pos = Ground(GiftSpot(index));
            var item = Prize(index, pos + Vector3.up * (index == 1 ? .35f : .08f));
            item.transform.localScale = Vector3.one * new[] { 7f, .32f, .24f, 1.7f }[index];
            item.transform.rotation = Quaternion.Euler(0, 28f, index == 3 ? 12 : 0);
        }

        private void Dance()
        {
            FindAnyObjectByType<SceneAmbience>()?.StartRoundDance();
            SetControls(false);
            target = null;
            marker.gameObject.SetActive(false);
            danceStart = Position;
            // Use the last gift's radius even if the player placed it from the side next to Santa.
            outward = (GiftSpot(3) - Tree).normalized;
            playerRotation = player.transform.rotation;
            cameraStart = view.transform.position;
            cameraRotation = view.transform.rotation;
            dancers = new MascotRig[AdventureSave.Names.Length];
            danceGround = new float[dancers.Length];
            for (int i = 0; i < dancers.Length; i++)
            {
                dancers[i] = Child(i, Tree);
                dancers[i].enabled = false;
                dancers[i].gameObject.SetActive(false);
            }
            clock = 0;
        }

        private void Finale(bool pressed)
        {
            if (dancers != null)
            {
                float retreat = Mathf.SmoothStep(0, 1, clock / StepBackTime);
                if (clock < StepBackTime + Time.deltaTime)
                {
                    Vector3 p = Vector3.Lerp(danceStart, Tree + outward * 10.65f, retreat);
                    player.Teleport(Ground(p) + Vector3.up * .025f,
                        Quaternion.Slerp(playerRotation, Quaternion.LookRotation(-outward), Mathf.Min(1, retreat * 3)));
                }
                float wide = Mathf.SmoothStep(0, 1, clock / 2.4f);
                float sweep = Mathf.Max(0, clock - 2.4f);
                Vector3 camera = Tree + Quaternion.Euler(0, 17 * Mathf.Sin(sweep * .23f), 0) * outward * 20f + Vector3.up * 8;
                view.transform.SetPositionAndRotation(Vector3.Lerp(cameraStart, camera, wide),
                    Quaternion.Slerp(cameraRotation, Quaternion.LookRotation(Tree + Vector3.up * 3.6f - camera), wide));
                float time = clock - StepBackTime;
                if (time < 0) { return; }
                float beat = time * Mathf.PI * 2;
                for (int i = 0; i < dancers.Length; i++)
                {
                    var dancer = dancers[i];
                    if (!dancer.gameObject.activeSelf) { dancer.gameObject.SetActive(true); }
                    float phase = beat + .14f * i;
                    float angle = i * 72 + 12 * time - .48f * Mathf.Sin(2 * beat);
                    var radial = Quaternion.Euler(0, angle, 0) * Vector3.back;
                    float hop = Mathf.Max(0, -Mathf.Cos(phase * 2));
                    var point = Tree + radial * (8.18f + .23f * Mathf.Sin(beat * .5f));
                    // Granite paving and kerbs rise to .26 m. Ignore elevated scenery.
                    float surface = Ground(point, .32f).y;
                    if (time > Time.deltaTime)
                    {
                        surface = Mathf.MoveTowards(danceGround[i], surface, Time.deltaTime * .85f);
                    }
                    danceGround[i] = surface;
                    point.y = surface + .09f * hop;
                    dancer.transform.position = point;
                    Face(dancer.transform, Tree);
                    dancer.RoundDance(phase);
                }
                if (time > 1f && pressed)
                {
                    loading = true;
                    FindAnyObjectByType<InGameMenu>().Load("MainMenu");
                }
                return;
            }
            target = marker;
            if (markedStep != save.step)
            {
                markedStep = save.step;
                Vector3 center = GiftSpot(markedStep);
                // The raised kerb can run under the middle of the disc as well as its edge.
                float top = Ground(center).y;
                for (int x = -6; x <= 6; x++)
                {
                    for (int z = -6; z <= 6; z++)
                    {
                        if (x*x + z*z > 42) { continue; }
                        top = Mathf.Max(top, Ground(center + new Vector3(.105f*x, 0, .105f*z)).y);
                    }
                }
                marker.position = center + Vector3.up * (top + .052f);
            }
            hint = "Положите четыре подарка под главную ёлку.";
            if (Vector3.Distance(Position, marker.position) > 2.35f) { return; }
            prompt = "Положить подарок";
            if (!pressed) { return; }
            PutGift(save.step++);
            Checkpoint();
            if (save.step == 4) { Dance(); }
        }

        private void FinaleUI()
        {
            float h = Screen.height;
            var rect = new Rect((Screen.width - .79f*h)*.5f, .025f*h, .79f*h, .11f*h);
            ParkUI.Panel(rect);
            GUI.Label(rect, "Желание исполнено! С Новым годом!", ParkUI.Title);
            if (clock > StepBackTime + 1f) { ActionButton("В главное меню"); }
        }
    }
}
