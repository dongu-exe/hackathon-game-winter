using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace GameHackathon.Core
{
    public sealed class StoryVideo : MonoBehaviour
    {
        public static readonly string[] Wishes = { "Park-Girl.mp4", "Football.mp4", "Mammoth-Girl.mp4", "Circus.mp4" };
        private VideoPlayer player;
        private RenderTexture picture;
        private AdventureSave save;
        private bool intro, finished;
        private string error;
        private float started;
        private void Start()
        {
            int chapter = 0;
            string anchor = LocationPortal.PendingAnchor;
            if (!string.IsNullOrEmpty(anchor) && anchor.StartsWith("Room") && int.TryParse(anchor.Substring(4), out int room)) { chapter = room - 1; }
            save = AdventureSave.Current ?? AdventureSave.UseForCutscene(chapter);
            LocationPortal.Arrived();
            var source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false; source.volume = .8f;
            player = gameObject.AddComponent<VideoPlayer>(); player.playOnAwake = false;
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource; player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0, true); player.SetTargetAudioSource(0, source);
            picture = new RenderTexture(1280, 720, 0); picture.Create(); player.renderMode = VideoRenderMode.RenderTexture; player.targetTexture = picture;
            player.prepareCompleted += ready => ready.Play();
            player.loopPointReached += Completed; player.errorReceived += (_, message) => error = message;
            intro = save.chapter == 0 && !save.openingSeen;
            Play(intro ? "Ded-Moroz-3D-v3.mp4" : Wishes[save.chapter]);
        }
        private void Play(string file)
        {
            started = Time.unscaledTime; error = null; player.Stop();
#if UNITY_EDITOR_LINUX || UNITY_STANDALONE_LINUX
            file = Path.ChangeExtension(file, ".webm");
#endif
            player.url = Path.Combine(Application.streamingAssetsPath, "Cutscenes", file);
            player.Prepare();
        }
        private void Completed(VideoPlayer _)
        {
            if (intro)
            { SceneTransition.Teleport(() => { save.openingSeen = true; save.Write(); intro = false; Play(Wishes[save.chapter]); }); return; }
            Finish();
        }
        public void FinishForReview() { if (save != null) { save.openingSeen = true; Finish(); } }
        private void Finish()
        {
            if (finished || SceneTransition.IsRunning) { return; }
            finished = true; player.Stop(); save.introductionSeen = true; save.Write();
            LocationPortal.Load(AdventureSave.Scenes[save.chapter]);
        }
        private void Update()
        {
            if (!SceneTransition.IsRunning && Time.unscaledTime - started > 1 && GameSettings.Pressed(GameAction.Continue)) { Completed(player); }
        }
        private void OnGUI()
        {
            ParkUI.Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
            if (picture != null) { GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), picture, ScaleMode.ScaleToFit); }
            float h = Screen.height;
            bool mobile = Application.isMobilePlatform;
            Rect safe = ParkUI.SafeScreen;
            string skip = mobile ? "Пропустить" : "Пропустить · Enter";
            if (error != null)
            {
                GUI.Label(new Rect(safe.x, safe.y + .7f * safe.height, safe.width, h * .12f),
                    "Не удалось воспроизвести видео.", ParkUI.Body);
            }
            var button = new Rect(safe.xMax - h * .40f, safe.y + h * .035f, h * .36f, h * (mobile ? .11f : .07f));
            if (!SceneTransition.IsRunning && Time.unscaledTime - started > 1 && ParkUI.ButtonAt(button, skip))
            {
                Completed(player);
            }
        }
        private void OnDestroy() { if (picture != null) { picture.Release(); Destroy(picture); } }
    }
}
