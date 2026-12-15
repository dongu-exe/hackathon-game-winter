using UnityEngine;

namespace GameHackathon.Core
{
    public sealed partial class Adventure
    {
        private bool flying;
        private Vector3 startView, controlView, landmark, endView;
        private Quaternion endRotation;
        private float flightTime;
        private float FlightDuration => save.chapter == 0 ? 5f : 3f;

        private void StartFlyover()
        {
            (startView, controlView, landmark) = save.chapter switch
            {
                0 => (new Vector3(76, 25, 34), new Vector3(-42, 48, 60), new Vector3(38, 2, 53)),
                1 => (new Vector3(-83, 60, -161), new Vector3(24, 27, -151), new Vector3(0, 20, -90)),
                2 => (new Vector3(-39, 19, -35), new Vector3(14, 30, -52), new Vector3(-17, 1, -24)),
                3 => (new Vector3(41, 28, -47), new Vector3(-14, 18, -62), new Vector3(0, 9, -18)),
                _ => (new Vector3(-35, 29, -26), new Vector3(13, 30, -56), Tree + Vector3.up * 9)
            };
            SetControls(false);
            if (guide != null) { guide.Suppress = true; }
            orbit.Place();
            endView = view.transform.position;
            endRotation = view.transform.rotation;
            flying = true;
            Flyover(0);
        }

        private void Flyover(float dt)
        {
            flightTime += dt;
            float t = Mathf.SmoothStep(0, 1, flightTime / FlightDuration);
            Vector3 from = Vector3.Lerp(Vector3.Lerp(startView, controlView, t), Vector3.Lerp(controlView, endView, t), t);
            Vector3 focus = Vector3.Lerp(landmark, Position + Vector3.up * 1.45f, t);
            Quaternion gaze = Quaternion.LookRotation(focus - from);
            view.transform.SetPositionAndRotation(from, Quaternion.Slerp(gaze, endRotation, Mathf.SmoothStep(0, 1, (t - .65f) / .35f)));
            if (flightTime < FlightDuration) { return; }
            flying = false;
            if (guide != null) { guide.Suppress = false; }
            SetControls(true);
            orbit.Place();
        }
    }
}
