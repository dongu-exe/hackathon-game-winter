using System;
using GameHackathon.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Video;

namespace GameHackathon.Editor
{
    public static class DeliveryVideoReview
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/StoryCutscene.unity");
            string[] movies = { "Ded-Moroz-3D-v3.mp4", "Park-Girl.mp4", "Football.mp4", "Mammoth-Girl.mp4", "Circus.mp4" };
            int index = -1; double deadline = EditorApplication.timeSinceStartup + 40;
            StoryVideo story = null; VideoPlayer video = null; string error = null;
            void Finish(int code)
            {
                EditorApplication.update -= Tick;
                EditorApplication.playModeStateChanged += status => {
                    if (status == PlayModeStateChange.EnteredEditMode) { EditorApplication.Exit(code); }
                };
                EditorApplication.isPlaying = false;
            }
            void Tick()
            {
                if (!EditorApplication.isPlaying) { return; }
                try
                {
                    if (error != null) { throw new Exception(error); }
                    if (EditorApplication.timeSinceStartup > deadline) { throw new TimeoutException("Video decoding: " + index + " prepared=" + (video && video.isPrepared) + " playing=" + (video && video.isPlaying) + " frame=" + (video ? video.frame : -2)); }
                    if (story == null)
                    {
                        story = UnityEngine.Object.FindAnyObjectByType<StoryVideo>();
                        if (story == null) { return; }
                        video = story.GetComponent<VideoPlayer>();
                        if (video == null) { story = null; return; }
                        video.errorReceived += (_, message) => error = message;
                    }
                    if (index >= 0)
                    {
                        if (!video.isPrepared || !video.isPlaying || video.frame < 4) { return; }
                        if (video.audioTrackCount < 1 || video.GetTargetAudioSource(0) == null)
                        { throw new Exception("Cutscene audio missing: " + movies[index]); }
                        Debug.Log("VIDEO_DECODE_OK " + movies[index]);
                    }
                    if (++index == movies.Length) { Debug.Log("ALL_VIDEO_DECODE_OK"); Finish(0); return; }
                    typeof(StoryVideo).GetMethod("Play", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(story, new object[] { movies[index] }); deadline = EditorApplication.timeSinceStartup + 20;
                }
                catch (Exception exception) { Debug.LogException(exception); Finish(1); }
            }
            EditorApplication.update += Tick; EditorApplication.isPlaying = true;
        }
    }
}
