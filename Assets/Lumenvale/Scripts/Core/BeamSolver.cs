using System.Collections.Generic;

namespace Lumenvale
{
    /// <summary>A point on the beam, in grid units (may sit between cells).</summary>
    public struct BeamPoint
    {
        public float col, row;
        public BeamPoint(float col, float row) { this.col = col; this.row = row; }
    }

    /// <summary>One straight piece of light.</summary>
    public struct BeamSegment
    {
        public BeamPoint from, to;
        /// <summary>True when this piece flies off the edge of the level instead of hitting something.</summary>
        public bool fliesAway;
    }

    public sealed class BeamResult
    {
        public readonly List<BeamSegment> segments = new List<BeamSegment>();
        /// <summary>Cell indices (LevelGrid.CellIndex) of every mirror the light bounces off.</summary>
        public readonly List<int> mirrorsHit = new List<int>();
        /// <summary>Cell indices of every crystal the light touches.</summary>
        public readonly List<int> crystalsLit = new List<int>();
    }

    /// <summary>
    /// The light rules:
    ///  - light travels in straight lines, cell by cell
    ///  - a mirror turns it (or stops it, when hit edge-on)
    ///  - a prism lets it through AND sends a beam out of each side
    ///  - a crystal lights up and lets the light pass through
    ///  - everything else solid (crate, pillar, tree, lantern, shut gate) stops it
    /// </summary>
    public static class BeamSolver
    {
        struct Start { public int col, row; public Dir dir; }

        /// <summary>
        /// What a two-sided mirror does to light travelling in a direction.
        /// Returns false when the light hits the mirror edge-on and stops.
        /// </summary>
        public static bool Reflect(int mirrorState, Dir travelling, out Dir result)
        {
            result = travelling;
            switch (mirrorState)
            {
                case 0: // "-" flat: sends north/south light straight back
                    if (travelling == Dir.North) { result = Dir.South; return true; }
                    if (travelling == Dir.South) { result = Dir.North; return true; }
                    return false;
                case 1: // "\"
                    if (travelling == Dir.East) result = Dir.South;
                    else if (travelling == Dir.South) result = Dir.East;
                    else if (travelling == Dir.West) result = Dir.North;
                    else result = Dir.West;
                    return true;
                case 2: // "|" upright: sends east/west light straight back
                    if (travelling == Dir.East) { result = Dir.West; return true; }
                    if (travelling == Dir.West) { result = Dir.East; return true; }
                    return false;
                default: // "/"
                    if (travelling == Dir.East) result = Dir.North;
                    else if (travelling == Dir.North) result = Dir.East;
                    else if (travelling == Dir.West) result = Dir.South;
                    else result = Dir.West;
                    return true;
            }
        }

        public static BeamResult Trace(LevelGrid grid)
        {
            var result = new BeamResult();
            var todo = new Queue<Start>();
            var seen = new HashSet<int>(); // beams already followed, so loops end

            Enqueue(grid, todo, seen, grid.EmitterCol, grid.EmitterRow, grid.EmitterDir);
            while (todo.Count > 0) Follow(grid, todo.Dequeue(), result, todo, seen);
            return result;
        }

        static void Enqueue(LevelGrid grid, Queue<Start> todo, HashSet<int> seen, int c, int r, Dir d)
        {
            if (seen.Add(grid.CellIndex(c, r) * 4 + (int)d)) todo.Enqueue(new Start { col = c, row = r, dir = d });
        }

        static void Follow(LevelGrid grid, Start start, BeamResult result, Queue<Start> todo, HashSet<int> seen)
        {
            int c = start.col, r = start.row;
            int dc = DirUtil.Dc(start.dir), dr = DirUtil.Dr(start.dir);
            var segment = new BeamSegment { from = new BeamPoint(c, r) };

            while (true)
            {
                c += dc;
                r += dr;

                if (!grid.InBounds(c, r))
                {
                    segment.to = new BeamPoint(c + dc, r + dr); // a little past the edge
                    segment.fliesAway = true;
                    break;
                }

                if (grid.HasCrate(c, r))
                {
                    segment.to = new BeamPoint(c - dc * 0.4f, r - dr * 0.4f);
                    break;
                }

                CellKind kind = grid.Kind(c, r);
                int index = grid.CellIndex(c, r);

                if (kind == CellKind.Crystal)
                {
                    if (!result.crystalsLit.Contains(index)) result.crystalsLit.Add(index);
                    continue; // light shines on through
                }

                if (kind == CellKind.Mirror)
                {
                    segment.to = new BeamPoint(c, r);
                    if (!result.mirrorsHit.Contains(index)) result.mirrorsHit.Add(index);
                    Dir next;
                    if (Reflect(grid.MirrorState(c, r), start.dir, out next)) Enqueue(grid, todo, seen, c, r, next);
                    break;
                }

                if (kind == CellKind.Prism)
                {
                    segment.to = new BeamPoint(c, r);
                    Enqueue(grid, todo, seen, c, r, start.dir);
                    Enqueue(grid, todo, seen, c, r, (Dir)(((int)start.dir + 1) % 4));
                    Enqueue(grid, todo, seen, c, r, (Dir)(((int)start.dir + 3) % 4));
                    break;
                }

                bool solid = kind == CellKind.Emitter || kind == CellKind.Pillar || kind == CellKind.Tree
                    || kind == CellKind.Lantern || (kind == CellKind.Gate && !grid.GateOpen);
                if (solid)
                {
                    segment.to = new BeamPoint(c - dc * 0.35f, r - dr * 0.35f);
                    break;
                }
            }

            result.segments.Add(segment);
        }
    }
}
