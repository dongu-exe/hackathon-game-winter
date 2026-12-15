using System;
using System.IO;
using System.Linq;
using GameHackathon.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        private static void ReviewTreeCollisions()
        {
            foreach (string id in Trees)
            {
                var tree = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trees/" + id + ".prefab");
                var trunk = tree.GetComponent<CapsuleCollider>();
                if (trunk == null || trunk.isTrigger || trunk.height < 3 || trunk.radius <= .1f)
                { throw new Exception("Tree trunk collision missing: " + id); }
                var instance = UnityEngine.Object.Instantiate(tree, new Vector3(10000,0,0), Quaternion.identity);
                Physics.SyncTransforms();
                var collider = instance.GetComponent<CapsuleCollider>();
                if (!collider.Raycast(new Ray(instance.transform.position + new Vector3(0,1.3f,-3), Vector3.forward), out _, 5))
                { throw new Exception("Tree trunk can be crossed: " + id); }
                UnityEngine.Object.DestroyImmediate(instance);
            }
            Debug.Log("TREE_COLLISIONS_OK: five reusable species, solid trunks");
        }

        public static void ReviewIdentityAndControls()
        {
            ConfigureGameIcon();
            GameSettings.ResetBindings(); GameSettings.Load();
            var actions = new[] { GameAction.Forward, GameAction.Backward, GameAction.Left, GameAction.Right,
                GameAction.Sprint, GameAction.Interact, GameAction.Look, GameAction.Hit, GameAction.Continue };
            var keys = new[] { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.E,
                KeyCode.Mouse1, KeyCode.Space, KeyCode.Return };
            for (int i = 0; i < actions.Length; i++)
            { if (GameSettings.Key(actions[i]) != keys[i]) { throw new Exception("Wrong default key: " + actions[i]); } }
            Debug.Log("DEFAULT_CONTROLS_OK: WASD, Shift, E, RMB, Space, Enter; QA preferences isolated");
            ReviewCampaign();
        }

        public static void BuildAndReviewCampaign()
        {
            BuildCampaign();
            BuildAdventureProps();
            ReviewTreeCollisions();
            ReviewCampaign();
        }

        private static float ImageLuminance(string path)
        {
            var image = new Texture2D(2, 2); image.LoadImage(File.ReadAllBytes(path));
            float total = 0;
            foreach (var color in image.GetPixels()) { total += color.grayscale; }
            float result = total / (image.width * image.height);
            UnityEngine.Object.DestroyImmediate(image); return result;
        }

        private static void ValidateSettings()
        {
            var keys = Enum.GetValues(typeof(GameAction)).Cast<GameAction>().ToDictionary(x => x, GameSettings.Key);
            float volume = AudioListener.volume, brightness = GameSettings.Brightness;
            try
            {
                GameSettings.Bind(GameAction.Forward, KeyCode.UpArrow);
                GameSettings.Bind(GameAction.Interact, KeyCode.F);
                GameSettings.SetDisplay(.37f, 1.4f); GameSettings.Load();
                if (GameSettings.Key(GameAction.Forward) != KeyCode.UpArrow || GameSettings.Key(GameAction.Interact) != KeyCode.F
                    || Mathf.Abs(AudioListener.volume - .37f) > .01f || Mathf.Abs(GameSettings.Brightness - 1.4f) > .01f)
                { throw new Exception("Settings did not persist"); }
                var profile = Camera.main.GetComponent<UnityEngine.Rendering.Volume>().sharedProfile;
                if (!profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var color)
                    || Mathf.Abs(color.postExposure.value - Mathf.Log(1.4f, 2)) > .01f)
                { throw new Exception("Brightness volume not applied"); }
                if (GameSettings.Bind(GameAction.Hit, KeyCode.Escape)) { throw new Exception("Escape must remain available for menu"); }
            }
            finally
            {
                foreach (var key in keys) { GameSettings.Bind(key.Key, key.Value); }
                GameSettings.SetDisplay(volume, brightness);
            }
        }

        public static void ReviewCampaign()
        {
            ConfigureRenderPipeline(); AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MenuScene);
            bool previousEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            var previousOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            string[] names = { "MainMenu", "children-apartments", "forged-figures-park", "children-apartments", "donbass-arena-base",
                "children-apartments", "yugorsky-park", "children-apartments", "circus-kosmos", "central-park", "children-apartments", "children-apartments", "MainMenu" };
            int phase = 0, frames = 0; bool warmed = false;
            double deadline = EditorApplication.timeSinceStartup + 400;
            EditorApplication.CallbackFunction tick = null;
            Action<int> finish = code =>
            {
                EditorApplication.update -= tick;
                EditorApplication.playModeStateChanged += state =>
                {
                    if (state != PlayModeStateChange.EnteredEditMode) { return; }
                    EditorSettings.enterPlayModeOptionsEnabled = previousEnabled; EditorSettings.enterPlayModeOptions = previousOptions;
                    EditorApplication.Exit(code);
                };
                EditorApplication.isPlaying = false;
            };
            tick = () =>
            {
                if (!EditorApplication.isPlaying) { return; }
                try
                {
                    if (EditorApplication.timeSinceStartup > deadline) { throw new Exception("Campaign timed out in phase " + phase); }
                    if (SceneManager.GetActiveScene().name != names[phase] || ++frames < 90) { return; }
                    if (phase == 12)
                    {
                        if (Time.timeScale != 1 || InGameMenu.IsOpen || AudioListener.pause) { throw new Exception("Main screen retained pause state"); }
                        Debug.Log("CAMPAIGN_PLAY_OK: four apartment visits, five locations, physical shop doors, circus seating/exit, snow exclusion, settings and new game"); finish(0); return;
                    }
                    if (phase == 0)
                    {
                        ValidateSettings();
                        // This review exercises the original free-roam route generated by BuildCampaign.
                        SceneManager.LoadSceneAsync(names[1]); phase++; frames = 0; return;
                    }
                    var player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
                    var snow = UnityEngine.Object.FindAnyObjectByType<OutdoorSnow>();
                    var pause = UnityEngine.Object.FindAnyObjectByType<InGameMenu>();
                    if (player == null || snow == null || pause == null) { throw new Exception("Scene missing core components"); }
                    if (names[phase] == "children-apartments")
                    {
                        var story = UnityEngine.Object.FindAnyObjectByType<ApartmentStory>();
                        int room = phase == 1 || phase >= 10 ? 0 : phase == 3 ? 1 : phase == 5 ? 2 : 3;
                        if (story.Room != room || !snow.IsIndoor || snow.flakes.particleCount > 0) { throw new Exception("Wrong apartment or indoor snow: " + phase); }
                        if (!warmed)
                        {
                            story.Pose(2); CaptureCurrentView(Path.Combine(Path.GetTempPath(), "apartment-warmup.png"));
                            CaptureCurrentView("docs/previews/apartment-" + (room + 1) + "-unity.png");
                            story.Pose(10); warmed = true; frames = 0; return;
                        }
                        if (!story.Finished || !player.enabled || !story.exits[room].enabled) { throw new Exception("Gift cutscene did not release controls"); }
                        var actors = story.rooms[room].GetComponentsInChildren<MascotRig>();
                        if (room == 0 && (actors.Length != 3 || actors.Count(x => x.actorId == "grandmother") != 1)) { throw new Exception("Grandmother-only household wrong"); }
                        if (room == 2 && (actors.Count(x => x.actorId == "girl") != 2 || actors.Count(x => x.actorId == "boy") != 3)) { throw new Exception("Four companion children missing"); }
                        var garland = story.rooms[room].GetComponent<GarlandLights>(); garland.Animate(0); float first = garland.lights[0].intensity;
                        garland.Animate(2); if (Mathf.Abs(first - garland.lights[0].intensity) < .02f) { throw new Exception("Fairy lights are static"); }
                        if (phase == 10) { pause.SetOpen(true); pause.Load("children-apartments"); phase++; frames = 0; warmed = false; return; }
                        if (phase == 11) { pause.Load("MainMenu"); phase++; frames = 0; return; }
                    }
                    else
                    {
                        if (snow.IsIndoor || !snow.flakes.isEmitting) { throw new Exception("Outdoor snow missing"); }
                        if (!warmed) { CaptureCurrentView(Path.Combine(Path.GetTempPath(), "winter-warmup.png")); warmed = true; frames = 0; return; }
                        CaptureCurrentView("docs/previews/" + names[phase] + "-winter-unity.png");
                        if (phase != 2 && UnityEngine.Object.FindObjectsByType<TextMesh>().Any(x => x.transform.parent != null && x.transform.parent.name.StartsWith("Transition square")))
                        { throw new Exception("Floating destination label intersects scene"); }
                        if (phase != 2 && !UnityEngine.Object.FindObjectsByType<Light>().Any(x => x.name == "Warm lantern spotlight" && x.intensity >= 60)) { throw new Exception("Warm lantern lighting missing"); }
                        pause.SetOpen(true); if (Time.timeScale != 0 || !AudioListener.pause) { throw new Exception("Pause did not freeze"); } pause.SetOpen(false);
                        if (phase == 6) { ReviewShop(player, snow); }
                        if (phase == 2)
                        {
                            float brightness = GameSettings.Brightness;
                            try
                            {
                                string low = Path.Combine(Path.GetTempPath(), "winter-brightness-low.png"), high = Path.Combine(Path.GetTempPath(), "winter-brightness-high.png");
                                GameSettings.SetDisplay(AudioListener.volume, .5f); CaptureCurrentView(low);
                                GameSettings.SetDisplay(AudioListener.volume, 1.5f); CaptureCurrentView(high);
                                if (ImageLuminance(high) < ImageLuminance(low) * 1.15f) { throw new Exception("Brightness not rendered"); }
                            }
                            finally { GameSettings.SetDisplay(AudioListener.volume, brightness); }
                        }
                        if (phase == 4)
                        {
                            var mascot = UnityEngine.Object.FindObjectsByType<MascotRig>().First(x => x.actorId == "ugolyok");
                            if (Vector3.Distance(mascot.transform.position, new Vector3(49,.15f,6)) > 1) { throw new Exception("Mascot not near far goal"); }
                            var arena = UnityEngine.Object.FindAnyObjectByType<ArenaEntrance>(); player.Teleport(arena.transform.position, Quaternion.identity); arena.Advance(true, 1.3f);
                            if (!snow.IsIndoor || snow.flakes.particleCount > 0) { throw new Exception("Arena snow leaked"); }
                            ReviewAmbience(true);
                            var exit = UnityEngine.Object.FindObjectsByType<InteriorDoor>().First(x => !x.enterIndoor);
                            player.Teleport(exit.transform.position, Quaternion.identity); exit.Advance(true, 1.3f);
                            if (snow.IsIndoor) { throw new Exception("Arena exit failed"); }
                            ReviewAmbience(false);
                        }
                        if (phase == 6)
                        {
                            player.Teleport(new Vector3(0,.25f,-74), Quaternion.identity); Camera.main.transform.rotation = Quaternion.identity;
                            for (int step = 0; step < 2150; step++) { player.Move(Vector2.up, 1f/60f); }
                            if (player.transform.position.z < 65) { throw new Exception("Yugorsky main path blocked at " + player.transform.position); }
                        }
                        if (phase == 8) { ReviewCircus(player, snow); }
                    }
                    string next = names[phase + 1];
                    string anchor = phase == 2 ? "Room2" : phase == 4 ? "Room3" : phase == 6 ? "Room4" : phase == 9 ? "Room1" : "Arrival";
                    if (phase == 2) { LocationPortal.Load(next, anchor); phase++; frames = 0; warmed = false; return; }
                    var portal = UnityEngine.Object.FindObjectsByType<LocationPortal>().First(x => x.enabled && x.destinationScene == next && x.destinationAnchor == anchor);
                    player.Teleport(portal.transform.position, Quaternion.identity); portal.Advance(true,.6f);
                    if (portal.Progress < .45f) { throw new Exception("Hold failed"); } portal.Advance(false,.01f);
                    if (portal.Progress != 0) { throw new Exception("Release failed"); } portal.Advance(true,1.3f);
                    phase++; frames = 0; warmed = false;
                }
                catch (Exception exception) { Debug.LogException(exception); finish(1); }
            };
            EditorApplication.update += tick; EditorApplication.isPlaying = true;
        }

        private static void ReviewAmbience(bool crowd)
        {
            var ambience = UnityEngine.Object.FindAnyObjectByType<SceneAmbience>();
            if (ambience == null) { throw new Exception("Scene audio router missing"); }
            ambience.Refresh(2);
            var library = Resources.Load<LocationAudioLibrary>("LocationAudio");
            var sources = ambience.GetComponents<AudioSource>();
            var music = sources.First(x => x.clip == library.outdoor);
            var stands = sources.First(x => x.clip == library.crowd);
            if (crowd ? !stands.isPlaying || stands.volume < .1f || music.volume > .001f
                : !music.isPlaying || music.volume < .02f || stands.volume > .001f)
            { throw new Exception("Wrong stadium music/crowd zone"); }
        }

        private static void ReviewShop(ThirdPersonPlayer player, OutdoorSnow snow)
        {
            var shop = UnityEngine.Object.FindAnyObjectByType<ShopInterior>(); var door = shop.GetComponentInChildren<ShopDoor>();
            Vector3 saved = player.transform.position; var camera = Camera.main.transform; Quaternion rotation = camera.rotation;
            player.Teleport(shop.transform.TransformPoint(new Vector3(0,.1f,-5.5f)), Quaternion.identity); camera.rotation = Quaternion.identity;
            for (int step = 0; step < 60; step++) { player.Move(Vector2.up,1f/60f); }
            if (shop.transform.InverseTransformPoint(player.transform.position).z > -3.4f) { throw new Exception("Closed store door has no collision"); }
            door.Toggle(); door.Tick(2); Physics.SyncTransforms();
            for (int step = 0; step < 65; step++) { player.Move(Vector2.up,1f/60f); }
            shop.Refresh();
            if (shop.transform.InverseTransformPoint(player.transform.position).z < -2 || !snow.IsIndoor) { throw new Exception("Cannot physically enter shop: " + player.transform.position); }
            CaptureCurrentView("docs/previews/" + SceneManager.GetActiveScene().name + "-shop-unity.png");
            for (int step = 0; step < 90; step++) { player.Move(Vector2.down,1f/60f); }
            shop.Refresh(); if (snow.IsIndoor) { throw new Exception("Shop exit did not resume outdoor weather"); }
            player.Teleport(saved,Quaternion.identity); camera.rotation = rotation;
        }

        private static void ReviewCircus(ThirdPersonPlayer player, OutdoorSnow snow)
        {
            var show = UnityEngine.Object.FindAnyObjectByType<CircusShow>();
            if (show.interior.activeSelf || show.music.isPlaying) { throw new Exception("Circus hall visible outside"); }
            var entry = UnityEngine.Object.FindObjectsByType<InteriorDoor>().First(x => x.enterIndoor);
            player.Teleport(entry.transform.position,Quaternion.identity); entry.Advance(true,1.3f); show.Refresh(.1f);
            if (player.transform.position.z > -22 || !snow.IsIndoor || show.OnArena || show.music.isPlaying) { throw new Exception("Must enter quiet foyer"); }
            Camera.main.transform.rotation = Quaternion.identity;
            for (int step = 0; step < 330; step++) { player.Move(Vector2.up,1f/60f); }
            show.Refresh(1f); if (!show.OnArena || !show.music.isPlaying) { throw new Exception("Cannot walk foyer to ring: " + player.transform.position); }
            player.Teleport(new Vector3(9.7f,.25f,.30f),Quaternion.identity); Camera.main.transform.rotation = Quaternion.Euler(0,90,0);
            for (int step = 0; step < 100; step++) { player.Move(Vector2.up,1f/60f); }
            if (player.transform.position.x < 14 || player.transform.position.y < 1) { throw new Exception("Seats blocked by invisible wall at " + player.transform.position); }
            var animals = show.interior.GetComponentsInChildren<MascotRig>();
            foreach (string id in new[] { "elephant", "tiger", "dog" }) { if (animals.Count(x => x.actorId == id) != 2) { throw new Exception("Missing animal " + id); } }
            show.AnimateLights(0); Quaternion aim = show.spotlights[0].rotation; show.AnimateLights(3);
            if (Quaternion.Angle(aim,show.spotlights[0].rotation) < 3) { throw new Exception("Spotlight not animated"); }
            Camera.main.transform.position = new Vector3(0,10.5f,-19.5f); Camera.main.transform.LookAt(new Vector3(0,4,0));
            CaptureCurrentView("docs/previews/circus-kosmos-auditorium-unity.png");
            if (UnityEngine.Object.FindObjectsByType<InteriorDoor>().Any(x => !x.enterIndoor))
            { throw new Exception("Circus exit interaction must be removed"); }
            var fountain = UnityEngine.Object.FindAnyObjectByType<FountainMotion>();
            fountain.Animate(0); float height = fountain.jets[0].localScale.y; fountain.Animate(1);
            if (Mathf.Abs(height - fountain.jets[0].localScale.y) < .1f) { throw new Exception("Fountain jets do not move"); }

        }
    }
}
