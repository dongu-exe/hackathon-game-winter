using System;
using System.Collections.Generic;
using System.Reflection;
using GameHackathon.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GameHackathon.Editor
{
    // Run with -batchmode -executeMethod GameHackathon.Editor.AdventureReview.Run (without -quit).
    public static class AdventureReview
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private static T Field<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, Private).GetValue(instance);

        private static T Property<T>(object instance, string name) =>
            (T)instance.GetType().GetProperty(name, Private).GetValue(instance);

        private static void Press(Adventure game) => typeof(Adventure).GetField("tapped", Private).SetValue(game, true);

        private static void Check(bool valid, string message)
        {
            if (!valid) { throw new InvalidOperationException(message); }
            Debug.Log("ADVENTURE_CHECK " + message);
        }

        private static void CheckFurniture(int chapter)
        {
            var all = Object.FindObjectsByType<Transform>();
            var benches = Array.FindAll(all, t => t.name == (chapter == 0 ? "Bench" : "park_bench"));
            var lamps = Array.FindAll(all, t => t.name == (chapter == 0 ? "Light" : "park_lamp"));
            Check(benches.Length == new[] { 29, 56, 30, 10, 10 }[chapter] &&
                  lamps.Length == new[] { 39, 76, 58, 16, 22 }[chapter], "Furniture in " + AdventureSave.Scenes[chapter]);
            foreach (var t in benches)
            {
                if (chapter == 2 && Mathf.Abs(t.position.x) < 10)
                {
                    Check(Mathf.Abs(t.right.z) > .99f && Mathf.Abs(t.position.x) > 4.5f, "Bench parallel to avenue");
                }
                for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    CheckClearance(t, t.TransformPoint(.73f * x, 0, .263f * z));
                }
            }
            foreach (var lamp in lamps) { CheckClearance(lamp, lamp.position); }
        }

        private static void CheckClearance(Transform item, Vector3 foot)
        {
            foreach (var hit in Physics.RaycastAll(foot + Vector3.up * 1.6f, Vector3.down, 2, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(item) || hit.point.y <= foot.y + .08f) { continue; }
                throw new Exception($"{item.name} at {foot} obstructed by {hit.transform.name} at {hit.point}");
            }
        }

        private static void CheckTouchControls()
        {
            foreach (Rect safe in new[] { new Rect(0, 0, 1280, 720), new Rect(103, 37, 2140, 990),
                         new Rect(87, 30, 2180, 1010), new Rect(0, 0, 1280, 960) })
            {
                Rect pad = TouchLayout.Joystick(safe), action = TouchLayout.Action(safe), pause = TouchLayout.Pause(safe);
                foreach (Rect button in new[] { pad, action, pause })
                {
                    Check(safe.Contains(button.min) && button.xMax <= safe.xMax && button.yMax <= safe.yMax
                        && button.height >= safe.height * .1f, "Reachable touch target at width " + safe.width);
                }
                Check(!pad.Overlaps(action) && !pause.Overlaps(pad) && !pause.Overlaps(action),
                    "Touch targets do not overlap at width " + safe.width);
            }
            float previous = 0f;
            for (int i = 0; i <= 20; i++)
            {
                float reach = i / 20f;
                Vector2 motion = TouchLayout.WalkAndRun(Vector2.up * reach, 4f, 7f, out bool running);
                float travelled = motion.magnitude * (running ? 7f : 4f);
                Check(travelled >= previous - .001f && running == (reach > .8f), "Progressive stick at " + reach);
                if (reach <= .1f) { Check(travelled == 0f, "Joystick dead zone"); }
                previous = travelled;
            }
            Check(Mathf.Approximately(previous, 7f), "Full joystick reaches sprint speed");
        }

        private static IEnumerable<int> Walk()
        {
            CheckTouchControls();
            foreach (string cue in new[] { "keyring", "football", "mammoth", "circus-club" })
            {
                var owner = new GameObject("Reward audio review");
                int index = Array.IndexOf(new[] { "keyring", "football", "mammoth", "circus-club" }, cue);
                var clip = Resources.Load<AudioClip>("RewardSounds/" + cue);
                Check(clip != null && clip.length > .5f, "Reward cue " + cue);
                RewardAudio.Play(owner, index);
                yield return 1;
                var source = owner.GetComponent<AudioSource>();
                Check(source != null && source.isPlaying && source.spatialBlend == 0, "Reward plays " + cue);
                Object.Destroy(owner);
            }
            foreach (string cue in new[] { "calf-wake", "calf-startle", "calf-step", "goal", "keeper-save", "shot-wide", "club-drop" })
            {
                var clip = Resources.Load<AudioClip>("RewardSounds/" + cue);
                Check(clip && clip.length > .2f && clip.channels == 1, "Game sound " + cue);
            }
            foreach (string id in new[] { "boy", "girl", "mother", "father", "grandmother", "ded-moroz", "trainer", "traveller", "ugolyok", "mammoth", "elephant", "dog", "tiger", "park-child", "football-child", "mammoth-child", "circus-child" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Mascots/" + id + ".prefab");
                var actor = Object.Instantiate(prefab, new Vector3(5000, 0, 5000), Quaternion.identity).GetComponent<MascotRig>();
                actor.Pose(0); Quaternion head = actor.head.localRotation; actor.Pose(2.7f);
                Check(Quaternion.Angle(head, actor.head.localRotation) > .3f, "Living head motion " + id);
                actor.walking = true; actor.Pose(.125f); Quaternion leg = actor.legs[0].localRotation; actor.Pose(.375f);
                Check(Quaternion.Angle(leg, actor.legs[0].localRotation) > 1, "Walking motion " + id);
                Object.Destroy(actor.gameObject);
            }
            yield return 1;
            Time.captureDeltaTime = .075f;
            Check(AdventureSave.Read() == null, "No adventure before first game");
            Object.FindAnyObjectByType<MainMenuController>().StartGame();
            var kit = Resources.Load<AdventureKit>("AdventureKit");
            Check(kit && kit.girl && kit.boy && kit.shop && Array.TrueForAll(kit.prizes, x => x), "Resources");

            for (int chapter = 0; chapter < 5; chapter++)
            {
                string scene = AdventureSave.Scenes[chapter];
                while (SceneManager.GetActiveScene().name != scene)
                {
                    var story = Object.FindAnyObjectByType<StoryVideo>();
                    if (story != null && !SceneTransition.IsRunning)
                    {
                        Check(AdventureSave.Current.chapter == chapter, "Video chapter " + chapter);
                        var video = Field<UnityEngine.Video.VideoPlayer>(story, "player");
                        if (chapter == 0 && !AdventureSave.Current.openingSeen)
                        {
                            Check(System.IO.Path.GetFileNameWithoutExtension(video.url) == "Ded-Moroz-3D-v3", "Santa introduction plays first");
                            story.SendMessage("Completed", video); yield return 1; continue;
                        }
                        Check(System.IO.Path.GetFileNameWithoutExtension(video.url) == System.IO.Path.GetFileNameWithoutExtension(StoryVideo.Wishes[chapter]), "Correct wish video " + chapter);
                        story.FinishForReview();
                    }
                    yield return 1;
                }
                while (SceneTransition.IsRunning) { yield return 1; }
                yield return 6;
                var game = Object.FindAnyObjectByType<Adventure>();
                var player = Object.FindAnyObjectByType<ThirdPersonPlayer>();
                var state = AdventureSave.Current;
                Check(game && player && state.chapter == chapter, "Arrival " + scene);
                var walkAudio = Field<AudioSource>(Object.FindAnyObjectByType<SceneAmbience>(), "outdoors");
                Check(walkAudio.clip && walkAudio.clip.name == "once-more-metal" && walkAudio.loop && walkAudio.isPlaying, "Restored outdoor music " + scene);
                var weather = Object.FindAnyObjectByType<OutdoorSnow>();
                Check(weather.flakes.emission.rateOverTime.constant >= 240 && weather.flakes.isPlaying, "Active snowfall");
                if (chapter > 0)
                {
                    var details = GameObject.Find(scene + "(Clone)");
                    Check(details && details.GetComponentsInChildren<MeshRenderer>().Length > 1, "Spatial details " + scene);
                    foreach (var piece in details.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (Array.Exists(piece.sharedMaterials, m => !m || !m.shader.isSupported))
                        { throw new Exception("Missing material on " + piece.name); }
                    }
                }
                Check(!player.enabled && Field<bool>(game, "flying"), "Arrival flight " + scene);
                float duration = chapter == 0 ? 5 : 3;
                Check(Property<float>(game, "FlightDuration") == duration, "Flight duration " + duration);
                var pause = Object.FindAnyObjectByType<InGameMenu>();
                pause.SetOpen(true);
                float before = Field<float>(game, "flightTime");
                yield return 2;
                Check(Field<float>(game, "flightTime") == before, "Flight paused");
                pause.SetOpen(false);
                while (Field<bool>(game, "flying")) { yield return 1; }
                yield return 2;
                Check(player.enabled, "Controls after flight");
                CheckFurniture(chapter);
                Check(!Object.FindAnyObjectByType<LocationPortal>(), "Portals disabled");
                if (chapter == 1 || chapter == 3)
                {
                    Check(player.enabled && !Object.FindAnyObjectByType<OutdoorSnow>().IsIndoor, "Start outside landmark");
                    if (chapter == 1)
                    {
                        var entrance = Object.FindAnyObjectByType<ArenaEntrance>();
                        Check(Vector3.Distance(player.transform.position, entrance.transform.position) <= entrance.radius,
                            "Spawn beside arena entrance");
                        Check(Field<string>(game, "hint") == null && Property<string>(entrance, "ActionTitle") == "Войти на стадион",
                            "Only one hold-key instruction at the entrance");
                        player.Teleport(entrance.transform.position, Quaternion.identity); entrance.Advance(true, 1.3f);
                    }
                    else
                    {
                        var entrance = Array.Find(Object.FindObjectsByType<InteriorDoor>(), x => x.enterIndoor);
                        player.Teleport(entrance.transform.position, Quaternion.identity); entrance.Advance(true, 1.3f);
                        while (SceneTransition.IsRunning) { yield return 1; }
                        Check(!Field<bool>(game, "waitingForGame"), "Circus game starts on entry");
                        var waltz = Object.FindAnyObjectByType<CircusShow>().music;
                        Check(waltz.clip && waltz.clip.name == "super-circus-kevin-macleod" && Mathf.Approximately(waltz.pitch, 1f),
                            "Brass circus march at original tempo");
                        Check(Array.TrueForAll(Object.FindObjectsByType<InteriorDoor>(), x => x.enterIndoor), "No circus exit interaction");
                        var fountain = Object.FindAnyObjectByType<FountainMotion>();
                        fountain.Animate(0); float height = fountain.jets[0].localScale.y; fountain.Animate(1);
                        Check(Mathf.Abs(height - fountain.jets[0].localScale.y) > .1f, "Circus fountains animated");
                    }
                    while (SceneTransition.IsRunning) { yield return 1; }
                    yield return 3;
                    if (chapter == 1)
                    {
                        game.AdvanceGameStart(true, .6f);
                        Check(Field<bool>(game, "waitingForGame") && game.GameStartProgress > .4f, "Football needs holding");
                        game.AdvanceGameStart(false, .1f);
                        Check(game.GameStartProgress == 0, "Football release resets holding");
                        game.AdvanceGameStart(true, 1.3f);
                        Check(!Field<bool>(game, "waitingForGame"), "Football starts after holding");
                    }
                    yield return 3;
                }
                Check(player.transform.Find("Traveller visual") != null, "Detailed traveller " + scene);
                Check(player.enabled == (chapter != 1 && chapter != 3), "Movement");
                var menu = Object.FindAnyObjectByType<InGameMenu>();
                menu.SetOpen(true);
                yield return 1;
                Check(Time.timeScale == 0 && InGameMenu.IsOpen, "Pause");
                menu.SetOpen(false);

                if (chapter == 0)
                {
                    var guide = player.GetComponent<IExhibitGuide>();
                    var path = GameObject.Find("Мощение/Pathways").GetComponent<MeshFilter>();
                    var pavement = path.gameObject.AddComponent<MeshCollider>();
                    pavement.sharedMesh = path.sharedMesh;
                    Physics.IgnoreCollision(pavement, player.GetComponent<CharacterController>());
                    float[] offsets = { -3, -3, 3 };
                    for (int i = 0; i < offsets.Length; i++)
                    {
                        string title = guide.Target;
                        var figure = guide.FindFigure(title);
                        Check(figure, title);
                        var pos = new Vector3(figure.position.x, .18f, figure.position.z + offsets[i]);
                        Check(pavement.Raycast(new Ray(pos + Vector3.up, Vector3.down), out _, 5), "Path to " + title);
                        player.Teleport(pos, Quaternion.identity);
                        yield return 3;
                        ((MonoBehaviour)guide).SendMessage("Toggle");
                        yield return 1;
                        Check(state.step == i+1 && guide.Reading && AdventureSave.Read().step == i+1, "Read " + title);
                        ((MonoBehaviour)guide).SendMessage("Toggle");
                        yield return 1;
                    }
                    Object.Destroy(pavement);
                    var lawn = new Vector3(12, .2f, 5);
                    player.Teleport(lawn, Quaternion.identity);
                    yield return 3;
                    Check(Field<string>(game, "hint").Contains("лавку") && player.enabled, "Tour continues on lawn");
                    menu.SetOpen(true);
                    menu.Load("MainMenu");
                    while (SceneManager.GetActiveScene().name != "MainMenu" || SceneTransition.IsRunning) { yield return 1; }
                    yield return 3;
                    var saved = Field<AdventureSave>(Object.FindAnyObjectByType<MainMenuController>(), "saved");
                    Check(saved.chapter == 0 && saved.step == 3 && saved.checkpoint, "Continue");
                    saved.Play();
                    while (SceneManager.GetActiveScene().name != scene || SceneTransition.IsRunning) { yield return 1; }
                    yield return 6;
                    game = Object.FindAnyObjectByType<Adventure>();
                    state = AdventureSave.Current;
                    player = Object.FindAnyObjectByType<ThirdPersonPlayer>();
                    Check(Vector3.Distance(player.transform.position, lawn) < .7f && state.step == 3, "Resume position");
                }
                if (chapter == 1)
                {
                    var music = Field<AudioSource>(Object.FindAnyObjectByType<SceneAmbience>(), "activity");
                    Check(music.clip && music.clip.name == "arena-penalties" && music.isPlaying,
                        "Penalty theme plays during the series");
                    foreach (int wait in Penalties(game, state)) { yield return wait; }
                }
                if (chapter == 2)
                {
                    var start = player.transform.position;
                    var shoulder = player.leftArm;
                    var shin = player.leftLeg.Find("ShinL");
                    var elbow = shoulder.Find("ForearmL");
                    float armSwing = 0, kneeAngle = 0, walkElbow = 0, runElbow = 0;
                    Check(player.GetComponent<TravellerMotion>().Articulated && shin && elbow, "Traveller joints active");
                    for (int j = 0; j < 27; j++)
                    {
                        player.Move(Vector2.up, .075f, j >= 12);
                        yield return 1;
                        armSwing = Mathf.Max(armSwing, Quaternion.Angle(shoulder.localRotation, Quaternion.identity));
                        kneeAngle = Mathf.Max(kneeAngle, Quaternion.Angle(shin.localRotation, Quaternion.identity));
                        float bend = Quaternion.Angle(elbow.localRotation, Quaternion.identity);
                        if (j < 12) { walkElbow = Mathf.Max(walkElbow, bend); }
                        else { runElbow = Mathf.Max(runElbow, bend); }
                    }
                    Check(kneeAngle > 42 && kneeAngle < 60 && runElbow > walkElbow + 20 && armSwing < 30,
                        "Run lifts knees and bends elbows with compact shoulder swing");
                    player.Teleport(start, Quaternion.identity);
                    yield return 8;
                    var animal = Field<MascotRig>(game, "mammoth");
                    Check(Field<Transform>(game, "target") == animal.transform && Field<string>(game, "hint") != null, "Arrival directions");
                    int statues = 0;
                    var tint = new MaterialPropertyBlock();
                    foreach (var actor in Object.FindObjectsByType<MascotRig>())
                    {
                        if (actor.actorId != "mammoth") { continue; }
                        actor.GetComponentInChildren<MeshRenderer>().GetPropertyBlock(tint, 0);
                        Color stone = tint.GetColor("_BaseColor");
                        Check(!actor.enabled && stone.r > 0 && stone.r == stone.g && stone.g == stone.b, "Grey, still mammoth");
                        statues++;
                    }
                    Check(statues == 5, "Whole herd starts as statues");
                    player.Teleport(animal.transform.position + Vector3.back * 3 + Vector3.up * .4f, Quaternion.identity);
                    yield return 4;
                    Check(Field<AudioSource>(game, "effects").isPlaying, "Wake sound accompanies transformation");
                    Check(Field<string>(game, "hint") == "Мамонтёнок ожил!" && !Field<Transform>(game, "target")
                        && !Field<bool>(game, "running"), "Awakening precedes flight");
                    yield return 13;
                    animal.GetComponentInChildren<MeshRenderer>().GetPropertyBlock(tint, 0);
                    Check(Field<bool>(game, "running") && animal.enabled && tint.isEmpty, "Mammoth flees in natural colours");
                    foreach (var actor in Object.FindObjectsByType<MascotRig>())
                    {
                        if (actor.actorId == "mammoth" && actor != animal) { Check(!actor.enabled, "Herd stays still"); }
                    }
                    var voice = animal.GetComponent<AudioSource>();
                    Check(voice && voice.isPlaying && voice.spatialBlend == 1, "Running sound follows calf");
                    var pursuit = Field<AudioSource>(Object.FindAnyObjectByType<SceneAmbience>(), "activity");
                    Check(pursuit.clip && pursuit.clip.name == "mammoth-trail" && pursuit.isPlaying,
                        "Pursuit theme starts when the calf flees");
                    var marks = Field<List<GameObject>>(game, "prints");
                    Check(marks.Count > 1 && marks[0].GetComponent<MeshFilter>().sharedMesh.vertexCount == 85, "Footprint includes four toes");
                    game.SaveWalk();
                    var chase = AdventureSave.Read();
                    Check(chase.hasTrailPosition && chase.chaseSeconds > 0 && !chase.meat,
                        "Checkpoint includes moving mammoth and elapsed time");
                    menu.SetOpen(true);
                    menu.Load("MainMenu");
                    while (SceneManager.GetActiveScene().name != "MainMenu" || SceneTransition.IsRunning) { yield return 1; }
                    AdventureSave.Read().Play();
                    while (SceneManager.GetActiveScene().name != scene || SceneTransition.IsRunning) { yield return 1; }
                    yield return 3;
                    game = Object.FindAnyObjectByType<Adventure>();
                    player = Object.FindAnyObjectByType<ThirdPersonPlayer>();
                    state = AdventureSave.Current;
                    Check(Field<bool>(game, "running") && Field<float>(game, "searchTime") >= chase.chaseSeconds &&
                        !Field<Transform>(game, "target"), "Chase resumes with timer");
                    Time.captureDeltaTime = .2f;
                    while (Field<float>(game, "searchTime") < 19.6f) { yield return 1; }
                    Check(!Field<Transform>(game, "target") && Field<string>(game, "hint") == null, "No directions before 20 seconds");
                    yield return 3;
                    Check(Field<Transform>(game, "target") == Object.FindAnyObjectByType<ShopDoor>().transform &&
                        !string.IsNullOrEmpty(Field<string>(game, "hint")), "Directions to shop after 20 seconds");
                    animal = Field<MascotRig>(game, "mammoth");
                    Check(state.trail == 1 && !Field<bool>(game, "running") &&
                        Vector3.Distance(animal.transform.position, player.transform.position) > 30, "Calf waits after a long run");
                    game.SaveWalk();
                    var waiting = AdventureSave.Read();
                    Check(waiting.calfPosition.z == -60 && waiting.nextTurn == 5, "Waiting position saved");
                    for (int leg = 2; leg <= 5; leg++)
                    {
                        var lastStop = animal.transform.position;
                        player.Teleport(lastStop + Vector3.back * 5 + Vector3.up * .2f, Quaternion.identity);
                        yield return 6;
                        Check(Vector3.Distance(lastStop, animal.transform.position) < .02f, "Waits for approach " + leg);
                        player.Teleport(lastStop + Vector3.back * 3 + Vector3.up * .2f, Quaternion.identity);
                        yield return 2;
                        Check(Field<bool>(game, "running") && state.trail == leg % 5, "Flees on approach " + leg);
                        int ticks = 0;
                        while (Field<bool>(game, "running") && ticks++ < 80) { yield return 1; }
                        Check(!Field<bool>(game, "running") && Vector3.Distance(lastStop, animal.transform.position) > 30,
                            "Stops again after long run " + leg);
                    }
                    Time.captureDeltaTime = .075f;
                }
                if (chapter == 0 || chapter == 2)
                {
                    var shop = Object.FindAnyObjectByType<ShopInterior>();
                    var door = Object.FindAnyObjectByType<ShopDoor>();
                    shop.followCamera.yaw = 0;
                    if (chapter == 2)
                    {
                        player.Teleport(new Vector3(28, .23f, -60), Quaternion.Euler(0, 90, 0));
                        yield return 2;
                        for (int i = 0; i < 45; i++)
                        {
                            player.Move(Vector2.right, .075f, true);
                            yield return 1;
                        }
                        Check(player.transform.position.x > 50 && Mathf.Abs(player.transform.position.z + 60) < .7f,
                            "Southern path to the park shop is clear");
                    }
                    player.Teleport(door.transform.position + Vector3.back*2.6f + Vector3.up*.14f, Quaternion.identity);
                    Check(door.automatic, "Automatic shop door");
                    yield return 18;
                    Check(door.IsOpen, "Door opens");
                    Check((door.leaf.localRotation * Vector3.right).z > .9f, "Door swings inside shop");
                    for (int i = 0; i < 19; i++)
                    {
                        player.Move(Vector2.up, .075f);
                        yield return 1;
                    }
                    Check(shop.Inside && shop.weather.IsIndoor && !shop.weather.flakes.isPlaying, "Shop entrance");
                    Press(game);
                    yield return 3;
                    if (chapter == 2)
                    {
                        Check(state.meat && !state.candy && !Field<bool>(game, "running"), "Meat stops mammoth immediately");
                        Press(game);
                        yield return 3;
                        Check(state.candy && AdventureSave.Read().candy, "Second purchase");
                        var animal = Field<MascotRig>(game, "mammoth");
                        player.Teleport(animal.transform.position + Vector3.back*3, Quaternion.identity);
                        yield return 4;
                        Check(!Field<bool>(game, "running"), "Mammoth stays");
                        Press(game);
                        yield return 45;
                    }
                }
                if (chapter == 3)
                {
                    foreach (int wait in Circus(game, state)) { yield return wait; }
                }
                if (chapter == 4)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var spot = Field<Transform>(game, "marker").position;
                        for (int j = 0; j < 32; j++)
                        {
                            var edge = spot + Quaternion.Euler(0, j * 11.25f, 0) * Vector3.right * .625f;
                            if (Physics.Raycast(edge + Vector3.up, Vector3.down, out var ground, 2, ~(1 << 2),
                                    QueryTriggerInteraction.Ignore) && !(ground.collider is CharacterController) &&
                                ground.point.y > spot.y - .024f)
                            { throw new Exception($"Gift {i} at {spot} touches {ground.collider.name} at {ground.point}"); }
                        }
                        player.Teleport(spot + Vector3.back*1.5f + Vector3.up*.18f, Quaternion.identity);
                        yield return 2;
                        Press(game);
                        yield return 3;
                        Check(state.step == i+1, "Placed " + AdventureSave.Items[i]);
                    }
                    Check(Field<MascotRig[]>(game, "dancers").Length == 5, "Five dancers");
                    var ambience = Object.FindAnyObjectByType<SceneAmbience>();
                    var music = Field<AudioSource>(ambience, "finale");
                    Check(music.clip != null && music.clip.name == "yolochka-instrumental" && music.clip.length > 45, "Round dance instrumental");
                    Check(Field<bool>(ambience, "dancing"), "Round dance switches ambience");
                    yield return 18;
                    var dancers = Field<MascotRig[]>(game, "dancers");
                    var pose = dancers[0].arms[0].localRotation;
                    Check(dancers[4].actorId != dancers[0].actorId, "Sasha and Varya look different");
                    Check(Array.TrueForAll(dancers, child => !child.GetComponentInChildren<LineRenderer>()), "No dance ring");
                    var heights = Array.ConvertAll(dancers, child => child.transform.position.y);
                    // Five equally spaced children cover the entire circle after a fifth of a turn.
                    float maxLift = 0;
                    for (int frame = 0; frame < 88; frame++)
                    {
                        for (int index = 0; index < dancers.Length; index++)
                        {
                            var p = dancers[index].transform.position;
                            if (Vector3.Distance(p, player.transform.position) < 1.5f || p.y > .43f)
                            { throw new Exception($"Dance collision at {p}"); }
                            maxLift = Mathf.Max(maxLift, Mathf.Abs(heights[index] - p.y));
                            heights[index] = p.y;
                        }
                        yield return 1;
                    }
                    Check(maxLift < .16f, "Full dance path clear of boxes and player");
                    Check(Quaternion.Angle(pose, dancers[0].arms[0].localRotation) > 4, "Dancing arm motion");
                    Check(Vector3.Distance(player.transform.position, new Vector3(0, 0, -8)) > 10, "Player outside dance ring");
                    Press(game);
                    while (SceneManager.GetActiveScene().name != "MainMenu" || SceneTransition.IsRunning) { yield return 1; }
                    Check(AdventureSave.Read().Complete, "Saved finale");
                    Check(Field<AdventureSave>(Object.FindAnyObjectByType<MainMenuController>(), "saved") == null,
                        "Completed game cannot resume");
                    yield break;
                }
                yield return 15;
                Check(state.reward && AdventureSave.Read().reward, "Award " + AdventureSave.Items[chapter]);
                Press(game);
                yield return 1;
            }
        }

        private static IEnumerable<int> Penalties(Adventure game, AdventureSave state)
        {
            var player = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            var goalkeeper = Field<MascotGoalkeeper>(game, "goalkeeper");
            Check(goalkeeper.rig.actorId == "ugolyok", "Ugolyok is the goalkeeper");
            Vector3 assistant = player.transform.position;
            goalkeeper.Guard(0, 0, 0);
            goalkeeper.RememberPose();
            Check(goalkeeper.TrySave(new Vector3(50, 1.2f, 0), new Vector3(54, 1.2f, 0), .11f, out _), "Swept ball hits goalkeeper");
            Check(!goalkeeper.TrySave(new Vector3(50, 1.2f, 5), new Vector3(54, 1.2f, 5), .11f, out _), "Ball outside goalkeeper misses");
            foreach (int side in new[] { -1, 1 })
            {
                goalkeeper.Guard(0, side * 2f, 0);
                goalkeeper.Dive(0, side * 2f, .52f);
                goalkeeper.RememberPose();
                bool ShotAt(float z) => goalkeeper.TrySave(new Vector3(50, 1.2f, z), new Vector3(53, 1.2f, z), .11f, out _);
                Check(ShotAt(side * 1.9f) && !ShotAt(side * 3.1f), "Diving reach " + side);
            }
            foreach (float dt in new[] { 1f / 60, 1f / 24, .12f })
            {
                foreach (float z in new[] { -3.2f, -2.35f, -1.2f, 0, 1.2f, 2.35f, 3.2f })
                {
                    bool reachable = Mathf.Abs(z) < 3;
                    float line = reachable ? 0 : -Mathf.Sign(z) * 1.2f;
                    goalkeeper.Guard(line, z, 0);
                    var ball = new Vector3(41.5f, .18f, 0);
                    bool saved = false;
                    for (float time = dt; !saved; time += dt)
                    {
                        float t = Mathf.Min(time / .44f, 1);
                        goalkeeper.RememberPose();
                        goalkeeper.Dive(line, z, .12f + .44f * t, 1.16f);
                        Vector3 end = Vector3.Lerp(new Vector3(41.5f, .18f, 0), new Vector3(52.62f, 1.16f, z), t)
                            + Vector3.up * (1.45f * t * (1 - t));
                        saved = goalkeeper.TrySave(ball, end, .11f, out _);
                        ball = end;
                        if (t >= 1) { break; }
                    }
                    Check(saved == reachable, $"Moving keeper contact at z={z} dt={dt}");
                }
            }
            for (int series = 0; series < 2; series++)
            {
                for (int shot = 0; shot < 5; shot++)
                {
                    while (Field<bool>(game, "kicking")) { yield return 1; }
                    while (true)
                    {
                        float aim = Field<float>(game, "aim");
                        float distance = Mathf.Abs(aim - Field<float>(game, "keeper"));
                        bool goal = series == 1 && shot < 3;
                        if (goal ? distance > 3.6f && Mathf.Abs(aim) < 3.3f :
                            series == 0 && shot == 0 ? distance < .1f && Mathf.Abs(aim) < 2.3f : Mathf.Abs(aim) > 3.65f) { break; }
                        yield return 1;
                    }
                    float shotAim = Field<float>(game, "aim"), shotKeeper = Field<float>(game, "keeper");
                    Quaternion guard = goalkeeper.rig.arms[0].localRotation;
                    Press(game);
                    yield return 1;
                    Check(Field<bool>(game, "kicking"), "Single press shoots");
                    yield return 6;
                    if (series == 1 && shot == 0)
                    {
                        Check(Quaternion.Angle(goalkeeper.transform.rotation, Quaternion.Euler(0, 90, 0)) > 25,
                            "Goalkeeper dives sideways");
                        Check(Quaternion.Angle(guard, goalkeeper.rig.arms[0].localRotation) > 15,
                            "Goalkeeper reaches for ball");
                        Check(goalkeeper.IsAirborne && goalkeeper.transform.position.y > .45f, "Mascot jumps above ground");
                        Check(Vector3.Distance(player.transform.position, assistant) < .01f, "Assistant stays beside penalty taker");
                    }
                    yield return 5;
                    if (series == 0 && shot == 0)
                    {
                        Check(Field<Transform>(game, "ball").position.x < Field<Vector3>(game, "catchPosition").x - .35f,
                            "Saved ball actually rebounds toward shooter");
                    }
                    Check(Field<AudioSource>(game, "effects").isPlaying, "Sound for " + Field<string>(game, "verdict"));
                    int goalsAtLine = state.goals;
                    bool savedAtLine = Field<bool>(game, "blocked");
                    yield return 15;
                    Check(state.goals == goalsAtLine && Field<bool>(game, "blocked") == savedAtLine, "Stable verdict");
                    Debug.Log($"PENALTY_RESULT series={series} shot={shot} aim={shotAim:F2} keeper={shotKeeper:F2} blocked={Field<bool>(game, "blocked")} wide={Field<bool>(game, "wide")} goals={state.goals}");
                    Check(state.step == shot+1, "Shot " + state.step);
                    if (series == 0 && shot == 0) { Check(Field<bool>(game, "blocked") && state.goals == 0, "Mascot touch prevents a goal"); }
                }
                if (series == 0)
                {
                    Check(state.goals == 0 && !state.reward, "Saved shot and four misses do not score");
                    Press(game);
                    yield return 3;
                    Check(state.step == 0, "Retry");
                }
            }
            Check(state.goals == 3 && state.reward, "Won series with three goals; actual=" + state.goals);
        }

        private static IEnumerable<int> Circus(Adventure game, AdventureSave state)
        {
            float previousDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = .02f;
            try
            {
                Press(game); yield return 2;
                Press(game); yield return 2;
                Check(Field<float>(game, "dropTime") > 0 && !Field<bool>(game, "juggling"), "Early press fails");
                yield return 38;
                Check(Field<AudioSource>(game, "effects").isPlaying, "Sound on club impact");
                yield return 32;
                Press(game); yield return 85;
                Check(!Field<bool>(game, "juggling"), "Missed target fails");
                yield return 70;
                Press(game); yield return 2;
                float initialRadius = Property<float>(game, "ZoneRadius"), initialPeriod = Property<float>(game, "Pass");
                var show = Object.FindAnyObjectByType<CircusShow>();
                var music = Field<AudioSource>(show, "performance");
                Check(music.clip && music.clip.name == "circus-tent" && game.CircusMusicPlaying, "Circus performance soundtrack");
                float initialPitch = music.pitch;
                int hits = 0;
                float queuedAt = -1;
                Time.captureDeltaTime = .05f;
                while (!state.reward)
                {
                    if (!Field<bool>(game, "juggling")) { throw new Exception("Dropped after " + hits); }
                    if (queuedAt < 0 && Mathf.Abs(Property<float>(game, "Cursor") - Property<float>(game, "Zone")) < Property<float>(game, "ZoneRadius"))
                    { queuedAt = Field<float>(game, "elapsed") + .08f; }
                    if (queuedAt >= 0 && Field<float>(game, "elapsed") >= queuedAt)
                    {
                        queuedAt = -1;
                        int pass = Field<int>(game, "pass"); float zone = Property<float>(game, "Zone");
                        Press(game); yield return 1;
                        float radius = Property<float>(game, "ZoneRadius"), period = Property<float>(game, "Pass");
                        float phase = Field<float>(game, "cursorPhase"), target = Field<float>(game, "targetPhase");
                        Check(Field<int>(game, "pass") == pass+1 && Mathf.Abs(Property<float>(game, "Zone") - zone) >= .1f
                            && target - phase - radius >= .35f / period, "Reachable immediate next zone");
                        hits++;
                    }
                    else { yield return 1; }
                }
                Check(Field<float>(game, "elapsed") >= 20 && hits > 5, "Survived twenty seconds");
                Check(Property<float>(game, "ZoneRadius") < initialRadius*.7f && Property<float>(game, "Pass") < initialPeriod*.7f,
                    "Target shrinks and pointer accelerates");
                Check(music.pitch > initialPitch * 1.4f, "Circus music accelerates with pointer");
                float beforeFade = music.volume;
                yield return 30;
                Check(!game.CircusMusicPlaying && music.volume < beforeFade && show.music.volume > 0,
                    "Circus performance fades back to march after finish");
            }
            finally { Time.captureDeltaTime = previousDelta; }
        }

        public static void Run()
        {
            if (!Application.isBatchMode) { throw new InvalidOperationException("Use Unity batch mode."); }
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
            var options = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            var steps = Walk().GetEnumerator();
            double deadline = EditorApplication.timeSinceStartup + 660;
            int wait = 8, last = -1;
            PlayerPrefs.DeleteKey("winter-adventure-qa");
            void Finish(int code)
            {
                EditorApplication.update -= Tick;
                steps.Dispose();
                PlayerPrefs.DeleteKey("winter-adventure-qa");
                PlayerPrefs.Save();
                EditorApplication.playModeStateChanged += status =>
                {
                    if (status != PlayModeStateChange.EnteredEditMode) { return; }
                    EditorSettings.enterPlayModeOptionsEnabled = enabled;
                    EditorSettings.enterPlayModeOptions = options;
                    EditorApplication.Exit(code);
                };
                EditorApplication.isPlaying = false;
            }
            void Tick()
            {
                if (!EditorApplication.isPlaying) { return; }
                try
                {
                    if (EditorApplication.timeSinceStartup > deadline) { throw new TimeoutException("Adventure test"); }
                    if (last == Time.frameCount) { return; }
                    last = Time.frameCount;
                    if (--wait > 0) { return; }
                    if (!steps.MoveNext())
                    {
                        Debug.Log("ADVENTURE_ALL_OK");
                        Finish(0);
                        return;
                    }
                    wait = steps.Current;
                }
                catch (Exception error) { Debug.LogException(error); Finish(1); }
            }
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }
    }
}
