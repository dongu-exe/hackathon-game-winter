using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        [MenuItem("Game Hackathon/Apply game icon")]
        public static void ConfigureGameIcon()
        {
            const string path = "Assets/Art/Textures/UI/Resources/GameIcon.png";
            AssetDatabase.Refresh();
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048; importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            foreach (var target in new[] { NamedBuildTarget.Unknown, NamedBuildTarget.Standalone,
                NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.WebGL })
            {
                int count = PlayerSettings.GetIconSizes(target, IconKind.Any).Length;
                if (count > 0) { PlayerSettings.SetIcons(target, Enumerable.Repeat(texture, count).ToArray(), IconKind.Any); }
                foreach (var kind in PlayerSettings.GetSupportedIconKinds(target) ?? Array.Empty<PlatformIconKind>())
                {
                    var slots = PlayerSettings.GetPlatformIcons(target, kind);
                    foreach (var slot in slots) { slot.SetTextures(Enumerable.Repeat(texture, Mathf.Max(1, slot.minLayerCount)).ToArray()); }
                    PlayerSettings.SetPlatformIcons(target, kind, slots);
                }
            }
            AssetDatabase.SaveAssets();
            if (!PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any).Contains(texture))
            { throw new InvalidOperationException("Default game icon not assigned"); }
            Debug.Log("GAME_ICON_OK: supplied original image assigned to default and supported platform slots");
        }
    }
}
