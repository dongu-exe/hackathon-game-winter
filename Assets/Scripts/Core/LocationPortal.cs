using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Core
{
    public sealed class LocationPortal : HoldInteraction
    {
        public string destinationScene;
        public string destinationAnchor = "Arrival";
        private static bool loading;
        public static string PendingAnchor { get; private set; }
        public override bool IsAvailable => !loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTravel() { loading = false; PendingAnchor = null; }

        public static void Arrived() { loading = false; PendingAnchor = null; }

        protected override void Complete() => Load(destinationScene, destinationAnchor);

        public static void Load(string scene, string anchor = "Arrival")
        {
            if (SceneTransition.IsRunning) { return; }
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("Location not included in build: " + scene);
                return;
            }
            PendingAnchor = anchor;
            loading = true;
            SceneTransition.Load(scene);
        }
    }
}
