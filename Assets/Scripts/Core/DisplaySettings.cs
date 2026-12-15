using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameHackathon.Core
{
    [RequireComponent(typeof(Camera))]
    public sealed class DisplaySettings : MonoBehaviour
    {
        private VolumeProfile profile;
        private ColorAdjustments color;
        private void Awake()
        {
            var data = GetComponent<UniversalAdditionalCameraData>();
            if (data == null) { data = gameObject.AddComponent<UniversalAdditionalCameraData>(); }
            data.renderPostProcessing = true;
            var volume = gameObject.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 100;
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile = profile;
            color = profile.Add<ColorAdjustments>(true);
            GameSettings.Changed += Apply; Apply();
        }
        private void Apply() { color.postExposure.Override(Mathf.Log(GameSettings.Brightness, 2)); }
        private void OnDestroy() { GameSettings.Changed -= Apply; if (profile != null) { Destroy(profile); } }
    }
}
