using System.Collections.Generic;
using UnityEngine;

namespace Lumenvale
{
    /// <summary>
    /// Builds the 3D level from a LevelGrid and answers "where is this cell in the world?".
    /// Each Build... method first looks for a real art prefab in the theme and only
    /// falls back to simple shapes when that slot is empty.
    /// </summary>
    public sealed class LevelView : MonoBehaviour
    {
        public const float CellSize = 2f;      // one tile is 2 x 2 units
        public const float BeamHeight = 1.15f; // how high the light travels above the tiles
        public const float WaterLevel = -0.5f;

        public LevelGrid Grid { get; private set; }
        public LevelTheme Theme { get; private set; }
        public Gate Gate { get; private set; }
        public readonly List<Crystal> Crystals = new List<Crystal>();
        public readonly List<Mirror> Mirrors = new List<Mirror>();
        public readonly List<Crate> Crates = new List<Crate>();
        public readonly List<Gem> Gems = new List<Gem>();

        // ------------------------------------------------------------------ grid <-> world

        public Vector3 CellToWorld(float col, float row, float y = 0f)
        {
            float x = (col - (Grid.Width - 1) * 0.5f) * CellSize;
            float z = ((Grid.Height - 1) * 0.5f - row) * CellSize;
            return transform.TransformPoint(new Vector3(x, y, z));
        }

        public void WorldToCell(Vector3 world, out int col, out int row)
        {
            Vector3 local = transform.InverseTransformPoint(world);
            col = Mathf.RoundToInt(local.x / CellSize + (Grid.Width - 1) * 0.5f);
            row = Mathf.RoundToInt((Grid.Height - 1) * 0.5f - local.z / CellSize);
        }

        public bool IsWalkable(Vector3 world)
        {
            int c, r;
            WorldToCell(world, out c, out r);
            return Grid.IsWalkable(c, r);
        }

        /// <summary>Can a hero of this size stand here without poking over the edge of the path?</summary>
        public bool CanStand(Vector3 world, float radius)
        {
            return IsWalkable(world)
                && IsWalkable(world + new Vector3(radius, 0f, radius))
                && IsWalkable(world + new Vector3(radius, 0f, -radius))
                && IsWalkable(world + new Vector3(-radius, 0f, radius))
                && IsWalkable(world + new Vector3(-radius, 0f, -radius));
        }

        public Vector3 HalfSize
        {
            get { return new Vector3(Grid.Width * CellSize * 0.5f, 0f, Grid.Height * CellSize * 0.5f); }
        }

        public static float DirToYaw(Dir dir) { return (int)dir * 90f; }

        public static Vector3 DirToVector(Dir dir) { return new Vector3(DirUtil.Dc(dir), 0f, -DirUtil.Dr(dir)); }

        public Crate CrateAt(int col, int row)
        {
            foreach (Crate crate in Crates) if (crate.col == col && crate.row == row) return crate;
            return null;
        }

        /// <summary>Pushes the crate on that cell one tile. Returns false (and the crate shakes) if it cannot move.</summary>
        public bool TryPushCrate(int col, int row, Dir dir)
        {
            Crate crate = CrateAt(col, row);
            if (!crate) return false;
            if (!Grid.TryPushCrate(col, row, dir))
            {
                crate.Refuse();
                return false;
            }
            int toCol = col + DirUtil.Dc(dir), toRow = row + DirUtil.Dr(dir);
            crate.SlideTo(toCol, toRow, CellToWorld(toCol, toRow));
            return true;
        }

        // ------------------------------------------------------------------ building

