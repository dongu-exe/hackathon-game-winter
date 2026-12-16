using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class MascotRig : MonoBehaviour
    {
        public string actorId;
        public Transform head, tail;
        public Transform[] legs, shins, trunk, ears, arms;
        public bool walking;
        [Range(0, 1)] public float gesture;
        public float strideSpeed = 2f;
        private float clock, gait, phaseOffset;
        private Quaternion headRest, tailRest, bodyRotation;
        private Quaternion[] legRest, shinRest, trunkRest, earRest, armRest, elbowRest;
        private Transform body;
        private Transform[] elbows;
        private WalkCycle cycle;
        private Vector3 bodyRest, previousPosition;

        private static Quaternion[] Rest(Transform[] joints)
        {
            var result = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++) { result[i] = joints[i].localRotation; }
            return result;
        }
        private void Awake()
        {
            if (head != null) { headRest = head.localRotation; body = head.parent; }
            if (tail != null) { tailRest = tail.localRotation; }
            if (body != null) { bodyRest = body.localPosition; bodyRotation = body.localRotation; }
            previousPosition = transform.position; phaseOffset = Mathf.Repeat(transform.position.x * .37f + transform.position.z * .21f + actorId.Length, Mathf.PI * 2);
            var forearms = new System.Collections.Generic.List<Transform>();
            foreach (var arm in arms)
            { foreach (Transform child in arm) { if (child.name.StartsWith("Forearm")) { forearms.Add(child); } } }
            elbows = forearms.ToArray(); elbowRest = Rest(elbows);
            if (legs.Length == 2 && shins.Length == 2 && elbows.Length == 2 && arms.Length == 2)
            {
                cycle = new WalkCycle(transform, body, head, legs, shins, arms, elbows);
            }
            legRest = Rest(legs); shinRest = Rest(shins); trunkRest = Rest(trunk); earRest = Rest(ears); armRest = Rest(arms);
        }
        private void Update()
        {
            clock += Time.deltaTime;
            float travel = Vector3.Distance(transform.position, previousPosition);
            gait = Mathf.MoveTowards(gait, walking || (travel > Time.deltaTime * .15f && travel < 2) ? 1 : 0, Time.deltaTime * 5);
            previousPosition = transform.position;
            if (cycle != null && (cycle.Step(Time.deltaTime) || gesture == 0)) { return; }
            Pose(clock);
        }
        public void SetWalking(bool enabled) { walking = enabled; }
        public void RoundDance(float phase)
        {
            float sway = Mathf.Sin(phase), lift = Mathf.Sin(phase * .5f);
            body.localPosition = bodyRest + new Vector3(.045f * sway, -.04f * Mathf.Cos(2 * phase), 0);
            body.localRotation = bodyRotation * Quaternion.Euler(3, -9 * sway, 6 * sway);
            head.localRotation = headRest * Quaternion.Euler(3 * lift, 14 * sway, -8 * sway);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float knee = Mathf.Max(0, side * sway);
                legs[i].localRotation = legRest[i] * Quaternion.Euler(22 * knee, 0, 29 * Mathf.Cos(phase) + side * 6);
                shins[i].localRotation = shinRest[i] * Quaternion.Euler(-36 * knee, 0, 0);
                arms[i].localRotation = armRest[i] * Quaternion.Euler(16 + 9 * sway, 0, side * (61 + lift * 24));
                elbows[i].localRotation = elbowRest[i] * Quaternion.Euler(18 + side * sway * 13, 0, side * 9);
            }
        }

        public void Pose(float elapsed)
        {
            if (legRest == null) { Awake(); }
            elapsed += phaseOffset;
            float blend = walking ? 1 : gait, phase = elapsed * strideSpeed * Mathf.PI;
            float breath = Mathf.Sin(elapsed * 1.65f);
            if (body != null)
            {
                body.localPosition = bodyRest + new Vector3(Mathf.Sin(elapsed * .8f) * .008f * (1 - blend), breath * .007f + Mathf.Abs(Mathf.Sin(phase)) * .012f * blend, 0);
                body.localRotation = bodyRotation * Quaternion.Euler(breath * .65f, Mathf.Sin(phase) * 2 * blend, Mathf.Sin(elapsed * .75f) * .7f);
            }
            if (head != null) { head.localRotation = headRest * Quaternion.Euler(Mathf.Sin(elapsed * .7f) * 3 - gesture * 5, Mathf.Sin(elapsed * .45f) * 8, Mathf.Sin(elapsed * .6f) * 1.5f); }
            if (tail != null) { tail.localRotation = tailRest * Quaternion.Euler(0, Mathf.Sin(elapsed * (actorId == "dog" ? 5 : 1.1f)) * (actorId == "dog" ? 24 : 12), 0); }
            for (int i = 0; i < legs.Length; i++)
            { legs[i].localRotation = legRest[i] * Quaternion.Euler(Mathf.Sin(phase + (i % 3 == 0 ? 0 : Mathf.PI)) * 26 * blend, 0, 0); }
            for (int i = 0; i < shins.Length; i++)
            { shins[i].localRotation = shinRest[i] * Quaternion.Euler(Mathf.Max(0, Mathf.Sin(phase + i * Mathf.PI)) * 34 * blend, 0, 0); }
            for (int i = 0; i < trunk.Length; i++)
            { trunk[i].localRotation = trunkRest[i] * Quaternion.Euler(Mathf.Sin(elapsed * .6f + i * .5f) * 4 + gesture * 14, Mathf.Sin(elapsed * .5f + i) * 3, 0); }
            for (int i = 0; i < ears.Length; i++)
            { ears[i].localRotation = earRest[i] * Quaternion.Euler(0, Mathf.Sin(elapsed * .8f) * 5 + Mathf.Pow(Mathf.Max(0, Mathf.Sin(elapsed * 2.3f + i)), 12) * 8, 0); }
            for (int i = 0; i < arms.Length; i++)
            { arms[i].localRotation = armRest[i] * Quaternion.Euler(Mathf.Sin(phase + i * Mathf.PI) * 25 * blend + Mathf.Sin(elapsed * .8f + i) * 2.5f + gesture * 42, 0, (i % 2 == 0 ? 1 : -1) * gesture * 20); }
            for (int i = 0; i < elbows.Length; i++)
            { elbows[i].localRotation = elbowRest[i] * Quaternion.Euler(-8 - blend * 14 + Mathf.Sin(elapsed * 1.3f + i) * 4 - gesture * 24, 0, 0); }
        }
    }
}
