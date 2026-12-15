using System;
using System.Collections.Generic;
using System.IO;
using GameHackathon.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        private static void ClearTransitionPads()
        {
            foreach (var portal in UnityEngine.Object.FindObjectsByType<LocationPortal>())
            { UnityEngine.Object.DestroyImmediate(portal.gameObject); }
        }

        private static void AddPauseMenu()
        {
            if (Camera.main.GetComponent<DisplaySettings>() == null) { Camera.main.gameObject.AddComponent<DisplaySettings>(); }
            if (UnityEngine.Object.FindAnyObjectByType<InGameMenu>() == null)
            { new GameObject("Pause menu — Esc").AddComponent<InGameMenu>(); }
        }

        private static void RefineForgedLawns()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/ForgedFiguresPark/Lawns.obj");
            var mesh = asset.GetComponentInChildren<MeshFilter>().sharedMesh;
            var lawns = GameObject.Find("Lawns");
            if (lawns == null) { throw new InvalidOperationException("Forged park lawn missing"); }
            lawns.GetComponent<MeshFilter>().sharedMesh = mesh;
            var collider = lawns.GetComponent<MeshCollider>();
            if (collider == null) { collider = lawns.AddComponent<MeshCollider>(); }
            collider.sharedMesh = mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(lawns.GetComponent<MeshFilter>());
            var trees = GameObject.Find("Деревья");
            if (trees != null)
            {
                foreach (Transform tree in trees.transform)
                {
                    var anchor = tree.GetComponent<GroundAnchor>();
                    if (anchor == null) { anchor = tree.gameObject.AddComponent<GroundAnchor>(); anchor.originalHeight = tree.position.y; }
                    if (collider.Raycast(new Ray(tree.position + Vector3.up * 30, Vector3.down), out RaycastHit hit, 60))
                    { tree.position = new Vector3(tree.position.x, anchor.originalHeight + Mathf.Max(0, hit.point.y), tree.position.z); }
                }
            }
            const string prefabPath = "Assets/Locations/ForgedFiguresPark/Prefabs/Lawns.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            prefab.GetComponent<MeshFilter>().sharedMesh = mesh;
            PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath); PrefabUtility.UnloadPrefabContents(prefab);
        }

        private static void ConfigureCircusShow(ThirdPersonPlayer player, OutdoorSnow weather)
        {
            var show = new GameObject("Kosmos performance and indoor visibility").AddComponent<CircusShow>();
            show.player = player; show.weather = weather;
            show.followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
            show.interior = GameObject.Find("circus_kosmos_interior");
            show.music = show.gameObject.AddComponent<AudioSource>();
            show.music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/CircusKosmos/super-circus-kevin-macleod.mp3");
            const string settingsPath = "Assets/Locations/CircusKosmos/Data/CircusKosmosMusic.asset";
            var settings = AssetDatabase.LoadAssetAtPath<LocationMusicSettings>(settingsPath);
            if (settings == null)
            { settings = ScriptableObject.CreateInstance<LocationMusicSettings>(); AssetDatabase.CreateAsset(settings, settingsPath); }
            settings.instrumental = show.music.clip; settings.volume = .08f; settings.loop = true;
            show.settings = settings; EditorUtility.SetDirty(settings);

            show.music.loop = true; show.music.playOnAwake = false; show.music.volume = 0f;
            show.music.spatialBlend = 0f;
            var spots = new List<Transform>();
            Color[] colors = { new Color(.22f, .43f, 1f), new Color(1f, .18f, .4f),
                new Color(.5f, .23f, 1f), new Color(1f, .87f, .52f), new Color(.18f, .85f, .65f), new Color(.25f, .64f, 1f) };
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI * 2f / 6f;
                var lamp = new GameObject("Moving circus spotlight " + (i + 1), typeof(Light));
                lamp.transform.SetParent(show.interior.transform);
                lamp.transform.position = new Vector3(Mathf.Cos(angle) * 9.8f, 14.5f, Mathf.Sin(angle) * 9.8f);
                lamp.transform.rotation = Quaternion.LookRotation(Vector3.up * .2f - lamp.transform.position);
                var light = lamp.GetComponent<Light>(); light.type = LightType.Spot;
                light.color = colors[i]; light.intensity = 140f; light.range = 29f;
                light.spotAngle = 30; light.innerSpotAngle = 19; light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForcePixel;
                var housing = GameObject.CreatePrimitive(PrimitiveType.Cube); housing.name = "Moving head housing";
                housing.transform.SetParent(lamp.transform, false); housing.transform.localScale = new Vector3(.65f, .65f, .8f);
                UnityEngine.Object.DestroyImmediate(housing.GetComponent<Collider>());
                housing.GetComponent<Renderer>().sharedMaterial = CircusMaterial("ShowHousing", new Color(.025f, .03f, .035f));
                AddCircusBeam(lamp.transform, colors[i], i);
                spots.Add(lamp.transform);
            }
            show.spotlights = spots.ToArray();
            AddPointLight(new Vector3(0, 7, 0), new Color(1f, .84f, .59f), 12f, 22f, show.interior.transform);
            foreach (float x in new[] { -9f, 0f, 9f })
            { AddPointLight(new Vector3(x, 3.2f, -24.8f), new Color(1f, .82f, .56f), 7f, 10f, show.interior.transform); }
            foreach (var renderer in show.interior.GetComponentsInChildren<Renderer>())
            {
                if (renderer.sharedMaterial != null && renderer.sharedMaterial.shader.name == "GameHackathon/Stadium Beam") { continue; }
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var original = materials[i]; if (original == null) { continue; }
                    string path = "Assets/Art/Materials/Winter/Indoor_" + original.name + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null) { material = new Material(original); AssetDatabase.CreateAsset(material, path); }
                    material.SetColor("_AmbientColor", new Color(.26f, .23f, .25f));
                    if (original.name.Contains("cp_lamp_glow")) { material.SetColor("_EmissionColor", new Color(1f, .8f, .52f)); }
                    if (original.name.Contains("cp_gold")) { material.SetColor("_EmissionColor", new Color(.10f, .065f, .02f)); }
                    materials[i] = material; EditorUtility.SetDirty(material);
                }
                renderer.sharedMaterials = materials;
            }
            show.interior.SetActive(false);
        }

        private static Material CircusMaterial(string name, Color color)
        {
            string path = "Assets/Art/Materials/Winter/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            { material = new Material(Shader.Find("GameHackathon/Low Poly Night")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BaseColor", color); EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddCircusBeam(Transform lamp, Color color, int index)
        {
            const string meshPath = "Assets/Art/Models/CircusBeam.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Circus haze cone 24m" };
                const int sides = 32;
                var vertices = new Vector3[sides + 2]; var triangles = new int[sides * 6];
                vertices[1] = Vector3.forward * 24f;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    vertices[i + 2] = new Vector3(Mathf.Cos(a) * 6.4f, Mathf.Sin(a) * 6.4f, 24);
                    int n = (i + 1) % sides + 2, t = i * 6;
                    triangles[t] = 0; triangles[t + 1] = n; triangles[t + 2] = i + 2;
                    triangles[t + 3] = 1; triangles[t + 4] = i + 2; triangles[t + 5] = n;
                }
                mesh.vertices = vertices; mesh.triangles = triangles; mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            string path = "Assets/Art/Materials/Winter/CircusBeam" + index + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            { material = new Material(Shader.Find("GameHackathon/Stadium Beam")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BeamColor", color * .8f); material.SetFloat("_BeamLength", 24f);
            material.SetFloat("_BeamRadius", 6.4f); material.SetFloat("_Density", .035f);
            EditorUtility.SetDirty(material);
            var beam = new GameObject("Visible colored haze beam", typeof(MeshFilter), typeof(MeshRenderer));
            beam.transform.SetParent(lamp, false); beam.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = beam.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }

        private static void RefineSnowAndPavement()
        {
            var originals = new Dictionary<string, Material>();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art", "Assets/Locations" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Winter/")) { continue; }
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) { originals[mat.name] = mat; }
            }
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                if (renderer is ParticleSystemRenderer || renderer.GetComponent<TextMesh>() != null) { continue; }
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var original = materials[i]; if (original == null) { continue; }
                    string name = original.name.Replace(" (Instance)", "");
                    if (name.StartsWith("SnowFoliage_") || name.StartsWith("Frost_"))
                    {
                        string source = name.StartsWith("Frost_") ? name.Substring(6) : name.Substring(12);
                        if (originals.TryGetValue(source, out var restored)) { original = materials[i] = restored; name = source; }
                        else if (original.HasProperty("_SnowAmount")) { original.SetFloat("_SnowAmount", 0); }
                    }
                    if (name.StartsWith("Snow_")) { name = name.Substring(5); }
                    bool snow = name == "grass" || name == "grass_light" || name == "Grass";
                    if (snow)
                    {
                        string path = "Assets/Art/Materials/Winter/Snow_" + name + ".mat";
                        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (material == null)
                        { material = new Material(Shader.Find("GameHackathon/Low Poly Night")); AssetDatabase.CreateAsset(material, path); }
                        material.shader = Shader.Find("GameHackathon/Low Poly Night");
                        material.SetColor("_BaseColor", new Color(.89f, .92f, .93f));
                        material.SetFloat("_GroundSnow", 1); material.SetFloat("_SnowAmount", 0);
                        materials[i] = material; EditorUtility.SetDirty(material);
                    }
                    if (name == "cp_snow" || name == "cp_snow_shade")
                    { original.SetFloat("_GroundSnow", 1); EditorUtility.SetDirty(original); }
                    if (name == "cp_path" || name == "cp_paving")
                    {
                        original.SetColor("_BaseColor", name == "cp_path" ? new Color(.78f, .76f, .71f) : new Color(.95f, .9f, .8f));
                        original.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Locations/ForgedFiguresPark/Art/Pavers.png"));
                        original.SetFloat("_WorldTextureScale", .5f); EditorUtility.SetDirty(original);
                    }
                }
                renderer.sharedMaterials = materials;
                if (PrefabUtility.IsPartOfPrefabInstance(renderer)) { PrefabUtility.RecordPrefabInstancePropertyModifications(renderer); }
            }
        }
    }
}
