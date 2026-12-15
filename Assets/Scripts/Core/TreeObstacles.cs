using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Core
{
    public static class TreeObstacles
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            // Add physics to the author's existing trees without modifying the saved park.
            var trees = GameObject.Find("Деревья");
            if (trees == null) { return; }
            foreach (Transform tree in trees.transform) { Add(tree.gameObject, .38f); }
        }

        public static void Add(GameObject tree, float radius)
        {
            if (tree.GetComponentInChildren<Collider>() != null) { return; }
            var trunk = tree.AddComponent<CapsuleCollider>();
            trunk.radius = radius; trunk.height = 5; trunk.center = Vector3.up * 2.5f;
            trunk.direction = 1; trunk.isTrigger = false;
        }
    }
}
