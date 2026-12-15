using System;
using GameHackathon.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameHackathon.Location03
{
    [Serializable]
    public sealed class ParkExhibit
    {
        public Transform figure;
        public string title;
        [TextArea] public string history;
    }

    public sealed class ParkWalk : MonoBehaviour, IExhibitGuide
    {
        public ThirdPersonPlayer player;
        public ThirdPersonCamera orbit;
        public RenderPipelineAsset summerLighting;
        public ParkExhibit[] exhibits;

        private RenderPipelineAsset previousPipeline;
        private ParkExhibit nearest;
        private bool reading;
        public string Target { get; set; }
        public bool Reading => reading;
        public bool Suppress { get; set; }
        public event Action<string> Opened;
        public Transform FindFigure(string name) => Array.Find(exhibits, e => e.title == name)?.figure;

        private void Toggle()
        {
            reading = !reading;
            if (reading) { Opened?.Invoke(nearest.title); }
        }

        private GUIStyle titleStyle, bodyStyle, buttonStyle;

        private void OnEnable()
        {
            previousPipeline = QualitySettings.renderPipeline;
            if (FindAnyObjectByType<OutdoorSnow>() == null && summerLighting != null) { QualitySettings.renderPipeline = summerLighting; }
        }

        private void OnDisable()
        {
            if (QualitySettings.renderPipeline == summerLighting)
            {
                QualitySettings.renderPipeline = previousPipeline;
            }
            player.enabled = true;
        }

        private void Update()
        {
            if (InGameMenu.IsOpen) { return; }
            if (Suppress) { nearest = null; reading = false; return; }
            if (reading && (nearest.figure.position - transform.position).sqrMagnitude < 4.5f * 4.5f)
            {
                if (GameSettings.Pressed(GameAction.Interact)) { Toggle(); }
                return;
            }
            ParkExhibit closest = null;
            float best = 4.5f * 4.5f;
            foreach (ParkExhibit exhibit in exhibits)
            {
                if (!exhibit.figure) continue;
                float distance = (exhibit.figure.position - player.transform.position).sqrMagnitude;
                if (exhibit.title == Target && distance < 4.5f * 4.5f)
                {
                    closest = exhibit;
                    break;
                }
                if (distance < best)
                {
                    best = distance;
                    closest = exhibit;
                }
            }

            if (closest != nearest)
            {
                reading = false;
                nearest = closest;
            }
            if (nearest != null && GameSettings.Pressed(GameAction.Interact)) { Toggle(); }
        }

        private static Rect ButtonRect()
        {
            return ParkUI.ActionRect();
        }

        private void OnGUI()
        {
            if (InGameMenu.IsOpen || nearest == null) return;
            titleStyle ??= ParkUI.Title;
            bodyStyle ??= ParkUI.Body;
            buttonStyle ??= ParkUI.Button;
            int size = ParkUI.FontSize;
            buttonStyle.fontSize = titleStyle.fontSize = size;
            bodyStyle.fontSize = Mathf.RoundToInt(size * .88f);
            Rect button = ButtonRect();
            string prompt = reading ? "Закрыть" : "Осмотреть";
            if (!Application.isMobilePlatform) prompt += "  [" + GameSettings.KeyLabel(GameAction.Interact) + "]";
            if (GUI.Button(button, prompt, buttonStyle)) { Toggle(); }
            if (!reading) return;

            float width = Mathf.Min(Screen.width * .62f, Screen.height * .94f);
            float left = (Screen.width - width) * .5f;
            float top = Screen.height * .31f;
            float height = bodyStyle.CalcHeight(new GUIContent(nearest.history), width - size * 2f);
            GUI.color = ParkUI.PanelColor;
            GUI.DrawTexture(new Rect(left, top, width, height + 3.2f * size), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(left, top + .35f * size, width, 1.7f * size), nearest.title, titleStyle);
            GUI.Label(new Rect(left + size, top + 2.1f * size, width - size * 2f, height), nearest.history, bodyStyle);
        }
    }
}
