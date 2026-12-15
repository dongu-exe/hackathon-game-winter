using System;
using GameHackathon.Core;
using UnityEditor;
using UnityEngine;

namespace GameHackathon.Editor
{
    public static partial class ProjectSetup
    {
        private static void ReviewTreeCollisions()
        {
            foreach (string id in Trees)
            {
                var tree = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trees/" + id + ".prefab");
                var trunk = tree.GetComponent<CapsuleCollider>();
                if (trunk == null || trunk.isTrigger || trunk.height < 3 || trunk.radius <= .1f)
                { throw new Exception("Tree trunk collision missing: " + id); }
                var instance = UnityEngine.Object.Instantiate(tree, new Vector3(10000,0,0), Quaternion.identity);
                Physics.SyncTransforms();
                var collider = instance.GetComponent<CapsuleCollider>();
                if (!collider.Raycast(new Ray(instance.transform.position + new Vector3(0,1.3f,-3), Vector3.forward), out _, 5))
                { throw new Exception("Tree trunk can be crossed: " + id); }
                UnityEngine.Object.DestroyImmediate(instance);
            }
            Debug.Log("TREE_COLLISIONS_OK: five reusable species, solid trunks");
        }

        public static void ReviewIdentityAndControls()
        {
            ConfigureGameIcon();
            GameSettings.ResetBindings(); GameSettings.Load();
            var actions = new[] { GameAction.Forward, GameAction.Backward, GameAction.Left, GameAction.Right,
                GameAction.Sprint, GameAction.Interact, GameAction.Look, GameAction.Hit, GameAction.Continue };
            var keys = new[] { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.E,
                KeyCode.Mouse1, KeyCode.Space, KeyCode.Return };
            for (int i = 0; i < actions.Length; i++)
            { if (GameSettings.Key(actions[i]) != keys[i]) { throw new Exception("Wrong default key: " + actions[i]); } }
            Debug.Log("DEFAULT_CONTROLS_OK: WASD, Shift, E, RMB, Space, Enter; QA preferences isolated");
            ReviewCampaign();
        }

        public static void BuildAndReviewCampaign()
        {
            BuildCampaign();
            BuildAdventureProps();
            ReviewTreeCollisions();
            ReviewCampaign();
        }

        public static void ReviewCampaign() { AdventureReview.Run(); }
    }
}
