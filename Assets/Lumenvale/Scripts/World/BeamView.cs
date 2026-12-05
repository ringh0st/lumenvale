using System.Collections.Generic;
using UnityEngine;

namespace Lumenvale
{
    /// <summary>Draws the beam of light: a bright core, a soft halo, and a spark at every bounce.</summary>
    public sealed class BeamView : MonoBehaviour
    {
        public float coreWidth = 0.09f;
        public float haloWidth = 0.5f;
        public float sparkSize = 0.45f;

        LevelView level;
        readonly List<Transform> cores = new List<Transform>();
        readonly List<Transform> halos = new List<Transform>();
        readonly List<Transform> sparks = new List<Transform>();
        int activeSegments;

        public void Init(LevelView level) { this.level = level; }

        public void Show(BeamResult beam)
        {
            activeSegments = beam.points.Count - 1;

            for (int i = 0; i < activeSegments; i++)
            {
                if (i >= cores.Count) AddSegment();

                Vector3 a = ToWorld(beam.points[i]);
                Vector3 b = ToWorld(beam.points[i + 1]);
                Stretch(cores[i], a, b, coreWidth);
                Stretch(halos[i], a, b, haloWidth);

                // The last spark is bigger when the light is doing something useful there.
                bool last = i == activeSegments - 1;
                sparks[i].position = b;
                sparks[i].gameObject.SetActive(!(last && beam.end == BeamEnd.OffGrid));
                sparks[i].localScale = Vector3.one * (last && beam.crystalLit ? sparkSize * 1.8f : sparkSize);
            }

            for (int i = activeSegments; i < cores.Count; i++)
            {
                cores[i].gameObject.SetActive(false);
                halos[i].gameObject.SetActive(false);
                sparks[i].gameObject.SetActive(false);
            }
        }

        void Update()
        {
            // The halo breathes a little so the light feels alive.
            float pulse = haloWidth * (1f + Mathf.Sin(Time.time * 5f) * 0.12f);
            for (int i = 0; i < activeSegments && i < halos.Count; i++)
            {
                Vector3 s = halos[i].localScale;
                halos[i].localScale = new Vector3(pulse, s.y, pulse);
            }
        }

        Vector3 ToWorld(BeamPoint p) { return level.CellToWorld(p.col, p.row, LevelView.BeamHeight); }

        void AddSegment()
        {
            LevelTheme theme = level.Theme;
            cores.Add(Shapes.Prim(PrimitiveType.Cylinder, transform, "Beam Core", Vector3.zero, Vector3.one,
                theme.beamCore, default(Vector3), false));
            halos.Add(Shapes.Prim(PrimitiveType.Cylinder, transform, "Beam Halo", Vector3.zero, Vector3.one,
                theme.beamHalo, default(Vector3), false));
            sparks.Add(Shapes.Prim(PrimitiveType.Sphere, transform, "Beam Spark", Vector3.zero, Vector3.one,
                theme.beamHalo, default(Vector3), false));
        }

        static void Stretch(Transform segment, Vector3 a, Vector3 b, float width)
        {
            Vector3 along = b - a;
            float length = along.magnitude;
            segment.gameObject.SetActive(length > 0.001f);
            if (length <= 0.001f) return;

            segment.position = (a + b) * 0.5f;
            segment.rotation = Quaternion.FromToRotation(Vector3.up, along / length);
            segment.localScale = new Vector3(width, length * 0.5f, width); // a Unity cylinder is 2 units tall
        }
    }
}
