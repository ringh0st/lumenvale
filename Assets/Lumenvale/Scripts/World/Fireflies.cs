using UnityEngine;

namespace Lumenvale
{
    /// <summary>Little glowing dots that drift around the level.</summary>
    public sealed class Fireflies : MonoBehaviour
    {
        Transform[] flies;
        Vector3[] homes;
        float[] seeds;

        public void Init(LevelView level, int count)
        {
            flies = new Transform[count];
            homes = new Vector3[count];
            seeds = new float[count];
            Vector3 half = level.HalfSize + new Vector3(3f, 0f, 3f);

            for (int i = 0; i < count; i++)
            {
                float x = (LevelView.Hash(i, 1, 21) * 2f - 1f) * half.x;
                float z = (LevelView.Hash(i, 2, 22) * 2f - 1f) * half.z;
                float y = 0.5f + LevelView.Hash(i, 3, 23) * 2.4f;
                homes[i] = new Vector3(x, y, z);
                seeds[i] = LevelView.Hash(i, 4, 24) * 100f;
                flies[i] = Shapes.Prim(PrimitiveType.Sphere, transform, "Firefly", homes[i], Vector3.one * 0.1f,
                    level.Theme.firefly, default(Vector3), false);
            }
        }

        void Update()
        {
            if (flies == null) return;
            float t = Time.time;
            for (int i = 0; i < flies.Length; i++)
            {
                float s = seeds[i];
                Vector3 drift = new Vector3(
                    Mathf.Sin(t * 0.50f + s) + Mathf.Sin(t * 0.23f + s * 1.7f),
                    Mathf.Sin(t * 0.70f + s * 2.3f) * 0.4f,
                    Mathf.Cos(t * 0.40f + s * 0.6f) + Mathf.Sin(t * 0.31f + s * 1.1f));
                flies[i].localPosition = homes[i] + drift * 0.8f;

                // Blink on and off like real fireflies.
                float blink = Mathf.Clamp01(Mathf.Sin(t * 1.3f + s) * 1.5f + 0.4f);
                flies[i].localScale = Vector3.one * (0.04f + 0.1f * blink);
            }
        }
    }
}
