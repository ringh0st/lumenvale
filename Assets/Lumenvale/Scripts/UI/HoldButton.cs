using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Lumenvale
{
    /// <summary>A round touch button. Reports the moment it is pressed and whether it is held down.</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action onPress;         // once, when the finger lands
        public Action<bool> onHeld;    // true while held, false on release

        bool held;
        float squish;

        public void OnPointerDown(PointerEventData eventData)
        {
            held = true;
            if (onPress != null) onPress();
            if (onHeld != null) onHeld(true);
        }

        public void OnPointerUp(PointerEventData eventData) { Let(); }

        void OnDisable() { Let(); }

        void Let()
        {
            if (!held) return;
            held = false;
            if (onHeld != null) onHeld(false);
        }

        void Update()
        {
            // Shrink a little while pressed so it feels like a real button.
            squish = Mathf.MoveTowards(squish, held ? 1f : 0f, Time.unscaledDeltaTime * 12f);
            transform.localScale = Vector3.one * (1f - squish * 0.1f);
        }
    }
}