        public void Build(LevelGrid grid, LevelTheme theme)
        {
            Grid = grid;
            Theme = theme;

            BuildWater();

            for (int r = 0; r < grid.Height; r++)
            {
                for (int c = 0; c < grid.Width; c++)
                {
                    CellKind kind = grid.Kind(c, r);
                    Transform cell = Shapes.Group("Cell " + c + "," + r + " " + kind, transform, Vector3.zero);
                    cell.position = CellToWorld(c, r);

                    switch (kind)
                    {
                        case CellKind.Water:
                            char decor = grid.Decor(c, r);
                            if (decor == 'o') BuildLilyPad(cell, c, r);
                            else if (decor == 'r') BuildReeds(cell, c, r);
                            else if (decor == 'm') BuildMushrooms(cell, c, r);
                            break;
                        case CellKind.Path:
                            BuildTile(cell, c, r, 1f);
                            break;
                        case CellKind.Prism:
                            BuildTile(cell, c, r, 0.8f);
                            BuildPrism(cell);
                            break;
                        case CellKind.Tree:
                            BuildTile(cell, c, r, 0.7f);
                            BuildTree(cell, c, r);
                            break;
                        case CellKind.Mirror:
                            BuildTile(cell, c, r, 0.8f);
                            BuildMirror(cell, c, r);
                            break;
                        case CellKind.Emitter:
                            BuildTile(cell, c, r, 0.9f);
                            BuildEmitter(cell);
                            break;
                        case CellKind.Crystal:
                            BuildTile(cell, c, r, 0.9f);
                            BuildCrystal(cell, c, r);
                            break;
                        case CellKind.Gate:
                            BuildTile(cell, c, r, 1f);
                            BuildGate(cell, c, r);
                            break;
                        case CellKind.Pillar:
                            BuildTile(cell, c, r, 0.75f);
                            BuildPillar(cell, c, r);
                            break;
                        case CellKind.Lantern:
                            BuildTile(cell, c, r, 0.6f);
                            BuildLantern(cell);
                            break;
                    }

                    if (grid.HasGem(c, r)) BuildGem(cell, c, r);
                    if (grid.HasCrate(c, r)) BuildCrate(c, r);
                }
            }
        }

        void BuildWater()
        {
            Transform water = Shapes.Prim(PrimitiveType.Plane, transform, "Water", new Vector3(0f, WaterLevel, 0f),
                new Vector3(24f, 1f, 24f), Theme.water, default(Vector3), false);
            water.GetComponent<MeshRenderer>().receiveShadows = true;
        }

        void BuildTile(Transform cell, int c, int r, float size)
        {
            Transform art = Shapes.Spawn(Theme.pathTilePrefab, cell, "Tile");
            if (art)
            {
                art.localScale *= size;
                return;
            }

            // A stone slab on a darker foot that disappears into the water.
            float wobble = (Hash(c, r, 1) - 0.5f) * 5f;
            float width = (CellSize - 0.1f - Hash(c, r, 2) * 0.08f) * size;
            Shapes.Prim(PrimitiveType.Cube, cell, "Slab", new Vector3(0f, -0.175f, 0f),
                new Vector3(width, 0.35f, width), Theme.stone, new Vector3(0f, wobble, 0f));
            Shapes.Prim(PrimitiveType.Cube, cell, "Foot", new Vector3(0f, -0.95f, 0f),
                new Vector3(width * 0.78f, 1.2f, width * 0.78f), Theme.stoneDark, new Vector3(0f, wobble, 0f));
        }

        void BuildMirror(Transform cell, int c, int r)
        {
            var mirror = cell.gameObject.AddComponent<Mirror>();

            Transform pivot = Shapes.Spawn(Theme.mirrorPrefab, cell, "Mirror Art");
            if (!pivot)
            {
                Shapes.Prim(PrimitiveType.Cylinder, cell, "Stand Base", new Vector3(0f, 0.08f, 0f),
                    new Vector3(0.9f, 0.08f, 0.9f), Theme.wood);
                Shapes.Prim(PrimitiveType.Cylinder, cell, "Stand Pole", new Vector3(0f, 0.4f, 0f),
                    new Vector3(0.18f, 0.3f, 0.18f), Theme.wood);

                pivot = Shapes.Group("Pivot", cell, Vector3.zero);
                Shapes.Prim(PrimitiveType.Cube, pivot, "Frame", new Vector3(0f, 1.2f, 0f),
                    new Vector3(1.5f, 1.15f, 0.12f), Theme.metal);
                Shapes.Prim(PrimitiveType.Cube, pivot, "Glass", new Vector3(0f, 1.2f, 0f),
                    new Vector3(1.3f, 0.95f, 0.17f), Theme.mirrorGlass);
            }

            Transform ring = Shapes.Prim(PrimitiveType.Cylinder, cell, "Highlight", new Vector3(0f, 0.03f, 0f),
                new Vector3(1.45f, 0.02f, 1.45f), Theme.highlight, default(Vector3), false);

            mirror.pivot = pivot;
            mirror.highlight = ring.gameObject;
            mirror.Init(c, r, Grid.MirrorState(c, r));
            Mirrors.Add(mirror);
        }

