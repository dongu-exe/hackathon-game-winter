using UnityEngine;
using System.Collections.Generic;

namespace GameHackathon.Core
{
    public sealed class MascotGoalkeeper : MonoBehaviour
    {
        public MascotRig rig;
        public bool IsAirborne { get; private set; }
        private bool controlled;
        private Transform body;
        private Transform[] joints;
        private Quaternion[] rest;
        private Vector3 bodyRest;
        private float clock;
        // Ellipsoids follow the skeleton in metres. They work with non-readable meshes in a player build.
        private sealed class Zone
        {
            public Transform joint;
            public Vector3 center, radii;
            public Matrix4x4 previous;
        }
        private readonly List<Zone> zones = new List<Zone>();
        public Vector3 ContactNormal { get; private set; }
        private float guardTime, guardTarget;

        private void Awake()
        {
            if (rig == null) { rig = GetComponent<MascotRig>(); }
            rig.enabled = false;
            body = rig.head.parent; bodyRest = body.localPosition;
            joints = new[] { rig.arms[0], rig.arms[1], rig.legs[0], rig.legs[1],
                rig.arms[0].Find("ForearmL"), rig.arms[1].Find("ForearmR"), rig.head };
            rest = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++)
            { if (joints[i] != null) { rest[i] = joints[i].localRotation; } }
            AddZone(body, new Vector3(0, .13f, 0), new Vector3(.405f, .51f, .25f));
            AddZone(body, new Vector3(0, -.2f, 0), new Vector3(.36f, .24f, .235f));
            AddZone(rig.head, new Vector3(0, .27f, 0), new Vector3(.50f, .45f, .44f));
            AddZone(rig.head, new Vector3(0, .15f, -.37f), new Vector3(.315f, .22f, .415f));
            for (int i = 0; i < 2; i++)
            {
                float side = Mathf.Sign(rig.arms[i].localPosition.x);
                AddZone(rig.head, new Vector3(side * .31f, .15f, -.31f), new Vector3(.17f, .19f, .18f));
                AddZone(rig.arms[i], new Vector3(side * .05f, -.12f, 0), new Vector3(.16f, .255f, .15f));
                Transform elbow = joints[4 + i];
                AddZone(elbow, new Vector3(side * .038f, -.097f, -.01f), new Vector3(.147f, .243f, .14f));
                AddZone(elbow, new Vector3(side * .09f, -.34f, -.064f), new Vector3(.175f, .21f, .155f));
                AddZone(rig.legs[i], new Vector3(0, -.22f, 0), new Vector3(.15f, .37f, .15f));
                AddZone(rig.legs[i], new Vector3(side * .01f, -.51f, 0), new Vector3(.124f, .27f, .127f));
                AddZone(rig.legs[i], new Vector3(side * .01f, -.69f, -.09f), new Vector3(.155f, .14f, .285f));
            }
            RememberPose();
        }

        private void AddZone(Transform joint, Vector3 center, Vector3 radii)
        {
            zones.Add(new Zone { joint = joint, center = center, radii = radii });
        }

        private void Update()
        {
            if (controlled || InGameMenu.IsOpen) { return; }
            clock += Time.deltaTime;
            Guard(Mathf.Sin(clock * 1.4f) * .8f, 0, clock);
        }

        public void RememberPose()
        {
            foreach (var zone in zones) { zone.previous = zone.joint.worldToLocalMatrix; }
        }

        public bool TrySave(Vector3 from, Vector3 to, float radius, out Vector3 contact)
        {
            float first = float.PositiveInfinity;
            foreach (var zone in zones)
            {
                // In the moving joint frame the swept ball becomes a segment against a unit sphere.
                var size = zone.radii + Vector3.one * (radius / zone.joint.lossyScale.x);
                var inverse = new Vector3(1 / size.x, 1 / size.y, 1 / size.z);
                var p = Vector3.Scale(zone.previous.MultiplyPoint3x4(from) - zone.center, inverse);
                var q = Vector3.Scale(zone.joint.InverseTransformPoint(to) - zone.center, inverse);
                var step = q - p;
                float c = p.sqrMagnitude - 1;
                float fraction = 0;
                if (c > 0)
                {
                    float a = step.sqrMagnitude, b = Vector3.Dot(p, step);
                    float discriminant = b * b - a * c;
                    if (b >= 0 || a < 1e-10f || discriminant < 0) { continue; }
                    fraction = c / (-b + Mathf.Sqrt(discriminant));
                }
                if (fraction > 1 || fraction >= first) { continue; }
                first = fraction;
                var normal = Vector3.Scale(p + step * fraction, inverse);
                ContactNormal = zone.joint.TransformDirection(normal).normalized;
            }
            contact = Vector3.Lerp(from, to, Mathf.Min(first, 1));
            return first <= 1;
        }

