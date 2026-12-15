using System.IO;
using GameHackathon.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        [MenuItem("Game Hackathon/Rebuild adventure props")]
        public static void BuildAdventureProps()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { return; }
            var previous = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            const string folder = "Assets/Prefabs/Adventure/";
            const string path = folder + "Resources/AdventureKit.asset";
            Directory.CreateDirectory(folder + "Resources");
            AssetDatabase.Refresh();
            BuildActorPrefabs("boy", "girl");
            var kit = AssetDatabase.LoadAssetAtPath<AdventureKit>(path);
            if (kit == null)
            {
                kit = ScriptableObject.CreateInstance<AdventureKit>();
                AssetDatabase.CreateAsset(kit, path);
            }
            kit.boy = AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + "boy.prefab").GetComponent<MascotRig>();
            kit.girl = AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + "girl.prefab").GetComponent<MascotRig>();
            kit.goalkeeper = AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + "ugolyok.prefab").GetComponent<MascotRig>();
            kit.accent = CircusMaterial("AdventureGold", new Color(1, .66f, .13f));
            kit.accent.SetColor("_EmissionColor", new Color(.6f, .26f, .04f));
            kit.prizes = new GameObject[4];
            kit.prizes[2] = AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + "mammoth.prefab");
            foreach (var (index, directory, name) in new[] {
                (0, "Props/wishes", "keyring"), (1, "Props/football", "football"), (3, "Props/wishes", "club") })
            {
                var model = ImportCampaignModel(directory, name, null, false);
                ConvertActorMaterials(model);
                kit.prizes[index] = PrefabUtility.SaveAsPrefabAsset(model, folder + name + ".prefab");
                Object.DestroyImmediate(model);
            }
            AddWalkInShop(null, null, Vector3.zero);
            var shop = Object.FindAnyObjectByType<ShopInterior>();
            kit.shop = PrefabUtility.SaveAsPrefabAsset(shop.gameObject, folder + "Shop.prefab");
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (previous.Length > 0 && !string.IsNullOrEmpty(previous[0].path))
            {
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
            Debug.Log("ADVENTURE_PROPS_OK");
        }
    }
}
