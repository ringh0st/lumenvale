using UnityEngine;

namespace Lumenvale
{
    /// <summary>
    /// Walks the hero around the stone paths. There is no physics: the hero simply
    /// may not step onto a cell the level says is not walkable (water, mirrors, crates, a shut gate).
    /// </summary>
    public sealed class HeroController : MonoBehaviour
    {
        public float walkSpeed = 3.4f;
        public float runSpeed = 5.8f;
        public float radius = 0.32f;
        public float turnSpeed = 720f;

        public Transform visual;      // the part that bobs up and down
        public Transform viewCamera;  // "up" on the joystick means "away from this camera"
        public bool canMove = true;

        public bool IsMoving { get; private set; }
        /// <summary>Called after the hero pushes (or tries to push) a crate.</summary>
        public System.Action CratePushed;

        public float pushDelay = 0.3f; // lean on a crate this long before it moves

        LevelView level;
        float stepPhase, pushTimer;

        public static HeroController Create(LevelView level, Transform parent)
        {
            LevelTheme theme = level.Theme;
            Transform root = Shapes.Group("Hero", parent, Vector3.zero);
            var hero = root.gameObject.AddComponent<HeroController>();
            hero.level = level;

            Transform art = Shapes.Spawn(theme.heroPrefab, root, "Hero Art");
            if (!art)
            {
                art = Shapes.Group("Hero Art", root, Vector3.zero);
                Shapes.Prim(PrimitiveType.Capsule, art, "Body", new Vector3(0f, 0.5f, 0f), new Vector3(0.62f, 0.42f, 0.62f), theme.hero);
                Shapes.Prim(PrimitiveType.Cylinder, art, "Scarf", new Vector3(0f, 0.9f, 0f), new Vector3(0.5f, 0.06f, 0.5f), theme.heroAccent);
                Shapes.Prim(PrimitiveType.Sphere, art, "Head", new Vector3(0f, 1.2f, 0f), Vector3.one * 0.58f, theme.skin);
                Shapes.Prim(PrimitiveType.Sphere, art, "Hat", new Vector3(0f, 1.36f, -0.02f), new Vector3(0.6f, 0.42f, 0.6f), theme.heroAccent);
                Shapes.Prim(PrimitiveType.Sphere, art, "Hat Bobble", new Vector3(0f, 1.62f, -0.02f), Vector3.one * 0.16f, theme.skin);
                Shapes.Prim(PrimitiveType.Sphere, art, "Eye L", new Vector3(-0.12f, 1.2f, 0.26f), Vector3.one * 0.09f, theme.eye, default(Vector3), false);
                Shapes.Prim(PrimitiveType.Sphere, art, "Eye R", new Vector3(0.12f, 1.2f, 0.26f), Vector3.one * 0.09f, theme.eye, default(Vector3), false);
                Shapes.Prim(PrimitiveType.Sphere, art, "Foot L", new Vector3(-0.15f, 0.07f, 0.04f), new Vector3(0.22f, 0.14f, 0.32f), theme.eye);
                Shapes.Prim(PrimitiveType.Sphere, art, "Foot R", new Vector3(0.15f, 0.07f, 0.04f), new Vector3(0.22f, 0.14f, 0.32f), theme.eye);
            }
            hero.visual = art;

            root.position = level.CellToWorld(level.Grid.StartCol, level.Grid.StartRow);
            return hero;
        }

        void Update()
        {
            Vector2 input = canMove ? GameInput.Move : Vector2.zero;
            Vector3 wish = CameraRelative(input);
            IsMoving = wish.sqrMagnitude > 0.0025f;

            if (IsMoving)
            {
                float speed = GameInput.Run ? runSpeed : walkSpeed;
                Vector3 step = wish * (speed * Time.deltaTime);

                // Try sideways and forwards separately, so the hero slides along edges
                // instead of getting stuck on them.
                Vector3 p = transform.position;
                Vector3 tryX = p + new Vector3(step.x, 0f, 0f);
                if (level.CanStand(tryX, radius)) p = tryX;
                Vector3 tryZ = p + new Vector3(0f, 0f, step.z);
                if (level.CanStand(tryZ, radius)) p = tryZ;
                transform.position = p;

                Quaternion face = Quaternion.LookRotation(wish.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, face, turnSpeed * Time.deltaTime);

                stepPhase += Time.deltaTime * speed * 2.6f;
                TryPush(wish.normalized);
            }
            else
            {
                pushTimer = 0f;
                // Settle back onto both feet.
                stepPhase = Mathf.MoveTowards(stepPhase % Mathf.PI, 0f, Time.deltaTime * 8f);
            }

            if (visual)
            {
                float hop = Mathf.Abs(Mathf.Sin(stepPhase)) * 0.12f;
                float breathe = IsMoving ? 0f : Mathf.Sin(Time.time * 2f) * 0.015f;
                visual.localPosition = new Vector3(0f, hop, 0f);
                visual.localScale = new Vector3(1f - breathe, 1f + breathe, 1f - breathe);
            }
        }

        /// <summary>Walking into a crate for a moment pushes it one tile away from the hero.</summary>
        void TryPush(Vector3 heading)
        {
            int col, row;
            level.WorldToCell(transform.position, out col, out row);

            for (int i = 0; i < 4; i++)
            {
                Dir dir = (Dir)i;
                int crateCol = col + DirUtil.Dc(dir), crateRow = row + DirUtil.Dr(dir);
                if (!level.Grid.HasCrate(crateCol, crateRow)) continue;

                // Are we walking towards it, and standing right against it?
                Vector3 toCrate = LevelView.DirToVector(dir);
                Vector3 offset = level.CellToWorld(crateCol, crateRow) - transform.position;
                float along = Vector3.Dot(offset, toCrate);
                float sideways = (offset - toCrate * along).magnitude;
                if (Vector3.Dot(heading, toCrate) < 0.5f || along > LevelView.CellSize * 0.5f + radius + 0.2f || sideways > 0.75f)
                    continue;

                pushTimer += Time.deltaTime;
                if (pushTimer >= pushDelay)
                {
                    pushTimer = 0f;
                    level.TryPushCrate(crateCol, crateRow, dir);
                    if (CratePushed != null) CratePushed();
                }
                return;
            }
            pushTimer = 0f;
        }

        Vector3 CameraRelative(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector3.zero;

            Vector3 forward = Vector3.forward, right = Vector3.right;
            if (viewCamera)
            {
                forward = viewCamera.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f) forward = viewCamera.up; // camera looking straight down
                forward.y = 0f;
                forward.Normalize();
                right = new Vector3(forward.z, 0f, -forward.x);
            }
            return forward * input.y + right * input.x;
        }
    }
}
