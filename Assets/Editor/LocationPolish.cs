using System;
using System.IO;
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

        public static void ApplyAndReviewLocationPolish()
        {
            ApplyLocationPolish();
            ReviewCampaign();
        }
    }
}
