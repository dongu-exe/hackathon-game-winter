using UnityEngine;
using System.Runtime.CompilerServices;

namespace GameHackathon.Core
{
    public static class MusicFade
    {
        private sealed class Envelope { public float volume; }
        private static readonly ConditionalWeakTable<AudioSource, Envelope> levels = new ConditionalWeakTable<AudioSource, Envelope>();

        public static void Drive(AudioSource source, float volume, float deltaTime, bool menu = false)
        {
            if (source == null) { return; }
            source.ignoreListenerPause = true;
            if (!menu && InGameMenu.IsOpen) { volume = 0; }
            var level = levels.GetValue(source, _ => new Envelope());
            level.volume = Mathf.MoveTowards(level.volume, volume, Mathf.Max(0, deltaTime) * .1f);
            source.volume = level.volume * SceneTransition.MusicLevel;
            if (source.volume > .0005f && !source.isPlaying && source.clip != null) { source.Play(); }
            else if (source.volume <= .0005f && source.isPlaying) { source.Pause(); }
        }
    }
}
