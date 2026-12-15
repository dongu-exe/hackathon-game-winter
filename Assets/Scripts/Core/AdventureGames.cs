using UnityEngine;

namespace GameHackathon.Core
{
    public sealed partial class Adventure
    {
        private static readonly Vector3 Spot = new Vector3(41.5f, .18f, 0);
        private Transform ball;
        private float aim, keeper, kickTime;
        private bool kicking, blocked, wide;
        private string verdict;
        private Transform[] keeperJoints;
        private Quaternion[] keeperRest;
        private float AimSpeed => Mathf.Lerp(2.75f, 3.55f, Mathf.Clamp01(save.step / 4f));
        private float KeeperSpeed => Mathf.Lerp(3.1f, 3.8f, Mathf.Clamp01(save.step / 4f));

        private void KeeperPose(float dive, float direction)
        {
            if (keeperJoints == null)
            {
                keeperJoints = new[] { player.leftArm, player.rightArm, player.leftLeg, player.rightLeg,
                    player.leftArm.Find("ForearmL"), player.rightArm.Find("ForearmR"),
                    player.leftLeg.Find("ShinL"), player.rightLeg.Find("ShinR") };
                keeperRest = new Quaternion[keeperJoints.Length];
                for (int i = 0; i < keeperJoints.Length; i++)
                { if (keeperJoints[i] != null) { keeperRest[i] = keeperJoints[i].localRotation; } }
            }
            float step = Mathf.Sin(clock * KeeperSpeed * 2), guard = 1 - dive;
            Vector3[] angles = {
                new Vector3(-35 * guard - 80 * dive, 0, -38 - 42 * dive),
                new Vector3(-35 * guard - 80 * dive, 0, 38 + 42 * dive),
                new Vector3(14 * guard + step * 14 * guard, 0, -direction * dive * 24),
                new Vector3(14 * guard - step * 14 * guard, 0, direction * dive * 35),
                new Vector3(-58 * guard - 18 * dive, 0, 0), new Vector3(-58 * guard - 18 * dive, 0, 0),
                new Vector3(-22 * guard - Mathf.Max(0, step) * 20 * guard, 0, 0),
                new Vector3(-22 * guard - Mathf.Max(0, -step) * 20 * guard, 0, 0)
            };
            for (int i = 0; i < keeperJoints.Length; i++)
            { if (keeperJoints[i] != null) { keeperJoints[i].localRotation = keeperRest[i] * Quaternion.Euler(angles[i]); } }
        }

        private void CameraAt(Vector3 from, Vector3 to, float fov)
        {
            view.transform.position = from;
            view.transform.LookAt(to);
            view.fieldOfView = fov;
        }

        private void StartArena()
        {
            player.GetComponent<CharacterController>().enabled = false;
            ball = Prize(1, Spot).transform;
            ball.localScale = Vector3.one * .11f;
            child.enabled = false;
            child.transform.SetPositionAndRotation(new Vector3(41.08f,.075f,-.22f), Quaternion.Euler(0,-90,0));
            CameraAt(new Vector3(35.2f, 2.15f, 1.25f), new Vector3(50, .4f, 0), 34);
            Ready();
        }

        private void Ready()
        {
            kicking = false;
            verdict = null;
            ball.position = Spot;
            child.legs[1].localRotation = Quaternion.identity;
            player.transform.SetPositionAndRotation(new Vector3(52, .08f, 0), Quaternion.Euler(0,-90,0));
            KeeperPose(0, 0);
            hint = null;
        }

