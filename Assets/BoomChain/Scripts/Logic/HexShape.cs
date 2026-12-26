using System;
using System.Collections.Generic;

namespace BoomChain.Logic
{
    /// <summary>
    /// Geometry of a board: an arbitrary set of pointy-top hexagonal cells in axial coordinates
    /// (q, r). `ForRadius(r)` gives the classic full hexagon (r = 2 -> 19, r = 3 -> 37, r = 4 -> 61,
    /// r = 5 -> 91 cells). `FromCells` builds any other silhouette (random blobs, ragged slabs,
    /// rings, crosses...) from its axial cells. Cells are indexed in reading order (row r
    /// ascending, q ascending inside a row) and instances are immutable.
    /// </summary>
    public sealed class HexShape
    {
        public const int MinRadius = 2;
        public const int MaxRadius = 5;

        private static readonly HexShape[] Cache = new HexShape[MaxRadius + 1];

        /// <summary>Largest axial distance of any cell from the origin (1..5 for full hexes).</summary>
        public readonly int Radius;

        public readonly int CellCount;

        /// <summary>Axial coordinate bounds of the shape (useful for fitting the board on screen).</summary>
        public readonly int MinQ, MaxQ, MinR, MaxR;

        private readonly int[] _qs;
        private readonly int[] _rs;
        private readonly int[][] _neighbors;

        public static int CellCountFor(int radius)
        {
            return 1 + 3 * radius * (radius + 1);
        }

        public static HexShape ForRadius(int radius)
        {
            if (radius < 1 || radius > MaxRadius) throw new ArgumentOutOfRangeException("radius");
            HexShape cached = Cache[radius];
            if (cached == null)
            {
                List<int> qs = new List<int>();
                List<int> rs = new List<int>();
                for (int r = -radius; r <= radius; r++)
                {
                    int qMin = Math.Max(-radius, -r - radius);
                    int qMax = Math.Min(radius, -r + radius);
                    for (int q = qMin; q <= qMax; q++)
                    {
                        qs.Add(q);
                        rs.Add(r);
                    }
                }
                cached = new HexShape(qs, rs);
                Cache[radius] = cached;
            }
            return cached;
        }

        /// <summary>Builds a shape from axial cells. Cells must be unique (any order).</summary>
        public static HexShape FromCells(IList<int> qs, IList<int> rs)
        {
            if (qs == null) throw new ArgumentNullException("qs");
            if (rs == null) throw new ArgumentNullException("rs");
            if (qs.Count != rs.Count) throw new ArgumentException("qs and rs must have the same length.");
            if (qs.Count == 0) throw new ArgumentException("A shape needs at least one cell.");
            return new HexShape(new List<int>(qs), new List<int>(rs));
        }

        private HexShape(List<int> qs, List<int> rs)
        {
            int n = qs.Count;

            // Reading order: row (r) ascending, q ascending inside the row.
            int[] order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            Array.Sort(order, (a, b) => rs[a] != rs[b] ? rs[a].CompareTo(rs[b]) : qs[a].CompareTo(qs[b]));

            _qs = new int[n];
            _rs = new int[n];
            Dictionary<int, int> lookup = new Dictionary<int, int>(n);
            int minQ = int.MaxValue, maxQ = int.MinValue, minR = int.MaxValue, maxR = int.MinValue, radius = 0;
            for (int i = 0; i < n; i++)
            {
                int q = qs[order[i]];
                int r = rs[order[i]];
                if (lookup.ContainsKey(Key(q, r))) throw new ArgumentException("Duplicate cell (" + q + "," + r + ").");
                _qs[i] = q;
                _rs[i] = r;
                lookup[Key(q, r)] = i;
                if (q < minQ) minQ = q;
                if (q > maxQ) maxQ = q;
                if (r < minR) minR = r;
                if (r > maxR) maxR = r;
                int d = (Math.Abs(q) + Math.Abs(r) + Math.Abs(q + r)) / 2;
                if (d > radius) radius = d;
            }

            CellCount = n;
            Radius = Math.Max(1, radius);
            MinQ = minQ;
            MaxQ = maxQ;
            MinR = minR;
            MaxR = maxR;

            int[][] dirs =
            {
                new[] { 1, 0 }, new[] { 1, -1 }, new[] { 0, -1 },
                new[] { -1, 0 }, new[] { -1, 1 }, new[] { 0, 1 }
            };

            _neighbors = new int[n][];
            for (int i = 0; i < n; i++)
            {
                List<int> list = new List<int>(6);
                for (int d = 0; d < dirs.Length; d++)
                {
                    int j;
                    if (lookup.TryGetValue(Key(_qs[i] + dirs[d][0], _rs[i] + dirs[d][1]), out j)) list.Add(j);
                }
                list.Sort(); // deterministic, ascending cell indices
                _neighbors[i] = list.ToArray();
            }
        }

        private static int Key(int q, int r)
        {
            return q * 1000 + r;
        }

        public int Q(int cell) { return _qs[cell]; }
        public int R(int cell) { return _rs[cell]; }

        /// <summary>Neighbour indices of a cell (immutable by convention).</summary>
        public int[] Neighbors(int cell) { return _neighbors[cell]; }

        /// <summary>Full adjacency table (immutable by convention).</summary>
        public int[][] AllNeighbors() { return _neighbors; }

        /// <summary>True when every cell can be reached from cell 0 through neighbours.</summary>
        public bool IsConnected
        {
            get
            {
                if (CellCount <= 1) return true;
                bool[] seen = new bool[CellCount];
                int[] stack = new int[CellCount];
                int top = 0, count = 0;
                stack[top++] = 0;
                seen[0] = true;
                while (top > 0)
                {
                    int c = stack[--top];
                    count++;
                    int[] nb = _neighbors[c];
                    for (int i = 0; i < nb.Length; i++)
                    {
                        int j = nb[i];
                        if (!seen[j])
                        {
                            seen[j] = true;
                            stack[top++] = j;
                        }
                    }
                }
                return count == CellCount;
            }
        }
    }
}
