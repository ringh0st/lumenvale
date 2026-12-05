using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Lumenvale
{
    /// <summary>
    /// An invisible sheet behind the buttons that catches touches on the game world:
    ///   quick tap           -> "the player tapped here" (used to tap mirrors)
    ///   one-finger drag     -> swing the camera
    ///   two-finger pinch / mouse wheel -> zoom
    /// </summary>
    public sealed class TouchSurface : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IScrollHandler
    {
        public Action<Vector2> onTap;   // screen position
        public Action<float> onOrbit;   // degrees
        public Action<float> onZoom;    // factor, above 1 = zoom out

        readonly Dictionary<int, Vector2> fingers = new Dictionary<int, Vector2>();
        float travelled;
        bool wasPinch;

        public void OnPointerDown(PointerEventData e)
        {
            if (fingers.Count == 0) { travelled = 0f; wasPinch = false; }
            fingers[e.pointerId] = e.position;
            if (fingers.Count > 1) wasPinch = true;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!fingers.ContainsKey(e.pointerId)) return;

            if (fingers.Count == 1)
            {
                travelled += e.delta.magnitude;
                if (travelled > Screen.height * 0.02f && onOrbit != null)
                    onOrbit(e.delta.x / Mathf.Max(1, Screen.width) * 220f);
            }
            else
            {
                float before = Spread();
                fingers[e.pointerId] = e.position;
                float after = Spread();
                if (before > 1f && after > 1f && onZoom != null) onZoom(before / after);
                return;
            }
            fingers[e.pointerId] = e.position;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!fingers.Remove(e.pointerId)) return;
            if (fingers.Count == 0 && !wasPinch && travelled <= Screen.height * 0.02f && onTap != null)
                onTap(e.position);
        }

        public void OnScroll(PointerEventData e)
        {
            if (onZoom != null && Mathf.Abs(e.scrollDelta.y) > 0.01f) onZoom(e.scrollDelta.y > 0f ? 0.92f : 1.08f);
        }

        void OnDisable() { fingers.Clear(); }

        /// <summary>Distance between the first two fingers.</summary>
        float Spread()
        {
            Vector2 a = Vector2.zero, b = Vector2.zero;
            int i = 0;
            foreach (Vector2 p in fingers.Values)
            {
                if (i == 0) a = p; else if (i == 1) b = p;
                i++;
            }
            return i >= 2 ? Vector2.Distance(a, b) : 0f;
        }
    }
}