        private void Penalties(bool pressed)
        {
            if (!kicking)
            {
                if (save.step == 5)
                {
                    if (save.goals >= 3) { Win(); return; }
                    hint = "Серия закончилась. Для победы нужно 3 гола.";
                    prompt = "Ещё пять ударов";
                    if (pressed)
                    {
                        save.step = save.goals = 0;
                        Checkpoint();
                        Ready();
                    }
                    return;
                }
                prompt = "Ударить";
                if (!pressed)
                {
                    aim = 4.06f * Mathf.Sin(clock * AimSpeed);
                    keeper = 1.9f * Mathf.Sin(clock * KeeperSpeed + 1) + .28f * Mathf.Sin(clock * 5.2f);
                    player.transform.position = new Vector3(52, .08f + .035f * Mathf.Abs(Mathf.Sin(clock * 7)), keeper);
                    player.transform.rotation = Quaternion.Euler(0, -90 + Mathf.Clamp(aim - keeper, -2, 2) * 4, Mathf.Sin(clock * KeeperSpeed) * 5);
                    KeeperPose(0, 0);
                    return;
                }
                kicking = true;
                kickTime = 0;
                hint = null;
                wide = Mathf.Abs(aim) > 3.49f;
                blocked = !wide && Mathf.Abs(aim - keeper) <= 1.65f;
            }
            kickTime += Time.deltaTime;
            float flight = Mathf.Clamp01((kickTime - .12f)/.44f);
            float leg = Mathf.Sin(Mathf.Clamp01(kickTime/.36f)*Mathf.PI);
            child.legs[1].localRotation = Quaternion.Euler(leg*65, 0, 0);
            var destination = new Vector3(blocked ? 51.94f : 52.65f, 1.05f, aim);
            ball.position = Vector3.Lerp(Spot, destination, flight) + Vector3.up*(1.9f*flight*(1-flight));
            ball.Rotate(Vector3.forward, -900*Time.deltaTime, Space.World);
            float reach = Mathf.Clamp(aim - keeper, -1.35f, 1.35f);
            float dive = Mathf.SmoothStep(0, 1, Mathf.Clamp01((kickTime - .06f) / .42f));
            float recovery = Mathf.SmoothStep(0, 1, Mathf.Clamp01((kickTime - .88f) / .67f));
            float stretch = dive * (1 - recovery), direction = Mathf.Sign(reach);
            player.transform.position = new Vector3(52 - .18f * stretch,
                .08f + .38f * Mathf.Sin(dive * Mathf.PI) * (1 - recovery), keeper + reach * dive);
            player.transform.rotation = Quaternion.Euler(0, -90, -direction * stretch * 62);
            KeeperPose(stretch, direction);
            if (flight < 1) { return; }
            if (verdict == null)
            {
                verdict = wide ? "Мимо!" : blocked ? "Ассистент отбил!" : "Гол!";
                save.step++;
                if (!blocked && !wide) { save.goals++; }
                Checkpoint();
            }
            float t = Mathf.Clamp01((kickTime-.56f)/.7f);
            ball.position += new Vector3(blocked ? -4 : 1.55f, -.88f * t, .22f * aim) * t;
            if (kickTime < 1.6f) { return; }
            Ready();
        }

        private void PenaltyUI(float top)
        {
            float h = Screen.height;
            var rect = new Rect(Screen.width*.5f-.29f*h, top, .58f*h, .105f*h);
            ParkUI.Panel(rect);
            GUI.Label(rect, verdict ?? $"Удары   {save.step} / 5       Голы   {save.goals}", ParkUI.Title);
            if (kicking || save.step == 5) { return; }
            var rules = new Rect(Screen.safeArea.xMax - .43f*h, top, .40f*h, .136f*h);
            ParkUI.Panel(rules);
            GUI.Label(rules, "Миша бьёт пенальти.\nЗабейте 3 гола из 5.", ParkUI.Body);
            var spot = view.WorldToScreenPoint(new Vector3(52.5f, 1.05f, aim));
            var center = new Vector2(spot.x, Screen.height - spot.y);
            float r = h*.023f;
            ParkUI.Fill(new Rect(center.x-r, center.y-r, r*2, r*2), ParkUI.Gold, r);
            ParkUI.Fill(new Rect(center.x-r*.45f, center.y-r*.45f, r*.9f, r*.9f), ParkUI.PanelColor, r);
        }

        private const float CircusDuration = 20f;
        private float Pass => Mathf.Lerp(1.8f, .65f, Mathf.Clamp01(elapsed / CircusDuration));
        private float ZoneRadius => Mathf.Lerp(.15f, .045f, Mathf.Clamp01(elapsed / CircusDuration));
        private readonly Transform[] clubs = new Transform[3];
        private readonly Vector3[] missedAt = new Vector3[3];
        private bool juggling, caught;
        private float elapsed, dropTime, catchTime, cursorPhase, targetPhase, zone = .55f;
        private int pass;
        private float Cursor => Mathf.PingPong(cursorPhase, 1);
        private float Zone => zone;

        private void StartCircus()
        {
            player.Teleport(new Vector3(3.7f, .22f, 2.7f), Quaternion.Euler(0,225,0));
            var show = FindAnyObjectByType<CircusShow>();
            show.Refresh(0);
            CameraAt(new Vector3(0, 1.6f, -4.4f), new Vector3(0, 1.41f, 0), 46);
            child.transform.SetPositionAndRotation(new Vector3(0,.22f,0), Quaternion.identity);
            child.enabled = false;
            foreach (var actor in show.interior.GetComponentsInChildren<MascotRig>())
            {
                if (actor.actorId == "trainer")
                {
                    actor.transform.SetPositionAndRotation(new Vector3(-1.65f,.22f,.9f), Quaternion.Euler(0,-22,0));
                    var nose = Decoration(PrimitiveType.Sphere, new Vector3(0,.15f,-.25f), Vector3.one*.14f, actor.head);
                    var red = new MaterialPropertyBlock();
                    red.SetColor("_BaseColor", Color.red);
                    red.SetColor("_EmissionColor", new Color(.38f,0,0));
                    nose.GetComponent<Renderer>().SetPropertyBlock(red);
                }
                else if (actor.actorId == "dog")
                {
                    actor.transform.position = new Vector3(Mathf.Sign(actor.transform.position.x)*2.7f,.22f,1.8f);
                }
            }
            for (int i = 0; i < clubs.Length; i++)
            {
                var item = Prize(3, Vector3.zero).transform;
                clubs[i] = new GameObject("Кегля " + (i + 1)).transform;
                item.SetParent(clubs[i], false);
                item.localPosition = Vector3.down*.235f;
                clubs[i].position = new Vector3((i-1)*.29f,.47f,-.47f);
            }
            hint = "Клоун предлагает Дане жонглировать. Ловите по разу на каждом проходе шкалы. Цель — 20 секунд. Зона сужается, указатель ускоряется.";
        }