        void BuildEmitter(Transform cell)
        {
            Transform root = Shapes.Group("Emitter", cell, Vector3.zero);
            root.localRotation = Quaternion.Euler(0f, DirToYaw(Grid.EmitterDir), 0f);

            if (!Shapes.Spawn(Theme.emitterPrefab, root, "Emitter Art"))
            {
                Shapes.Prim(PrimitiveType.Cube, root, "Base", new Vector3(0f, 0.35f, 0f),
                    new Vector3(1.1f, 0.7f, 1.1f), Theme.stoneDark);
                Shapes.Prim(PrimitiveType.Cylinder, root, "Neck", new Vector3(0f, 0.85f, 0f),
                    new Vector3(0.5f, 0.15f, 0.5f), Theme.metal);
                Shapes.Prim(PrimitiveType.Sphere, root, "Lens", new Vector3(0f, BeamHeight, 0f),
                    Vector3.one * 0.62f, Theme.lanternGlow, default(Vector3), false);
                Shapes.Prim(PrimitiveType.Cylinder, root, "Barrel", new Vector3(0f, BeamHeight, 0.32f),
                    new Vector3(0.42f, 0.14f, 0.42f), Theme.metal, new Vector3(90f, 0f, 0f));
            }

            AddPointLight(root, new Vector3(0f, BeamHeight + 0.4f, 0f), new Color(1f, 0.82f, 0.5f), 7f, 5f);
        }

        void BuildCrystal(Transform cell, int c, int r)
        {
            var crystal = cell.gameObject.AddComponent<Crystal>();
            crystal.asleepMaterial = Theme.crystalAsleep;
            crystal.litMaterial = Theme.crystalAwake;

            Transform art = Shapes.Spawn(Theme.crystalPrefab, cell, "Crystal Art");
            if (art)
            {
                crystal.gemBody = art;
                crystal.renderers = new Renderer[0]; // real art keeps its own materials
            }
            else
            {
                Shapes.Prim(PrimitiveType.Cylinder, cell, "Pedestal", new Vector3(0f, 0.2f, 0f),
                    new Vector3(1.1f, 0.2f, 1.1f), Theme.stoneDark);
                Shapes.Prim(PrimitiveType.Cylinder, cell, "Pedestal Top", new Vector3(0f, 0.45f, 0f),
                    new Vector3(0.75f, 0.06f, 0.75f), Theme.stone);
                Transform body = Shapes.Diamond(cell, "Crystal Body", new Vector3(0f, 1.25f, 0f),
                    new Vector3(0.8f, 1.4f, 0.8f), Theme.crystalAsleep);
                crystal.gemBody = body;
                crystal.renderers = new Renderer[] { body.GetComponent<MeshRenderer>() };
            }

            crystal.glow = AddPointLight(cell, new Vector3(0f, 1.6f, 0f), new Color(0.5f, 0.9f, 1f), 8f, 8f);
            crystal.Init(c, r);
            Crystals.Add(crystal);
        }

        void BuildPrism(Transform cell)
        {
            if (Shapes.Spawn(Theme.prismPrefab, cell, "Prism Art")) return;

            Shapes.Prim(PrimitiveType.Cylinder, cell, "Prism Stand", new Vector3(0f, 0.3f, 0f),
                new Vector3(0.5f, 0.3f, 0.5f), Theme.stoneDark);
            Transform body = Shapes.Diamond(cell, "Prism Body", new Vector3(0f, BeamHeight, 0f),
                new Vector3(0.9f, 0.9f, 0.9f), Theme.mirrorGlass);
            body.gameObject.AddComponent<Bobber>().spin = 25f;
        }

