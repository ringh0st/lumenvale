using UnityEngine;

namespace Lumenvale
{
    /// <summary>The slanted "toy diorama" camera that glides after the hero.</summary>
    public sealed class IsoCameraRig : MonoBehaviour
    {
        public Transform target;
        public float pitch = 48f;      // how steeply we look down
        public float yaw = 45f;        // which corner we look from
        public float distance = 24f;
        public float minDistance = 14f;
        public float maxDistance = 36f;
        public float fieldOfView = 30f;
        public float smoothTime = 0.25f;
        public Vector3 lookOffset = new Vector3(0f, 0.8f, 0f);

        Camera cam;
        Vector3 focus, velocity;

        void Awake() { cam = GetComponent<Camera>(); }

        /// <summary>Swing the camera around the hero (drag on the screen).</summary>
        public void Orbit(float degrees) { yaw += degrees; }

        /// <summary>Move closer or further away (pinch, or mouse wheel). Above 1 = further.</summary>
        public void Zoom(float factor) { distance = Mathf.Clamp(distance * factor, minDistance, maxDistance); }

        /// <summary>Jump straight to the target (used when a level starts).</summary>
        public void Snap()
        {
            if (!target) return;
            focus = target.position + lookOffset;
            velocity = Vector3.zero;
            Apply();
        }

        void LateUpdate()
        {
            if (!target) return;
            focus = Vector3.SmoothDamp(focus, target.position + lookOffset, ref velocity, smoothTime);
            Apply();
        }

        void Apply()
        {
            float pullBack = distance;
            if (cam)
            {
                cam.orthographic = false;
                cam.fieldOfView = fieldOfView;
                // Holding the phone upright shows less to the sides, so step back a bit.
                if (cam.aspect < 1f) pullBack *= 1.45f;
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * pullBack, rotation);
        }
    }
}
