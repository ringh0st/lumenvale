using System.Collections.Generic;
using UnityEngine;

namespace Lumenvale
{
    /// <summary>
    /// The Pal hops along behind the hero, following the hero's exact footsteps
    /// (so it never cuts corners across the water).
    /// </summary>
    public sealed class PalFollower : MonoBehaviour
    {
        public Transform target;
        public Transform visual;
        public float followDistance = 1.25f;
        public float speed = 7f;

        readonly List<Vector3> trail = new List<Vector3>();
        float hopPhase;

        public static PalFollower Create(LevelView level, Transform parent, Transform hero)
        {
            LevelTheme theme = level.Theme;
            Transform root = Shapes.Group("Pal", parent, Vector3.zero);
            var pal = root.gameObject.AddComponent<PalFollower>();
            pal.target = hero;

            Transform art = Shapes.Spawn(theme.palPrefab, root, "Pal Art");
            if (!art)
            {
                // A glowing slime: a squashed ball with two eyes.
                art = Shapes.Group("Pal Art", root, Vector3.zero);
                Shapes.Prim(PrimitiveType.Sphere, art, "Slime", new Vector3(0f, 0.27f, 0f), new Vector3(0.62f, 0.54f, 0.62f), theme.pal);
                Shapes.Prim(PrimitiveType.Sphere, art, "Eye L", new Vector3(-0.11f, 0.33f, 0.26f), Vector3.one * 0.085f, theme.eye, default(Vector3), false);
                Shapes.Prim(PrimitiveType.Sphere, art, "Eye R", new Vector3(0.11f, 0.33f, 0.26f), Vector3.one * 0.085f, theme.eye, default(Vector3), false);
            }
            pal.visual = art;

            var glow = Shapes.Group("Pal Glow", root, new Vector3(0f, 0.6f, 0f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.55f, 1f, 0.75f);
            glow.range = 4.5f;
            glow.intensity = 4f;
            glow.shadows = LightShadows.None;

            root.position = hero.position;
            return pal;
        }

        void Update()
        {
            if (!target) return;

            // Remember where the hero has walked.
            Vector3 heroPosition = target.position;
            if (trail.Count == 0 || (trail[trail.Count - 1] - heroPosition).sqrMagnitude > 0.04f)
                trail.Add(heroPosition);

            // How long is the path from the Pal to the hero?
            Vector3 p = transform.position;
            float pathLength = 0f;
            Vector3 from = p;
            for (int i = 0; i < trail.Count; i++)
            {
                pathLength += Vector3.Distance(from, trail[i]);
                from = trail[i];
            }

            // Walk along it until we are close enough.
            float budget = Mathf.Min(speed * Time.deltaTime, pathLength - followDistance);
            bool moving = budget > 0.0005f;
            Vector3 heading = Vector3.zero;
            while (budget > 0f && trail.Count > 0)
            {
                Vector3 to = trail[0] - p;
                float distance = to.magnitude;
                if (distance <= budget)
                {
                    p = trail[0];
                    trail.RemoveAt(0);
                    budget -= distance;
                }
                else
                {
                    heading = to / distance;
                    p += heading * budget;
                    budget = 0f;
                }
            }
            transform.position = p;

            if (heading.sqrMagnitude > 0.5f)
            {
                Quaternion face = Quaternion.LookRotation(heading, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, face, 540f * Time.deltaTime);
            }

            Animate(moving);
        }

        void Animate(bool moving)
        {
            if (!visual) return;

            if (moving) hopPhase += Time.deltaTime * 11f;
            else hopPhase = Mathf.MoveTowards(hopPhase % Mathf.PI, 0f, Time.deltaTime * 10f);

            // Hop with squash and stretch; wobble gently when standing still.
            float hop = Mathf.Abs(Mathf.Sin(hopPhase));
            float squash = moving ? (hop - 0.5f) * 0.3f : Mathf.Sin(Time.time * 3f) * 0.06f;
            visual.localPosition = new Vector3(0f, hop * 0.32f, 0f);
            visual.localScale = new Vector3(1f - squash * 0.5f, 1f + squash, 1f - squash * 0.5f);
        }
    }
}
