using UnityEngine;

namespace GameHackathon.Core
{
    public sealed class TravellerMotion : MonoBehaviour
    {
        private Transform body, head;
        private Vector3 rest, previous;
        private Quaternion bodyRest, headRest;
        private float time, movement;
        private void Start()
        {
            var visual = transform.Find("Traveller visual");
            if (visual == null) { enabled = false; return; }
            foreach (Transform joint in visual.GetComponentsInChildren<Transform>())
            { if (joint.name == "Body") { body = joint; } if (joint.name == "Head") { head = joint; } }
            if (body == null || head == null) { enabled = false; return; }
            rest = body.localPosition; bodyRest = body.localRotation; headRest = head.localRotation; previous = transform.position;
        }
        private void LateUpdate()
        {
            if (InGameMenu.IsOpen) { return; }
            time += Time.deltaTime;
            float delta = Vector3.Distance(transform.position, previous);
            movement = Mathf.MoveTowards(movement, delta > Time.deltaTime * .2f && delta < 2 ? 1 : 0, Time.deltaTime * 5);
            previous = transform.position;
            body.localPosition = rest + Vector3.up * (.006f * Mathf.Sin(time * 1.7f) + .018f * movement * Mathf.Abs(Mathf.Sin(time * 9)));
            body.localRotation = bodyRest * Quaternion.Euler(2 * movement, Mathf.Sin(time * 4.5f) * 2 * movement, Mathf.Sin(time * .9f) * .6f);
            head.localRotation = headRest * Quaternion.Euler(Mathf.Sin(time * 1.3f) * 1.5f, Mathf.Sin(time * .55f) * 5 * (1 - movement), 0);
        }
    }
}
