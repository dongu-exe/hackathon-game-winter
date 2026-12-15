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
        private Collider pavement;
        private ShopInterior shop;
        private ShopDoor door;
        private readonly Queue<Vector3> footsteps = new Queue<Vector3>();
        private Vector3 previousStep;

        private void StartTour()
        {
            guide = player.GetComponent<IExhibitGuide>();
            guide.Opened += Inspect;
            var mesh = GameObject.Find("Мощение/Pathways").GetComponent<MeshFilter>();
            var surface = new GameObject("Path surface query") { layer = 2 };
            surface.transform.SetParent(mesh.transform, false);
            var collider = surface.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh.sharedMesh;
            Physics.IgnoreCollision(collider, player.GetComponent<CharacterController>());
            pavement = collider;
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
            bool paved = pavement.Raycast(new Ray(Position + Vector3.up*3, Vector3.down), out _, 7);
            if (shop.Inside)
            {
                hint = save.step < Route.Length - 1 ? "Сначала покажите Варе три экспоната." : "Варя выбрала брелок со снежинкой.";
                if (save.step == Route.Length - 1)
                {
                    prompt = "Купить брелок";
                    if (pressed) { Win(); }
                }
            }
            else if (!paved && !door.IsNearby) { hint = "Пожалуйста, вернитесь с газона на дорожку."; }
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
            new[] { new Vector3(-16, 0, -28.8f) },
            new[] { new Vector3(-20, 0, -34), new Vector3(-21, 0, -44), new Vector3(-31, 0, -45),
                new Vector3(-31, 0, -54), new Vector3(-40, 0, -56), new Vector3(-41, 0, -60) },
            new[] { new Vector3(-31, 0, -60), new Vector3(-20, 0, -54), new Vector3(-12, 0, -54),
                new Vector3(-5, 0, -60), new Vector3(12, 0, -60), new Vector3(18, 0, -56) },
            new[] { new Vector3(18, 0, -42), new Vector3(16, 0, -32), new Vector3(6, 0, -30),
                new Vector3(0, 0, -25), new Vector3(0, 0, -12), new Vector3(-14, 0, -1) },
            new[] { new Vector3(0, 0, -4), new Vector3(0, 0, -44), new Vector3(4, 0, -53),
                new Vector3(17, 0, -54), new Vector3(27, 0, -60), new Vector3(41, 0, -60) }
        };
        private static Vector3 Stop(int trail) => Trails[trail][^1];
        private float FleeSpeed => 11 + 2 * save.trail;
        private int waypoint;
        private MascotRig mammoth;
        private const float SearchDelay = 20f;
        private float trailDistance, viewing, searchTime;
        private readonly List<GameObject> prints = new List<GameObject>();
        private bool running;
        private int printIndex;

        private static Vector3 Ground(Vector3 pos)
        {
            if (Physics.Raycast(new Vector3(pos.x, 2f, pos.z), Vector3.down, out var hit, 5, ~(1 << 2),
                QueryTriggerInteraction.Ignore)) { pos.y = hit.point.y; }
            return pos;
        }

        private void StartChase()
        {
            orbit.pitch = 21;
            orbit.distance = 6.2f;
            orbit.Place();
            OpenShop(new Vector3(52f, .04f, -51.2f));
            foreach (var actor in FindObjectsByType<MascotRig>())
            {
                if (actor.actorId != "mammoth") { continue; }
                if (!mammoth || actor.transform.localScale.x < mammoth.transform.localScale.x) { mammoth = actor; }
            }
            mammoth.GetComponent<Collider>().enabled = false;
            mammoth.transform.position = Ground(Stop(save.trail));
            if (save.trail == 0) { return; }
            Vector3 from = Stop(save.trail - 1);
            foreach (var next in Trails[save.trail])
            {
                LeaveTracks(from, next);
                from = next;
            }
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

        private void Print(Vector3 point, Vector3 direction)
        {
            if (printIndex == prints.Count)
            {
                var mark = Decoration(PrimitiveType.Cylinder, point, new Vector3(.38f, .016f, .55f));
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", new Color(.12f,.28f,.42f));
                tint.SetColor("_EmissionColor", new Color(.04f,.08f,.13f));
                mark.GetComponent<Renderer>().SetPropertyBlock(tint);
                prints.Add(mark);
            }
            var footprint = prints[printIndex++].transform;
            point += Vector3.Cross(Vector3.up, direction) * (printIndex % 2 == 0 ? .24f : -.24f);
            if (Physics.Raycast(point + Vector3.up * 3, Vector3.down, out var hit, 6, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                footprint.position = hit.point + hit.normal * .013f;
                footprint.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, hit.normal), hit.normal);
            }
            else { footprint.SetPositionAndRotation(point, Quaternion.LookRotation(direction)); }
            footprint.gameObject.SetActive(true);
        }

        private void Flee()
        {
            if (save.trail == Trails.Length - 1) { return; }
            save.trail++;
            waypoint = 0;
            save.step = Mathf.Min(2, save.step + 1);
            foreach (var mark in prints) { mark.SetActive(false); }
            printIndex = 0;
            trailDistance = 0;
            running = true;
            searchTime = 0;
            target = null;
            hint = null;
            mammoth.SetWalking(true);
            mammoth.strideSpeed = 3.2f + save.trail * .3f;
            Face(mammoth.transform, Trails[save.trail][0]);
            Checkpoint();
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
                running = ++waypoint < Trails[save.trail].Length;
                mammoth.SetWalking(running);
            }

            bool stocked = save.meat && save.candy;
            searchTime += Time.deltaTime;
            bool searching = !shop.Inside && searchTime < SearchDelay;
            bool needShop = !stocked && (save.step > 1 || save.meat);
            target = searching ? null : needShop ? door.transform : animal;
            if (searching) { hint = null; }
            else if (save.step == 0) { hint = "Алиса хочет рассмотреть маленького мамонта. Подойдите к нему."; }
            else if (stocked) { hint = "Отнесите мясо мамонтёнку, а конфеты Алисе."; }
            else if (save.step == 1 && !shop.Inside && !save.meat)
            {
                hint = "Мамонтёнок ожил и убежал! Идите по его следам на снегу.";
            }
            else
            {
                hint = "Загляните в лавку за угощением.\n" +
                    (save.meat ? "Мясо куплено" : "Мясо для мамонтёнка") + "   •   " +
                    (save.candy ? "Конфеты куплены" : "Конфеты для Алисы");
                if (shop.Inside)
                {
                    prompt = save.meat ? "Купить конфеты" : "Купить мясо";
                    if (pressed)
                    {
                        if (!save.meat) { save.meat = true; }
                        else { save.candy = true; searchTime = 0; }
                        Checkpoint();
                    }
                }
            }
            if (running || Vector3.Distance(Position, animal.position) > 4f) { return; }
            if (!stocked) { Flee(); return; }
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
        private MascotRig[] dancers;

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
            orbit.yaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(Tree - Position, Vector3.up)).eulerAngles.y;
            orbit.distance = 14f;
            orbit.pitch = 27;
            orbit.Place();
            dancers = new MascotRig[5];
            for (int i = 0; i < dancers.Length; i++)
            {
                dancers[i] = Child(i, Tree);
                dancers[i].SetWalking(true);
            }
            clock = 0;
        }

        private void Finale(bool pressed)
        {
            if (dancers != null)
            {
                for (int i = 0; i < dancers.Length; i++)
                {
                    var rotation = Quaternion.Euler(0, i*72 + clock*23, 0);
                    var person = dancers[i].transform;
                    var point = Tree + rotation * Vector3.back * 7.45f;
                    person.position = Ground(point) + Vector3.up * (.08f * Mathf.Abs(Mathf.Sin(clock*5)));
                    Face(person, Tree);
                    foreach (var arm in dancers[i].arms)
                    {
                        arm.localRotation = Quaternion.Euler(0, 0, Mathf.Sign(arm.localPosition.x) * 58);
                    }
                }
                if (clock > 1f && pressed)
                {
                    loading = true;
                    FindAnyObjectByType<InGameMenu>().Load("MainMenu");
                }
                return;
            }
            target = marker;
            marker.position = Ground(GiftSpot(save.step)) + Vector3.up * .04f;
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
            if (clock > 1f) { ActionButton("В главное меню"); }
        }
    }
}