        public void TakeControl()
        {
            controlled = true;
            foreach (var collider in GetComponentsInChildren<Collider>()) { collider.enabled = false; }
        }

        private void Joint(int index, Vector3 angle)
        {
            if (joints[index] != null) { joints[index].localRotation = rest[index] * Quaternion.Euler(angle); }
        }

        public void Guard(float lateral, float target, float elapsed)
        {
            IsAirborne = false;
            guardTime = elapsed;
            guardTarget = target;
            float step = Mathf.Sin(elapsed * 8);
            float sway = Mathf.Sin(elapsed * 4);
            transform.SetPositionAndRotation(new Vector3(52, .08f + .035f * step * step, lateral),
                Quaternion.Euler(0, 90, sway * 3));
            body.localPosition = bodyRest - Vector3.up * (.07f + .025f * step);
            Joint(0, new Vector3(28 + step * 6, 0, -42 + sway * 6));
            Joint(1, new Vector3(28 - step * 6, 0, 42 + sway * 6));
            Joint(2, new Vector3(12 + step * 12, 0, -5)); Joint(3, new Vector3(12 - step * 12, 0, 5));
            Joint(4, new Vector3(55, 0, 0)); Joint(5, new Vector3(55, 0, 0));
            Joint(6, new Vector3(0, Mathf.Clamp(target - lateral, -3, 3) * 7, 0));
        }

        public void Dive(float lateral, float target, float elapsed, float height = 1.15f)
        {
            // Intercept the path at the keeper, slightly ahead of the goal line.
            float offset = target * .93f - lateral;
            float lean = Mathf.Clamp(offset / 2.05f, -1, 1);
            float reach = Mathf.Clamp(offset * .7f, -1.87f, 1.87f);
            float flight = Mathf.Clamp01((elapsed - .135f) / .63f);
            float recover = Mathf.SmoothStep(0, 1, (elapsed - .85f) / .69f);
            float stretch = Mathf.SmoothStep(0, 1, (elapsed - .14f) / .355f) * (1 - recover);
            float bend = Mathf.Sin(Mathf.Clamp01(elapsed / .135f) * Mathf.PI);
            float high = Mathf.InverseLerp(.28f, 2.15f, height);
            float lift = (.065f + Mathf.Abs(lean) * (.22f + high * .31f)) * 4 * flight * (1 - flight);
            float shift = Mathf.SmoothStep(0, 1, (elapsed - .135f) / .425f) * (1 - recover);

            Guard(lateral, guardTarget, guardTime);
            IsAirborne = flight > 0 && flight < 1;
            transform.position += new Vector3(-.25f * shift, lift, reach * shift);
            // Rotate about the hips so the feet trail behind the dive.
            Vector3 hips = body.position;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, 90, lean * (65 - high * 16)), stretch);
            transform.position += hips - body.position;
            body.localPosition += Vector3.up * (-bend * .13f + stretch * (high * .31f - .17f));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float leading = Mathf.Clamp01(-side * lean);
                Reach(i, new Vector3(58 - 43 * leading, 0, side * (39 + 46 * leading)), stretch);
                Reach(i + 2, new Vector3(12 + side * lean * 33, 0, side * 22), stretch);
                Reach(i + 4, new Vector3(33 - leading * 21, 0, 0), stretch);
            }
            Reach(6, new Vector3(-8, lean * 12, -lean * 19), stretch);
        }

        private void Reach(int index, Vector3 angle, float blend)
        {
            var joint = joints[index];
            if (joint) { joint.localRotation = Quaternion.Slerp(joint.localRotation, rest[index] * Quaternion.Euler(angle), blend); }
        }
    }
}