        private void Miss()
        {
            juggling = false;
            dropTime = 1.3f;
            for (int i = 0; i < clubs.Length; i++) { missedAt[i] = clubs[i].position; }
            hint = "Кегли упали! Попробуйте ещё раз.";
            elapsed = 0;
        }

        private void Juggle(bool pressed)
        {
            if (dropTime > 0)
            {
                dropTime -= Time.deltaTime;
                float t = Mathf.Clamp01((1.3f-dropTime)/.72f);
                for (int i = 0; i < clubs.Length; i++)
                {
                    Vector3 floor = new Vector3((i-1)*.57f,.285f,-.61f);
                    clubs[i].position = Vector3.Lerp(missedAt[i], floor, t*t);
                    clubs[i].rotation = Quaternion.Euler(0,i*31,90*t);
                }
                return;
            }
            if (!juggling)
            {
                prompt = "Начать";
                if (!pressed) { return; }
                juggling = true;
                hint = null;
                pass = 0;
                elapsed = cursorPhase = 0;
                zone = .55f; targetPhase = zone;
                caught = false;
                pressed = false;
                catchTime = -1;
            }
            if (pressed)
            {
                if (Mathf.Abs(Cursor - Zone) > ZoneRadius) { Miss(); return; }
                caught = true; catchTime = elapsed; pass++;
                float previous = zone;
                zone = .175f + Mathf.Repeat(pass * .618034f, 1) * .65f;
                if (Mathf.Abs(zone - previous) < .22f) { zone = previous < .5f ? .8f : .2f; }
                int leg = Mathf.FloorToInt(cursorPhase);
                targetPhase = leg + (leg % 2 == 0 ? zone : 1-zone);
                if (targetPhase <= cursorPhase + .16f)
                {
                    leg++;
                    targetPhase = leg + (leg % 2 == 0 ? zone : 1-zone);
                }
            }
            cursorPhase += Time.deltaTime / Pass;
            elapsed += Time.deltaTime;
            if (cursorPhase > targetPhase + ZoneRadius) { Miss(); return; }
            if (elapsed >= CircusDuration) { Win(); return; }
            if (elapsed-catchTime > .18f) { caught = false; }
            prompt = "Поймать";
            float beat = Mathf.Repeat(cursorPhase, 1);
            float lift = Mathf.Max(0, 1 - (elapsed-catchTime)*4);
            for (int i = 0; i < clubs.Length; i++)
            {
                float t = pass + beat + (i+.5f)/3;
                float arc = Mathf.Repeat(t, 1);
                float side = (Mathf.FloorToInt(t)+i)%2 == 0 ? 1 : -1;
                clubs[i].position = new Vector3(side*Mathf.Lerp(-.39f,.39f,arc),
                    1.29f + 5.4f*arc*(1-arc) + lift*.04f, -.36f - i*.075f);
                clubs[i].rotation = Quaternion.Euler(0,0,side * (360*arc - 12));
            }
            for (int i = 0; i < child.arms.Length; i++)
            {
                float swing = Mathf.Sin((pass + beat)*3*Mathf.PI + i*Mathf.PI);
                child.arms[i].localRotation = Quaternion.Euler(81 + swing*14 + lift*17, 0, 0);
            }
        }

        private void CircusUI(float top)
        {
            float h = Screen.height;
            var box = new Rect(Screen.width*.5f-h*.17f, top, h*.34f, .095f*h);
            ParkUI.Panel(box);
            GUI.Label(box, $"{Mathf.FloorToInt(elapsed)} / 20 с", ParkUI.Title);
            float x = Screen.safeArea.xMax - h*.19f, length = h*.55f;
            ParkUI.Panel(new Rect(x - h*.035f, h*.17f, h*.15f, h*.66f));
            ParkUI.Fill(new Rect(x, h*.225f, h*.08f, length), new Color(.22f,.32f,.41f), h*.02f);
            ParkUI.Fill(new Rect(x, h*.225f + (1-Zone-ZoneRadius)*length, h*.08f, ZoneRadius*2*length),
                new Color(.16f,.81f,.51f), h*.012f);
            ParkUI.Fill(new Rect(x-h*.024f, h*.214f+(1-Cursor)*length, h*.128f, h*.022f), ParkUI.Gold);
            if (caught && juggling) { GUI.Label(new Rect(box.x, box.yMax, box.width, h*.06f), "Поймано!", ParkUI.Title); }
        }
    }
}
