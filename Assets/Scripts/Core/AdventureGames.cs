using UnityEngine;

namespace GameHackathon.Core
{
    public sealed partial class Adventure
    {
        private static readonly Vector3 Spot = new Vector3(41.5f, .18f, 0);
        private Transform ball;
        private Vector3 catchPosition;
        private float savedAt;
        private const float BallRadius = .11f, FlightEnd = .56f;
        private const float ShotHeight = 1.16f;
        private float aim, keeper, kickTime, aimTime, guardTime, guardPhase;
        private Vector3 reboundVelocity;
        private AudioSource effects;

        private void PlayEffect(string name)
        {
            var clip = RewardAudio.Load(name);
            if (!clip) { return; }
            if (!effects)
            {
                effects = gameObject.AddComponent<AudioSource>();
                effects.playOnAwake = false;
            }
            effects.PlayOneShot(clip, .49f);
        }

        private bool kicking, blocked, wide;
        private string verdict;
        private MascotGoalkeeper goalkeeper;
        private float AimSpeed => Mathf.Lerp(1.48f, 2.04f, Mathf.Clamp01(save.step / 4f));
        private float KeeperSpeed => Mathf.Lerp(1.72f, 2.28f, Mathf.Clamp01(save.step / 4f));

        private void CameraAt(Vector3 from, Vector3 to, float fov)
        {
            view.transform.position = from;
            view.transform.LookAt(to);
            view.fieldOfView = fov;
        }

        private void StartArena()
        {
            player.Teleport(new Vector3(37.8f, .08f, -2.2f), Quaternion.Euler(0, 90, 0));
            player.GetComponent<CharacterController>().enabled = false;
            goalkeeper = FindAnyObjectByType<MascotGoalkeeper>();
            if (goalkeeper == null)
            {
                var actor = System.Array.Find(FindObjectsByType<MascotRig>(), x => x.actorId == "ugolyok");
                if (actor == null) { actor = Instantiate(kit.goalkeeper); }
                goalkeeper = actor.gameObject.AddComponent<MascotGoalkeeper>();
            }
            goalkeeper.TakeControl();
            FillPortrait(goalkeeper.transform);
            ball = Prize(1, Spot).transform;
            ball.localScale = Vector3.one * BallRadius;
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
            goalkeeper.Guard(keeper, aim, guardTime);
            hint = null;
        }

