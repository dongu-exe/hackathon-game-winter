using System;
using System.IO;
using GameHackathon.Core;
using UnityEditor;
using UnityEngine;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        [Serializable] private sealed class PlaygroundBox
        {
            public float x, y, z, width, height, depth;
        }

        [Serializable] private sealed class YugorskyDetails
        {
            public TreePlacement[] trees;
            public PlaygroundBox[] boxes;
            public Vector3[] lamps;
        }

        private static void AddYugorskyDetails(GameObject root)
        {
            var data = JsonUtility.FromJson<YugorskyDetails>(File.ReadAllText(Models + "/Details/yugorsky-layout.json"));
            foreach (int side in new[] { -1, 1 })
            {
                foreach (float z in new[] { -64f, -55f, -46f, -37f })
                {
                    Shared("park_bench", root.transform, new Vector3(side * 4.7f, 0, z), 1f, side * 90f);
                }
            }
            foreach (var position in data.lamps)
            {
                var lamp = Shared("park_lamp", root.transform, position);
                IlluminateLampGlass(lamp.GetComponent<MeshRenderer>());
                AddPointLight(position + Vector3.up * 3.78f, new Color(1f, .8f, .54f), 12f, 9f, lamp.transform);
            }
            foreach (var b in data.boxes)
            {
                var collider = root.AddComponent<BoxCollider>();
                collider.center = new Vector3(b.x, b.y, b.z);
                collider.size = new Vector3(b.width, b.height, b.depth);
            }
            foreach (var t in data.trees)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Trees/{t.assetId}.prefab");
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                tree.transform.localPosition = new Vector3(t.x, t.y, t.z);
                tree.transform.localRotation = Quaternion.Euler(0, t.yaw, 0);
                tree.transform.localScale = Vector3.one * t.scale;
                TreeObstacles.Add(tree, .27f);
            }
        }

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
                        Glow(-23, 7, -16, warm, 24, 12);
                        Glow(-2, 4.9f, -72, warm, 19, 9);
                        Glow(-29, 4, -11, cool, 13, 10);
                        Glow(10, 4, -19, cool, 19, 13);
                        Glow(15, 3, 0, warm, 20, 10);
                        Glow(-46, 5, -12, warm, 39, 15);
                        Glow(-35, 3, -23, warm, 16, 8);
                        Glow(-38, 6, 39, warm, 71, 16);
                        Glow(-46, 4, 44, cool, 30, 11);
                        Glow(-31, 4, 44, warm, 31, 11);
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
                        Glow(-3.6f, 13.8f, 41, new Color(1f, .87f, .68f), 72, 13);
                        Glow(3.4f, 10.3f, 47, cool, 46, 10);
                        Glow(2, 4, 39, warm, 37, 10);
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
                if (chapter == 2) { AddYugorskyDetails(root); }
                PrefabUtility.SaveAsPrefabAsset(root, folder + "/" + name + ".prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("WINTER_DETAILS_OK");
        }
    }
}
