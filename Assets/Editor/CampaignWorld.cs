using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        private const string ApartmentScene = "Assets/Locations/ChildrenApartments/Scenes/children-apartments.unity";
        private const string ForgedPrefabs = "Assets/Locations/ForgedFiguresPark/Prefabs/";

        private static void UpgradeTravellerVisual(GameObject root)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(root))
            { PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); }
            var children = new List<GameObject>(); foreach (Transform child in root.transform) { children.Add(child.gameObject); }
            foreach (var child in children) { UnityEngine.Object.DestroyImmediate(child); }
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + "traveller.prefab"));
            visual.name = "Traveller visual"; visual.transform.SetParent(root.transform, false);
            visual.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var rig = visual.GetComponent<MascotRig>(); var player = root.GetComponent<ThirdPersonPlayer>();
            player.leftArm = rig.arms.First(x => x.name == "ArmL"); player.rightArm = rig.arms.First(x => x.name == "ArmR");
            player.leftLeg = rig.legs.First(x => x.name == "LegL"); player.rightLeg = rig.legs.First(x => x.name == "LegR");
            foreach (Transform part in visual.GetComponentsInChildren<Transform>())
            { if (part.name == "Cap") { part.name = "Кепка"; } if (part.name == "Backpack") { part.name = "Рюкзак"; } }
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<CapsuleCollider>());
            UnityEngine.Object.DestroyImmediate(rig);
        }

        private static void ConfigureTreeCollisions()
        {
            float[] radii = { .48f, .36f, .24f, .32f, .38f };
            for (int i = 0; i < Trees.Length; i++)
            {
                string path = "Assets/Prefabs/Trees/" + Trees[i] + ".prefab";
                var tree = PrefabUtility.LoadPrefabContents(path);
                TreeObstacles.Add(tree, radii[i]);
                PrefabUtility.SaveAsPrefabAsset(tree, path); PrefabUtility.UnloadPrefabContents(tree);
            }
        }

        private static void BuildSharedFurniture()
        {
            foreach (var pair in new[] { ("Bench", "park_bench"), ("Light", "park_lamp") })
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ForgedPrefabs + pair.Item1 + ".prefab");
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                copy.name = pair.Item2;
                PrefabUtility.SaveAsPrefabAsset(copy, SharedPrefabs + pair.Item2 + ".prefab");
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        private static void ReplaceForgedTrees()
        {
            var trees = GameObject.Find("Деревья"); if (trees == null) { return; }
            var old = new List<Transform>(); foreach (Transform t in trees.transform) { old.Add(t); }
            int i = 0;
            foreach (var tree in old)
            {
                Vector3 p = tree.position; Quaternion q = tree.rotation;
                var bounds = tree.GetComponentInChildren<Renderer>().bounds;
                string id = Trees[i++ % Trees.Length];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trees/" + id + ".prefab");
                var next = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                next.transform.SetParent(trees.transform); next.transform.SetPositionAndRotation(p, q);
                var renderer = next.GetComponentInChildren<Renderer>();
                float height = renderer.bounds.size.y;
                next.transform.localScale = Vector3.one * Mathf.Clamp(bounds.size.y / Mathf.Max(.1f, height), .35f, .8f);
                UnityEngine.Object.DestroyImmediate(tree.gameObject);
            }
        }

        private static void ReplaceArenaFurniture()
        {
            var old = GameObject.Find("Shared park furniture"); if (old != null) { UnityEngine.Object.DestroyImmediate(old); }
            var root = new GameObject("Shared park furniture");
            var layout = JsonUtility.FromJson<ParkLayout>(File.ReadAllText(Models + "/DonbassArena/park_layout.json"));
            foreach (var item in layout.furniture)
            {
                var instance = Shared(item.type == "bench" ? "park_bench" : "park_lamp", root.transform,
                    new Vector3(item.x, item.type == "lamp" ? item.y - 4.65f : 0, item.z));
                // Base is anchored by the generated terrain, not by the top-of-lantern Y value.
                foreach (var collider in UnityEngine.Object.FindObjectsByType<MeshCollider>())
                {
                    if (AssetDatabase.GetAssetPath(collider.sharedMesh).EndsWith("/DonbassArena/park_environment.obj") && collider.Raycast(new Ray(instance.transform.position + Vector3.up * 30, Vector3.down), out RaycastHit hit, 70))
                    { instance.transform.position = hit.point; break; }
                }
            }
            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>())
            { if (light.gameObject.name == "Warm park lamp") { UnityEngine.Object.DestroyImmediate(light.gameObject); } }
        }

        private static void RefineNightAndLamps()
        {
            ConfigureNightSky(); Camera.main.clearFlags = CameraClearFlags.Skybox;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.18f, .21f, .30f);
            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>())
            { if (light.type == LightType.Directional) { light.intensity = .34f; } }
            var seen = new HashSet<Material>();
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !seen.Add(material) || !material.HasProperty("_AmbientColor") || material.name.StartsWith("Indoor_")) { continue; }
                    material.SetColor("_AmbientColor", new Color(.27f, .30f, .38f)); EditorUtility.SetDirty(material);
                }
            }
            var old = GameObject.Find("Warm lamp lighting"); if (old != null) { UnityEngine.Object.DestroyImmediate(old); }
            var root = new GameObject("Warm lamp lighting");
            var lampRenderers = UnityEngine.Object.FindObjectsByType<Renderer>().Where(x => x.gameObject.name == "Light" || x.gameObject.name == "park_lamp").ToArray();
            var sources = new HashSet<Transform>();
            foreach (var renderer in lampRenderers)
            {
                IlluminateLampGlass(renderer);
                Transform lamp = renderer.transform;
                if (!sources.Add(lamp)) { continue; }
                Vector3 top = new Vector3(renderer.bounds.center.x, renderer.bounds.max.y - .30f, renderer.bounds.center.z);
                var spot = new GameObject("Warm lantern spotlight", typeof(Light)); spot.transform.SetParent(root.transform);
                spot.transform.position = top; spot.transform.rotation = Quaternion.LookRotation(Vector3.down);
                var light = spot.GetComponent<Light>(); light.type = LightType.Spot; light.color = new Color(1f, .81f, .48f);
                light.intensity = 75f; light.range = 13f; light.spotAngle = 110; light.innerSpotAngle = 58;
                light.renderMode = LightRenderMode.ForcePixel; light.shadows = LightShadows.None;
                AddLanternBeam(spot.transform);
                AddPointLight(top, new Color(1f, .72f, .35f), 1.8f, 4f, root.transform);
            }
        }

        private static void IlluminateLampGlass(Renderer renderer)
        {
            var filter = renderer.GetComponent<MeshFilter>(); if (filter == null) { return; }
            const string path = "Assets/Art/Models/IlluminatedForgedLamp.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(ForgedPrefabs + "Light.prefab").GetComponent<MeshFilter>().sharedMesh;
                mesh = UnityEngine.Object.Instantiate(source); mesh.name = "Forged lantern with emissive glass";
                var vertices = source.vertices; var glass = new List<int>();
                mesh.subMeshCount = source.subMeshCount + 1;
                for (int sub = 0; sub < source.subMeshCount; sub++)
                {
                    var solid = new List<int>(); var triangles = source.GetTriangles(sub);
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        float y = (vertices[triangles[i]].y + vertices[triangles[i+1]].y + vertices[triangles[i+2]].y) / 3;
                        var target = y > 3.5f && y < 4.12f ? glass : solid;
                        target.Add(triangles[i]); target.Add(triangles[i+1]); target.Add(triangles[i+2]);
                    }
                    mesh.SetTriangles(solid, sub);
                }
                mesh.SetTriangles(glass, source.subMeshCount); AssetDatabase.CreateAsset(mesh, path);
            }
            filter.sharedMesh = mesh;
            var glow = CircusMaterial("LanternGlassGlow", new Color(1f, .86f, .56f));
            glow.SetColor("_EmissionColor", new Color(3f, 2.2f, 1.1f)); EditorUtility.SetDirty(glow);
            var materials = renderer.sharedMaterials.Take(2).ToList(); materials.Add(glow); renderer.sharedMaterials = materials.ToArray();
            if (PrefabUtility.IsPartOfPrefabInstance(renderer))
            { PrefabUtility.RecordPrefabInstancePropertyModifications(renderer); PrefabUtility.RecordPrefabInstancePropertyModifications(filter); }
        }

        private static void AddLanternBeam(Transform lamp)
        {
            const string meshPath = "Assets/Art/Models/LanternBeam.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Short lantern haze" }; const int n = 20;
                var v = new Vector3[n + 2]; var t = new int[n * 6]; v[1] = Vector3.forward * 5.2f;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n; v[i + 2] = new Vector3(Mathf.Cos(a) * 5.6f, Mathf.Sin(a) * 5.6f, 5.2f);
                    int next = (i + 1) % n + 2, k = i * 6;
                    t[k] = 0; t[k + 1] = next; t[k + 2] = i + 2; t[k + 3] = 1; t[k + 4] = i + 2; t[k + 5] = next;
                }
                mesh.vertices = v; mesh.triangles = t; mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, meshPath);
            }
            const string path = "Assets/Art/Materials/Winter/LanternHaze.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("GameHackathon/Stadium Beam")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BeamColor", new Color(1f, .78f, .38f)); mat.SetFloat("_BeamLength", 5.2f);
            mat.SetFloat("_BeamRadius", 5.6f); mat.SetFloat("_Density", .006f); EditorUtility.SetDirty(mat);
            var beam = new GameObject("Warm visible lantern shaft", typeof(MeshFilter), typeof(MeshRenderer));
            beam.transform.SetParent(lamp, false); beam.GetComponent<MeshFilter>().sharedMesh = mesh;
            beam.GetComponent<MeshRenderer>().sharedMaterial = mat; beam.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject Primitive(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool collide = true)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name; obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position; obj.transform.localScale = scale; obj.GetComponent<Renderer>().sharedMaterial = material;
            if (!collide) { UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>()); } return obj;
        }

        private static Material ShopGlass()
        {
            const string path = "Assets/Art/Materials/Winter/ShopWindow.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("GameHackathon/Window Glass")); AssetDatabase.CreateAsset(material, path); }
            return material;
        }

        private static void AddWalkInShop(ThirdPersonPlayer player, OutdoorSnow weather, Vector3 position)
        {
            var old = GameObject.Find("Walk-in park shop"); if (old != null) { UnityEngine.Object.DestroyImmediate(old); }
            var root = ImportCampaignModel("Shops", "park-shop", null); root.name = "Walk-in park shop"; root.transform.position = position;
            var region = root.AddComponent<ShopInterior>(); region.player = player; region.weather = weather;
            region.followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
            for (int i = -1; i <= 1; i += 2)
            { Primitive("Transparent shop window", root.transform, new Vector3(i * 3, 1.72f, -3.50f), new Vector3(3.83f, 2.0f, .035f), ShopGlass()); }
            var hinge = new GameObject("Shop door hinge").transform; hinge.SetParent(root.transform, false); hinge.localPosition = new Vector3(-.92f, 0, -3.5f);
            var wood = CircusMaterial("ShopDoorWood", new Color(.30f, .19f, .10f));
            Primitive("Door bottom rail", hinge, new Vector3(.92f, .25f, 0), new Vector3(1.84f, .5f, .13f), wood);
            Primitive("Door top rail", hinge, new Vector3(.92f, 2.65f, 0), new Vector3(1.84f, .13f, .13f), wood);
            foreach (float x in new[] { .04f, 1.80f }) { Primitive("Door side rail", hinge, new Vector3(x, 1.55f, 0), new Vector3(.10f, 2.18f, .13f), wood); }
            Primitive("Transparent swinging door pane", hinge, new Vector3(.92f, 1.55f, 0), new Vector3(1.65f, 2.05f, .04f), ShopGlass());
            Primitive("Brass door handle", hinge, new Vector3(1.55f, 1.3f, -.15f), new Vector3(.06f, .35f, .05f), CircusMaterial("ShopBrass", new Color(.64f, .46f, .16f)));
            var door = new GameObject("Press E to open shop door").AddComponent<ShopDoor>(); door.transform.SetParent(root.transform, false);
            door.transform.localPosition = new Vector3(0, .1f, -3.5f); door.leaf = hinge; door.player = player;
            AddPointLight(position + new Vector3(0, 2.65f, .4f), new Color(1f, .81f, .52f), 12, 9, root.transform);
            Primitive("Store ceiling light", root.transform, new Vector3(0, 3.08f, .4f), new Vector3(1.7f, .06f, .4f), CircusMaterial("ShopCeilingGlow", new Color(.95f, .80f, .52f)), false);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var original = materials[i]; if (original.shader.name == "GameHackathon/Window Glass") { continue; }
                    Color color = original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") : original.color;
                    materials[i] = CircusMaterial("Store_" + original.name, color);
                    materials[i].SetColor("_AmbientColor", new Color(.2f,.19f,.17f));
                }
                renderer.sharedMaterials = materials;
            }
        }

        private static void ConfigureLocationAudio()
        {
            Directory.CreateDirectory("Assets/Prefabs/Shared/Resources"); AssetDatabase.Refresh();
            const string path = "Assets/Prefabs/Shared/Resources/LocationAudio.asset";
            var audio = AssetDatabase.LoadAssetAtPath<LocationAudioLibrary>(path);
            if (audio == null) { audio = ScriptableObject.CreateInstance<LocationAudioLibrary>(); AssetDatabase.CreateAsset(audio, path); }
            audio.outdoor = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/DonbassArena/once-more-metal.wav");
            audio.crowd = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/DonbassArena/stadium-crowd.mp3");
            if (audio.outdoor == null || audio.crowd == null) { throw new InvalidOperationException("Location audio is missing"); }
            foreach (var clip in new[] { audio.outdoor, audio.crowd })
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                var settings = importer.defaultSampleSettings; settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = .6f;
                importer.defaultSampleSettings = settings; importer.SaveAndReimport();
            }
            audio.outdoorVolume = .10f / 3f; audio.crowdVolume = .18f; EditorUtility.SetDirty(audio);
        }

        private static void CreateApartments()
        {
            Directory.CreateDirectory("Assets/Locations/ChildrenApartments/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCameraAndLight(new Vector3(3, 2.3f, -2.7f), Vector3.up);
            var moon = GameObject.Find("Directional Light"); UnityEngine.Object.DestroyImmediate(moon);
            RenderSettings.ambientLight = new Color(.13f, .12f, .14f); RenderSettings.fog = false;
            Camera.main.backgroundColor = new Color(.025f, .04f, .08f); Camera.main.farClipPlane = 45;
            var player = CreateCampaignPlayer(new Vector3(1.9f, .1f, -.5f)); var weather = CreateSnow(player.transform); weather.startIndoors = true; weather.SetIndoors(true);
            var story = new GameObject("Four Christmas wishes").AddComponent<ApartmentStory>(); story.player = player; story.followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
            story.rooms = new GameObject[4]; story.gifts = new Transform[4]; story.children = new Transform[4]; story.exits = new LocationPortal[4];
            var arrival = new GameObject("Apartment arrival anchors").AddComponent<LocationArrival>(); arrival.player = player;
            arrival.followCamera = Camera.main.GetComponent<ThirdPersonCamera>(); arrival.indoor = true;
            var anchors = new List<Transform>(); string[] destinations = { "forged-figures-park", "donbass-arena-base", "yugorsky-park", "circus-kosmos" };
            for (int i = 0; i < 4; i++)
            {
                Vector3 origin = new Vector3(i * 60, 0, 0);
                var room = ImportCampaignModel("Apartments", "apartment-" + (i + 1), null); room.transform.position = origin; story.rooms[i] = room;
                var anchor = new GameObject("Room" + (i + 1)).transform; anchor.position = origin + new Vector3(1.9f, .1f, -.5f); anchors.Add(anchor);
                if (i == 0) { var start = new GameObject("Arrival").transform; start.position = anchor.position; anchors.Add(start); }
                story.children[i] = Actor(i % 2 == 0 ? "girl" : "boy", room.transform, origin + new Vector3(0, .57f, .5f), 0, .62f).transform;
                Actor("ded-moroz", room.transform, origin + new Vector3(-1.1f, .04f, -.9f), 160, .88f);
                if (i == 0) { Actor("grandmother", room.transform, origin + new Vector3(1.8f, .03f, .2f), 20, .87f); }
                else if (i == 2)
                {
                    Vector3[] positions = { new Vector3(-2, .02f, .8f), new Vector3(-1.2f, .02f, 1.6f), new Vector3(1.2f, .02f, 1.6f), new Vector3(2, .02f, .8f) };
                    for (int j = 0; j < 4; j++) { Actor(j == 0 ? "girl" : "boy", room.transform, origin + positions[j], 0, .56f + j * .025f); }
                    Actor("mother", room.transform, origin + new Vector3(3.7f, .03f, -.7f), 15, .95f);
                }
                else
                {
                    Actor("mother", room.transform, origin + new Vector3(-1.8f, .03f, 1.5f), 0, .94f);
                    Actor("father", room.transform, origin + new Vector3(2.9f, .03f, .45f), 10);
                }
                var gift = Primitive("Gift handed to child", room.transform, new Vector3(-1, 1, -.55f), new Vector3(.35f, .28f, .3f), CircusMaterial("Gift" + i, new[] { Color.red, new Color(.25f,.6f,.7f), new Color(.7f,.5f,.2f), new Color(.55f,.3f,.6f) }[i]), false);
                story.gifts[i] = gift.transform;
                foreach (var collider in story.children[i].GetComponentsInChildren<Collider>()) { collider.enabled = false; }
                AddPortal(player, origin + new Vector3(2.4f, .1f, -2.1f), destinations[i], "Arrival", new[] { "Парк кованых фигур", "Донбасс Арена", "Югорский парк", "Цирк «Космос»" }[i]);
                story.exits[i] = UnityEngine.Object.FindObjectsByType<LocationPortal>().First(x => x.transform.position.x > origin.x && x.transform.position.x < origin.x + 5);
                story.exits[i].transform.SetParent(room.transform, true); story.exits[i].radius = 1.4f;
                float intensity = new[] { 1.8f, 10f, 6f, 5f }[i];
                AddPointLight(origin + new Vector3(i == 0 ? -2.7f : 0, i == 0 ? 1.65f : 2.8f, i == 0 ? .9f : 0), new Color(1f, .81f, .59f), intensity, 11, room.transform);
                AddPointLight(origin + new Vector3(1.1f, 2.4f, -1.4f), new Color(1f, .86f, .69f), i == 0 ? 1.2f : 2f, 6, room.transform);
                AddApartmentGarlands(room.transform, i);
                Primitive("Apartment transparent window", room.transform, new Vector3(0, 2.1f, -(i == 0 ? 7 : i == 1 ? 8 : i == 2 ? 8.5f : 9) * .5f), new Vector3(i == 0 ? 3.5f : 5, 1.8f, .04f), ShopGlass());
            }
            arrival.anchors = anchors.ToArray(); ConvertSceneMaterials();
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var original = materials[i]; if (!original.HasProperty("_AmbientColor")) { continue; }
                    string materialPath = "Assets/Art/Materials/Winter/Apartment_" + original.name + ".mat";
                    var copy = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (copy == null) { copy = new Material(original); AssetDatabase.CreateAsset(copy, materialPath); }
                    copy.SetColor("_AmbientColor", new Color(.26f, .24f, .23f)); EditorUtility.SetDirty(copy); materials[i] = copy;
                }
                renderer.sharedMaterials = materials;
            }
            AddPauseMenu(); EditorSceneManager.SaveScene(scene, ApartmentScene);
        }

        private static void AddApartmentGarlands(Transform room, int index)
        {
            var animation = room.gameObject.AddComponent<GarlandLights>(); var lamps = new List<Light>();
            foreach (var filter in room.GetComponentsInChildren<MeshFilter>())
            {
                // OBJ groups share a mesh; emissive bulb materials are animated independently below.
                foreach (var renderer in filter.GetComponents<Renderer>())
                {
                    foreach (var material in renderer.sharedMaterials)
                    { if (material.name.Contains(new[] { "light", "bulb2", "bulb3", "bulb4" }[index])) { animation.sourceMaterials.Add(material); } }
                }
            }
            Vector3 tree = new Vector3(-(index == 0 ? 8 : index == 1 ? 10 : index == 2 ? 11 : 9) * .5f + 1.35f, 1.4f, -(index == 0 ? 7 : index == 1 ? 8 : index == 2 ? 8.5f : 9) * .5f + 1.5f);
            for (int j = 0; j < 3; j++)
            {
                var lamp = new GameObject("Working fairy lights", typeof(Light)); lamp.transform.SetParent(room, false); lamp.transform.localPosition = tree + new Vector3(j * .17f, j * .25f, 0);
                var light = lamp.GetComponent<Light>(); light.type = LightType.Point;
                light.color = new[] { new Color(1f,.68f,.24f), new Color(.25f,.7f,1f), new Color(1f,.2f,.15f), new Color(.6f,.35f,1f) }[index];
                light.range = 3.2f; light.intensity = .7f; lamps.Add(light);
            }
            animation.lights = lamps.ToArray(); animation.phase = index * 1.3f;
            animation.bulbToken = "apartment-" + (index + 1) + "_" + new[] { "light", "bulb2", "bulb3", "bulb4" }[index];
        }
    }
}