        private void Penalties(bool pressed)
        {
            child.Pose(clock);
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
                    aimTime += Time.deltaTime * AimSpeed;
                    aim = 4.12f * Mathf.Sin(aimTime);
                    guardTime += Time.deltaTime;
                    guardPhase += Time.deltaTime * KeeperSpeed;
                    keeper = 1.35f * Mathf.Sin(guardPhase) + .28f * Mathf.Sin(guardTime * 3.8f);
                    goalkeeper.Guard(keeper, aim, guardTime);
                    return;
                }
                kicking = true;
                kickTime = 0;
                hint = null;
                // Inside edges of the posts and crossbar, allowing for the full ball.
                wide = Mathf.Abs(aim) > 3.60f - BallRadius;
                blocked = false;
            }
            float nextTime = kickTime + Time.deltaTime;
            while (kickTime < FlightEnd && kickTime < nextTime)
            {
                kickTime = Mathf.Min(Mathf.Min(kickTime + 1f / 120, FlightEnd), nextTime);
                if (blocked) { break; }
                goalkeeper.RememberPose();
                goalkeeper.Dive(keeper, aim, kickTime, ShotHeight);
                if (kickTime <= .12f) { continue; }
                float t = Mathf.Clamp01((kickTime - .12f) / (FlightEnd - .12f));
                Vector3 goal = new Vector3(52.62f, ShotHeight, aim);
                Vector3 next = Vector3.Lerp(Spot, goal, t) + Vector3.up * (1.45f * t * (1 - t));
                if (goalkeeper.TrySave(ball.position, next, BallRadius, out catchPosition))
                {
                    blocked = true;
                    PlayEffect("keeper-save");
                    savedAt = kickTime;
                    // Present the contact pose for one full frame even during a long frame.
                    nextTime = savedAt;
                    Vector3 outgoing = Vector3.Reflect((next - ball.position).normalized, goalkeeper.ContactNormal);
                    reboundVelocity = new Vector3(Mathf.Min(-4.5f, outgoing.x * 7), 2f + outgoing.y * 1.5f, outgoing.z * 5);
                }
                else { ball.position = next; }
            }
            kickTime = nextTime;
            float leg = Mathf.Sin(Mathf.Clamp01(kickTime / .36f) * Mathf.PI);
            child.legs[1].localRotation = Quaternion.Euler(leg * 65, 0, 0);
            if (blocked || kickTime > FlightEnd)
            {
                float poseTime = blocked ? Mathf.Max(savedAt, kickTime - .075f) : kickTime;
                goalkeeper.Dive(keeper, aim, poseTime, ShotHeight);
            }
            ball.Rotate(Vector3.forward, -900 * Time.deltaTime, Space.World);
            if (blocked)
            {
                float bounce = Mathf.Max(0, kickTime - savedAt - .045f);
                Vector3 rebound = catchPosition + reboundVelocity * bounce + Physics.gravity * (.5f * bounce * bounce);
                rebound.y = Mathf.Max(Spot.y, rebound.y);
                ball.position = rebound;
            }
            if (kickTime < FlightEnd) { return; }
            if (verdict == null)
            {
                verdict = blocked ? "Уголёк отбил!" : wide ? "Мимо!" : "Гол!";
                if (!blocked) { PlayEffect(wide ? "shot-wide" : "goal"); }
                save.step++;
                if (!blocked && !wide) { save.goals++; }
                Checkpoint();
            }
            if (!blocked)
            {
                float t = Mathf.Clamp01((kickTime - FlightEnd) / .64f);
                float y = Mathf.Lerp(ShotHeight, Spot.y, t * t);
                ball.position = new Vector3(52.62f + (wide ? 5 : 1.66f) * (2 - t) * t, y, aim);
            }
            if (kickTime >= 1.65f) { Ready(); }
        }

        private void PenaltyUI(float top)
        {
            float h = Screen.height;
            var rect = new Rect(Screen.width*.5f-.29f*h, top, .58f*h, .105f*h);
            ParkUI.Panel(rect);
            GUI.Label(rect, verdict ?? $"Удары   {save.step} / 5       Голы   {save.goals}", ParkUI.Title);
            if (kicking || save.step == 5) { return; }
            var rules = new Rect(Screen.safeArea.xMax - .48f*h, top, .46f*h, .15f*h);
            ParkUI.Panel(rules);
            GUI.Label(rules, "Цельтесь мимо вратаря.\nЗабейте 3 гола из 5.", ParkUI.Body);
            var spot = view.WorldToScreenPoint(new Vector3(52.5f, ShotHeight, aim));
            var center = new Vector2(spot.x, Screen.height - spot.y);
            float r = h*.023f;
            ParkUI.Fill(new Rect(center.x-r, center.y-r, r*2, r*2), (Mathf.Abs(aim) > 3.49f) ? new Color(.9f,.2f,.15f) : new Color(.3f,.9f,.45f), r);
            ParkUI.Fill(new Rect(center.x-r*.45f, center.y-r*.45f, r*.9f, r*.9f), ParkUI.PanelColor, r);
        }

        private const float CircusDuration = 20f;
        private float Pass => Mathf.Lerp(1.8f, 1.05f, Mathf.Clamp01(elapsed / CircusDuration));
        private float ZoneRadius => Mathf.Lerp(.18f, .12f, Mathf.Clamp01(elapsed / CircusDuration));
        private readonly Transform[] clubs = new Transform[3];
        private readonly Transform[] hands = new Transform[2], elbows = new Transform[2];
        private readonly Quaternion[] missedRotation = new Quaternion[3];
        private readonly Vector3[] missedAt = new Vector3[3];
        private bool juggling, caught;
        private float elapsed, dropTime, catchTime, cursorPhase, targetPhase, zone = .55f;
        private int pass;
        private float Cursor => Mathf.PingPong(cursorPhase, 1);
        private float Zone => zone;

        private void StartCircus()
        {
            player.Teleport(new Vector3(6.6f, .22f, -1.4f), Quaternion.Euler(0,225,0));
            var show = FindAnyObjectByType<CircusShow>();
            show.Refresh(0);
            CameraAt(new Vector3(0, 1.6f, -4.85f), new Vector3(0, 1.41f, 0), 46);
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
                else
                {
                    float side = Mathf.Sign(actor.transform.position.x);
                    Vector3 spot = actor.actorId switch
                    {
                        "elephant" => new Vector3(side * 4.3f, .22f, 4.35f),
                        "tiger" => new Vector3(side * 3.52f, .22f, 1.04f),
                        "dog" => new Vector3(side * 1.72f, .22f, -.65f),
                        _ => actor.transform.position
                    };
                    actor.transform.SetPositionAndRotation(spot, Quaternion.Euler(0, side * 19, 0));
                }
            }
            for (int i = 0; i < 2; i++)
            {
                string side = child.arms[i].localPosition.x < 0 ? "L" : "R";
                elbows[i] = child.arms[i].Find("Forearm" + side);
                hands[i] = elbows[i].Find("Hand" + side);
            }
            for (int i = 0; i < clubs.Length; i++)
            {
                var item = Prize(3, Vector3.zero).transform;
                clubs[i] = new GameObject("Кегля " + (i + 1)).transform;
                item.SetParent(clubs[i], false);
                item.localPosition = Vector3.down*.235f;
                clubs[i].position = new Vector3((i-1)*.29f,.47f,-.47f);
            }
            hint = "Клоун предлагает Дане жонглировать. Нажимайте в зелёной зоне 20 секунд.";
        }

        private void Miss()
        {
            juggling = false;
            dropTime = 1.3f;
            for (int i = 0; i < clubs.Length; i++)
            {
                missedAt[i] = clubs[i].position;
                missedRotation[i] = clubs[i].rotation;
            }
            hint = "Кегли упали! Попробуйте ещё раз.";
            elapsed = 0;
        }

        private void Juggle(bool pressed)
        {
            child.Pose(clock);
            if (dropTime > 0)
            {
                const float floorTime = 1.3f - .72f;
                if (dropTime > floorTime && dropTime - Time.deltaTime <= floorTime) { PlayEffect("club-drop"); }
                dropTime -= Time.deltaTime;
                float t = Mathf.Clamp01((1.3f-dropTime)/.72f);
                for (int i = 0; i < clubs.Length; i++)
                {
                    Vector3 floor = new Vector3((i-1)*.57f,.285f,-.61f);
                    clubs[i].position = Vector3.Lerp(missedAt[i], floor, t*t);
                    clubs[i].rotation = Quaternion.Slerp(missedRotation[i], Quaternion.Euler(0, i*31, 90), t);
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
                while (targetPhase <= cursorPhase + .45f / Pass + ZoneRadius)
                {
                    leg++;
                    targetPhase = leg + (leg % 2 == 0 ? zone : 1-zone);
                }
            }
            cursorPhase += Time.deltaTime / Pass;
            elapsed += Time.deltaTime;
            if (elapsed >= CircusDuration) { Win(); return; }
            if (cursorPhase > targetPhase + ZoneRadius) { Miss(); return; }
            if (elapsed-catchTime > .18f) { caught = false; }
            prompt = "Поймать";
            AnimateClubs();
        }

        private void AnimateClubs()
        {
            // Integrate the increasing tempo independently of hits and pointer reversals.
            float cycle = elapsed * (.86f + .006f * elapsed);
            for (int i = 0; i < 2; i++)
            {
                float swing = Mathf.Cos((cycle * 3 + i) * Mathf.PI);
                float side = Mathf.Sign(child.arms[i].localPosition.x);
                child.arms[i].localRotation = Quaternion.Euler(40 + swing * 11, 0, side * (11 - swing * 8));
                elbows[i].localRotation = Quaternion.Euler(54 + swing * 12, 0, 0);
                hands[i].localRotation = Quaternion.Euler(12 + swing * 17, 0, 0);
            }
            child.head.localRotation = Quaternion.Euler(13, 12 * Mathf.Sin(cycle * 3 * Mathf.PI), 0);
            for (int i = 0; i < clubs.Length; i++)
            {
                float phase = cycle + i / 3f;
                float arc = Mathf.Repeat(phase, 1);
                int source = (Mathf.FloorToInt(phase) + i) % 2;
                float side = source == 0 ? 1 : -1;
                Vector3 grip = Vector3.Lerp(hands[source].position, hands[1 - source].position, arc);
                float parabola = 4 * arc * (1 - arc);
                float depth = .135f * Mathf.Sin(arc * Mathf.PI * 2);
                Vector3 center = grip + new Vector3(0, .13f + 1.34f * parabola, -.05f - .19f * parabola + depth);
                clubs[i].SetPositionAndRotation(center, Quaternion.Euler(0, 0, side * 360 * arc));
            }
        }

        private void CircusUI(float top)
        {
            float h = Screen.height;
            var box = new Rect(Screen.width*.5f-h*.17f, top, h*.34f, .095f*h);
            ParkUI.Panel(box);
            GUI.Label(box, $"{Mathf.FloorToInt(elapsed)} / 20 с", ParkUI.Title);
            float x = Screen.safeArea.xMax - h * .12f, length = h * .51f, bottom = h * .727f;
            if (Application.isMobilePlatform)
            {
                Rect touchAction = ParkUI.ActionRect();
                bottom = touchAction.y - h * .09f;
                length = Mathf.Min(length, bottom - top - h * .16f);
            }
            float trackTop = bottom - length;
            float y = bottom - Cursor * length;
            float radius = ZoneRadius * length;
            ParkUI.Panel(new Rect(x - h*.085f, trackTop - h*.073f, h*.17f, length + h*.146f));
            ParkUI.Fill(new Rect(x - h*.035f, bottom-length, h*.07f, length), new Color(.16f,.25f,.31f), h*.02f);
            for (int i = 0; i <= 10; i++)
            {
                float tick = h * (i % 5 == 0 ? .022f : .011f);
                foreach (int side in Sides)
                {
                    float edge = x + side * h * .044f;
                    ParkUI.Fill(new Rect(edge - (side < 0 ? tick : 0), bottom - i * length / 10, tick, h*.003f), Color.gray);
                }
            }
            var window = new Rect(x - h*.039f, bottom - Zone*length - radius, h*.078f, radius*2);
            ParkUI.Fill(window, new Color(.12f,.79f,.54f), h*.012f);
            float bar = h * .014f;
            ParkUI.Fill(new Rect(x-h*.069f, y-bar, h*.138f, bar*2), ParkUI.PanelColor, bar);
            ParkUI.Fill(new Rect(x-h*.065f, y-bar*.68f, h*.13f, bar*1.36f), ParkUI.Gold, bar);
            bool rising = Mathf.Repeat(cursorPhase, 2) < 1;
            var arrow = new Rect(x - h*.014f, rising ? trackTop - h*.065f : bottom + h*.016f, h*.028f, h*.042f);
            var matrix = GUI.matrix;
            if (!rising) { GUIUtility.RotateAroundPivot(180, arrow.center); }
            GUI.DrawTexture(arrow, CompassArrow);
            GUI.matrix = matrix;
            ParkUI.Fill(new Rect(box.x + .02f*h, box.yMax - .012f*h, (box.width - .04f*h) * elapsed / CircusDuration, .005f*h), ParkUI.Gold);
            if (caught && juggling) { GUI.Label(new Rect(box.x, box.yMax, box.width, h*.06f), "Поймано!", ParkUI.Title); }
        }
    }
}
