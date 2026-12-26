using System;

namespace BoomChain.Logic
{
    /// <summary>
    /// Planner for boards that are too large for the exact subset DP (more than 19 standing gems).
    /// It builds a complete burst order greedily: at every step it simulates bursting each standing
    /// gem (paying its residual taps and replaying the resulting cascade) and picks the burst with
    /// the best "progress per tap", where progress is the number of gem hits removed from the board
    /// (paid taps included) and ties are broken by more bursts, then cheaper cost.
    ///
    /// The result is a verified, executable plan: following its burst order clears the board in
    /// exactly PlanResult.Taps taps, so a tap budget never drops below a reachable solution.
    /// </summary>
    public static class BoomPlanner
    {
        public sealed class PlanResult
        {
            public int Taps;
            public int[] BurstOrder;
            public int FirstCell { get { return BurstOrder.Length > 0 ? BurstOrder[0] : -1; } }
        }

        public static PlanResult Plan(int[] residual, int[] power, int[][] neighbors)
        {
            if (residual == null) throw new ArgumentNullException("residual");
            if (power == null) throw new ArgumentNullException("power");
            if (neighbors == null) throw new ArgumentNullException("neighbors");

            int n = residual.Length;
            int[] res = (int[])residual.Clone();
            int nTotal = 0;
            for (int i = 0; i < n; i++) nTotal += res[i];

            int[] order = new int[n];
            int count = 0;
            int taps = 0;
            int[] scratch = new int[n];
            int[] queue = new int[n];

            while (nTotal > 0)
            {
                int bestCell = -1;
                int bestDelta = 0;
                int bestCost = int.MaxValue;
                int bestBursts = 0;

                for (int i = 0; i < n; i++)
                {
                    if (res[i] <= 0) continue;

                    int cost = res[i];
                    Array.Copy(res, scratch, n);
                    scratch[i] = 0;
                    int scratchTotal = nTotal - cost;
                    int bursts = 1;
                    int head = 0, tail = 0;
                    queue[tail++] = i;
                    while (head < tail)
                    {
                        int b = queue[head++];
                        int p = power[b];
                        int[] nb = neighbors[b];
                        for (int j = 0; j < nb.Length; j++)
                        {
                            int c = nb[j];
                            if (scratch[c] <= 0) continue;
                            for (int hit = 0; hit < p; hit++)
                            {
                                if (scratch[c] <= 0) break;
                                scratch[c]--;
                                scratchTotal--;
                                if (scratch[c] == 0)
                                {
                                    bursts++;
                                    queue[tail++] = c;
                                    break;
                                }
                            }
                        }
                    }
                    int delta = nTotal - scratchTotal; // gems' hits removed by this action (taps + free hits)

                    bool better = bestCell < 0;
                    if (!better)
                    {
                        long lhs = (long)delta * bestCost;
                        long rhs = (long)bestDelta * cost;
                        if (lhs != rhs) better = lhs > rhs; // higher progress per tap
                        else if (bursts != bestBursts) better = bursts > bestBursts;
                        else better = cost < bestCost;
                    }
                    if (better)
                    {
                        bestCell = i;
                        bestDelta = delta;
                        bestCost = cost;
                        bestBursts = bursts;
                    }
                }

                // Commit the chosen burst to the working state.
                order[count++] = bestCell;
                int paid = res[bestCell];
                taps += paid;
                res[bestCell] = 0;
                nTotal -= paid;
                int qHead = 0, qTail = 0;
                queue[qTail++] = bestCell;
                while (qHead < qTail)
                {
                    int b = queue[qHead++];
                    int p = power[b];
                    int[] nb = neighbors[b];
                    for (int j = 0; j < nb.Length; j++)
                    {
                        int c = nb[j];
                        if (res[c] <= 0) continue;
                        for (int hit = 0; hit < p; hit++)
                        {
                            if (res[c] <= 0) break;
                            res[c]--;
                            nTotal--;
                            if (res[c] == 0)
                            {
                                queue[qTail++] = c;
                                break;
                            }
                        }
                    }
                }
            }

            int[] trimmed = new int[count];
            Array.Copy(order, trimmed, count);
            return new PlanResult { Taps = taps, BurstOrder = trimmed };
        }
    }
}