        void BuildCrate(int c, int r)
        {
            // Crates are not children of a cell, because they move between cells.
            Transform root = Shapes.Group("Crate", transform, Vector3.zero);
            root.position = CellToWorld(c, r);

            if (!Shapes.Spawn(Theme.cratePrefab, root, "Crate Art"))
            {
                Shapes.Prim(PrimitiveType.Cube, root, "Box", new Vector3(0f, 0.75f, 0f),
                    new Vector3(1.45f, 1.5f, 1.45f), Theme.crate);
                Shapes.Prim(PrimitiveType.Cube, root, "Band Low", new Vector3(0f, 0.3f, 0f),
                    new Vector3(1.52f, 0.14f, 1.52f), Theme.wood);
                Shapes.Prim(PrimitiveType.Cube, root, "Band High", new Vector3(0f, 1.2f, 0f),
                    new Vector3(1.52f, 0.14f, 1.52f), Theme.wood);
            }

            var crate = root.gameObject.AddComponent<Crate>();
            crate.Init(c, r);
            Crates.Add(crate);
        }

        void BuildTree(Transform cell, int c, int r)
        {
            if (Shapes.Spawn(Theme.treePrefab, cell, "Tree Art")) return;

            // A fat, leaning swamp tree with a blobby crown.
            float height = 2.2f + Hash(c, r, 11) * 1.2f;
            float lean = (Hash(c, r, 12) - 0.5f) * 14f;
            Transform tree = Shapes.Group("Tree", cell, Vector3.zero);
            tree.localRotation = Quaternion.Euler(lean, Hash(c, r, 13) * 360f, 0f);
            Shapes.Prim(PrimitiveType.Cylinder, tree, "Trunk", new Vector3(0f, height * 0.5f, 0f),
                new Vector3(0.55f, height * 0.5f, 0.55f), Theme.wood);
            Shapes.Prim(PrimitiveType.Sphere, tree, "Roots", new Vector3(0f, 0.1f, 0f),
                new Vector3(1.0f, 0.5f, 1.0f), Theme.wood);
            Shapes.Prim(PrimitiveType.Sphere, tree, "Crown", new Vector3(0f, height + 0.5f, 0f),
                new Vector3(2.2f, 1.6f, 2.2f), Theme.leaves);
            Shapes.Prim(PrimitiveType.Sphere, tree, "Crown Side", new Vector3(0.8f, height + 0.1f, 0.3f),
                new Vector3(1.3f, 1.0f, 1.3f), Theme.leaves);
            Shapes.Prim(PrimitiveType.Sphere, tree, "Crown Back", new Vector3(-0.7f, height + 0.2f, -0.4f),
                new Vector3(1.4f, 1.1f, 1.4f), Theme.leaves);
        }

        void BuildReeds(Transform cell, int c, int r)
        {
            if (Shapes.Spawn(Theme.reedsPrefab, cell, "Reeds Art")) return;

            for (int i = 0; i < 5; i++)
            {
                float x = (Hash(c * 7 + i, r, 14) - 0.5f) * 1.2f, z = (Hash(c, r * 7 + i, 15) - 0.5f) * 1.2f;
                float height = 0.9f + Hash(c + i, r + i, 16) * 0.9f;
                Vector3 tilt = new Vector3((Hash(i, c, 17) - 0.5f) * 16f, 0f, (Hash(i, r, 18) - 0.5f) * 16f);
                Transform reed = Shapes.Group("Reed", cell, new Vector3(x, WaterLevel, z));
                reed.localRotation = Quaternion.Euler(tilt);
                Shapes.Prim(PrimitiveType.Cylinder, reed, "Stem", new Vector3(0f, height * 0.5f, 0f),
                    new Vector3(0.05f, height * 0.5f, 0.05f), Theme.lily, default(Vector3), false);
                Shapes.Prim(PrimitiveType.Capsule, reed, "Head", new Vector3(0f, height, 0f),
                    new Vector3(0.13f, 0.2f, 0.13f), Theme.wood, default(Vector3), false);
            }
        }

