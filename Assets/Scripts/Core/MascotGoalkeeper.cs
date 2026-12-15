using UnityEngine;
using UnityEngine.SceneManagement;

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
        private MeshFilter[] surfaces;
        private Matrix4x4[] previousPose;
        private Scene collisionScene;
        private float guardTime, guardTarget;
        private const float Spacing = 16f;

        private void Awake()
        {
            if (rig == null) { rig = GetComponent<MascotRig>(); }
            rig.enabled = false;
            surfaces = GetComponentsInChildren<MeshFilter>();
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

        // Cast in each rigid part's local space. The ball moves relative to both
        // poses, so even a fast glove crossing its path between frames counts.
        private void PrepareSurfaces()
        {
            collisionScene = SceneManager.CreateScene("Keeper contact", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            previousPose = new Matrix4x4[surfaces.Length];
            for (int i = 0; i < surfaces.Length; i++)
            {
                var copy = new GameObject(surfaces[i].name);
                SceneManager.MoveGameObjectToScene(copy, collisionScene);
                copy.transform.position = Vector3.right * (i * Spacing);
                copy.AddComponent<MeshCollider>().sharedMesh = surfaces[i].sharedMesh;
            }
            Physics.SyncTransforms();
            RememberPose();
        }

        private void OnDestroy()
        {
            if (collisionScene.IsValid() && collisionScene.isLoaded) { SceneManager.UnloadSceneAsync(collisionScene); }
        }

        public void RememberPose()
        {
            if (previousPose == null) { return; }
            for (int i = 0; i < surfaces.Length; i++)
            {
                previousPose[i] = surfaces[i].transform.worldToLocalMatrix;
            }
        }

        public bool TrySave(Vector3 from, Vector3 to, float radius, out Vector3 contact)
        {
            if (previousPose == null) { PrepareSurfaces(); }
            float nearest = float.PositiveInfinity;
            var physics = collisionScene.GetPhysicsScene();
            for (int i = 0; i < surfaces.Length; i++)
            {
                Transform part = surfaces[i].transform;
                Vector3 start = previousPose[i].MultiplyPoint3x4(from);
                Vector3 delta = part.InverseTransformPoint(to) - start;
                float length = delta.magnitude;
                float r = radius / part.lossyScale.x;
                var bounds = surfaces[i].sharedMesh.bounds;
                bounds.Expand(2 * r);
                if (length < .00001f) { continue; }
                if (!bounds.Contains(start) && (!bounds.IntersectRay(new Ray(start, delta), out float entry) || entry > length))
                {
                    continue;
                }
                Vector3 origin = start + Vector3.right * (i * Spacing);
                if (physics.SphereCast(origin, r, delta / length, out var hit, length))
                {
                    nearest = Mathf.Min(nearest, hit.distance / length);
                }
            }
            contact = Vector3.Lerp(from, to, Mathf.Min(1, nearest));
            return nearest <= 1;
        }

        public void TakeControl()
        {
            controlled = true;
            if (Application.isPlaying && previousPose == null) { PrepareSurfaces(); }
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
            float reach = Mathf.Clamp(target - lateral, -1.6f, 1.6f);
            float lean = Mathf.Clamp(reach / 1.25f, -1, 1);
            float flight = Mathf.Clamp01((elapsed - .11f) / .56f);
            float recover = Mathf.SmoothStep(0, 1, (elapsed - .8f) / .85f);
            float launch = Mathf.SmoothStep(0, 1, flight);
            float stretch = Mathf.Sin(flight * Mathf.PI * .5f) * (1 - recover);
            float bend = Mathf.Sin(Mathf.Clamp01(elapsed / .11f) * Mathf.PI);
            float high = Mathf.InverseLerp(.28f, 2.15f, height);
            float lift = (.07f + high * .46f + Mathf.Abs(lean) * .32f) * 4 * flight * (1 - flight);
            float shift = launch * (1 - recover);

            Guard(lateral, guardTarget, guardTime);
            IsAirborne = flight > 0 && flight < 1;
            transform.position += new Vector3(-.25f * shift, lift, reach * shift);
            // Rotate about the hips so the feet trail behind the dive.
            Vector3 hips = body.position;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, 90, lean * (76 - high * 28)), stretch);
            transform.position += hips - body.position;
            body.localPosition += Vector3.up * (-bend * .13f + stretch * (high * .31f - .17f));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float leading = Mathf.Clamp01(-side * lean);
                Reach(i, new Vector3(68 - 40 * leading, 0, side * (55 + 54 * leading)), stretch);
                Reach(i + 2, new Vector3(12 + side * lean * 33, 0, side * 22), stretch);
                Reach(i + 4, new Vector3(16, 0, 0), stretch);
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
