using System;
using System.IO;
using System.Linq;
using GameHackathon.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        private const string StoryScene = "Assets/Scenes/StoryCutscene.unity";
        private static void CreateStoryCutscene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Cutscene camera").AddComponent<Camera>(); camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            camera.gameObject.AddComponent<AudioListener>();
            new GameObject("Video story").AddComponent<StoryVideo>();
            EditorSceneManager.SaveScene(scene, StoryScene);
        }
        public static void PrepareDelivery()
        {
            AssetDatabase.Refresh();
            BuildActorPrefabs("park-child", "football-child", "mammoth-child", "circus-child");
            var kit = AssetDatabase.LoadAssetAtPath<AdventureKit>("Assets/Prefabs/Adventure/Resources/AdventureKit.asset");
            kit.children = new[] { "park-child", "football-child", "mammoth-child", "circus-child" }
                .Select(id => AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + id + ".prefab").GetComponent<MascotRig>()).ToArray();
            EditorUtility.SetDirty(kit);
            CreateStoryCutscene();
            foreach (string scene in new[] { ForgedScene, BaseScene, YugorskyScene, CircusScene, SquareScene })
            {
                EditorSceneManager.OpenScene(scene);
                foreach (var portal in UnityEngine.Object.FindObjectsByType<LocationPortal>())
                { if (portal.destinationScene == "children-apartments") { portal.destinationScene = "StoryCutscene"; } }
                if (scene == CircusScene)
                {
                    var show = UnityEngine.Object.FindAnyObjectByType<CircusShow>();
                    show.music.pitch = 1.12f;
                    show.music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/CircusKosmos/circus-waltz-kevin-macleod.mp3");
                }
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            }
            EditorSceneManager.OpenScene(MenuScene);
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
            string folder = "Assets/Art/Textures/Concepts/";
            menu.slides = new[] { "lenin-square-winter-night", "menu-arena", "menu-forged-park", "menu-river", "menu-boulevard" }
                .Select(id => AssetDatabase.LoadAssetAtPath<Texture2D>(folder + id + ".png")).ToArray();
            if (menu.slides.Any(x => x == null)) { throw new Exception("All five menu backgrounds are required"); }
            menu.background = menu.slides[0]; EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            foreach (string folderToRemove in new[] { "Assets/Locations/ChildrenApartments", "Assets/Art/Models/Apartments" })
            { if (AssetDatabase.IsValidFolder(folderToRemove)) { AssetDatabase.DeleteAsset(folderToRemove); } }
            PlayerSettings.productName = "Донецк в деталях";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.donguexe.donetskdetails");
            ConfigureGameIcon();
            EditorBuildSettings.scenes = new[] { MenuScene, StoryScene, ForgedScene, BaseScene, YugorskyScene, CircusScene, SquareScene }
                .Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("DELIVERY_SETUP_OK: video story, four matching children, " + menu.slides.Length + " menu slides, title and icon");
        }
        public static void PrepareAndReviewDelivery() { PrepareDelivery(); AdventureReview.Run(); }
        public static void PrepareAndReviewDeliveryVisuals() { PrepareDelivery(); ReviewDeliveryVisuals(); }
        public static void PrepareVisualsAndBuildWindows() { PrepareDelivery(); ReviewDeliveryVisuals(); BuildWindowsDelivery(); }
        public static void ReviewDeliveryVisuals()
        {
            EditorSceneManager.OpenScene(BaseScene);
            var camera = Camera.main;
            ShaderUtil.allowAsyncCompilation = false;
            AddPointLight(new Vector3(45.5f, 3.2f, -5.5f), new Color(1f, .85f, .64f), 12, 8, null);
            foreach (string id in new[] { "park-child", "football-child", "mammoth-child", "circus-child" })
            {
                var actor = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + id + ".prefab"));
                actor.transform.SetPositionAndRotation(new Vector3(48, .08f, -4), Quaternion.Euler(0, 90, 0));
                actor.transform.localScale = Vector3.one * (.59f + .026f * Array.IndexOf(new[] { "park-child", "football-child", "mammoth-child", "circus-child" }, id));
                actor.GetComponent<MascotRig>().Pose(0);
                camera.transform.position = new Vector3(44.8f, 1.15f, -5.2f);
                camera.transform.LookAt(new Vector3(48, .82f, -4)); camera.fieldOfView = 30;
                CaptureCurrentView(Path.Combine(Path.GetTempPath(), "donetsk-preview-warmup.png"));
                CaptureCurrentView("docs/previews/" + id + "-ingame.png");
                float faceY = .08f + 1.74f * actor.transform.localScale.x;
                camera.transform.position = new Vector3(46.4f, faceY + .06f, -4.5f);
                camera.transform.LookAt(new Vector3(48, faceY, -4)); camera.fieldOfView = 22;
                CaptureCurrentView("docs/previews/" + id + "-face.png");
                UnityEngine.Object.DestroyImmediate(actor);
            }
            Debug.Log("DELIVERY_VISUALS_OK: four child silhouettes and faces in arena lighting");
        }
        private static void ValidateDelivery()
        {
            string[] images = { "lenin-square-winter-night", "menu-arena", "menu-forged-park", "menu-river", "menu-boulevard" };
            foreach (string image in images)
            { if (!File.Exists("Assets/Art/Textures/Concepts/" + image + ".png")) { throw new Exception("Missing menu slide: " + image); } }
            foreach (string movie in StoryVideo.Wishes.Concat(new[] { "Ded-Moroz-3D-v3.mp4" }))
            { if (!File.Exists("Assets/StreamingAssets/Cutscenes/" + movie)) { throw new Exception("Missing cutscene: " + movie); } }
            if (EditorBuildSettings.scenes.Length != 7 || PlayerSettings.productName != "Донецк в деталях")
            { throw new Exception("Release scenes or game title are not configured"); }
        }
        public static void BuildWindowsDelivery()
        {
            ValidateDelivery();
            Directory.CreateDirectory("Builds/Windows");
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
                target = BuildTarget.StandaloneWindows64, locationPathName = "Builds/Windows/DonetskInDetails.exe" });
            if (result.summary.result != BuildResult.Succeeded) { throw new Exception("Windows build failed: " + result.summary.result); }
            Debug.Log("WINDOWS_BUILD_OK: " + result.summary.totalSize);
        }
        public static void BuildLinuxDelivery()
        {
            ConfigureGameIcon();
            ValidateDelivery();
            Directory.CreateDirectory("Builds/Linux");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
                target = BuildTarget.StandaloneLinux64, locationPathName = "Builds/Linux/DonetskInDetails.x86_64" });
            if (result.summary.result != BuildResult.Succeeded) { throw new Exception("Linux build failed: " + result.summary.result); }
            Debug.Log("LINUX_BUILD_OK: " + result.summary.totalSize);
        }
        public static void BuildAndroidDelivery()
        {
            ConfigureGameIcon();
            ValidateDelivery();
            Directory.CreateDirectory("Builds/Android");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.buildAppBundle = false;
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
                target = BuildTarget.Android, locationPathName = "Builds/Android/DonetskInDetails.apk" });
            if (result.summary.result != BuildResult.Succeeded) { throw new Exception("Android build failed: " + result.summary.result); }
            Debug.Log("ANDROID_BUILD_OK: " + result.summary.totalSize);
        }
    }
}
