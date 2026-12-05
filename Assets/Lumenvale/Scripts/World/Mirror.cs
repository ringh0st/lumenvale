using UnityEngine;

namespace Lumenvale
{
    /// <summary>A mirror on a stand. The hero turns it 45 degrees at a time.</summary>
    public sealed class Mirror : MonoBehaviour
    {
        public int col, row;
        public Transform pivot;      // the part that turns
        public GameObject highlight; // shown when the hero is close enough to use it
        public float turnSpeed = 420f;

        float yaw, targetYaw;

        public void Init(int col, int row, int state)
        {
            this.col = col;
            this.row = row;
            yaw = targetYaw = state * 45f;
            Apply();
            SetHighlight(false);
        }

        public void TurnTo(int state)
        {
            // Always turn the same way round, even when wrapping from "/" back to "-".
            float goal = state * 45f;
            while (goal <= targetYaw) goal += 180f;
            targetYaw = goal;
        }

        public void SetHighlight(bool on)
        {
            if (highlight && highlight.activeSelf != on) highlight.SetActive(on);
        }

        void Update()
        {
            if (yaw != targetYaw)
            {
                yaw = Mathf.MoveTowards(yaw, targetYaw, turnSpeed * Time.deltaTime);
                Apply();
            }
            if (highlight && highlight.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.06f;
                highlight.transform.localScale = new Vector3(pulse, 1f, pulse);
            }
        }

        void Apply()
        {
            if (pivot) pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
