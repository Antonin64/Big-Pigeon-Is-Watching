using UnityEngine;

namespace BigPigeon
{
    /// Swings the legs of a person by the distance actually covered.
    public sealed class Walk : MonoBehaviour
    {
        Transform left, right;
        Vector3 last;
        float stride, swing;

        void Start()
        {
            left = transform.Find("LegL");
            right = transform.Find("LegR");
            last = transform.position;
        }

        void LateUpdate()
        {
            var moved = transform.position - last;
            last = transform.position;
            moved.y = 0;
            float distance = moved.magnitude;
            if (left == null || right == null || Time.deltaTime <= 0) return;
            if (distance < 1) stride += distance * 4.2f;
            // Slow walkers take short steps.
            float target = distance < 1 ? Mathf.Clamp(distance / Time.deltaTime * 60, 0, 30) : 0;
            swing = Mathf.Lerp(swing, target, Time.deltaTime * 6);
            float angle = Mathf.Sin(stride) * swing;
            left.localRotation = Quaternion.Euler(angle, 0, 0);
            right.localRotation = Quaternion.Euler(-angle, 0, 0);
        }
    }
}
