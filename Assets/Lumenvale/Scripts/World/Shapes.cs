using UnityEngine;

namespace Lumenvale
{
    /// <summary>Little helpers for building placeholder art out of simple shapes.</summary>
    public static class Shapes
    {
        // Keeps these engine parts in iPhone builds, where unused ones get stripped out
        // (GameObject.CreatePrimitive needs them).
        static readonly System.Type[] keepInBuild =
        {
            typeof(BoxCollider), typeof(SphereCollider), typeof(CapsuleCollider), typeof(MeshCollider),
            typeof(MeshFilter), typeof(MeshRenderer),
        };

        static Mesh octahedron;

        public static Transform Group(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        /// <summary>A cube, sphere, cylinder... with no collider (the game does not use physics).</summary>
        public static Transform Prim(PrimitiveType type, Transform parent, string name, Vector3 localPosition,
            Vector3 localScale, Material material, Vector3 euler = default(Vector3), bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (collider) Object.Destroy(collider);
            return Place(go, parent, localPosition, localScale, material, euler, shadows);
        }

        /// <summary>A diamond shape, used for the crystal and the gems.</summary>
        public static Transform Diamond(Transform parent, string name, Vector3 localPosition, Vector3 localScale,
            Material material, bool shadows = true)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = Octahedron();
            go.AddComponent<MeshRenderer>();
            return Place(go, parent, localPosition, localScale, material, Vector3.zero, shadows);
        }

        /// <summary>Makes a copy of an art prefab, or returns null when the slot is empty.</summary>
        public static Transform Spawn(GameObject prefab, Transform parent, string name)
        {
            if (!prefab) return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            return go.transform;
        }

        static Transform Place(GameObject go, Transform parent, Vector3 localPosition, Vector3 localScale,
            Material material, Vector3 euler, bool shadows)
        {
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            t.localEulerAngles = euler;
            t.localScale = localScale;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (!shadows)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return t;
        }

        static Mesh Octahedron()
        {
            if (octahedron) return octahedron;

            Vector3 top = new Vector3(0f, 0.5f, 0f), bottom = new Vector3(0f, -0.5f, 0f);
            Vector3[] ring =
            {
                new Vector3(0.5f, 0f, 0f), new Vector3(0f, 0f, 0.5f),
                new Vector3(-0.5f, 0f, 0f), new Vector3(0f, 0f, -0.5f),
            };

            // Every face gets its own three corners so the facets look flat and sharp.
            var vertices = new Vector3[24];
            var triangles = new int[24];
            int v = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 4];
                vertices[v] = top; vertices[v + 1] = b; vertices[v + 2] = a;
                vertices[v + 3] = bottom; vertices[v + 4] = a; vertices[v + 5] = b;
                v += 6;
            }
            for (int i = 0; i < 24; i++) triangles[i] = i;

            octahedron = new Mesh { name = "Octahedron" };
            octahedron.vertices = vertices;
            octahedron.triangles = triangles;
            octahedron.RecalculateNormals();
            octahedron.RecalculateBounds();
            return octahedron;
        }
    }
}
