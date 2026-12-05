using UnityEngine;

namespace Lumenvale
{
    /// <summary>Gentle bobbing and spinning for gems, lily pads and other floaty things.</summary>
    public sealed class Bobber : MonoBehaviour
    {
        public float height = 0.1f;
        public float speed = 1.5f;
        public float spin = 0f;
        public float phase;

        Vector3 basePosition;

        void Start() { basePosition = transform.localPosition; }

        void Update()
        {
            transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(Time.time * speed + phase) * height);
            if (spin != 0f) transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
        }
    }
}
