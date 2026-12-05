using UnityEngine;
using UnityEngine.EventSystems;

namespace Lumenvale
{
    /// <summary>The on-screen joystick. Drag the knob; it writes into GameInput.Stick.</summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float deadZone = 0.12f;

        RectTransform area;

        void Awake() { area = (RectTransform)transform; }

        void OnDisable() { Release(); }

        public void OnPointerDown(PointerEventData eventData) { Move(eventData); }

        public void OnDrag(PointerEventData eventData) { Move(eventData); }

        public void OnPointerUp(PointerEventData eventData) { Release(); }

        void Move(PointerEventData eventData)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position,
                    eventData.pressEventCamera, out local)) return;

            float reach = area.rect.width * 0.5f - (knob ? knob.rect.width * 0.25f : 0f);
            Vector2 value = Vector2.ClampMagnitude(local / Mathf.Max(1f, reach), 1f);
            if (knob) knob.anchoredPosition = value * reach;
            GameInput.Stick = value.magnitude < deadZone ? Vector2.zero : value;
        }

        void Release()
        {
            if (knob) knob.anchoredPosition = Vector2.zero;
            GameInput.Stick = Vector2.zero;
        }
    }
}
