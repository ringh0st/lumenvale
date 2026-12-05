using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenvale
{
    /// <summary>
    /// Placeholder icons drawn by code (circle, heart, gem, star, hand, boot, bag...),
    /// so the game needs no image files yet. Swap for real UI art later.
    /// </summary>
    public static class UiSprites
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Circle { get { return Get("circle", 96, (u, v) => u * u + v * v <= 0.94f); } }

        public static Sprite Ring
        {
            get { return Get("ring", 96, (u, v) => { float d = u * u + v * v; return d <= 0.94f && d >= 0.62f; }); }
        }

        /// <summary>A rounded box that can stretch to any size without squashing its corners.</summary>
        public static Sprite Rounded
        {
            get { return Get("rounded", 64, (u, v) => Box(u, v, 0f, 0f, 0.97f, 0.97f, 0.5f), 20f); }
        }

        public static Sprite Heart
        {
            get
            {
                return Get("heart", 96, (u, v) =>
                {
                    float x = u * 1.25f, y = v * 1.25f + 0.2f;
                    float a = x * x + y * y - 1f;
                    return a * a * a - x * x * y * y * y <= 0f;
                });
            }
        }

        public static Sprite Diamond { get { return Get("diamond", 96, (u, v) => Mathf.Abs(u) * 1.25f + Mathf.Abs(v) <= 0.95f); } }

        public static Sprite Star
        {
            get
            {
                return Get("star", 128, (u, v) =>
                {
                    // Count how many edges of a 10-corner star lie to one side of the point.
                    bool inside = false;
                    for (int i = 0, j = 9; i < 10; j = i++)
                    {
                        Vector2 a = StarCorner(i), b = StarCorner(j);
                        if ((a.y > v) != (b.y > v) && u < (b.x - a.x) * (v - a.y) / (b.y - a.y) + a.x) inside = !inside;
                    }
                    return inside;
                });
            }
        }

        public static Sprite Check
        {
            get
            {
                return Get("check", 96, (u, v) =>
                    Capsule(u, v, -0.55f, 0.0f, -0.15f, -0.42f, 0.16f) || Capsule(u, v, -0.15f, -0.42f, 0.6f, 0.45f, 0.16f));
            }
        }

        public static Sprite Hand
        {
            get
            {
                return Get("hand", 128, (u, v) =>
                    Box(u, v, 0.05f, -0.35f, 0.42f, 0.36f, 0.2f)
                    || Capsule(u, v, -0.26f, -0.1f, -0.28f, 0.52f, 0.095f)
                    || Capsule(u, v, -0.05f, -0.1f, -0.05f, 0.72f, 0.095f)
                    || Capsule(u, v, 0.16f, -0.1f, 0.17f, 0.64f, 0.095f)
                    || Capsule(u, v, 0.37f, -0.1f, 0.39f, 0.42f, 0.09f)
                    || Capsule(u, v, -0.3f, -0.45f, -0.62f, -0.08f, 0.105f));
            }
        }

        public static Sprite Boot
        {
            get
            {
                return Get("boot", 128, (u, v) =>
                    Box(u, v, -0.2f, 0.15f, 0.26f, 0.55f, 0.1f)          // leg
                    || Box(u, v, 0.1f, -0.38f, 0.56f, 0.24f, 0.2f)       // foot
                    || Box(u, v, 0.1f, -0.68f, 0.6f, 0.06f, 0.05f));     // sole
            }
        }

        public static Sprite Bag
        {
            get
            {
                return Get("bag", 128, (u, v) =>
                {
                    bool body = Box(u, v, 0f, -0.2f, 0.6f, 0.5f, 0.22f);
                    float dx = u, dy = v - 0.3f, d = dx * dx + dy * dy;
                    bool handle = v > 0.3f && d <= 0.40f * 0.40f && d >= 0.26f * 0.26f;
                    bool clasp = Box(u, v, 0f, -0.08f, 0.12f, 0.1f, 0.05f);
                    return (body && !clasp) || handle;
                });
            }
        }

        // ------------------------------------------------------------------ drawing helpers

        static Vector2 StarCorner(int i)
        {
            float radius = (i % 2 == 0) ? 0.96f : 0.42f;
            float angle = i * Mathf.PI / 5f;
            return new Vector2(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius);
        }

        /// <summary>Rounded box centred on (cx, cy) with half-size (hx, hy).</summary>
        static bool Box(float u, float v, float cx, float cy, float hx, float hy, float corner)
        {
            float qx = Mathf.Abs(u - cx) - (hx - corner);
            float qy = Mathf.Abs(v - cy) - (hy - corner);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return ox * ox + oy * oy <= corner * corner && qx <= corner && qy <= corner;
        }

        /// <summary>A sausage shape from (ax, ay) to (bx, by).</summary>
        static bool Capsule(float u, float v, float ax, float ay, float bx, float by, float radius)
        {
            float px = u - ax, py = v - ay, dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01((px * dx + py * dy) / (dx * dx + dy * dy));
            float ex = px - dx * t, ey = py - dy * t;
            return ex * ex + ey * ey <= radius * radius;
        }

        static Sprite Get(string name, int size, Func<float, float, bool> inside, float border = 0f)
        {
            Sprite sprite;
            if (cache.TryGetValue(name, out sprite) && sprite) return sprite;

            // Test several points inside every pixel to get smooth edges.
            const int samples = 4;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float u = (x + (sx + 0.5f) / samples) / size * 2f - 1f;
                            float v = (y + (sy + 0.5f) / samples) / size * 2f - 1f;
                            if (inside(u, v)) hits++;
                        }
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(hits * 255 / (samples * samples)));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "ui_" + name;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = name;
            cache[name] = sprite;
            return sprite;
        }
    }
}
