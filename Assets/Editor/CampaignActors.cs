using System;
using System.Collections.Generic;
using System.IO;
using GameHackathon.Core;
using UnityEditor;
using UnityEngine;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        [Serializable] private sealed class JointPart { public string name, parent; public float[] pivot; }
        [Serializable] private sealed class ActorManifest { public string id, name; public JointPart[] parts; }
        private const string ActorPrefabs = "Assets/Prefabs/Mascots/";

        private static void BuildActorPrefabs(params string[] actors)
        {
            Directory.CreateDirectory(ActorPrefabs);
            if (actors.Length == 0)
            {
                actors = new[] { "mammoth", "elephant", "tiger", "dog", "trainer", "ugolyok",
                    "ded-moroz", "girl", "boy", "mother", "father", "grandmother", "traveller", "park-child", "football-child", "mammoth-child", "circus-child" };
            }
            foreach (string id in actors)
            {
                string folder = "Assets/Art/Models/Mascots/" + id;
                var manifest = JsonUtility.FromJson<ActorManifest>(File.ReadAllText(folder + "/rig.json"));
                var root = new GameObject(manifest.name);
                var joints = new Dictionary<string, Transform>();
                var positions = new Dictionary<string, Vector3>();
                foreach (var part in manifest.parts)
                {
                    var bone = new GameObject(part.name).transform;
                    Vector3 pivot = new Vector3(part.pivot[0], part.pivot[1], part.pivot[2]);
                    bone.SetParent(string.IsNullOrEmpty(part.parent) ? root.transform : joints[part.parent], false);
                    bone.localPosition = pivot - (string.IsNullOrEmpty(part.parent) ? Vector3.zero : positions[part.parent]);
                    joints[part.name] = bone; positions[part.name] = pivot;
                    string path = folder + "/parts/" + part.name + ".obj";
                    ConfigureModel(path);
                    var mesh = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    mesh.transform.SetParent(bone, false); mesh.transform.localPosition = Vector3.zero;
                }
                var rig = root.AddComponent<MascotRig>(); rig.actorId = id;
                rig.head = joints.GetValueOrDefault("Head"); rig.tail = joints.GetValueOrDefault("Tail");
                rig.legs = ActorJoints(joints, "Leg"); rig.shins = ActorJoints(joints, "Shin");
                rig.trunk = ActorJoints(joints, "Trunk"); rig.ears = ActorJoints(joints, "Ear"); rig.arms = ActorJoints(joints, "Arm");
                var collider = root.AddComponent<CapsuleCollider>();
                bool large = id == "mammoth" || id == "elephant";
                collider.height = large ? 2.8f : id == "tiger" ? 1f : id == "dog" ? .65f : 1.9f;
                collider.radius = large ? .82f : id == "tiger" ? .4f : .25f;
                collider.center = Vector3.up * collider.height * .5f;
                ConvertActorMaterials(root);
                PrefabUtility.SaveAsPrefabAsset(root, ActorPrefabs + id + ".prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Transform[] ActorJoints(Dictionary<string, Transform> joints, string prefix)
        {
            var result = new List<Transform>();
            foreach (var joint in joints) { if (joint.Key.StartsWith(prefix)) { result.Add(joint.Value); } }
            return result.ToArray();
        }

        private static void ConvertActorMaterials(GameObject root)
        {
            string actor = root.GetComponent<MascotRig>()?.actorId ?? root.name;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var source = mats[i]; string path = "Assets/Art/Materials/Winter/Actor_" + actor + "_" + source.name + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(Shader.Find("GameHackathon/Low Poly Night"));
                        material.SetColor("_BaseColor", source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color);
                        material.SetColor("_AmbientColor", new Color(.52f, .54f, .6f));
                        AssetDatabase.CreateAsset(material, path);
                    }
                    material.SetColor("_BaseColor", source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color);
                    EditorUtility.SetDirty(material);
                    mats[i] = material;
                }
                renderer.sharedMaterials = mats;
            }
        }

        private static GameObject Actor(string id, Transform parent, Vector3 position, float yaw = 0, float scale = 1)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + id + ".prefab"));
            instance.transform.SetParent(parent, false); instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            instance.transform.localScale = Vector3.one * scale;
            return instance;
        }

        private static void AddCircusAnimals()
        {
            var parent = GameObject.Find("circus_kosmos_interior").transform;
            Actor("trainer", parent, new Vector3(0, .22f, 4), 180);
            Actor("elephant", parent, new Vector3(-3.1f, .22f, 2.2f), -15, .85f);
            Actor("elephant", parent, new Vector3(3.1f, .22f, 2.2f), 15, .85f);
            Actor("tiger", parent, new Vector3(-4.2f, .22f, -1.8f), -12);
            Actor("tiger", parent, new Vector3(4.2f, .22f, -1.8f), 12);
            Actor("dog", parent, new Vector3(-1.9f, .22f, -3.4f), -15);
            Actor("dog", parent, new Vector3(1.9f, .22f, -3.4f), 15);
        }
    }
}
