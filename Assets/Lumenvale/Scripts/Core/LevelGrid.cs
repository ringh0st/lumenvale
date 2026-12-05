using System;

namespace Lumenvale
{
    // Pure game rules. Nothing in the Core folder touches Unity, so the puzzle
    // logic can be tested on its own and never depends on art or physics.

    public enum CellKind { Water, Path, Emitter, Mirror, Crystal, Gate, Exit, Pillar, Lantern }

    public enum Dir { North = 0, East = 1, South = 2, West = 3 }

    public static class DirUtil
    {
        public static int Dc(Dir d) { return d == Dir.East ? 1 : d == Dir.West ? -1 : 0; }
        public static int Dr(Dir d) { return d == Dir.South ? 1 : d == Dir.North ? -1 : 0; }
    }

    /// <summary>
    /// A level written as a picture made of letters. Top row = north.
    ///   .  water          #  stone path       S  hero start (on a path)
    ///   *  gem on a path  o  lily pad         X  exit (behind the gate)
    ///   ^ &gt; v &lt;  light source, pointing that way
    ///   - \ | /  mirror, drawn the way it looks from above
    ///   C  crystal        G  gate             R  ruin pillar     L  lantern
    /// </summary>
    public sealed class LevelDefinition
    {
        public string name;
        public string[] rows;
        /// <summary>Fewest mirror turns that solve the level (3 stars).</summary>
        public int parTurns;
    }

    public sealed class LevelGrid
    {
        public const int MirrorStates = 4; // 0 "-", 1 "\", 2 "|", 3 "/"  (each turn = 45 degrees)

        public readonly int Width;
        public readonly int Height;
        public readonly string Name;
        public readonly int ParTurns;

        public int StartCol, StartRow;
        public int EmitterCol = -1, EmitterRow = -1;
        public Dir EmitterDir;
        public bool GateOpen;

        readonly CellKind[,] kinds;
        readonly bool[,] gems;
        readonly bool[,] lilies;
        readonly int[,] mirrorState;

        public LevelGrid(LevelDefinition def)
        {
            if (def == null || def.rows == null || def.rows.Length == 0)
                throw new ArgumentException("Level has no rows.");

            Name = def.name;
            ParTurns = def.parTurns;
            Height = def.rows.Length;
            Width = def.rows[0].Length;
            kinds = new CellKind[Width, Height];
            gems = new bool[Width, Height];
            lilies = new bool[Width, Height];
            mirrorState = new int[Width, Height];

            bool hasStart = false;
            for (int r = 0; r < Height; r++)
            {
                string row = def.rows[r];
                if (row.Length != Width)
                    throw new ArgumentException("Level '" + Name + "': row " + r + " has a different length.");

                for (int c = 0; c < Width; c++)
                {
                    char ch = row[c];
                    switch (ch)
                    {
                        case '.': kinds[c, r] = CellKind.Water; break;
                        case 'o': kinds[c, r] = CellKind.Water; lilies[c, r] = true; break;
                        case '#': kinds[c, r] = CellKind.Path; break;
                        case '*': kinds[c, r] = CellKind.Path; gems[c, r] = true; break;
                        case 'S': kinds[c, r] = CellKind.Path; StartCol = c; StartRow = r; hasStart = true; break;
                        case 'X': kinds[c, r] = CellKind.Exit; break;
                        case 'G': kinds[c, r] = CellKind.Gate; break;
                        case 'C': kinds[c, r] = CellKind.Crystal; break;
                        case 'R': kinds[c, r] = CellKind.Pillar; break;
                        case 'L': kinds[c, r] = CellKind.Lantern; break;
                        case '-': SetMirror(c, r, 0); break;
                        case '\\': SetMirror(c, r, 1); break;
                        case '|': SetMirror(c, r, 2); break;
                        case '/': SetMirror(c, r, 3); break;
                        case '^': SetEmitter(c, r, Dir.North); break;
                        case '>': SetEmitter(c, r, Dir.East); break;
                        case 'v': SetEmitter(c, r, Dir.South); break;
                        case '<': SetEmitter(c, r, Dir.West); break;
                        default:
                            throw new ArgumentException("Level '" + Name + "': unknown letter '" + ch + "' in row " + r + ".");
                    }
                }
            }

            if (!hasStart) throw new ArgumentException("Level '" + Name + "' has no start (S).");
            if (EmitterCol < 0) throw new ArgumentException("Level '" + Name + "' has no light source (^ > v <).");
        }

        void SetMirror(int c, int r, int state)
        {
            kinds[c, r] = CellKind.Mirror;
            mirrorState[c, r] = state;
        }

        void SetEmitter(int c, int r, Dir dir)
        {
            kinds[c, r] = CellKind.Emitter;
            EmitterCol = c;
            EmitterRow = r;
            EmitterDir = dir;
        }

        public bool InBounds(int c, int r) { return c >= 0 && r >= 0 && c < Width && r < Height; }

        public CellKind Kind(int c, int r) { return InBounds(c, r) ? kinds[c, r] : CellKind.Water; }

        public bool HasGem(int c, int r) { return InBounds(c, r) && gems[c, r]; }

        public bool HasLily(int c, int r) { return InBounds(c, r) && lilies[c, r]; }

        public int MirrorState(int c, int r) { return InBounds(c, r) ? mirrorState[c, r] : 0; }

        /// <summary>Turns a mirror one step (45 degrees). Returns its new state.</summary>
        public int TurnMirror(int c, int r)
        {
            if (Kind(c, r) != CellKind.Mirror) return 0;
            mirrorState[c, r] = (mirrorState[c, r] + 1) % MirrorStates;
            return mirrorState[c, r];
        }

        public void SetMirrorState(int c, int r, int state)
        {
            if (Kind(c, r) == CellKind.Mirror) mirrorState[c, r] = ((state % MirrorStates) + MirrorStates) % MirrorStates;
        }

        /// <summary>Can the hero stand on this cell?</summary>
        public bool IsWalkable(int c, int r)
        {
            switch (Kind(c, r))
            {
                case CellKind.Path:
                case CellKind.Exit:
                    return true;
                case CellKind.Gate:
                    return GateOpen;
                default:
                    return false;
            }
        }

        /// <summary>Does this cell have a stone tile under it (everything except open water)?</summary>
        public bool HasFloor(int c, int r) { return Kind(c, r) != CellKind.Water; }

        public int CellIndex(int c, int r) { return r * Width + c; }
    }
}
