using UnityEngine;

namespace Lumenvale
{
    /// <summary>A gem to collect.</summary>
    public sealed class Gem : MonoBehaviour
    {
        public int col, row;
        public bool Collected { get; private set; }
        float collectTime;

        public void Collect()
        {
            Collected = true;
            collectTime = Time.time;
            var bobber = GetComponent<Bobber>();
            if (bobber) bobber.enabled = false;
        }

        void Update()
        {
            if (!Collected) return;
            // Fly up and shrink away.
            float t = (Time.time - collectTime) / 0.35f;
            transform.position += Vector3.up * (4f * Time.deltaTime);
            transform.localScale = Vector3.one * Mathf.Max(0f, 1f - t);
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
