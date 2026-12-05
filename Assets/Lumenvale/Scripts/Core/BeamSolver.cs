using System.Collections.Generic;

namespace Lumenvale
{
    public enum BeamEnd { OffGrid, Blocked, Crystal, Loop }

    /// <summary>A corner or end of the beam, in grid units (may sit between cells).</summary>
    public struct BeamPoint
    {
        public float col, row;
        public BeamPoint(float col, float row) { this.col = col; this.row = row; }
    }

    public sealed class BeamResult
    {
        public readonly List<BeamPoint> points = new List<BeamPoint>();
        /// <summary>Cell indices (LevelGrid.CellIndex) of every mirror the beam bounces off.</summary>
        public readonly List<int> mirrorsHit = new List<int>();
        public BeamEnd end;
        public bool crystalLit;
    }

    /// <summary>Follows the light from the source, cell by cell, bouncing off mirrors.</summary>
    public static class BeamSolver
    {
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
            int c = grid.EmitterCol, r = grid.EmitterRow;
            Dir d = grid.EmitterDir;
            result.points.Add(new BeamPoint(c, r));

            var seen = new HashSet<int>();

            while (true)
            {
                int dc = DirUtil.Dc(d), dr = DirUtil.Dr(d);
                c += dc;
                r += dr;

                if (!grid.InBounds(c, r))
                {
                    // Fly a little past the edge of the level, then fade out.
                    result.points.Add(new BeamPoint(c + dc, r + dr));
                    result.end = BeamEnd.OffGrid;
                    return result;
                }

                switch (grid.Kind(c, r))
                {
                    case CellKind.Mirror:
                    {
                        result.points.Add(new BeamPoint(c, r));
                        int index = grid.CellIndex(c, r);
                        if (!result.mirrorsHit.Contains(index)) result.mirrorsHit.Add(index);

                        Dir next;
                        if (!Reflect(grid.MirrorState(c, r), d, out next))
                        {
                            result.end = BeamEnd.Blocked;
                            return result;
                        }

                        // Same mirror, same direction twice = the light is going round in circles.
                        if (!seen.Add(index * 4 + (int)next))
                        {
                            result.end = BeamEnd.Loop;
                            return result;
                        }
                        d = next;
                        break;
                    }

                    case CellKind.Crystal:
                        result.points.Add(new BeamPoint(c - dc * 0.15f, r - dr * 0.15f));
                        result.crystalLit = true;
                        result.end = BeamEnd.Crystal;
                        return result;

                    case CellKind.Emitter:
                    case CellKind.Pillar:
                    case CellKind.Lantern:
                        result.points.Add(new BeamPoint(c - dc * 0.35f, r - dr * 0.35f));
                        result.end = BeamEnd.Blocked;
                        return result;

                    case CellKind.Gate:
                        if (!grid.GateOpen)
                        {
                            result.points.Add(new BeamPoint(c - dc * 0.1f, r - dr * 0.1f));
                            result.end = BeamEnd.Blocked;
                            return result;
                        }
                        break;
                }
            }
        }
    }
}
