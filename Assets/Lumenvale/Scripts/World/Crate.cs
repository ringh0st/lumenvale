using UnityEngine;

namespace Lumenvale
{
    /// <summary>A wooden crate the hero can push one tile at a time. It blocks light.</summary>
    public sealed class Crate : MonoBehaviour
    {
        public int col, row;
        public float slideSpeed = 7f;

        Vector3 target;
        float bump;

        public void Init(int col, int row)
        {
            this.col = col;
            this.row = row;
            target = transform.position;
        }

        public void SlideTo(int col, int row, Vector3 worldPosition)
        {
            this.col = col;
            this.row = row;
            target = worldPosition;
        }

        /// <summary>A little shake to show "it will not go that way".</summary>
        public void Refuse() { bump = 1f; }

        void Update()
        {
            transform.position = Vector3.MoveTowards(transform.position, target, slideSpeed * Time.deltaTime);
            if (bump > 0f)
            {
                bump = Mathf.Max(0f, bump - Time.deltaTime * 4f);
                transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(bump * 25f) * 6f * bump, 0f);
            }
        }
    }
}
