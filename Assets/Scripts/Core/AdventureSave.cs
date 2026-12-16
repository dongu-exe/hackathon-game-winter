using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameHackathon.Core
{
    [Serializable]
    public sealed class AdventureSave
    {
        private static string Key => Application.isBatchMode ? "winter-adventure-qa" : "winter-adventure-v1";
        public static readonly string[] Scenes = {
            "forged-figures-park", "donbass-arena-base", "yugorsky-park", "circus-kosmos", "central-park"
        };
        public static readonly string[] Places = {
            "Парк кованых фигур", "Донбасс Арена", "Югорский парк", "Цирк «Космос»", "Центральный парк"
        };
        public static readonly string[] Names = { "Варя", "Миша", "Алиса", "Даня", "Саша" };
        public static readonly string[] Items = { "Брелок", "Футбольный мяч", "Плюшевый мамонт", "Цирковая кегля" };

        public static AdventureSave Current { get; private set; }
        public int chapter, step, goals, trail;
        public float chaseSeconds;
        public int nextTurn;
        public Vector3 calfPosition;
        public bool hasTrailPosition;
        public bool Complete => chapter == Scenes.Length - 1 && step == Items.Length;
        public bool meat, candy, reward, introductionSeen, openingSeen;
        public Vector3 position;
        public float yaw;
        public bool checkpoint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Leave() => Current = null;

        public static AdventureSave UseForCutscene(int chapter)
        {
            Current ??= new AdventureSave { chapter = Mathf.Clamp(chapter, 0, 3), openingSeen = true };
            return Current;
        }

        public static AdventureSave Read()
        {
            if (!PlayerPrefs.HasKey(Key)) { return null; }
            try
            {
                var save = JsonUtility.FromJson<AdventureSave>(PlayerPrefs.GetString(Key));
                if (save == null || (uint)save.chapter >= Scenes.Length || save.step < 0 ||
                    save.step > new[] { 5, 5, 2, 0, 4 }[save.chapter] || save.goals < 0 || save.goals > save.step ||
                    save.trail < 0 || save.trail >= 5 || (save.chapter == 4 && save.reward)) { return null; }
                // Earlier versions had five exhibits before the shop.
                if (save.chapter == 0) { save.step = Mathf.Min(save.step, 3); }
                if (save.checkpoint || save.step > 0 || save.reward) { save.introductionSeen = true; }
                return save;
            }
            catch (ArgumentException) { return null; }
        }

        public void Write()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public void Play()
        {
            Current = this;
            LocationPortal.Arrived();
            Write();
            if (chapter < 4 && !introductionSeen) { LocationPortal.Load("StoryCutscene"); }
            else { LocationPortal.Load(Scenes[chapter]); }
        }

        public void Next()
        {
            if (reward && chapter + 1 < Scenes.Length) { new AdventureSave { chapter = chapter + 1, openingSeen = true }.Play(); }
        }
    }
}
