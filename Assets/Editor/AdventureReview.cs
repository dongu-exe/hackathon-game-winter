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

        private static IEnumerable<int> Walk()
        {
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
                Check(!Object.FindAnyObjectByType<LocationPortal>(), "Portals disabled");
                if (chapter == 1 || chapter == 3)
                {
                    Check(player.enabled && !Object.FindAnyObjectByType<OutdoorSnow>().IsIndoor, "Start outside landmark");
                    if (chapter == 1)
                    {
                        var entrance = Object.FindAnyObjectByType<ArenaEntrance>();
                        Check(Vector3.Distance(player.transform.position, entrance.transform.position) <= entrance.radius,
                            "Spawn beside arena entrance");
                        player.Teleport(entrance.transform.position, Quaternion.identity); entrance.Advance(true, 1.3f);
                    }
                    else
                    {
                        var entrance = Array.Find(Object.FindObjectsByType<InteriorDoor>(), x => x.enterIndoor);
                        player.Teleport(entrance.transform.position, Quaternion.identity); entrance.Advance(true, 1.3f);
                        while (SceneTransition.IsRunning) { yield return 1; }
                        Check(!Field<bool>(game, "waitingForGame"), "Circus game starts on entry");
                        Check(Array.TrueForAll(Object.FindObjectsByType<InteriorDoor>(), x => x.enterIndoor), "No circus exit interaction");
                        var fountain = Object.FindAnyObjectByType<FountainMotion>();
                        fountain.Animate(0); float height = fountain.jets[0].localScale.y; fountain.Animate(1);
                        Check(Mathf.Abs(height - fountain.jets[0].localScale.y) > .1f, "Circus fountains animated");
                    }
                    while (SceneTransition.IsRunning) { yield return 1; }
                    yield return 3; if (chapter == 1) { Press(game); } yield return 3;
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
                    var pavement = Field<Collider>(game, "pavement");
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
                    var lawn = new Vector3(12, .2f, 5);
                    player.Teleport(lawn, Quaternion.identity);
                    yield return 3;
                    Check(Field<string>(game, "hint").Contains("газона") && player.enabled, "Lawn warning");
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
                    foreach (int wait in Penalties(game, state)) { yield return wait; }
                }
                if (chapter == 2)
                {
                    var animal = Field<MascotRig>(game, "mammoth");
                    Check(!Field<Transform>(game, "target") && Field<string>(game, "hint") == null, "Free search on arrival");
                    int lastCount = 0;
                    for (int i = 1; i <= 4; i++)
                    {
                        player.Teleport(animal.transform.position + Vector3.back*3 + Vector3.up*.4f, Quaternion.identity);
                        yield return 4;
                        Check(Field<bool>(game, "running"), "Mammoth flees");
                        while (Field<bool>(game, "running")) { yield return 1; }
                        Check(!Field<Transform>(game, "target") && Field<string>(game, "hint") == null, "Search by tracks first");
                        int count = Field<int>(game, "printIndex");
                        Check(state.trail == i && count > lastCount && count > 50, "Longer trail " + i + " with " + count + " tracks");
                        lastCount = count;
                        if (i > 2) { continue; }
                        Time.captureDeltaTime = .25f;
                        while (Field<float>(game, "searchTime") < 19.5f) { yield return 1; }
                        Check(!Field<Transform>(game, "target") && Field<string>(game, "hint") == null, "Still searching before 20 seconds");
                        yield return 3;
                        Time.captureDeltaTime = .075f;
                        Check(Field<Transform>(game, "target") && !string.IsNullOrEmpty(Field<string>(game, "hint")), "Delayed directions");
                    }
                }
                if (chapter == 0 || chapter == 2)
                {
                    var shop = Object.FindAnyObjectByType<ShopInterior>();
                    var door = Object.FindAnyObjectByType<ShopDoor>();
                    shop.followCamera.yaw = 0;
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
                    Check(shop.Inside && shop.weather.IsIndoor, "Shop entrance");
                    Press(game);
                    yield return 3;
                    if (chapter == 2)
                    {
                        Check(state.meat && !state.candy, "First purchase");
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
                    yield return 16;
                    Press(game);
                    while (SceneManager.GetActiveScene().name != "MainMenu" || SceneTransition.IsRunning) { yield return 1; }
                    Check(AdventureSave.Read().step == 4, "Saved finale");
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
                    Press(game);
                    yield return 1;
                    Check(Field<bool>(game, "verticalAim") && !Field<bool>(game, "kicking"), "Select shot height");
                    Quaternion guard = goalkeeper.rig.arms[0].localRotation;
                    Press(game);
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
                yield return 70;
                Press(game); yield return 85;
                Check(!Field<bool>(game, "juggling"), "Missed target fails");
                yield return 70;
                Press(game); yield return 2;
                float initialRadius = Property<float>(game, "ZoneRadius"), initialPeriod = Property<float>(game, "Pass");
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
                        Check(Field<int>(game, "pass") == pass+1 && Mathf.Abs(Property<float>(game, "Zone") - zone) >= .2f, "Immediate next zone");
                        hits++;
                    }
                    else { yield return 1; }
                }
                Check(Field<float>(game, "elapsed") >= 20 && hits > 5, "Survived twenty seconds");
                Check(Property<float>(game, "ZoneRadius") < initialRadius*.7f && Property<float>(game, "Pass") < initialPeriod*.7f,
                    "Target shrinks and pointer accelerates");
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
