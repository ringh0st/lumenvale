using UnityEngine;

namespace Lumenvale
{
    /// <summary>The gate that opens when the crystal wakes.</summary>
    public sealed class Gate : MonoBehaviour
    {
        public Transform bars;          // slides down into the ground
        public float openDepth = 2.2f;
        public float openSeconds = 1.1f;

        public bool IsOpen { get; private set; }
        /// <summary>True once the bars are all the way down and the hero may walk through.</summary>
        public bool IsFullyOpen { get { return IsOpen && (progress >= 1f || !bars); } }
        float progress;
        Vector3 closedPosition;

        void Start()
        {
            if (bars) closedPosition = bars.localPosition;
        }

        public void Open() { IsOpen = true; }

        void Update()
        {
            if (!IsOpen || !bars || progress >= 1f) return;
            progress = Mathf.Min(1f, progress + Time.deltaTime / openSeconds);
            float eased = progress * progress * (3f - 2f * progress);
            bars.localPosition = closedPosition + Vector3.down * (openDepth * eased);
        }
    }
}
