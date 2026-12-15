using UnityEngine;

namespace GameHackathon.Core
{
    // The traveller and the children both face local -Z and share the same joint layout.
    internal sealed class WalkCycle
    {
        private readonly Transform root, body, head;
        private readonly Transform[] legs, shins, arms, elbows;
        private readonly Vector3 bodyRest;
        private Vector3 previous;
        private float phase, blend, run, speed, time;

        public WalkCycle(Transform root, Transform body, Transform head, Transform[] legs, Transform[] shins,
            Transform[] arms, Transform[] elbows)
        {
            this.root = root;
            this.body = body;
            this.head = head;
            this.legs = legs;
            this.shins = shins;
            this.arms = arms;
            this.elbows = elbows;
            previous = root.position;
            bodyRest = body.localPosition;
        }

        public bool Step(float dt)
        {
            if (dt <= 0) { return blend > 0; }
            Vector3 travel = Vector3.ProjectOnPlane(root.position - previous, Vector3.up);
            previous = root.position;
            float measured = travel.magnitude / dt;
            // Ignore scene teleports. Actual displacement stops the feet when blocked by scenery.
            if (measured > 13f) { measured = 0; }
            speed = Mathf.Lerp(speed, measured, 1 - Mathf.Exp(-15 * dt));
            blend = Mathf.MoveTowards(blend, Mathf.SmoothStep(0, 1, speed / 1.15f), dt * 7);
            run = Mathf.MoveTowards(run, Mathf.InverseLerp(4.05f, 6.8f, speed), dt * 5);
            float cadence = Mathf.Lerp(.85f, 1.59f, speed / 4) + .55f * run;
            cadence /= Mathf.Sqrt(root.lossyScale.y);
            float direction = Vector3.Dot(travel, -body.parent.forward) < 0 ? -1 : 1;
            phase = Mathf.Repeat(phase + direction * dt * Mathf.PI * 2 * cadence * blend, Mathf.PI * 2);
            time += dt;
            float swing = Mathf.Sin(phase), lift = Mathf.Cos(phase);
            float breath = Mathf.Sin(time * 1.74f);
            float bob = (.032f + .043f * run) * lift * lift - .018f;
            body.localPosition = bodyRest + new Vector3(.026f * lift * blend,
                bob * blend + breath * .006f * (1 - blend), 0);
            body.localRotation = Quaternion.Euler(-(3 + run * 9) * blend, swing * 6 * blend, lift * 3 * blend);
            head.localRotation = Quaternion.Euler((2 + run * 7) * blend + breath * 1.4f,
                -swing * 4 * blend + (1 - blend) * Mathf.Sin(time * .65f) * 4, -lift * 2 * blend);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                float stride = swing * side;
                float recovery = Mathf.Max(0, lift * side);
                float flex = 6 + (32 + 34 * run) * recovery * recovery;
                float thigh = (30 + run * 13) * stride + flex * .52f + 3 + run * 9;
                legs[i].localRotation = Quaternion.Euler(thigh * blend, 0, -side * 2 * blend);
                shins[i].localRotation = Quaternion.Euler(-flex * blend, 0, 0);
                float arm = (-stride * (24 + run * 14) - 7 - run * 13) * blend;
                arms[i].localRotation = Quaternion.Euler(arm + side * breath * 1.5f, 0, side * (4 - run * 6));
                elbows[i].localRotation = Quaternion.Euler(8 + blend * (12 + run * 43 - 7 * stride), 0, 0);
            }
            return blend > 0;
        }
    }

    public sealed class TravellerMotion : MonoBehaviour
    {
        private WalkCycle cycle;
        public bool Articulated => cycle != null;

        private void Start()
        {
            Transform body = transform.Find("Traveller visual/Body");
            if (!body) { enabled = false; return; }
            cycle = new WalkCycle(transform, body, body.Find("Head"),
                new[] { body.Find("LegL"), body.Find("LegR") },
                new[] { body.Find("LegL/ShinL"), body.Find("LegR/ShinR") },
                new[] { body.Find("ArmL"), body.Find("ArmR") },
                new[] { body.Find("ArmL/ForearmL"), body.Find("ArmR/ForearmR") });
        }

        private void LateUpdate()
        {
            if (!InGameMenu.IsOpen) { cycle.Step(Time.deltaTime); }
        }
    }
}
