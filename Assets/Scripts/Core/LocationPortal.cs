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

        protected override void Complete()
        {
            if (!Application.CanStreamedLevelBeLoaded(destinationScene))
            {
                Debug.LogError("Location not included in build: " + destinationScene);
                return;
            }
            PendingAnchor = destinationAnchor;
            loading = true;
            SceneManager.LoadSceneAsync(destinationScene, LoadSceneMode.Single);
        }
    }
}
