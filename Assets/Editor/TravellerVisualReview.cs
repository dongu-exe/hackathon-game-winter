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
        public static void ReviewTravellerBackpack()
        {
            AssetDatabase.Refresh();
            foreach (string scene in new[] { ForgedScene, BaseScene, YugorskyScene, CircusScene, SquareScene })
            {
                EditorSceneManager.OpenScene(scene);
                var player = UnityEngine.Object.FindAnyObjectByType<ThirdPersonPlayer>();
                var pack = player.GetComponentsInChildren<Transform>().First(x => (x.name == "Рюкзак" || x.name == "Backpack") && x.parent.name == "Body");
                if (Mathf.Abs(pack.localPosition.z - .3657277f) > .001f || player.leftArm == null || player.rightLeg == null)
                { throw new Exception("Traveller prefab references or backpack anchor: " + scene + " pack=" + pack.name + " position=" + pack.localPosition + " arms=" + (player.leftArm != null) + " legs=" + (player.rightLeg != null)); }
                Debug.Log("TRAVELLER_BACKPACK_SCENE_OK: " + scene);
            }
            EditorSceneManager.OpenScene(BaseScene);
            ShaderUtil.allowAsyncCompilation = false;
            var actor = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + "traveller.prefab"));
            actor.transform.position = new Vector3(48, .08f, -4);
            actor.GetComponent<MascotRig>().Pose(0);
            AddPointLight(new Vector3(48, 2.8f, -1), new Color(1f, .85f, .65f), 5, 9, null);
            AddPointLight(new Vector3(50, 2.8f, -5), new Color(1f, .85f, .65f), 4, 9, null);
            var camera = Camera.main; camera.fieldOfView = 35;
            foreach (var item in new[] { ("back", new Vector3(48, 1.36f, -.3f)), ("side", new Vector3(51.4f, 1.3f, -4)), ("front", new Vector3(48, 1.36f, -7.7f)) })
            {
                camera.transform.position = item.Item2; camera.transform.LookAt(new Vector3(48, 1.08f, -3.88f));
                CaptureCurrentView(Path.Combine(Path.GetTempPath(), "donetsk-preview-warmup.png"));
                CaptureCurrentView("docs/previews/traveller-backpack-" + item.Item1 + ".png");
            }
            UnityEngine.Object.DestroyImmediate(actor);
            actor = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ActorPrefabs + "football-child.prefab"));
            actor.transform.position = new Vector3(48, .08f, -4); actor.transform.localScale = Vector3.one * .616f;
            var rig = actor.GetComponent<MascotRig>();
            camera.transform.position = new Vector3(50.4f, .9f, -5.3f); camera.transform.LookAt(new Vector3(48, .76f, -4)); camera.fieldOfView = 36;
            foreach (float time in new[] { .04f, .12f, .28f })
            {
                rig.Pose(0); rig.PoseKick(time);
                CaptureCurrentView(Path.Combine(Path.GetTempPath(), "donetsk-preview-warmup.png"));
                CaptureCurrentView("docs/previews/football-kick-" + Mathf.RoundToInt(time * 100) + ".png");
            }
            UnityEngine.Object.DestroyImmediate(actor); AssetDatabase.SaveAssets();
            Debug.Log("TRAVELLER_AND_KICK_VISUALS_OK");
        }
    }
}
