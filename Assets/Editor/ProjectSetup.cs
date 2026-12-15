using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using GameHackathon.Core;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        private const string Models = "Assets/Art/Models";
        private const string BaseScene = "Assets/Locations/DonbassArena/Scenes/donbass-arena-base.unity";
        private static readonly string[] Trees = { "oak", "maple", "birch", "pine", "spruce" };

        [Serializable]
        private sealed class TreePlacement
        {
            public string assetId;
            public float x, y, z, yaw, scale;
        }

        [Serializable]
        private sealed class Furniture
        {
            public string type;
            public float x, y, z, radius, pathClearance;
        }

        [Serializable]
        private sealed class WaterBody
        {
            public string id;
            public Vector2[] boundary;
            public float surfaceY;
        }

        [Serializable]
        private sealed class ParkLayout
        {
            public TreePlacement[] trees;
            public WaterBody[] waterBodies;
            public Furniture[] furniture;
        }

        [MenuItem("Game Hackathon/Initialize base project")]
        public static void Initialize()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            PlayerSettings.companyName = "GameHackathon";
            PlayerSettings.productName = "Game Hackathon";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gamehackathon.mobile");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.gamehackathon.mobile");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 2;
            QualitySettings.shadowDistance = 35f;
            QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
            QualitySettings.pixelLightCount = 1;

            ConfigureRenderPipeline();
            CreateArenaScene();
            if (File.Exists(MenuScene)) { UpdateArenaForCampaign(); ConfigureCampaignBuild(); }
            EditorSceneManager.OpenScene(BaseScene);
            AssetDatabase.SaveAssets();
            Debug.Log("PROJECT_SETUP_OK: base scenes, mobile settings and reusable park prefabs created");
        }

        private static void CreateEmptyScene(string path)
        {
            if (File.Exists(path))
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCameraAndLight(new Vector3(0f, 4f, -8f), new Vector3(0f, 1f, 0f));
            EditorSceneManager.SaveScene(scene, path);
        }

        [MenuItem("Game Hackathon/Rebuild Donbass Arena scene")]
        public static void RebuildArenaScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            CreateArenaScene(true);
        }

        private static void CreateArenaScene(bool overwrite = false)
        {
            const string scenePath = BaseScene;

            if (File.Exists(scenePath) && !overwrite)
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var locationRoot = new GameObject("donbass-arena-base");
            var prefabs = new Dictionary<string, GameObject>();

            foreach (string tree in Trees)
            {
                string path = $"{Models}/Trees/{tree}.obj";
                ConfigureModel(path);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                if (asset == null)
                {
                    throw new InvalidOperationException($"Missing tree model: {path}");
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                instance.name = tree;
                instance.isStatic = true;
                string prefabPath = $"Assets/Prefabs/Trees/{tree}.prefab";
                prefabs[tree] = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                UnityEngine.Object.DestroyImmediate(instance);
            }

            foreach (string model in new[] { "donbass_arena_1to1", "park_environment" })
            {
                string path = $"{Models}/DonbassArena/{model}.obj";
                ConfigureModel(path);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                if (asset == null)
                {
                    throw new InvalidOperationException($"Missing environment model: {path}");
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                instance.name = model;
                instance.transform.SetParent(locationRoot.transform);
                instance.isStatic = true;
                foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
                {
                    var collider = filter.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = filter.sharedMesh;
                }
            }

            var text = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Models}/DonbassArena/park_layout.json");
            ParkLayout layout = JsonUtility.FromJson<ParkLayout>(text.text);
            var treeRoot = new GameObject("Reusable tree instances");
            treeRoot.transform.SetParent(locationRoot.transform);

            foreach (TreePlacement placement in layout.trees)
            {
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[placement.assetId]);
                tree.transform.SetParent(treeRoot.transform);
                tree.transform.position = new Vector3(placement.x, placement.y, placement.z);
                tree.transform.rotation = Quaternion.Euler(0f, placement.yaw, 0f);
                tree.transform.localScale = Vector3.one * placement.scale;
                tree.isStatic = true;
            }

            CreateWaterBoundaries(layout);
            ConfigureNightSky();
            CreateSpinningBalls(locationRoot.transform);
            AddCameraAndLight(new Vector3(0f, 1.7f, -230f), new Vector3(0f, 22f, 0f));
            Camera.main.farClipPlane = 2000f;
            Camera.main.nearClipPlane = 0.1f;
            Camera.main.clearFlags = CameraClearFlags.Skybox;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.24f, .30f, .42f);
            var moonLight = GameObject.Find("Directional Light").GetComponent<Light>();
            moonLight.name = "Moon light";
            moonLight.transform.rotation = Quaternion.LookRotation(-new Vector3(.55f, .28f, 1f).normalized);
            moonLight.color = new Color(.57f, .69f, 1f);
            moonLight.intensity = .55f;
            CreateParkLighting(layout);
            CreatePlayerAndMusic();
            ConfigureArenaFeatures();
            ConvertSceneMaterials();
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SetLabels(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath), new[] { "donbass-arena-base" });
        }

        private static void CreatePlayerAndMusic()
        {
            var player = new GameObject("Player Male 190cm");
            player.layer = 2;
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.9f;
            controller.radius = .27f;
            controller.center = new Vector3(0f, .95f, 0f);
            controller.stepOffset = .25f;
            controller.skinWidth = .025f;
            player.transform.position = new Vector3(0f, .06f, -305f);
            var movement = player.AddComponent<ThirdPersonPlayer>();
            movement.view = Camera.main.transform;
            string directory = $"{Models}/Characters/Male190";
            string[] names = { "Torso", "Head", "LeftArm", "RightArm", "LeftLeg", "RightLeg" };
            Vector3[] pivots = {
                new Vector3(0, 1.02f, 0), new Vector3(0, 1.59f, 0),
                new Vector3(-.235f, 1.47f, 0), new Vector3(.235f, 1.47f, 0),
                new Vector3(-.105f, .98f, 0), new Vector3(.105f, .98f, 0)
            };
            var joints = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = $"{directory}/parts/{names[i]}.obj";
                ConfigureModel(path);
                var joint = new GameObject(names[i]).transform;
                joint.SetParent(player.transform, false);
                joint.localPosition = pivots[i];
                var model = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(path));
                model.transform.SetParent(joint, false);
                joints[i] = joint;
            }
            movement.leftArm = joints[2]; movement.rightArm = joints[3];
            movement.leftLeg = joints[4]; movement.rightLeg = joints[5];
            var follow = Camera.main.gameObject.AddComponent<ThirdPersonCamera>();
            follow.target = player.transform;
            follow.pitch = 8f;
            follow.Place();
            // Flat fallback below the visible park prevents falling through gaps between paths.
            var ground = new GameObject("Walkable ground");
            var box = ground.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -.11f, -50f);
            box.size = new Vector3(480f, .2f, 620f);
            PrefabUtility.SaveAsPrefabAsset(player, "Assets/Locations/DonbassArena/Prefabs/Male190Player.prefab");

            const string settingsPath = "Assets/Locations/DonbassArena/Data/DonbassArenaMusic.asset";
            var settings = AssetDatabase.LoadAssetAtPath<LocationMusicSettings>(settingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocationMusicSettings>();
                AssetDatabase.CreateAsset(settings, settingsPath);
            }
            var audioImporter = (AudioImporter)AssetImporter.GetAtPath("Assets/sounds/DonbassArena/once-more-metal.wav");
            AudioImporterSampleSettings audio = audioImporter.defaultSampleSettings;
            audio.loadType = AudioClipLoadType.Streaming;
            audio.compressionFormat = AudioCompressionFormat.Vorbis;
            audio.quality = .6f;
            audioImporter.defaultSampleSettings = audio;
            audioImporter.SaveAndReimport();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/sounds/DonbassArena/once-more-metal.wav");
            if (clip == null) { throw new InvalidOperationException("CC0 metal track missing"); }
            settings.instrumental = clip;
            settings.volume = .10f / 3f;
            settings.loop = true;
            EditorUtility.SetDirty(settings);
            var music = new GameObject("Location music", typeof(AudioSource));
            music.GetComponent<AudioSource>().playOnAwake = false;
            music.AddComponent<LocationMusic>().settings = settings;
        }

        private static void ConfigureRenderPipeline()
        {
            const string directory = "Assets/Settings";
            Directory.CreateDirectory(directory);
            AssetDatabase.Refresh();
            const string path = directory + "/MobileURP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, directory + "/MobileRenderer.asset");
                ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.msaaSampleCount = 2;
                pipeline.shadowDistance = 35f;
                pipeline.supportsHDR = false;
                AssetDatabase.CreateAsset(pipeline, path);
            }
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(directory + "/MobileRenderer.asset");
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (rendererData.postProcessData == null) { throw new InvalidOperationException("URP post-processing resources missing"); }
            var rendererSettings = new SerializedObject(rendererData);
            rendererSettings.FindProperty("m_CopyDepthMode").intValue = (int)CopyDepthMode.AfterOpaques;
            rendererSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rendererData);
            var pipelineSettings = new SerializedObject(pipeline);
            pipeline.supportsCameraDepthTexture = true;
            pipelineSettings.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
            pipelineSettings.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8;
            pipelineSettings.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            EditorUtility.SetDirty(pipeline);
        }

        private static void ConvertSceneMaterials()
        {
            Shader lit = Shader.Find("GameHackathon/Low Poly Night");
            if (lit == null) { throw new InvalidOperationException("URP low-poly shader missing"); }
            var converted = new Dictionary<Material, Material>();
            var palette = new Dictionary<string, Color>();
            foreach (string file in Directory.EnumerateFiles(Models, "*.mtl", SearchOption.AllDirectories))
            {
                string name = null;
                foreach (string line in File.ReadLines(file))
                {
                    if (line.StartsWith("newmtl ")) { name = line.Substring(7).Trim(); }
                    if (name != null && line.StartsWith("Kd "))
                    {
                        string[] values = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        palette[name] = new Color(float.Parse(values[1], CultureInfo.InvariantCulture),
                            float.Parse(values[2], CultureInfo.InvariantCulture),
                            float.Parse(values[3], CultureInfo.InvariantCulture));
                    }
                }
            }
            const string directory = "Assets/Art/Materials/LowPoly";
            Directory.CreateDirectory(directory);
            AssetDatabase.Refresh();
            foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                if (renderer is ParticleSystemRenderer || renderer.GetComponent<TextMesh>() != null) { continue; }
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material source = materials[i];
                    if (source.name == "TransitionSquare") { continue; }
                    if (source.shader.name == "GameHackathon/Stadium Beam" || source.shader.name == "GameHackathon/Window Glass") { continue; }

                    if (!converted.TryGetValue(source, out Material material))
                    {
                        Color color = palette.TryGetValue(source.name, out Color authored) ? authored
                            : source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor")
                            : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                        string path = directory + "/" + source.name.Replace(" (Instance)", "") + ".mat";
                        material = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (material == null)
                        {
                            material = new Material(lit);
                            AssetDatabase.CreateAsset(material, path);
                        }
                        material.shader = lit;
                        material.SetColor("_BaseColor", color);
                        material.SetColor("_AmbientColor", new Color(.48f, .56f, .72f));
                        material.SetFloat("_Cull", 0f);
                        if (source.name.StartsWith("StadiumGlow"))
                        {
                            material.SetColor("_EmissionColor", new Color(3f, 2.4f, 1.5f));
                        }
                        else if (source.name == "orange" || source.name == "orange_light")
                        {
                            material.SetColor("_EmissionColor", new Color(.32f, .09f, .015f));
                        }
                        else if (source.name.StartsWith("lamp_glass"))
                        {
                            material.EnableKeyword("_EMISSION");
                            material.SetColor("_EmissionColor", new Color(1f, .68f, .25f) * 2f);
                        }
                        EditorUtility.SetDirty(material);
                        converted[source] = material;
                    }
                    materials[i] = material;
                }
                renderer.sharedMaterials = materials;
                if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                EditorUtility.SetDirty(renderer);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] {
                "Assets/Prefabs/Trees", "Assets/Prefabs/SharedWinter", "Assets/Locations/DonbassArena/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        string materialPath = directory + "/" + materials[i].name + ".mat";
                        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                        if (material != null) { materials[i] = material; }
                    }
                    renderer.sharedMaterials = materials;
                if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                EditorUtility.SetDirty(renderer);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CreateWaterBoundaries(ParkLayout layout)
        {
            foreach (WaterBody body in layout.waterBodies)
            {
                var root = new GameObject("Water boundary - " + body.id);
                root.AddComponent<WaterBoundary>().waterBodyId = body.id;
                for (int i = 0; i < body.boundary.Length; i++)
                {
                    Vector2 a = body.boundary[i], b = body.boundary[(i + 1) % body.boundary.Length];
                    var wall = new GameObject("Invisible shoreline wall");
                    wall.transform.SetParent(root.transform);
                    wall.layer = 4;
                    wall.transform.position = new Vector3((a.x + b.x) * .5f,
                        body.surfaceY + 3f, (a.y + b.y) * .5f);
                    wall.transform.rotation = Quaternion.LookRotation(new Vector3(b.x - a.x, 0f, b.y - a.y));
                    var collider = wall.AddComponent<BoxCollider>();
                    collider.size = new Vector3(1f, 14f, Vector2.Distance(a, b) + 1f);
                    wall.isStatic = true;
                }
            }
        }

        private static void ConfigureArenaFeatures()
        {
            var old = GameObject.Find("Stadium lighting");
            if (old != null) { UnityEngine.Object.DestroyImmediate(old); }
            var root = new GameObject("Stadium lighting");
            const string glowPath = "Assets/Art/Materials/Environment/StadiumGlow.mat";
            var glow = AssetDatabase.LoadAssetAtPath<Material>(glowPath);
            if (glow == null)
            {
                glow = new Material(Shader.Find("GameHackathon/Low Poly Night"));
                AssetDatabase.CreateAsset(glow, glowPath);
            }
            glow.SetColor("_BaseColor", Color.white);
            glow.SetColor("_EmissionColor", new Color(3f, 2.4f, 1.5f));
            EditorUtility.SetDirty(glow);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12;
                var lamp = new GameObject("Facade floodlight", typeof(Light));
                lamp.transform.SetParent(root.transform);
                lamp.transform.position = new Vector3(142f * Mathf.Cos(angle), 1.6f, 117f * Mathf.Sin(angle));
                lamp.transform.LookAt(new Vector3(125f * Mathf.Cos(angle), 24f, 101f * Mathf.Sin(angle)));
                var light = lamp.GetComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(.5f, .72f, 1f);
                light.intensity = 22f; light.range = 65f; light.spotAngle = 65f;
                light.shadows = LightShadows.None;
            }
            foreach (float x in new[] { -90f, 90f })
            foreach (float z in new[] { -63f, 63f })
            {
                var lamp = new GameObject("Pitch floodlight", typeof(Light));
                lamp.transform.SetParent(root.transform);
                lamp.transform.position = new Vector3(x, 43f, z);
                lamp.transform.LookAt(new Vector3(-x * .15f, 0f, -z * .12f));
                var light = lamp.GetComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, .96f, .84f);
                light.intensity = 12000f; light.range = 190f;
                light.renderMode = LightRenderMode.ForcePixel;
                light.spotAngle = 65f; light.innerSpotAngle = 45f;
                light.shadows = LightShadows.None;
                CreateFloodlightBeam(lamp.transform);
                var fixture = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fixture.name = "Luminous floodlight fixture";
                fixture.transform.SetParent(root.transform);
                fixture.transform.SetPositionAndRotation(lamp.transform.position, lamp.transform.rotation);
                fixture.transform.localScale = new Vector3(3f, 1.2f, .35f);
                fixture.GetComponent<Renderer>().sharedMaterial = glow;
                UnityEngine.Object.DestroyImmediate(fixture.GetComponent<Collider>());
            }
            var entrance = UnityEngine.Object.FindAnyObjectByType<ArenaEntrance>();
            if (entrance == null) { entrance = new GameObject("Arena entrance").AddComponent<ArenaEntrance>(); }
            entrance.transform.position = new Vector3(0f, 1f, -111f);
            entrance.player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
            entrance.followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
        }

        private static void CreateFloodlightBeam(Transform lamp)
        {
            const string meshPath = "Assets/Art/Models/StadiumBeam.asset";
            const string materialPath = "Assets/Art/Materials/Environment/StadiumBeam.mat";
            float length = Vector3.Distance(lamp.position,
                new Vector3(-lamp.position.x * .15f, 0f, -lamp.position.z * .12f));
            float radius = length * Mathf.Tan(12f * Mathf.Deg2Rad);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Floodlight haze cone" };
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            const int sides = 48;
            var vertices = new Vector3[sides + 2];
            var triangles = new int[sides * 6];
            vertices[1] = new Vector3(0f, 0f, length);
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                vertices[i + 2] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, length);
                int next = (i + 1) % sides + 2, t = i * 6;
                triangles[t] = 0; triangles[t + 1] = next; triangles[t + 2] = i + 2;
                triangles[t + 3] = 1; triangles[t + 4] = i + 2; triangles[t + 5] = next;
            }
            mesh.Clear(); mesh.vertices = vertices; mesh.triangles = triangles;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("GameHackathon/Stadium Beam"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetColor("_BeamColor", new Color(1f, .96f, .78f));
            material.SetFloat("_BeamLength", length);
            material.SetFloat("_BeamRadius", radius);
            material.SetFloat("_Density", .012f);
            EditorUtility.SetDirty(material);
            var beam = new GameObject("Visible white gold floodlight beam", typeof(MeshFilter), typeof(MeshRenderer));
            beam.transform.SetParent(lamp, false);
            beam.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = beam.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void ConfigureModel(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;

            if (importer == null)
            {
                throw new InvalidOperationException($"No model importer for {path}");
            }

            importer.globalScale = 1f;
            importer.useFileScale = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 0f;
            importer.generateSecondaryUV = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        private static void ConfigureNightSky()
        {
            const string path = "Assets/Art/Materials/Environment/StarryNight.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("GameHackathon/Starry Night"));
                AssetDatabase.CreateAsset(material, path);
            }
            RenderSettings.skybox = material;
            RenderSettings.ambientMode = AmbientMode.Flat;
            EditorUtility.SetDirty(material);
        }

        private static void CreateSpinningBalls(Transform parent)
        {
            string path = $"{Models}/Props/football/football.obj";
            ConfigureModel(path);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var positions = new[] { new Vector3(0, 2.51f, -161),
                new Vector3(-15, 1.04f, -181), new Vector3(15, 1.04f, -181) };
            for (int i = 0; i < positions.Length; i++)
            {
                var ball = (GameObject)PrefabUtility.InstantiatePrefab(model);
                ball.name = $"Spinning football {i + 1}";
                ball.transform.SetParent(parent);
                ball.transform.position = positions[i];
                ball.transform.localScale = Vector3.one * (i == 0 ? 1.35f : .6f);
                ball.AddComponent<SpinDecoration>().degreesPerSecond = i == 0 ? 12f : 24f;
                var collider = ball.AddComponent<SphereCollider>();
                collider.radius = 1f;
            }
        }

        private static void CreateParkLighting(ParkLayout layout)
        {
            var root = new GameObject("Night park lighting");
            int candidate = 0, count = 0;
            foreach (Furniture item in layout.furniture)
            {
                if (item.type != "lamp" || item.z > -170 || Mathf.Abs(item.x) > 45) { continue; }
                if (candidate++ % 3 != 0 || count++ >= 12) { continue; }
                var lamp = new GameObject("Warm park lamp", typeof(Light));
                lamp.transform.SetParent(root.transform);
                lamp.transform.position = new Vector3(item.x, item.y, item.z);
                var light = lamp.GetComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, .72f, .38f);
                light.intensity = 3f;
                light.range = 24f;
                light.shadows = LightShadows.None;
            }
            foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (!material.name.StartsWith("lamp_glass") || !material.HasProperty("_EmissionColor"))
                    {
                        continue;
                    }
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", new Color(1f, .68f, .25f) * 2f);
                    EditorUtility.SetDirty(material);
                }
            }
        }

        private static void AddCameraAndLight(Vector3 position, Vector3 target)
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = position;
            cameraObject.transform.LookAt(target);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.68f, 0.78f, 0.85f);

            var lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = .7f;
            light.shadows = LightShadows.Hard;
        }

        public static void Validate()
        {
            var report = new List<string>();

            foreach (string tree in Trees)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Trees/{tree}.prefab");

                if (prefab == null || prefab.GetComponentsInChildren<MeshFilter>().Length == 0)
                {
                    throw new InvalidOperationException($"Invalid tree prefab: {tree}");
                }

                report.Add(tree);
                ValidateBounds(prefab, $"{Models}/Trees/{tree}.obj");
            }

            EditorSceneManager.OpenScene(BaseScene);
            var treeRoot = GameObject.Find("Reusable tree instances");

            if (treeRoot == null || treeRoot.transform.childCount != 281)
            {
                throw new InvalidOperationException("Park must contain 281 reusable tree instances");
            }

            foreach (Transform tree in treeRoot.transform)
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(tree.gameObject))
                {
                    throw new InvalidOperationException("Tree lost its prefab link");
                }
            }

            foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null || material.shader == null || material.shader.name.Contains("InternalError"))
                    {
                        throw new InvalidOperationException($"Missing material on {renderer.name}");
                    }
                }
            }

            if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset)
            {
                throw new InvalidOperationException("Project must use URP");
            }
            var water = UnityEngine.Object.FindObjectsByType<WaterBoundary>();
            if (water.Length != 3) { throw new InvalidOperationException("Three water barriers required"); }
            foreach (WaterBoundary waterBody in water)
            {
                if (waterBody.GetComponentsInChildren<Renderer>().Length != 0
                    || waterBody.GetComponentsInChildren<BoxCollider>().Length < 4)
                {
                    throw new InvalidOperationException("Water barriers must be invisible and continuous");
                }
            }
            if (RenderSettings.skybox == null || RenderSettings.skybox.shader.name != "GameHackathon/Starry Night")
            {
                throw new InvalidOperationException("Night sky is missing");
            }

            if (ShaderUtil.ShaderHasError(RenderSettings.skybox.shader))
            {
                throw new InvalidOperationException("Night sky shader has compilation errors");
            }

            EditorSceneManager.OpenScene(BaseScene);
            var player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
            if (player == null || Mathf.Abs(player.GetComponent<CharacterController>().height - 1.9f) > .001f
                || Camera.main.GetComponent<ThirdPersonCamera>().target != player.transform)
            {
                throw new InvalidOperationException("Player height or third person camera is invalid");
            }
            Bounds body = default;
            bool firstBody = true;
            foreach (Renderer renderer in player.GetComponentsInChildren<Renderer>())
            {
                if (firstBody) { body = renderer.bounds; firstBody = false; }
                else { body.Encapsulate(renderer.bounds); }
            }
            if (Mathf.Abs(body.size.y - 1.9f) > .005f)
            {
                throw new InvalidOperationException($"Character model must be 1.90 m: {body.size.y}");
            }
            if (UnityEngine.Object.FindAnyObjectByType<LocationMusic>()?.settings?.instrumental == null)
            {
                throw new InvalidOperationException("Location music settings missing");
            }
            Debug.Log($"PROJECT_VALIDATION_OK: {report.Count} tree prefabs, 281 instances, 1.90m player, camera, music settings and scene valid");
        }

        public static void ValidateMovement()
        {
            EditorSceneManager.OpenScene(BaseScene);
            var player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
            var controller = player.GetComponent<CharacterController>();
            Vector3 start = player.transform.position;
            Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right,
                new Vector2(1f, 1f) };
            foreach (bool sprint in new[] { false, true })
            foreach (Vector2 input in directions)
            {
                controller.enabled = false;
                player.transform.position = start;
                controller.enabled = true;
                Physics.SyncTransforms();
                for (int i = 0; i < 60; i++) { player.Move(input, 1f / 60f, sprint); }
                Vector3 travel = Vector3.ProjectOnPlane(player.transform.position - start, Vector3.up);
                Vector3 expected = new Vector3(input.normalized.x, 0f, input.normalized.y) * (sprint ? 7f : 4f);
                if (Vector3.Distance(travel, expected) > .12f || player.transform.position.y < -.1f)
                {
                    throw new InvalidOperationException($"Movement failed: {input}, travel={travel}");
                }
            }
            EditorSceneManager.OpenScene(BaseScene);
            player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
            for (int i = 0; i < 60; i++) { player.Move(Vector2.zero, 1f / 60f); }
            float baseline = player.transform.position.y;
            float apex = baseline;
            for (int i = 0; i < 150; i++)
            {
                player.Move(Vector2.zero, 1f / 60f, false, i == 0 || i == 15);
                apex = Mathf.Max(apex, player.transform.position.y);
            }
            if (apex - baseline < 1f || apex - baseline > 1.3f
                || Mathf.Abs(player.transform.position.y - baseline) > .1f)
            {
                throw new InvalidOperationException($"Jump/landing failed: height={apex - baseline}");
            }
            var balls = UnityEngine.Object.FindObjectsByType<SpinDecoration>();
            if (balls.Length != 3) { throw new InvalidOperationException("Expected three rotating balls"); }
            foreach (SpinDecoration ball in balls)
            {
                Quaternion before = ball.transform.rotation;
                ball.Advance(1f);
                if (Mathf.Abs(Quaternion.Angle(before, ball.transform.rotation) - ball.degreesPerSecond) > .1f)
                {
                    throw new InvalidOperationException("Football does not rotate correctly");
                }
            }
            EditorSceneManager.OpenScene(BaseScene);
            ValidateWaterBarriers();
            Debug.Log("PLAYER_MOVEMENT_OK: walk 4m/s, sprint 7m/s, diagonal clamp, jump/landing, no air jump; three balls rotate");
        }

        private static void ValidateWaterBarriers()
        {
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>(Models + "/DonbassArena/park_layout.json");
            ParkLayout layout = JsonUtility.FromJson<ParkLayout>(data.text);
            foreach (WaterBody body in layout.waterBodies)
            {
                Physics.SyncTransforms();
                foreach (Vector2 point in body.boundary)
                {
                    if (!Physics.CheckSphere(new Vector3(point.x, body.surfaceY + 1f, point.y),
                        .2f, 1 << 4, QueryTriggerInteraction.Ignore))
                    {
                        throw new InvalidOperationException("Gap in water barrier: " + body.id);
                    }
                }
                var player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
                var controller = player.GetComponent<CharacterController>();
                Vector2 a = body.boundary[0], b = body.boundary[1];
                Vector2 midpoint = (a + b) * .5f;
                Vector2 normal = new Vector2(-(b.y - a.y), b.x - a.x).normalized;
                controller.enabled = false;
                player.transform.position = new Vector3(midpoint.x + normal.x * 3f,
                    body.surfaceY + .15f, midpoint.y + normal.y * 3f);
                controller.enabled = true;
                Physics.SyncTransforms();
                for (int frame = 0; frame < 180; frame++)
                {
                    player.Move(-normal, 1f / 60f, true, frame == 30);
                }
                Vector2 result = new Vector2(player.transform.position.x, player.transform.position.z);
                if (Vector2.Dot(result - midpoint, normal) < .35f)
                {
                    throw new InvalidOperationException("Player entered water: " + body.id);
                }
                EditorSceneManager.OpenScene(BaseScene);
            }
            Debug.Log("WATER_BARRIERS_OK: all shoreline joints closed; running/jumping cannot cross three water boundaries");
        }

        public static void FinalizeRendering()
        {
            ConfigureRenderPipeline();
            EditorSceneManager.OpenScene(BaseScene);
            ConfigureArenaFeatures();
            ConvertSceneMaterials();
            RenderSettings.ambientLight = new Color(.24f, .30f, .42f);
            var moon = GameObject.Find("Moon light").GetComponent<Light>();
            moon.transform.rotation = Quaternion.LookRotation(-new Vector3(.55f, .28f, 1f).normalized);
            DynamicGI.UpdateEnvironment();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Validate();
            ValidateEntrance();
            CaptureBaseScene();
        }

        private static void ValidateEntrance()
        {
            var entrance = UnityEngine.Object.FindAnyObjectByType<ArenaEntrance>();
            entrance.player.Teleport(new Vector3(0f, .15f, -122f), Quaternion.identity);
            entrance.Advance(true, .6f);
            if (entrance.Progress < .45f) { throw new InvalidOperationException("Hold progress missing"); }
            entrance.Advance(false, .1f);
            if (entrance.Progress != 0f) { throw new InvalidOperationException("Hold release must reset progress"); }
            entrance.Advance(true, .6f);
            entrance.Advance(true, .7f);
            if (Vector3.Distance(entrance.player.transform.position, entrance.fieldCenter) > .01f)
            {
                throw new InvalidOperationException("Arena entrance did not teleport player to field centre");
            }
            Debug.Log("ARENA_ENTRANCE_OK: hold progress, release reset and centre-field teleport valid");
            EditorSceneManager.OpenScene(BaseScene);
        }

        public static void CheckAndCapture()
        {
            Validate();
            ValidateMovement();
            CaptureBaseScene();
        }

        public static void RefreshBaseScene()
        {
            Initialize();
            CreateArenaScene(true);
            AssetDatabase.SaveAssets();
            Validate();
            ValidateMovement();
            CaptureBaseScene();
        }

        private static void ValidateBounds(GameObject prefab, string objPath)
        {
            Bounds actual = prefab.GetComponentInChildren<Renderer>().bounds;
            Bounds expected = default;
            bool first = true;

            foreach (string line in File.ReadLines(objPath))
            {
                if (!line.StartsWith("v ", StringComparison.Ordinal))
                {
                    continue;
                }

                string[] values = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var vertex = new Vector3(
                    float.Parse(values[1], CultureInfo.InvariantCulture),
                    float.Parse(values[2], CultureInfo.InvariantCulture),
                    float.Parse(values[3], CultureInfo.InvariantCulture));

                if (first)
                {
                    expected = new Bounds(vertex, Vector3.zero);
                    first = false;
                }
                else
                {
                    expected.Encapsulate(vertex);
                }
            }

            if ((expected.min - actual.min).magnitude > 0.1f || (expected.max - actual.max).magnitude > 0.1f)
            {
                throw new InvalidOperationException($"Unity scale/axis mismatch in {objPath}");
            }
        }

        public static void FinalizeAndReview()
        {
            FinalizeRendering();
            RunPlayReview();
        }

        public static void RunPlayReview()
        {
            EditorSceneManager.OpenScene(BaseScene);
            bool previousEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            EnterPlayModeOptions previousOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            int frames = 0, phase = 0;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!EditorApplication.isPlaying) { return; }
                if (++frames < 90) { return; }
                try
                {
                    if (phase == 0)
                    {
                        CaptureCurrentView(Path.Combine(Path.GetTempPath(), "donbass-render-warmup.png"));
                        phase = 1; frames = 0;
                        return;
                    }
                    CaptureCurrentView(phase == 1 ? "docs/previews/donbass-arena-base-unity.png"
                        : phase == 2 ? "docs/previews/donbass-arena-field-unity.png"
                        : "docs/previews/donbass-arena-floodlights-unity.png");
                    if (phase++ == 1)
                    {
                        var entrance = UnityEngine.Object.FindAnyObjectByType<ArenaEntrance>();
                        entrance.player.Teleport(new Vector3(0, .15f, -122), Quaternion.identity);
                        entrance.Advance(true, 1.3f);
                        frames = 0;
                        return;
                    }
                    if (phase == 3)
                    {
                        Camera.main.GetComponent<ThirdPersonCamera>().enabled = false;
                        Camera.main.transform.position = new Vector3(0f, 24f, -28f);
                        Camera.main.transform.LookAt(new Vector3(0f, 16f, 15f));
                        Camera.main.fieldOfView = 75f;
                        frames = 0;
                        return;
                    }
                    EditorApplication.update -= tick;
                    EditorApplication.playModeStateChanged += state =>
                    {
                        if (state != PlayModeStateChange.EnteredEditMode) { return; }
                        EditorSettings.enterPlayModeOptionsEnabled = previousEnabled;
                        EditorSettings.enterPlayModeOptions = previousOptions;
                        Debug.Log("PLAY_REVIEW_OK: runtime exterior and centre-field views captured");
                        EditorApplication.Exit(0);
                    };
                    EditorApplication.isPlaying = false;
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    EditorApplication.Exit(1);
                }
            };
            EditorApplication.update += tick;
            EditorApplication.isPlaying = true;
        }

        public static void CaptureBaseScene()
        {
            EditorSceneManager.OpenScene(BaseScene);
            CaptureCurrentView("docs/previews/donbass-arena-base-unity.png");
        }

        private static void CaptureCurrentView(string path)
        {
            Camera camera = Camera.main;
            var target = new RenderTexture(1600, 900, 24);
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0f, 0f, 1600f, 900f), 0, 0);
            image.Apply();
            Directory.CreateDirectory("docs/previews");
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log("BASE_SCENE_CAPTURE_OK");
        }
    }
}
