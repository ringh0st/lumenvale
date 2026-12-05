using UnityEngine;

namespace Lumenvale
{
    /// <summary>A crystal. It glows while light touches it and goes dark again when the light leaves.</summary>
    public sealed class Crystal : MonoBehaviour
    {
        public int col, row;
        public Transform gemBody;        // spins; faster when lit
        public Renderer[] renderers;     // swap between the two materials below
        public Material asleepMaterial;
        public Material litMaterial;
        public Light glow;

        public bool IsLit { get; private set; }
        float litTime;
        Vector3 baseScale = Vector3.one;

        public void Init(int col, int row)
        {
            this.col = col;
            this.row = row;
            if (gemBody) baseScale = gemBody.localScale;
            if (glow) glow.enabled = false;
        }

        public void SetLit(bool lit)
        {
            if (IsLit == lit) return;
            IsLit = lit;
            litTime = Time.time;

            Material material = lit ? litMaterial : asleepMaterial;
            if (material && renderers != null)
                foreach (var r in renderers) if (r) r.sharedMaterial = material;
            if (glow) glow.enabled = lit;
            if (!lit && gemBody) gemBody.localScale = baseScale;
        }

        void Update()
        {
            if (!gemBody) return;
            gemBody.Rotate(0f, (IsLit ? 120f : 15f) * Time.deltaTime, 0f, Space.World);
            if (IsLit)
            {
                // A happy little pop, then a slow breathing pulse.
                float since = Time.time - litTime;
                float pop = 1f + Mathf.Exp(-since * 4f) * 0.5f * Mathf.Cos(since * 14f);
                float breathe = 1f + Mathf.Sin(Time.time * 2.5f) * 0.05f;
                gemBody.localScale = baseScale * (pop * breathe);
            }
        }
    }
}
