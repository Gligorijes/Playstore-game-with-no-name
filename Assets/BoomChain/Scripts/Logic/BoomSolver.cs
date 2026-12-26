using System;

namespace BoomChain.Logic
{
    /// <summary>
    /// Exact minimum number of taps for a Boom Chain position, by a DP over subsets.
    /// Only used for boards with at most MaxExactCells (19) standing gems; bigger boards are
    /// handled by BoomPlanner.
    ///
    /// Model: a gem i with residual r_i still needs r_i hits. Hits come either from direct taps
    /// (one tap each) or for free from bursts of its neighbours. A burst of neighbour j delivers
    /// p_j hits (Power: 1 for a normal gem, 2 for a bomb gem). If the burst order is a permutation
    /// p, gem i receives  e_i(p) = sum of p_j over neighbours j earlier in p  free hits and needs
    /// max(0, r_i - e_i(p)) paid taps. Every permutation can be executed by paying those taps in
    /// order, and every real play induces a burst order whose paid taps are at least that many.
    /// Therefore:
    ///
    ///     par = min over permutations p of sum_i max(0, r_i - e_i(p))
    ///
    /// solved exactly with a DP over subsets ("which gems have already burst"):
    ///     g(mask) = min over i not in mask of  max(0, r_i - free_i(mask)) + g(mask + i)
    ///     free_i(mask) = popcount(adj_i &amp; mask) + popcount(adj_i &amp; mask &amp; bombs)
    /// </summary>
    public static class BoomSolver
    {
        public const int MaxExactCells = 19;

        // Popcount lookup for all masks up to 2^19 (one 512 KB table, built once).
        private static readonly byte[] PopTable = BuildPopTable(1 << MaxExactCells);
        private static readonly int[] EmptyOrder = new int[0];

        private static byte[] BuildPopTable(int size)
        {
            byte[] table = new byte[size];
            for (int i = 1; i < size; i++) table[i] = (byte)(table[i >> 1] + (i & 1));
            return table;
        }

        /// <summary>Minimum taps, plus the first gem of an optimal burst order (-1 when already clear).</summary>
        public static int Solve(int[] residual, int[] power, int[][] neighbors, out int firstCell)
        {
            int[] order;
            int taps = SolvePlan(residual, power, neighbors, out order);
            firstCell = order.Length > 0 ? order[0] : -1;
            return taps;
        }

        /// <summary>
        /// Minimum taps and a full optimal burst order. Executing the order (for every cell: tap it
        /// until it bursts, skipping gems that already burst as part of an earlier cascade) clears
        /// the board in exactly `taps` taps.
        /// </summary>
        public static int SolvePlan(int[] residual, int[] power, int[][] neighbors, out int[] burstOrder)
        {
            if (residual == null) throw new ArgumentNullException("residual");
            if (power == null) throw new ArgumentNullException("power");
            if (neighbors == null) throw new ArgumentNullException("neighbors");

            int n = residual.Length;
            int[] alive = new int[n];
            int k = 0;
            for (int i = 0; i < n; i++)
            {
                if (residual[i] > 0) alive[k++] = i;
            }
            if (k == 0)
            {
                burstOrder = EmptyOrder;
                return 0;
            }
            if (k > MaxExactCells) throw new ArgumentException("Too many standing gems for the exact solver: " + k);

            int[] local = new int[n];
            for (int i = 0; i < n; i++) local[i] = -1;
            int[] req = new int[k];
            int bombMask = 0;
            for (int a = 0; a < k; a++)
            {
                int cell = alive[a];
                local[cell] = a;
                req[a] = residual[cell];
                if (power[cell] >= 2) bombMask |= 1 << a;
            }

            int[] adj = new int[k];
            for (int a = 0; a < k; a++)
            {
                int mask = 0;
                int[] nb = neighbors[alive[a]];
                for (int j = 0; j < nb.Length; j++)
                {
                    int b = local[nb[j]];
                    if (b >= 0) mask |= 1 << b;
                }
                adj[a] = mask;
            }

            int states = 1 << k;
            int full = states - 1;
            int[] g = new int[states];
            g[full] = 0;

            for (int mask = full - 1; mask >= 0; mask--)
            {
                int best = int.MaxValue;
                for (int i = 0; i < k; i++)
                {
                    int bit = 1 << i;
                    if ((mask & bit) != 0) continue;
                    int earlier = adj[i] & mask;
                    int free = PopTable[earlier] + PopTable[earlier & bombMask];
                    int cost = req[i] - free;
                    if (cost < 0) cost = 0;
                    int v = cost + g[mask | bit];
                    if (v < best) best = v;
                }
                g[mask] = best;
            }

            // Reconstruct one optimal burst order.
            int[] order = new int[k];
            int current = 0;
            int count = 0;
            while (current != full)
            {
                int bestI = -1;
                int bestValue = int.MaxValue;
                for (int i = 0; i < k; i++)
                {
                    int bit = 1 << i;
                    if ((current & bit) != 0) continue;
                    int earlier = adj[i] & current;
                    int free = PopTable[earlier] + PopTable[earlier & bombMask];
                    int cost = req[i] - free;
                    if (cost < 0) cost = 0;
                    int v = cost + g[current | bit];
                    if (v < bestValue)
                    {
                        bestValue = v;
                        bestI = i;
                    }
                }
                order[count++] = alive[bestI];
                current |= 1 << bestI;
            }

            burstOrder = order;
            return g[0];
        }

        public static int PopCount(int v)
        {
            v = v - ((v >> 1) & 0x55555555);
            v = (v & 0x33333333) + ((v >> 2) & 0x33333333);
            return (((v + (v >> 4)) & 0x0F0F0F0F) * 0x01010101) >> 24;
        }
    }
}
