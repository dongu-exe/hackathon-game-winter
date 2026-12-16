using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Build;

namespace GameHackathon.Editor
{
    public static class AndroidIconLayout
    {
        public static void Apply(string project)
        {
            project = Path.GetFullPath(project).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string root = Directory.Exists(Path.Combine(project, "launcher")) ? project : Path.GetDirectoryName(project);
            string resources = Path.Combine(root, "launcher/src/main/res");
            XNamespace android = "http://schemas.android.com/apk/res/android";
            int changed = 0;
            foreach (string file in Directory.GetFiles(resources, "*.xml", SearchOption.AllDirectories))
            {
                var document = XDocument.Load(file);
                if (document.Root?.Name.LocalName != "adaptive-icon") { continue; }
                foreach (var layer in document.Root.Elements().Where(x => x.Name.LocalName == "foreground" || x.Name.LocalName == "monochrome"))
                {
                    string drawable = (string)layer.Attribute(android + "drawable")
                        ?? (string)layer.Element("inset")?.Attribute(android + "drawable");
                    if (drawable == null) { throw new BuildFailedException("Adaptive icon foreground is missing"); }
                    layer.RemoveAttributes(); layer.RemoveNodes();
                    layer.Add(new XElement("inset", new XAttribute(android + "drawable", drawable), new XAttribute(android + "inset", "20%")));
                }
                document.Root.Element("background")?.SetAttributeValue(android + "drawable", "@color/game_icon_background");
                document.Save(file); changed++;
            }
            if (changed == 0) { throw new BuildFailedException("No Android adaptive icons generated"); }
            string values = Path.Combine(resources, "values"); Directory.CreateDirectory(values);
            new XDocument(new XElement("resources", new XElement("color", new XAttribute("name", "game_icon_background"), "#A66AE3")))
                .Save(Path.Combine(values, "game_icon_background.xml"));
            UnityEngine.Debug.Log("ANDROID_ICON_SAFE_AREA_OK: " + changed + " adaptive icons, original artwork inset 20%");
        }
    }

#if UNITY_ANDROID
    public sealed class AndroidIconPostprocessor : UnityEditor.Android.IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;
        public void OnPostGenerateGradleAndroidProject(string path) { AndroidIconLayout.Apply(path); }
    }
#endif
}
