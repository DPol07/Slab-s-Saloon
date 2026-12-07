using UnityEngine;

namespace SlabsSaloon.Environment
{
    /// <summary>Small periodic rotation, used for the batwing doors, hanging lamps and signs.</summary>
    public class GentleSway : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float amplitude = 3f;
        public float period = 4f;
        public float phase;

        Quaternion _base;

        void Awake() => _base = transform.localRotation;

        void Update()
        {
            float t = (Time.time / Mathf.Max(0.01f, period) + phase) * Mathf.PI * 2f;
            float angle = Mathf.Sin(t) * amplitude + Mathf.Sin(t * 2.3f + 1.1f) * amplitude * 0.25f;
            transform.localRotation = _base * Quaternion.AngleAxis(angle, axis);
        }
    }
}
