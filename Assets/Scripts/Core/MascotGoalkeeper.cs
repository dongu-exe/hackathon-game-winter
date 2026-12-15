using UnityEngine;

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
        private Renderer[] surfaces;

        private void Awake()
        {
            if (rig == null) { rig = GetComponent<MascotRig>(); }
            rig.enabled = false;
            surfaces = GetComponentsInChildren<MeshRenderer>();
            body = rig.head.parent; bodyRest = body.localPosition;
            joints = new[] { rig.arms[0], rig.arms[1], rig.legs[0], rig.legs[1],
                rig.arms[0].Find("ForearmL"), rig.arms[1].Find("ForearmR"), rig.head };
            rest = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++)
            { if (joints[i] != null) { rest[i] = joints[i].localRotation; } }
        }

        private void Update()
        {
            if (controlled || InGameMenu.IsOpen) { return; }
            clock += Time.deltaTime;
            Guard(Mathf.Sin(clock * 1.4f) * .8f, 0, clock);
        }

        public bool TrySave(Vector3 from, Vector3 to, float radius, out Vector3 contact)
        {
            Vector3 motion = to - from;
            float length = motion.magnitude, nearest = float.PositiveInfinity;
            var ray = new Ray(from, length > .0001f ? motion / length : Vector3.right);
            foreach (var surface in surfaces)
            {
                var bounds = surface.bounds; bounds.Expand(radius * 2);
                float distance = 0;
                if (bounds.Contains(from) || (bounds.IntersectRay(ray, out distance) && distance <= length))
                { nearest = Mathf.Min(nearest, Mathf.Max(0, distance)); }
            }
            contact = float.IsPositiveInfinity(nearest) ? to : ray.GetPoint(nearest);
            return !float.IsPositiveInfinity(nearest);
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
            float step = Mathf.Sin(elapsed * 7);
            transform.SetPositionAndRotation(new Vector3(52, .08f + .025f * Mathf.Abs(step), lateral),
                Quaternion.Euler(0, 90, step * 3));
            body.localPosition = bodyRest - Vector3.up * .07f;
            Joint(0, new Vector3(-28, 0, -42)); Joint(1, new Vector3(-28, 0, 42));
            Joint(2, new Vector3(12 + step * 12, 0, -5)); Joint(3, new Vector3(12 - step * 12, 0, 5));
            Joint(4, new Vector3(-55, 0, 0)); Joint(5, new Vector3(-55, 0, 0));
            Joint(6, new Vector3(0, Mathf.Clamp(target - lateral, -3, 3) * 7, 0));
        }

        public void Dive(float lateral, float target, float elapsed)
        {
            float reach = Mathf.Clamp(target - lateral, -1.5f, 1.5f), side = Mathf.Abs(reach) < .15f ? 0 : Mathf.Sign(reach);
            float sideways = Mathf.Clamp01(Mathf.Abs(reach) / .7f);
            float flight = Mathf.Clamp01((elapsed - .12f) / .56f);
            float launch = Mathf.SmoothStep(0, 1, flight);
            float recover = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - .93f) / .64f));
            float stretch = Mathf.Sin(flight * Mathf.PI * .5f) * (1 - recover);
            float height = 4 * Mathf.Lerp(.18f, .72f, sideways) * flight * (1 - flight);
            IsAirborne = elapsed > .12f && elapsed < .68f;
            transform.SetPositionAndRotation(new Vector3(52 - .22f * launch, .08f + height, lateral + reach * launch),
                Quaternion.Euler(0, 90, side * stretch * sideways * 67));
            float crouch = elapsed < .12f ? Mathf.Sin(elapsed / .12f * Mathf.PI) * .15f : .07f * recover;
            body.localPosition = bodyRest - Vector3.up * crouch;
            Joint(0, new Vector3(-28 - 72 * stretch, 0, -42 - 40 * stretch));
            Joint(1, new Vector3(-28 - 72 * stretch, 0, 42 + 40 * stretch));
            Joint(2, new Vector3(12 + 38 * stretch, 0, -side * 22 * stretch));
            Joint(3, new Vector3(12 - 22 * stretch, 0, side * 32 * stretch));
            Joint(4, new Vector3(-55 + 40 * stretch, 0, 0)); Joint(5, new Vector3(-55 + 40 * stretch, 0, 0));
            Joint(6, new Vector3(-8 * stretch, side * 12 * stretch, 0));
        }
    }
}
