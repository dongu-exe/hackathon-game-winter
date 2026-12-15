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

    public sealed class ParkWalk : MonoBehaviour
    {
        public ThirdPersonPlayer player;
        public ThirdPersonCamera orbit;
        public RenderPipelineAsset summerLighting;
        public ParkExhibit[] exhibits;

        private RenderPipelineAsset previousPipeline;
        private ParkExhibit nearest;
        private bool reading;
        private int moveFinger = -1;
        private int lookFinger = -1;
        private Vector2 origin;
        private Vector2 movement;
        private GUIStyle titleStyle, bodyStyle, buttonStyle;

        private void OnEnable()
        {
            previousPipeline = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = summerLighting;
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
            if (Input.touchSupported)
            {
                ReadTouches();
                // The shared controller handles the keyboard in its own Update.
                player.enabled = moveFinger < 0 && !Application.isMobilePlatform;
                if (!player.enabled)
                {
                    player.Move(movement, Time.deltaTime);
                }
            }

            ParkExhibit closest = null;
            float best = 4.5f * 4.5f;
            foreach (ParkExhibit exhibit in exhibits)
            {
                if (!exhibit.figure) continue;
                float distance = (exhibit.figure.position - player.transform.position).sqrMagnitude;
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
            if (nearest != null && Input.GetKeyDown(KeyCode.E)) reading = !reading;
        }

        private void ReadTouches()
        {
            bool moving = false;
            bool looking = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                if (touch.phase == TouchPhase.Began)
                {
                    if (nearest != null && ButtonRect().Contains(new Vector2(touch.position.x, Screen.height - touch.position.y)))
                        continue;

                    if (touch.position.x < Screen.width * .5f && moveFinger < 0)
                    {
                        moveFinger = touch.fingerId;
                        origin = touch.position;
                    }
                    else if (touch.position.x >= Screen.width * .5f && lookFinger < 0)
                    {
                        lookFinger = touch.fingerId;
                    }
                }
                if (touch.fingerId == moveFinger)
                {
                    moving = true;
                    movement = Vector2.ClampMagnitude((touch.position - origin) / (Screen.height * .12f), 1f);
                }
                if (touch.fingerId == lookFinger)
                {
                    looking = true;
                    Vector2 delta = touch.deltaPosition * (110f / Screen.height);
                    orbit.yaw += delta.x;
                    orbit.pitch = Mathf.Clamp(orbit.pitch - delta.y, -35f, 50f);
                }
            }
            if (!moving)
            {
                moveFinger = -1;
                movement = Vector2.zero;
            }
            if (!looking) lookFinger = -1;
        }

        private static Rect ButtonRect()
        {
            float height = Screen.height * .09f;
            return new Rect((Screen.width - height * 5f) * .5f, Screen.height - 1.65f * height, height * 5f, height);
        }

        private void OnGUI()
        {
            if (nearest == null) return;
            titleStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            bodyStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            buttonStyle ??= new GUIStyle(GUI.skin.button);
            int size = Mathf.RoundToInt(Screen.height * .035f);
            buttonStyle.fontSize = titleStyle.fontSize = size;
            bodyStyle.fontSize = Mathf.RoundToInt(size * .88f);
            Rect button = ButtonRect();
            string prompt = reading ? "Закрыть" : "Осмотреть";
            if (!Application.isMobilePlatform) prompt += "  [E]";
            if (GUI.Button(button, prompt, buttonStyle)) reading = !reading;
            if (!reading) return;

            float width = Mathf.Min(Screen.width * .84f, Screen.height * .94f);
            float left = (Screen.width - width) * .5f;
            float top = Mathf.Max(Screen.height * .05f, Screen.height - Screen.safeArea.yMax);
            float height = bodyStyle.CalcHeight(new GUIContent(nearest.history), width - size * 2f);
            GUI.color = new Color(.05f, .09f, .11f, .92f);
            GUI.DrawTexture(new Rect(left, top, width, height + 3.2f * size), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(left, top + .35f * size, width, 1.7f * size), nearest.title, titleStyle);
            GUI.Label(new Rect(left + size, top + 2.1f * size, width - size * 2f, height), nearest.history, bodyStyle);
        }
    }
}
