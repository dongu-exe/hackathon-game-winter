using UnityEngine;

namespace GameHackathon.Core
{
    // All coordinates are in IMGUI space, with the origin at the top left.
    public static class TouchLayout
    {
        public static Rect Joystick(Rect safe)
        {
            float diameter = safe.height * .245f;
            return new Rect(safe.x + safe.height * .045f, safe.yMax - safe.height * .05f - diameter, diameter, diameter);
        }

        public static Vector2 WalkAndRun(Vector2 stick, float walkSpeed, float runSpeed, out bool running)
        {
            const float deadZone = .12f, runEdge = .8f;
            float reach = Mathf.Min(1f, stick.magnitude);
            running = reach > runEdge;
            float power = running ? Mathf.Lerp(walkSpeed / runSpeed, 1f, Mathf.InverseLerp(runEdge, 1f, reach))
                : Mathf.InverseLerp(deadZone, runEdge, reach);
            return stick.normalized * power;
        }

        public static Rect Action(Rect safe)
        {
            float h = safe.height;
            return new Rect(safe.xMax - h * .49f, safe.yMax - h * .19f, h * .445f, h * .14f);
        }

        public static Rect Pause(Rect safe)
        {
            float size = safe.height * .105f;
            return new Rect(safe.x + safe.height * .025f, safe.y + safe.height * .022f, size, size);
        }

        public static Rect Location(Rect safe)
        {
            float h = safe.height, left = Pause(safe).xMax + h * .02f;
            float width = Mathf.Min(h * .47f, safe.center.x - h * .085f - left);
            return new Rect(left, safe.y + h * .022f, Mathf.Max(h * .15f, width), h * .09f);
        }
    }
}
