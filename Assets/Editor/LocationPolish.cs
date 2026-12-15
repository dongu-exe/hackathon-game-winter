using System;
using System.IO;
using System.Linq;
using GameHackathon.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        [MenuItem("Game Hackathon/Apply requested location polish")]
        public static void ApplyLocationPolish()
        {
            AssetDatabase.Refresh();
            ConfigureLocationAudio();
            foreach (string id in new[] { "DonbassArena", "YugorskyPark", "CircusKosmos", "CentralPark" })
            {
                var music = AssetDatabase.LoadAssetAtPath<LocationMusicSettings>($"Assets/Locations/{id}/Data/{id}Music.asset");
                if (music == null) { throw new InvalidOperationException("Missing music settings: " + id); }
                music.volume = .08f; EditorUtility.SetDirty(music);
            }
            foreach (string id in new[] { "keyring", "football", "mammoth", "circus-club" })
            {
                var clip = Resources.Load<AudioClip>("RewardSounds/" + id);
                if (clip == null || clip.length < .5f) { throw new InvalidOperationException("Missing reward cue: " + id); }
            }

            EditorSceneManager.OpenScene(BaseScene);
            var arrival = UnityEngine.Object.FindAnyObjectByType<LocationArrival>();
            Vector3 position = new Vector3(0, .15f, -125);
            foreach (var anchor in arrival.anchors) { anchor.SetPositionAndRotation(position, Quaternion.identity); }
            arrival.player.Teleport(position, Quaternion.identity);
            arrival.followCamera.yaw = 0; arrival.followCamera.Place();
            var entrance = UnityEngine.Object.FindAnyObjectByType<ArenaEntrance>();
            if (Vector3.Distance(position, entrance.transform.position) > entrance.radius)
            { throw new InvalidOperationException("Arena spawn must be within reach of entrance"); }
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorSceneManager.OpenScene(CircusScene);
            var old = GameObject.Find("circus_kosmos_exterior");
            var parent = old.transform.parent;
            UnityEngine.Object.DestroyImmediate(old);
            var exterior = ImportCampaignModel("CircusKosmos", "circus_kosmos_exterior", parent);
            foreach (var renderer in exterior.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string name = materials[i].name;
                    materials[i] = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/LowPoly/" + name + ".mat");
                    if (materials[i] == null) { throw new InvalidOperationException("Missing exterior material: " + name); }
                }
                renderer.sharedMaterials = materials;
            }
            if (File.ReadAllText("SourceAssets/models/CircusKosmos/circus_kosmos_exterior.bbmodel").Contains("Circus poster"))
            { throw new InvalidOperationException("Circus blue posters still present"); }
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("LOCATION_POLISH_OK: entrance spawn, 8% music, four reward sounds, no circus blue posters");
        }

        public static void ApplyActorConsistency()
        {
            AssetDatabase.Refresh();
            foreach (string scene in new[] { ForgedScene, BaseScene, YugorskyScene, CircusScene, SquareScene, ApartmentScene })
            {
                EditorSceneManager.OpenScene(scene);
                var player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
                bool consistent = player.transform.Find("Traveller visual") != null &&
                    player.GetComponentsInChildren<MeshFilter>().All(x => AssetDatabase.GetAssetPath(x.sharedMesh).StartsWith("Assets/Art/Models/Mascots/traveller/parts/"));
                if (!consistent) { UpgradeTravellerVisual(player.gameObject); }
                if (scene == BaseScene)
                {
                    var mascots = UnityEngine.Object.FindObjectsByType<MascotRig>().Where(x => x.actorId == "ugolyok").ToArray();
                    if (mascots.Length != 1) { throw new InvalidOperationException("Arena must have exactly one Ugolyok"); }
                    var mascot = mascots[0];
                    mascot.transform.SetPositionAndRotation(new Vector3(52, .08f, 0), Quaternion.Euler(0, 90, 0));
                    var keeper = mascot.GetComponent<MascotGoalkeeper>() ?? mascot.gameObject.AddComponent<MascotGoalkeeper>();
                    keeper.rig = mascot;
                }
                if (scene == CircusScene)
                {
                    foreach (var door in UnityEngine.Object.FindObjectsByType<InteriorDoor>())
                    { if (!door.enterIndoor) { UnityEngine.Object.DestroyImmediate(door.gameObject); } }
                    var garden = GameObject.Find("circus_garden");
                    var parent = garden.transform.parent; UnityEngine.Object.DestroyImmediate(garden);
                    garden = ImportCampaignModel("CircusKosmos", "circus_garden", parent);
                    foreach (var renderer in garden.GetComponentsInChildren<Renderer>())
                    {
                        var materials = renderer.sharedMaterials;
                        for (int n = 0; n < materials.Length; n++)
                        { materials[n] = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/LowPoly/" + materials[n].name + ".mat"); }
                        renderer.sharedMaterials = materials;
                    }
                    AddCircusFountains();
                }
                EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
            var kit = AssetDatabase.LoadAssetAtPath<AdventureKit>("Assets/Prefabs/Adventure/Resources/AdventureKit.asset");
            kit.goalkeeper = AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + "ugolyok.prefab").GetComponent<MascotRig>();
            EditorUtility.SetDirty(kit); AssetDatabase.SaveAssets();
            Debug.Log("ACTOR_CONSISTENCY_OK: six scenes share detailed traveller; Ugolyok goalkeeper; moving fountains; no circus exits");
        }

        private static void AddCircusFountains()
        {
            var old = GameObject.Find("Animated circus fountains");
            if (old != null) { UnityEngine.Object.DestroyImmediate(old); }
            var root = new GameObject("Animated circus fountains").transform;
            foreach (float x in new[] { -14.76f, 14.76f })
            {
                var fountain = new GameObject("Moving fountain jets").AddComponent<FountainMotion>();
                fountain.transform.SetParent(root); fountain.transform.position = new Vector3(x, .43f, -43.46f);
                fountain.jets = new Transform[12];
                for (int i = 0; i < fountain.jets.Length; i++)
                {
                    float angle = i * Mathf.PI * 2 / 12;
                    var jet = GameObject.CreatePrimitive(PrimitiveType.Cylinder); jet.name = "Animated water jet";
                    UnityEngine.Object.DestroyImmediate(jet.GetComponent<Collider>());
                    jet.transform.SetParent(fountain.transform, false);
                    jet.transform.localPosition = new Vector3(Mathf.Cos(angle) * 2.255f, 0, Mathf.Sin(angle) * 2.255f);
                    jet.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/LowPoly/cp_jet.mat");
                    fountain.jets[i] = jet.transform;
                }
                fountain.Animate(0);
            }
        }

        public static void ReviewActorVisuals()
        {
            EditorSceneManager.OpenScene(BaseScene);
            var goalkeeper = UnityEngine.Object.FindAnyObjectByType<MascotGoalkeeper>();
            goalkeeper.SendMessage("Awake"); goalkeeper.TakeControl();
            var camera = Camera.main;
            camera.transform.position = new Vector3(46.5f, 2.1f, -3.2f);
            camera.transform.LookAt(new Vector3(52, 1, 0)); camera.fieldOfView = 32;
            AddPointLight(new Vector3(49.5f, 3.2f, -1.5f), new Color(1f, .85f, .64f), 12, 8, null);
            goalkeeper.Guard(0, 0, 0);
            CaptureCurrentView("docs/previews/ugolyok-goalkeeper-guard.png");
            goalkeeper.Dive(0, 2.5f, .4f);
            CaptureCurrentView("docs/previews/ugolyok-goalkeeper-jump.png");
            Debug.Log("GOALKEEPER_VISUALS_OK");
        }

        public static void ApplyAndReviewActors()
        {
            ApplyActorConsistency();
            AdventureReview.Run();
        }

        public static void ApplyAndReviewLocationPolish()
        {
            ApplyLocationPolish();
            ReviewCampaign();
        }
    }
}
