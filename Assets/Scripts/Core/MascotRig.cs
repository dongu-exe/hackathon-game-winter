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
        private float clock;
        private Quaternion headRest, tailRest;
        private Quaternion[] legRest, shinRest, trunkRest, earRest, armRest;

        private static Quaternion[] Rest(Transform[] joints)
        {
            var result = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++) { result[i] = joints[i].localRotation; }
            return result;
        }
        private void Awake()
        {
            if (head != null) { headRest = head.localRotation; }
            if (tail != null) { tailRest = tail.localRotation; }
            legRest = Rest(legs); shinRest = Rest(shins); trunkRest = Rest(trunk); earRest = Rest(ears); armRest = Rest(arms);
        }
        private void Update() { clock += Time.deltaTime; Pose(clock); }
        public void SetWalking(bool enabled) { walking = enabled; }
        public void Pose(float elapsed)
        {
            if (legRest == null) { Awake(); }
            float phase = elapsed * strideSpeed * Mathf.PI;
            if (head != null) { head.localRotation = headRest * Quaternion.Euler(Mathf.Sin(elapsed * .7f) * 2f, Mathf.Sin(elapsed * .45f) * 3f, 0); }
            if (tail != null) { tail.localRotation = tailRest * Quaternion.Euler(0, Mathf.Sin(elapsed * 1.1f) * 9f, 0); }
            for (int i = 0; i < legs.Length; i++)
            { legs[i].localRotation = legRest[i] * Quaternion.Euler(walking ? Mathf.Sin(phase + (i % 3 == 0 ? 0 : Mathf.PI)) * 18f : 0, 0, 0); }
            for (int i = 0; i < shins.Length; i++)
            { shins[i].localRotation = shinRest[i] * Quaternion.Euler(walking ? Mathf.Max(0, Mathf.Sin(phase + i * Mathf.PI)) * 20f : 0, 0, 0); }
            for (int i = 0; i < trunk.Length; i++)
            { trunk[i].localRotation = trunkRest[i] * Quaternion.Euler(Mathf.Sin(elapsed * .6f + i * .5f) * 3f, Mathf.Sin(elapsed * .5f + i) * 2f, 0); }
            for (int i = 0; i < ears.Length; i++)
            { ears[i].localRotation = earRest[i] * Quaternion.Euler(0, Mathf.Sin(elapsed * .8f) * 4f, 0); }
            for (int i = 0; i < arms.Length; i++)
            { arms[i].localRotation = armRest[i] * Quaternion.Euler((walking ? Mathf.Sin(phase + i * Mathf.PI) * 12f : Mathf.Sin(elapsed * .8f + i) * 1.5f) + gesture * 42f, 0, (i % 2 == 0 ? 1 : -1) * gesture * 20f); }
        }
    }
}
