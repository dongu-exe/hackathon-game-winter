using System;
using System.IO;
using GameHackathon.Core;
using UnityEditor;
using UnityEngine;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        [MenuItem("Game Hackathon/Build winter location details")]
        public static void BuildWinterDetails()
        {
            const string folder = "Assets/Prefabs/Adventure/Resources/Details";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            for (int chapter = 1; chapter < AdventureSave.Scenes.Length; chapter++)
            {
                string name = AdventureSave.Scenes[chapter];
                GameObject root = ImportCampaignModel("Details", name, null, false);
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    var palette = renderer.sharedMaterials;
                    for (int i = 0; i < palette.Length; i++)
                    {
                        string path = "Assets/Art/Materials/LowPoly/" + palette[i].name + ".mat";
                        palette[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (!palette[i]) { throw new InvalidOperationException("Missing " + path); }
                    }
                    renderer.sharedMaterials = palette;
                }

                var warm = new Color(1f, .74f, .48f);
                var cool = new Color(.56f, .78f, 1f);
                void Glow(float x, float y, float z, Color tint, float power, float radius)
                {
                    AddPointLight(new Vector3(x, y, z), tint, power, radius, root.transform);
                }
                switch (chapter)
                {
                    case 1:
                        Glow(0, 7, -119, warm, 55, 20);
                        foreach (int side in new[] { -1, 1 })
                        {
                            Glow(side*9, 4.6f, -100, warm, 32, 12);
                            Glow(side*26, 6, -99, cool, 46, 17);
                            Glow(side*15, 20, -113, cool, 170, 35);
                        }
                        break;
                    case 2:
                        Glow(-16, 5, -31, warm, 40, 14);
                        Glow(-24, 6, -25, cool, 56, 16);
                        Glow(-9, 4, -23, warm, 28, 12);
                        Glow(52, 4, -57, warm, 18, 10);
                        foreach (int z in new[] { -68, -48, -36 }) { Glow(0, 4.3f, z, warm, 15, 9); }
                        break;
                    case 3:
                        Glow(0, 3.5f, -30, warm, 23, 12);
                        foreach (int side in new[] { -1, 1 })
                        {
                            Glow(side*5.8f, 4.5f, -41, warm, 26, 12);
                            Glow(side*10, 14, -32, cool, 46, 18);
                        }
                        break;
                    case 4:
                        foreach (int side in new[] { -1, 1 })
                        {
                            Glow(side*5, 5, -16, warm, 45, 16);
                            Glow(side*7, 5, -4, cool, 41, 15);
                            Glow(side*5, 5, -43, cool, 26, 12);
                        }
                        Glow(0, 5, -30, warm, 22, 12);
                        break;
                }

                // Only solid supports at pedestrian height obstruct movement.
                void Post(float x, float z, float height, float width)
                {
                    var box = root.AddComponent<BoxCollider>();
                    box.size = new Vector3(width, height, width);
                    box.center = new Vector3(x, height / 2, z);
                }

                foreach (int side in new[] { -1, 1 })
                {
                    if (chapter == 1)
                    {
                        var wall = root.AddComponent<BoxCollider>();
                        wall.center = new Vector3(side * 27, 2.7f, -91.7f);
                        wall.size = new Vector3(16, 5.4f, .6f);
                    }
                    if (chapter == 2)
                    {
                        foreach (int z in new[] { -68, -48, -36 }) { Post(side * 3.85f, z, 4.3f, .5f); }
                    }
                    if (chapter == 3)
                    {
                        for (int i = 0; i < 4; i++) { Post(side * 6.9f, -55 + i * 7, 4.9f, .18f); }
                    }
                    if (chapter == 4)
                    {
                        for (int i = 0; i < 6; i++) { Post(side * 7.9f, -48 + i * 4, 7.25f, .22f); }
                        for (int i = 0; i < 5; i++) { Post(side * (3 + 4*i), 8, 6, .17f); }
                    }
                }
                if (chapter == 2)
                {
                    var rail = root.AddComponent<BoxCollider>();
                    rail.center = new Vector3(-22, .62f, -15.65f);
                    rail.size = new Vector3(28.2f, 1.24f, .22f);
                }
                PrefabUtility.SaveAsPrefabAsset(root, folder + "/" + name + ".prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("WINTER_DETAILS_OK");
        }
    }
}
