using System;
using System.Collections.Generic;
using System.IO;
using GameHackathon.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        private const string YugorskyScene = "Assets/Locations/YugorskyPark/Scenes/yugorsky-park.unity";
        private const string CircusScene = "Assets/Locations/CircusKosmos/Scenes/circus-kosmos.unity";
        private const string SquareScene = "Assets/Locations/CentralPark/Scenes/central-park.unity";
        private const string ForgedScene = "Assets/Locations/ForgedFiguresPark/Scenes/forged-figures-park.unity";
        private const string SharedPrefabs = "Assets/Prefabs/SharedWinter/";

        [Serializable] private sealed class FeaturePlacement
        {
            public float x, y, z, yaw, scale;
            public string text;
        }
        [Serializable] private sealed class CampaignLayout
        {
            public TreePlacement[] trees;
            public FeaturePlacement[] benches, lamps, mammoths, holidayTrees, labels;
            public WaterBody[] waterBodies;
        }

        [MenuItem("Game Hackathon/Build winter locations and menu")]
        public static void BuildCampaign()
        {
            foreach (string id in new[] { "YugorskyPark", "CircusKosmos", "CentralPark" })
            {
                foreach (string folder in new[] { "Scenes", "Data", "Prefabs" })
                { Directory.CreateDirectory($"Assets/Locations/{id}/{folder}"); }
                Directory.CreateDirectory("Assets/sounds/" + id);
            }
            Directory.CreateDirectory(SharedPrefabs);
            Directory.CreateDirectory("Assets/Art/Materials/Winter");
            AssetDatabase.Refresh();
            ConfigureRenderPipeline();
            ConfigureGameIcon();
            ConfigureLocationAudio();
            BuildActorPrefabs();
            CreateTravellerPrefab();
            BuildSharedFurniture();
            ConfigureTreeCollisions();
            foreach (string name in new[] { "bronze_mammoth", "holiday_spruce" })
            {
                var instance = ImportCampaignModel("SharedWinter", name, null, name != "snow_crown" && name != "holiday_spruce");
                PrefabUtility.SaveAsPrefabAsset(instance, SharedPrefabs + name + ".prefab");
                UnityEngine.Object.DestroyImmediate(instance);
            }
            CreateWinterLocation("YugorskyPark", YugorskyScene, 88, new Vector3(0, .25f, -74.4f));
            CreateWinterLocation("CircusKosmos", CircusScene, 78, new Vector3(0, .25f, -63.96f));
            CreateWinterLocation("CentralPark", SquareScene, 112, new Vector3(0, .25f, -68));
            UpdateArenaForCampaign();
            // Forged Figures Park is maintained by its author; preserve its scene and local assets.
            CreateApartments();
            CreateMainMenu();
            ConfigureCampaignBuild();
            AssetDatabase.SaveAssets();
            ValidateCampaign();
            EditorSceneManager.OpenScene(MenuScene);
            Debug.Log("CAMPAIGN_BUILD_OK: menu, five connected winter locations and indoor snow exclusion");
        }

        private static GameObject ImportCampaignModel(string folder, string name, Transform parent, bool collide = true)
        {
            string path = $"{Models}/{folder}/{name}.obj";
            ConfigureModel(path);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { throw new InvalidOperationException("Missing model " + path); }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            instance.name = name;
            if (parent != null) { instance.transform.SetParent(parent, false); }
            if (collide)
            {
                foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
                {
                    var collider = filter.gameObject.AddComponent<MeshCollider>(); collider.sharedMesh = filter.sharedMesh;
                }
            }
            return instance;
        }

        private static GameObject Shared(string name, Transform parent, Vector3 position, float scale = 1f, float yaw = 0f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(SharedPrefabs + name + ".prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            instance.transform.SetParent(parent);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            instance.transform.localScale = Vector3.one * scale;
            return instance;
        }

        private static void CreateWinterLocation(string id, string path, float half, Vector3 start)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject(id);
            if (id == "YugorskyPark") { ImportCampaignModel(id, "yugorsky_park", root.transform); }
            else if (id == "CircusKosmos")
            {
                ImportCampaignModel(id, "circus_kosmos_exterior", root.transform);
                ImportCampaignModel(id, "circus_kosmos_interior", root.transform);
                ImportCampaignModel(id, "circus_garden", root.transform);
            }
            else { ImportCampaignModel(id, "lenin_square_winter", root.transform); }
            ConfigureNightSky();
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.07f, .09f, .13f);
            RenderSettings.fogStartDistance = 100; RenderSettings.fogEndDistance = 330;
            AddCameraAndLight(start + Vector3.up * 2f, Vector3.zero);
            Camera.main.clearFlags = CameraClearFlags.Skybox;
            Camera.main.farClipPlane = 1200f; Camera.main.nearClipPlane = .1f;
            RenderSettings.ambientLight = new Color(.13f, .17f, .25f);
            var moon = GameObject.Find("Directional Light").GetComponent<Light>();
            moon.name = "Moon light"; moon.color = new Color(.57f, .69f, 1f); moon.intensity = .55f;
            moon.transform.rotation = Quaternion.LookRotation(-new Vector3(.55f, .28f, 1f).normalized);
            var player = CreateCampaignPlayer(start);
            var weather = CreateSnow(player.transform);
            var fallback = new GameObject("Safety ground below snow terrain").AddComponent<BoxCollider>();
            fallback.center = new Vector3(0, -.2f, 0); fallback.size = new Vector3(half * 2, .2f, half * 2);
            var layout = JsonUtility.FromJson<CampaignLayout>(File.ReadAllText($"{Models}/{id}/layout.json"));
            var treeRoot = new GameObject("Reusable winter tree instances").transform;
            treeRoot.SetParent(root.transform);
            foreach (var t in layout.trees)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Trees/{t.assetId}.prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.SetParent(treeRoot);
                instance.transform.SetPositionAndRotation(new Vector3(t.x, t.y, t.z), Quaternion.Euler(0, t.yaw, 0));
                instance.transform.localScale = Vector3.one * t.scale;
            }
            foreach (var p in layout.benches) { Shared("park_bench", root.transform, new Vector3(p.x, p.y + .08f, p.z), 1f, p.yaw); }
            int lampIndex = 0;
            foreach (var p in layout.lamps)
            {
                var lamp = Shared("park_lamp", root.transform, new Vector3(p.x, p.y + .08f, p.z));
                lampIndex++;
            }
            if (layout.mammoths != null)
            {
                foreach (var p in layout.mammoths) { Actor("mammoth", root.transform, new Vector3(p.x, .18f, p.z), p.yaw, p.scale); }
            }
            if (layout.holidayTrees != null)
            {
                foreach (var p in layout.holidayTrees)
                {
                    Shared("holiday_spruce", root.transform, new Vector3(p.x, .1f, p.z), p.scale);
                    AddPointLight(new Vector3(p.x, 3f, p.z), new Color(1f, .72f, .32f), 18f, 25f, root.transform);
                }
            }
            CreateWaterBoundaries(new ParkLayout { waterBodies = layout.waterBodies });
            if (id != "CircusKosmos") { CreateLocationMusic(id); }
            AddArrival(player, start, new Vector3(0, .25f, id == "CircusKosmos" ? 60 : 62.4f));
            if (id == "YugorskyPark")
            {
                AddPortal(player, new Vector3(6.4f, .25f, -72), "children-apartments", "Room3", "Квартира третьего ребёнка");
                AddPortal(player, new Vector3(6.4f, .25f, 70.4f), "children-apartments", "Room4", "Квартира четвёртого ребёнка");
            }
            else if (id == "CircusKosmos")
            {
                AddPortal(player, new Vector3(6.56f, .25f, -63.96f), "children-apartments", "Room4", "Квартира четвёртого ребёнка");
                AddPortal(player, new Vector3(39.36f, .25f, -59.04f), "central-park", "Arrival", "Центральный парк");
                AddInteriorDoor(player, weather, new Vector3(0, .7f, -31), new Vector3(0, .25f, -25), 0,
                    true, "Для входа в цирк зажмите E", 5f);
                AddInteriorDoor(player, weather, new Vector3(0, .16f, -25), new Vector3(0, .16f, -38), 180,
                    false, "Для выхода из цирка зажмите E", 3f);
                var gate = new GameObject("Invisible entrance transition gate").AddComponent<BoxCollider>();
                gate.center = new Vector3(0, 2.5f, -27.5f); gate.size = new Vector3(9f, 5f, .5f);

            }
            else
            {
                AddPortal(player, new Vector3(7.2f, .25f, -67.2f), "circus-kosmos", "Arrival", "Цирк «Космос»");
                AddPortal(player, new Vector3(7.2f, .25f, 67.2f), "children-apartments", "Room1", "Квартира первого ребёнка");
            }
            if (id == "YugorskyPark") { AddWalkInShop(player, weather, new Vector3(52, .03f, -51.2f)); }
            if (id == "CircusKosmos")
            {
                AddCircusAnimals();
                AddInteriorDoor(player, weather, new Vector3(0, .2f, -9.5f), new Vector3(0, .16f, -38), 180, false, "Выйти из цирка — зажмите E", 4.5f);
            }
            if (id == "CentralPark") { Actor("ded-moroz", root.transform, new Vector3(4, .25f, -18), 180); }
            ConvertSceneMaterials();
            ApplyWinterMaterials();
            RefineSnowAndPavement();
            AddPauseMenu();
            RefineNightAndLamps();
            if (id == "CircusKosmos") { ConfigureCircusShow(player, weather); }
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SetLabels(AssetDatabase.LoadAssetAtPath<SceneAsset>(path), new[] { id });
        }

        private static void CreateTravellerPrefab()
        {
            EditorSceneManager.OpenScene(ForgedScene);
            var original = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
            var copy = UnityEngine.Object.Instantiate(original.gameObject);
            copy.name = "Traveller";
            UpgradeTravellerVisual(copy);
            foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>())
            {
                if (behaviour != null && behaviour.GetType().Name == "ParkWalk")
                { UnityEngine.Object.DestroyImmediate(behaviour); }
            }
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.GetComponent<ThirdPersonPlayer>().view = null;
            Directory.CreateDirectory("Assets/Prefabs/Characters");
            PrefabUtility.SaveAsPrefabAsset(copy, "Assets/Prefabs/Characters/Traveller.prefab");
            UnityEngine.Object.DestroyImmediate(copy);
        }

        private static ThirdPersonPlayer CreateCampaignPlayer(Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Traveller.prefab");
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var player = root.GetComponent<ThirdPersonPlayer>();
            player.Teleport(position, Quaternion.identity);
            player.view = Camera.main.transform;
            var camera = (Camera.main.GetComponent<ThirdPersonCamera>() ?? Camera.main.gameObject.AddComponent<ThirdPersonCamera>());
            camera.target = player.transform; camera.pitch = 8; camera.Place();
            return player;
        }

        private static void AddPointLight(Vector3 position, Color color, float intensity, float range, Transform parent)
        {
            var light = new GameObject("Warm winter light", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(parent); light.transform.position = position;
            light.type = LightType.Point; light.color = color; light.intensity = intensity; light.range = range;
            light.shadows = LightShadows.None;
        }

        private static OutdoorSnow CreateSnow(Transform target)
        {
            var old = UnityEngine.Object.FindAnyObjectByType<OutdoorSnow>();
            if (old != null) { UnityEngine.Object.DestroyImmediate(old.gameObject); }
            var root = new GameObject("Outdoor snowfall — disabled indoors");
            root.transform.position = target.position + Vector3.up * 15f;
            var weather = root.AddComponent<OutdoorSnow>(); weather.target = target;
            var flakes = root.AddComponent<ParticleSystem>(); weather.flakes = flakes;
            flakes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = flakes.main;
            main.duration = 12f; main.loop = true; main.prewarm = true; main.startLifetime = 14f;
            main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(.035f, .095f);
            main.startColor = new Color(.94f, .97f, 1f, .88f); main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 2200; main.playOnAwake = false;
            var emission = flakes.emission; emission.rateOverTime = 110f;
            var shape = flakes.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34, 1, 34);
            var velocity = flakes.velocityOverLifetime; velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-.4f, .3f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.9f, -1.2f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.2f, .4f);
            const string path = "Assets/Art/Materials/Winter/Snowflakes.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("GameHackathon/Snowflake"));
                AssetDatabase.CreateAsset(material, path);
            }
            var renderer = flakes.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            return weather;
        }

        private static void AddSnowCrown(Transform tree)
        {
            if (tree.Find("snow_crown") != null) { return; }
            var renderers = tree.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) { return; }
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) { bounds.Encapsulate(renderer.bounds); }
            var cap = Shared("snow_crown", tree, new Vector3(bounds.center.x, bounds.max.y - bounds.size.y * .08f, bounds.center.z));
            cap.transform.localScale = new Vector3(bounds.size.x * .46f / tree.lossyScale.x,
                bounds.size.y * .12f / tree.lossyScale.y, bounds.size.z * .46f / tree.lossyScale.z);
        }

        private static void WorldLabel(string value, Vector3 position, float height, Transform parent)
        {
            var root = new GameObject(value, typeof(TextMesh)); root.transform.SetParent(parent);
            root.transform.position = position;
            var text = root.GetComponent<TextMesh>(); text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 48; text.characterSize = height / 4.8f; text.anchor = TextAnchor.MiddleCenter;
            text.color = new Color(.95f, .86f, .65f);
            root.GetComponent<Renderer>().sharedMaterial = text.font.material;
        }

        private static void AddPortal(ThirdPersonPlayer player, Vector3 position, string destination, string anchor, string title)
        {
            var old = GameObject.Find("Transition square — " + title);
            if (old != null) { UnityEngine.Object.DestroyImmediate(old); }
            var root = new GameObject("Transition square — " + title);
            root.transform.position = position;
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube); pad.name = "Temporary transition marker";
            pad.transform.SetParent(root.transform, false); pad.transform.localScale = new Vector3(1.6f, .08f, 1.6f);
            UnityEngine.Object.DestroyImmediate(pad.GetComponent<Collider>());
            const string path = "Assets/Art/Materials/Winter/TransitionSquare.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("GameHackathon/Low Poly Night"));
                material.SetColor("_BaseColor", new Color(.14f, .42f, .55f));
                material.SetColor("_EmissionColor", new Color(.07f, .32f, .45f));
                AssetDatabase.CreateAsset(material, path);
            }
            pad.GetComponent<Renderer>().sharedMaterial = material;
            var portal = root.AddComponent<LocationPortal>(); portal.player = player;
            portal.followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
            portal.destinationScene = destination; portal.destinationAnchor = anchor;
            portal.prompt = title + " — зажмите E"; portal.radius = 3.2f;
            // Destination is displayed in the interaction HUD; no floating text through buildings.
        }

        private static void AddArrival(ThirdPersonPlayer player, Vector3 first, Vector3 back)
        {
            var old = GameObject.Find("Location spawn anchors");
            if (old != null) { UnityEngine.Object.DestroyImmediate(old); }
            var arrival = new GameObject("Location spawn anchors").AddComponent<LocationArrival>();
            arrival.player = player; arrival.followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
            var a = new GameObject("Arrival").transform; a.SetParent(arrival.transform); a.position = first;
            var b = new GameObject("Return").transform; b.SetParent(arrival.transform); b.position = back;
            b.rotation = Quaternion.Euler(0, 180, 0); arrival.anchors = new[] { a, b };
        }

        private static void AddInteriorDoor(ThirdPersonPlayer player, OutdoorSnow weather, Vector3 position,
            Vector3 destination, float yaw, bool indoors, string prompt, float radius)
        {
            var old = GameObject.Find(prompt);
            if (old != null) { UnityEngine.Object.DestroyImmediate(old); }
            var door = new GameObject(prompt).AddComponent<InteriorDoor>(); door.transform.position = position;
            door.player = player; door.followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
            door.weather = weather; door.destination = destination; door.destinationYaw = yaw;
            door.enterIndoor = indoors; door.prompt = prompt; door.radius = radius;
        }

        private static void CreateLocationMusic(string id)
        {
            string path = $"Assets/Locations/{id}/Data/{id}Music.asset";
            var settings = AssetDatabase.LoadAssetAtPath<LocationMusicSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocationMusicSettings>();
                settings.volume = .025f; AssetDatabase.CreateAsset(settings, path);
            }
            if (id != "CircusKosmos")
            {
                settings.instrumental = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/DonbassArena/once-more-metal.wav");
                settings.volume = .10f / 3f; settings.loop = true;
            }
            settings.name = id + "Music"; EditorUtility.SetDirty(settings);
            new GameObject("Location music").AddComponent<LocationMusic>().settings = settings;
        }

        private static void ApplyWinterMaterials()
        {
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                if (renderer is ParticleSystemRenderer || renderer.GetComponent<TextMesh>() != null) { continue; }
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var original = materials[i];
                    if (original == null) { continue; }
                    string name = original.name.Replace(" (Instance)", "");
                    bool snow = name == "grass" || name == "grass_light" || name == "Grass";
                    bool pavement = name == "path" || name == "paving" || name == "Pavers";
                    if (!snow && !pavement)
                    {
                        if (name == "cp_light_gold" || name == "cp_light_ice" || name == "cp_sculpture")
                        {
                            original.SetColor("_EmissionColor", original.GetColor("_BaseColor") * (name == "cp_light_gold" ? 1.2f : name == "cp_sculpture" ? .32f : .8f));
                            EditorUtility.SetDirty(original);
                        }
                        continue;
                    }
                    string path = "Assets/Art/Materials/Winter/" + (snow ? "Snow_" : "Frost_") + name + ".mat";
                    var replacement = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (replacement == null)
                    {
                        replacement = new Material(original); AssetDatabase.CreateAsset(replacement, path);
                    }
                    Color color = snow ? new Color(.85f, .91f, .94f) : new Color(.62f, .69f, .73f);
                    if (replacement.HasProperty("_BaseColor")) { replacement.SetColor("_BaseColor", color); }
                    if (replacement.HasProperty("_Color")) { replacement.SetColor("_Color", color); }
                    if (replacement.HasProperty("_BaseMap")) { replacement.SetTexture("_BaseMap", Texture2D.whiteTexture); }
                    if (replacement.HasProperty("_MainTex")) { replacement.SetTexture("_MainTex", Texture2D.whiteTexture); }
                    EditorUtility.SetDirty(replacement); materials[i] = replacement;
                }
                renderer.sharedMaterials = materials;
                if (PrefabUtility.IsPartOfPrefabInstance(renderer)) { PrefabUtility.RecordPrefabInstancePropertyModifications(renderer); }
            }
        }

        private static void UpdateArenaForCampaign()
        {
            EditorSceneManager.OpenScene(BaseScene);
            ClearTransitionPads();
            var player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
            var oldPlayer = player;
            player = CreateCampaignPlayer(oldPlayer.transform.position);
            foreach (var interaction in UnityEngine.Object.FindObjectsByType<HoldInteraction>())
            { interaction.player = player; interaction.followCamera = Camera.main.GetComponent<ThirdPersonCamera>(); }
            UnityEngine.Object.DestroyImmediate(oldPlayer.gameObject);
            var weather = CreateSnow(player.transform);
            RemoveOldSnowCrowns();
            var entrance = UnityEngine.Object.FindAnyObjectByType<ArenaEntrance>();
            entrance.radius = 22f; entrance.holdSeconds = 1.2f; entrance.prompt = "Для входа на арену зажмите E";
            AddInteriorDoor(player, weather, new Vector3(0, .15f, -28), new Vector3(0, .15f, -122), 180,
                false, "Для выхода со стадиона зажмите E", 3.5f);
            AddPortal(player, new Vector3(12, .15f, -190), "children-apartments", "Room3", "Квартира третьего ребёнка");
            AddPortal(player, new Vector3(-12, .15f, -190), "children-apartments", "Room2", "Квартира второго ребёнка");
            AddArrival(player, new Vector3(0, .15f, -196), new Vector3(0, .15f, -196));
            player.Teleport(new Vector3(0, .15f, -196), Quaternion.identity);
            var mascot = GameObject.Find("Arena mascot — Ugolyok");
            if (mascot != null) { UnityEngine.Object.DestroyImmediate(mascot); }
            mascot = Actor("ugolyok", null, new Vector3(49, .15f, 6), 90); mascot.name = "Arena mascot — Ugolyok";
            ReplaceArenaFurniture();
            ApplyWinterMaterials();
            RefineSnowAndPavement();
            RefineNightAndLamps();
            AddPauseMenu();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        private static void UpdateForgedParkForWinter()
        {
            if (!File.Exists(ForgedScene)) { throw new InvalidOperationException("Teammate scene missing: " + ForgedScene); }
            EditorSceneManager.OpenScene(ForgedScene);
            ClearTransitionPads();
            var player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
            UpgradeTravellerVisual(player.gameObject);
            CreateSnow(player.transform);
            ReplaceForgedTrees();
            RefineForgedLawns();
            RemoveOldSnowCrowns();
            ApplyWinterMaterials();
            RefineSnowAndPavement();
            AddPauseMenu();
            Vector3 arrival = player.transform.position;
            AddArrival(player, arrival, arrival);
            AddPortal(player, arrival + new Vector3(5, 0, -4), "children-apartments", "Room2", "Квартира второго ребёнка");
            AddWalkInShop(player, UnityEngine.Object.FindAnyObjectByType<OutdoorSnow>(), new Vector3(48, .10f, -44));
            RefineNightAndLamps();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        private static void RemoveOldSnowCrowns()
        {
            GameObject crown;
            while ((crown = GameObject.Find("snow_crown")) != null) { UnityEngine.Object.DestroyImmediate(crown); }
        }

        private static void CreateMainMenu()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCameraAndLight(new Vector3(0, 2, -5), Vector3.zero);
            var menu = new GameObject("Winter main menu").AddComponent<MainMenuController>();
            Camera.main.gameObject.AddComponent<DisplaySettings>();
            menu.background = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/UI/winter-mine-menu.png");
            EditorSceneManager.SaveScene(scene, MenuScene);
        }

        private static void ConfigureCampaignBuild()
        {
            EditorBuildSettings.scenes = new[] {
                new EditorBuildSettingsScene(MenuScene, true), new EditorBuildSettingsScene(ApartmentScene, true), new EditorBuildSettingsScene(ForgedScene, true), new EditorBuildSettingsScene(BaseScene, true),
                new EditorBuildSettingsScene(YugorskyScene, true), new EditorBuildSettingsScene(CircusScene, true),
                new EditorBuildSettingsScene(SquareScene, true)
            };
        }

        public static void ValidateCampaign()
        {
            var enabled = new HashSet<string>();
            foreach (var scene in EditorBuildSettings.scenes) { if (scene.enabled) { enabled.Add(Path.GetFileNameWithoutExtension(scene.path)); } }
            if (EditorBuildSettings.scenes[0].path != MenuScene) { throw new InvalidOperationException("Menu must be first"); }
            foreach (string path in new[] { BaseScene, YugorskyScene, CircusScene, SquareScene, ForgedScene })
            {
                EditorSceneManager.OpenScene(path);
                var player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
                var weather = UnityEngine.Object.FindAnyObjectByType<OutdoorSnow>();
                if (player == null || weather == null || weather.target != player.transform) { throw new InvalidOperationException("Player/weather missing " + path); }
                bool backpack = false, cap = false;
                foreach (Transform part in player.GetComponentsInChildren<Transform>())
                { backpack |= part.name == "Рюкзак"; cap |= part.name == "Кепка"; }
                if (!backpack || !cap || player.leftArm == null || player.rightArm == null
                    || player.leftLeg == null || player.rightLeg == null || player.view != Camera.main.transform)
                { throw new InvalidOperationException("Shared park traveller or movement bindings missing " + path); }
                foreach (var portal in UnityEngine.Object.FindObjectsByType<LocationPortal>())
                {
                    if (!enabled.Contains(portal.destinationScene)) { throw new InvalidOperationException("Unreachable destination " + portal.destinationScene); }
                    player.Teleport(portal.transform.position, Quaternion.identity);
                    portal.Advance(true, .6f);
                    if (portal.Progress < .45f) { throw new InvalidOperationException("Hold progress missing"); }
                    portal.Advance(false, .01f);
                    if (portal.Progress != 0f) { throw new InvalidOperationException("Release must reset interaction"); }
                }
                weather.flakes.Play(); weather.flakes.Emit(12); weather.SetIndoors(true);
                if (weather.flakes.particleCount != 0 || weather.flakes.isEmitting) { throw new InvalidOperationException("Snow leaked indoors"); }
                weather.SetIndoors(false);
                if (!weather.flakes.isPlaying) { throw new InvalidOperationException("Outdoor snow did not resume"); }
                foreach (var wall in UnityEngine.Object.FindObjectsByType<WaterBoundary>())
                {
                    foreach (var collider in wall.GetComponentsInChildren<BoxCollider>())
                    {
                        if (collider.isTrigger || collider.size.y < 10) { throw new InvalidOperationException("Unsafe winter shoreline"); }
                    }
                }
            }
            EditorSceneManager.OpenScene(MenuScene);
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
            if (menu == null || menu.background == null) { throw new InvalidOperationException("Menu image missing"); }
            menu.ToggleSettings(); if (!menu.SettingsOpen) { throw new InvalidOperationException("Settings did not open"); }
            menu.ToggleSettings();
            Debug.Log("CAMPAIGN_VALIDATION_OK: five scenes, portal destinations, hold/release, snow indoors/outdoors and menu");
        }
    }
}
