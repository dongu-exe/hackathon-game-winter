using System.Collections.Generic;
using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class GarlandLights : MonoBehaviour
    {
        public Light[] lights;
        public float phase;
        public string bulbToken;
        public List<Material> sourceMaterials = new List<Material>();
        private readonly List<Material> bulbs = new List<Material>();
        private void Start()
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (!sourceMaterials.Contains(materials[i]) && (string.IsNullOrEmpty(bulbToken) || !materials[i].name.Contains(bulbToken))) { continue; }
                    materials[i] = new Material(materials[i]); bulbs.Add(materials[i]);
                }
                renderer.sharedMaterials = materials;
            }
        }
        private void Update() { Animate(Time.time); }
        public void Animate(float elapsed)
        {
            float pulse = .65f + .35f * Mathf.Sin(elapsed * 1.8f + phase);
            for (int i = 0; i < lights.Length; i++) { lights[i].intensity = .4f + pulse * .6f + .12f * Mathf.Sin(elapsed * 2 + i); }
            foreach (var bulb in bulbs) { if (bulb.HasProperty("_EmissionColor")) { bulb.SetColor("_EmissionColor", bulb.GetColor("_BaseColor") * (pulse + .6f)); } }
        }
        private void OnDestroy() { foreach (var bulb in bulbs) { Destroy(bulb); } }
    }
}