        void BuildMushrooms(Transform cell, int c, int r)
        {
            if (Shapes.Spawn(Theme.mushroomPrefab, cell, "Mushroom Art")) return;

            // A tiny mossy islet with glowing mushrooms.
            Shapes.Prim(PrimitiveType.Sphere, cell, "Islet", new Vector3(0f, WaterLevel - 0.05f, 0f),
                new Vector3(1.5f, 0.5f, 1.5f), Theme.leaves);
            for (int i = 0; i < 3; i++)
            {
                float x = (Hash(c + i, r, 19) - 0.5f) * 0.8f, z = (Hash(c, r + i, 20) - 0.5f) * 0.8f;
                float size = 0.5f + Hash(c + i, r + i, 21) * 0.5f;
                Transform m = Shapes.Group("Mushroom", cell, new Vector3(x, WaterLevel + 0.15f, z));
                Shapes.Prim(PrimitiveType.Cylinder, m, "Stalk", new Vector3(0f, 0.2f * size, 0f),
                    new Vector3(0.12f * size, 0.2f * size, 0.12f * size), Theme.skin, default(Vector3), false);
                Shapes.Prim(PrimitiveType.Sphere, m, "Cap", new Vector3(0f, 0.42f * size, 0f),
                    new Vector3(0.5f * size, 0.3f * size, 0.5f * size), Theme.mushroom, default(Vector3), false);
            }
        }

        void BuildGate(Transform cell, int c, int r)
        {
            Gate = cell.gameObject.AddComponent<Gate>();

            // Turn the gate so it stands across the path.
            bool pathRunsNorthSouth = Grid.HasFloor(c, r - 1) || Grid.HasFloor(c, r + 1);
            Transform root = Shapes.Group("Gate", cell, Vector3.zero);
            root.localRotation = Quaternion.Euler(0f, pathRunsNorthSouth ? 0f : 90f, 0f);

            Transform art = Shapes.Spawn(Theme.gatePrefab, root, "Gate Art");
            if (art)
            {
                Gate.bars = art;
                return;
            }

            Shapes.Prim(PrimitiveType.Cube, root, "Post L", new Vector3(-0.85f, 1.1f, 0f),
                new Vector3(0.3f, 2.2f, 0.4f), Theme.stoneDark);
            Shapes.Prim(PrimitiveType.Cube, root, "Post R", new Vector3(0.85f, 1.1f, 0f),
                new Vector3(0.3f, 2.2f, 0.4f), Theme.stoneDark);
            Shapes.Prim(PrimitiveType.Cube, root, "Lintel", new Vector3(0f, 2.35f, 0f),
                new Vector3(2.1f, 0.3f, 0.5f), Theme.stone);

            Transform bars = Shapes.Group("Bars", root, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.51f + i * 0.34f;
                Shapes.Prim(PrimitiveType.Cylinder, bars, "Bar " + i, new Vector3(x, 1.05f, 0f),
                    new Vector3(0.1f, 1.05f, 0.1f), Theme.metal);
            }
            Shapes.Prim(PrimitiveType.Cube, bars, "Crossbar", new Vector3(0f, 1.5f, 0f),
                new Vector3(1.4f, 0.1f, 0.12f), Theme.metal);
            Gate.bars = bars;
        }

        void BuildPillar(Transform cell, int c, int r)
        {
            if (Shapes.Spawn(Theme.pillarPrefab, cell, "Pillar Art")) return;

            float height = 1.6f + Hash(c, r, 3) * 1.1f;
            Shapes.Prim(PrimitiveType.Cube, cell, "Pillar Base", new Vector3(0f, 0.12f, 0f),
                new Vector3(1.2f, 0.24f, 1.2f), Theme.stoneDark);
            Shapes.Prim(PrimitiveType.Cylinder, cell, "Pillar", new Vector3(0f, height * 0.5f, 0f),
                new Vector3(0.85f, height * 0.5f, 0.85f), Theme.stone);
            Shapes.Prim(PrimitiveType.Cube, cell, "Pillar Cap", new Vector3(0.05f, height + 0.1f, 0f),
                new Vector3(1.05f, 0.22f, 1.05f), Theme.stoneDark, new Vector3(4f, 20f, -6f));
        }

