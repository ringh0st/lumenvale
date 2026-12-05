using UnityEngine;

namespace Lumenvale
{
    /// <summary>The crystal the light has to reach.</summary>
    public sealed class Crystal : MonoBehaviour
    {
        public Transform gemBody;      // spins; faster when awake
        public Renderer[] renderers;   // get the "awake" material
        public Material awakeMaterial;
        public Light glow;

        public bool IsAwake { get; private set; }
        float wakeTime;
        Vector3 baseScale = Vector3.one;

        public void Init()
        {
            if (gemBody) baseScale = gemBody.localScale;
            if (glow) glow.enabled = false;
        }

        public void Wake()
        {
            if (IsAwake) return;
            IsAwake = true;
            wakeTime = Time.time;
            if (awakeMaterial && renderers != null)
                foreach (var r in renderers) if (r) r.sharedMaterial = awakeMaterial;
            if (glow) glow.enabled = true;
        }

        void Update()
        {
            if (!gemBody) return;
            gemBody.Rotate(0f, (IsAwake ? 120f : 15f) * Time.deltaTime, 0f, Space.World);
            if (IsAwake)
            {
                // A happy little pop, then a slow breathing pulse.
                float since = Time.time - wakeTime;
                float pop = 1f + Mathf.Exp(-since * 4f) * 0.5f * Mathf.Cos(since * 14f);
                float breathe = 1f + Mathf.Sin(Time.time * 2.5f) * 0.05f;
                gemBody.localScale = baseScale * (pop * breathe);
            }
        }
    }
}
