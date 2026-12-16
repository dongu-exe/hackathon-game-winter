using System;
using System.IO;
using GameHackathon.Core;
using UnityEditor;
using UnityEngine;

namespace GameHackathon.Editor
{
    public static class MobileFixReview
    {
        public static void Gameplay()
        {
            Check();
            PlayerSettings.bundleVersion = "1.0.1";
            PlayerSettings.Android.bundleVersionCode = 2;
            AssetDatabase.SaveAssets();
            AdventureReview.Run();
        }
        public static void Check()
        {
            var host = new GameObject("Music fade review");
            var source = host.AddComponent<AudioSource>();
            MusicFade.Drive(source, .08f, .4f);
            Require(Mathf.Abs(source.volume - .04f) < .001f && source.ignoreListenerPause, "Music fades in without a volume jump");
            MusicFade.Drive(source, .08f, .4f);
            MusicFade.Drive(source, 0, .4f);
            Require(Mathf.Abs(source.volume - .04f) < .001f, "Music fades out continuously");
            MusicFade.Drive(source, 0, .4f);
            Require(source.volume < .001f, "Music fade reaches silence");
            MusicFade.Drive(source, .11f, 1.1f);
            Require(Mathf.Abs(source.volume - .11f) < .001f, "Minigame music reaches eleven percent");
            MusicFade.Drive(source, .08f, .15f);
            Require(source.volume > .08f && source.volume < .11f, "Minigame volume decreases smoothly");
            MusicFade.Drive(source, .08f, .15f);
            Require(Mathf.Abs(source.volume - .08f) < .001f, "Background returns to eight percent");
            UnityEngine.Object.DestroyImmediate(host);
            foreach (var safe in new[] { new Rect(0, 0, 1280, 720), new Rect(48, 0, 2304, 1080), new Rect(0, 24, 1024, 720), new Rect(80, 0, 1280, 720) })
            {
                Rect title = TouchLayout.Location(safe), gear = TouchLayout.Pause(safe);
                Require(!title.Overlaps(gear) && title.xMax < safe.center.x - .055f * safe.height, "Header clearance " + safe);
            }
            int cases = 0;
            for (float phase = 0; phase < 2; phase += .01f)
            for (float progress = 0; progress <= 1; progress += .1f)
            for (float hit = -1; hit <= 1; hit += .5f)
            {
                float radius = Mathf.Lerp(.16f, .11f, progress), period = Mathf.Lerp(1.9f, 1.2f, progress);
                float previous = Mathf.PingPong(phase, 1) + radius * hit;
                if (previous < radius + .005f || previous > 1 - radius - .005f) { continue; }
                Vector2 next = CircusTiming.Next(phase, previous, period, radius, cases++);
                Require(next.x >= radius && next.x <= 1 - radius, "Zone fits bar");
                Require(Mathf.Abs(next.x - Mathf.PingPong(phase, 1)) >= radius + .054f, "Zone clears cursor");
                Require((next.y - phase - radius) * period >= .449f, "Reaction window");
                Require(Mathf.Abs(next.y - CircusTiming.FirstPass(phase, next.x)) < .001f, "First visible encounter");
            }
            foreach (int fps in new[] { 15, 20, 30, 60 }) { Simulate(fps); }
            string root = Path.Combine(Path.GetTempPath(), "donetsk-icon-check");
            string res = Path.Combine(root, "launcher/src/main/res/mipmap-anydpi-v26"); Directory.CreateDirectory(res);
            File.WriteAllText(Path.Combine(res, "app_icon.xml"), "<adaptive-icon xmlns:android='http://schemas.android.com/apk/res/android'><background android:drawable='@mipmap/bg'/><foreground android:drawable='@mipmap/fg'/></adaptive-icon>");
            AndroidIconLayout.Apply(root);
            Require(File.ReadAllText(Path.Combine(res, "app_icon.xml")).Contains("20%"), "Adaptive icon safe inset");
            Debug.Log("MOBILE_FIX_REVIEW_OK: " + cases + " zone placements, four frame rates, four safe areas and adaptive icon");
        }
        private static void Simulate(int fps)
        {
            float dt = 1f / fps, elapsed = 0, phase = 0, target = .55f, zone = .55f, queued = -1;
            int hits = 0;
            while (elapsed < 20)
            {
                float period = Mathf.Lerp(1.9f, 1.2f, elapsed / 20), radius = Mathf.Lerp(.16f, .11f, elapsed / 20);
                if (queued < 0 && phase >= target - radius) { queued = elapsed + .13f; }
                if (queued >= 0 && elapsed >= queued)
                {
                    Require(phase <= target + radius + Mathf.Min(.08f, dt) / period, "Hit at " + fps + " FPS");
                    Vector2 next = CircusTiming.Next(phase, zone, period, radius, ++hits);
                    zone = next.x; target = next.y; queued = -1;
                }
                phase += dt / period; elapsed += dt;
                Require(elapsed >= 20 || phase <= target + radius + Mathf.Min(.08f, dt) / period, "No skipped zone at " + fps + " FPS");
            }
            Require(hits > 5, "Twenty seconds completed at " + fps + " FPS");
            Debug.Log("CIRCUS_FRAME_RATE_OK: " + fps + " FPS, " + hits + " hits, 130 ms reaction");
        }
        private static void Require(bool value, string message)
        { if (!value) { throw new Exception("Mobile review: " + message); } }
    }
}