        void BuildLantern(Transform cell)
        {
            if (!Shapes.Spawn(Theme.lanternPrefab, cell, "Lantern Art"))
            {
                Shapes.Prim(PrimitiveType.Cylinder, cell, "Post", new Vector3(0f, 0.7f, 0f),
                    new Vector3(0.14f, 0.7f, 0.14f), Theme.wood);
                Shapes.Prim(PrimitiveType.Cube, cell, "Lamp", new Vector3(0f, 1.6f, 0f),
                    new Vector3(0.42f, 0.48f, 0.42f), Theme.lanternGlow, default(Vector3), false);
                Shapes.Prim(PrimitiveType.Cube, cell, "Lamp Roof", new Vector3(0f, 1.88f, 0f),
                    new Vector3(0.6f, 0.08f, 0.6f), Theme.wood);
            }
            AddPointLight(cell, new Vector3(0f, 1.7f, 0f), new Color(1f, 0.72f, 0.4f), 10f, 9f);
        }

        void BuildLilyPad(Transform cell, int c, int r)
        {
            Vector3 offset = new Vector3((Hash(c, r, 4) - 0.5f) * 0.9f, WaterLevel + 0.03f, (Hash(c, r, 5) - 0.5f) * 0.9f);
            Transform pad = Shapes.Group("Lily Pad", cell, offset);
            pad.localRotation = Quaternion.Euler(0f, Hash(c, r, 6) * 360f, 0f);

            if (!Shapes.Spawn(Theme.lilyPadPrefab, pad, "Lily Art"))
            {
                float size = 0.9f + Hash(c, r, 7) * 0.5f;
                Shapes.Prim(PrimitiveType.Cylinder, pad, "Leaf", Vector3.zero,
                    new Vector3(size, 0.02f, size), Theme.lily, default(Vector3), false);
                Shapes.Prim(PrimitiveType.Cylinder, pad, "Small Leaf", new Vector3(size * 0.7f, 0f, size * 0.3f),
                    new Vector3(size * 0.5f, 0.02f, size * 0.5f), Theme.lily, default(Vector3), false);
                if (Hash(c, r, 8) > 0.4f)
                    Shapes.Prim(PrimitiveType.Sphere, pad, "Flower", new Vector3(0f, 0.12f, 0f),
                        new Vector3(0.3f, 0.22f, 0.3f), Theme.lilyFlower, default(Vector3), false);
            }

            var bob = pad.gameObject.AddComponent<Bobber>();
            bob.height = 0.02f;
            bob.speed = 1.2f;
            bob.phase = Hash(c, r, 9) * 6f;
        }

        void BuildGem(Transform cell, int c, int r)
        {
            Transform root = Shapes.Group("Gem", cell, new Vector3(0f, 0.75f, 0f));
            if (!Shapes.Spawn(Theme.gemPrefab, root, "Gem Art"))
                Shapes.Diamond(root, "Gem Body", Vector3.zero, new Vector3(0.42f, 0.58f, 0.42f), Theme.gem, false);

            var gem = root.gameObject.AddComponent<Gem>();
            gem.col = c;
            gem.row = r;
            Gems.Add(gem);

            var bob = root.gameObject.AddComponent<Bobber>();
            bob.height = 0.12f;
            bob.speed = 2.2f;
            bob.spin = 90f;
            bob.phase = Hash(c, r, 10) * 6f;
        }

        static Light AddPointLight(Transform parent, Vector3 localPosition, Color color, float range, float intensity)
        {
            Transform t = Shapes.Group("Light", parent, localPosition);
            var light = t.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>The same "random" number every time for the same tile, so levels always look the same.</summary>
        public static float Hash(int c, int r, int salt)
        {
            float v = Mathf.Sin(c * 12.9898f + r * 78.233f + salt * 37.719f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }
    }
}
