using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class AdventureKit : ScriptableObject
    {
        public MascotRig girl, boy, goalkeeper;
        public MascotRig[] children;
        public GameObject shop;
        public GameObject[] prizes;
        public Material accent;
    }
}
