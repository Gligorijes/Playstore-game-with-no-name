using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using NUnit.Framework;
using BoomChain.Logic;

namespace BoomChain.Tests
{
    /// <summary>
    /// Rule-engine tests for the endless edition: exact solver, greedy planner, generator,
    /// session rules (tap budget, rescue taps, scoring), hint consistency and fuzzing.
    /// </summary>
    public class BoomLogicTests
    {
        // ------------------------------------------------------------------ helpers

        private static int[] NoBombs(int n)
        {
            int[] power = new int[n];
            for (int i = 0; i < n; i++) power[i] = 1;
            return power;
        }

        private static int[] RandomPower(Rng rng, int n, int percentBomb)
        {
            int[] power = new int[n];
            for (int i = 0; i < n; i++) power[i] = rng.Chance(percentBomb) ? 2 : 1;
            return power;
        }

        private static BoomLevel MakeLevel(int[] thresholds, int[][] neighbors, int budget)
        {
            return MakeLevel(thresholds, NoBombs(thresholds.Length), neighbors, budget);
        }

        private static BoomLevel MakeLevel(int[] thresholds, int[] power, int[][] neighbors, int budget)
        {
            return new BoomLevel
            {
                Round = 0,
                Shape = null,
                Neighbors = neighbors,
                Thresholds = thresholds,
                Power = power,
                TapBudget = budget,
                PlannedTaps = 0,
                ExactBudget = true,
                RescueTaps = 5
            };
        }

        private static int[][] PathNeighbors(int n)
        {
            int[][] nb = new int[n][];
            for (int i = 0; i < n; i++)
            {
                List<int> list = new List<int>();
                if (i > 0) list.Add(i - 1);
                if (i < n - 1) list.Add(i + 1);
                nb[i] = list.ToArray();
            }
            return nb;
        }

        private static int[][] StarNeighbors(int n)
        {
            int[][] nb = new int[n][];
            nb[0] = Enumerable.Range(1, n - 1).ToArray();
            for (int i = 1; i < n; i++) nb[i] = new[] { 0 };
            return nb;
        }

        private static int[][] RandomGraph(Rng rng, int n)
        {
            HashSet<int>[] sets = new HashSet<int>[n];
            for (int i = 0; i < n; i++) sets[i] = new HashSet<int>();
            for (int i = 1; i < n; i++)
            {
                int parent = rng.Range(0, i);
                sets[i].Add(parent);
                sets[parent].Add(i);
            }
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 2; j < n; j++)
                {
                    if (rng.Chance(25)) { sets[i].Add(j); sets[j].Add(i); }
                }
            }
            int[][] nb = new int[n][];
            for (int i = 0; i < n; i++) { List<int> l = sets[i].ToList(); l.Sort(); nb[i] = l.ToArray(); }
            return nb;
        }

        private static int[] RandomThresholds(Rng rng, int n)
        {
            int[] t = new int[n];
            for (int i = 0; i < n; i++) t[i] = rng.Range(1, 5); // 1..4
            return t;
        }

        /// <summary>Executes a burst order: for every cell tap it until it bursts (skip if already gone).</summary>
        private static int ExecuteBurstOrder(BoomSession session, int[] order, out List<TapOutcome> outcomes)
        {
            outcomes = new List<TapOutcome>();
            int taps = 0;
            foreach (int cell in order)
            {
                while (!session.IsOver && session.RemainingAt(cell) > 0)
                {
                    TapOutcome o = session.Tap(cell);
                    Assert.IsNotNull(o, "tap inside a plan must be a legal move");
                    taps++;
                    outcomes.Add(o);
                    if (o.TappedBurst) break;
                }
                if (session.IsSolved) break;
            }
            return taps;
        }

        /// <summary>
        /// Independent brute force: forward BFS over every residual vector (3 bits per cell).
        /// Written straight from the rules; it shares no code with the solver or the planner.
        /// </summary>
        private static int BruteForce(int[] thresholds, int[] power, int[][] neighbors)
        {
            int n = thresholds.Length;
            Func<int[], int> encode = r =>
            {
                int code = 0;
                for (int i = 0; i < n; i++) code |= r[i] << (3 * i);
                return code;
            };

            int start = encode(thresholds);
            Dictionary<int, int> dist = new Dictionary<int, int> { { start, 0 } };
            Queue<int> queue = new Queue<int>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                int code = queue.Dequeue();
                int d = dist[code];
                int[] r = new int[n];
                bool anyAlive = false;
                for (int i = 0; i < n; i++)
                {
                    r[i] = (code >> (3 * i)) & 7;
                    if (r[i] > 0) anyAlive = true;
                }
                if (!anyAlive) return d;

                for (int c = 0; c < n; c++)
                {
                    if (r[c] <= 0) continue;
                    int[] nr = (int[])r.Clone();
                    nr[c]--;
                    if (nr[c] == 0)
                    {
                        Queue<int> cascade = new Queue<int>();
                        cascade.Enqueue(c);
                        while (cascade.Count > 0)
                        {
                            int b = cascade.Dequeue();
                            foreach (int j in neighbors[b])
                            {
                                for (int k = 0; k < power[b]; k++)
                                {
                                    if (nr[j] <= 0) break;
                                    nr[j]--;
                                    if (nr[j] == 0) { cascade.Enqueue(j); break; }
                                }
                            }
                        }
                    }
                    int nc = encode(nr);
                    if (!dist.ContainsKey(nc))
                    {
                        dist[nc] = d + 1;
                        queue.Enqueue(nc);
                    }
                }
            }
            return -1;
        }

        /// <summary>Independent forward simulation of one tap; returns the new residuals and events.</summary>
        private static int[] SimulateTap(int[] before, int[] power, int[][] neighbors, int cell, out List<int[]> bursts, out List<int[]> hits)
        {
            int n = before.Length;
            int[] r = (int[])before.Clone();
            bursts = new List<int[]>();
            hits = new List<int[]>();
            r[cell]--;
            if (r[cell] > 0) return r;

            Queue<int[]> queue = new Queue<int[]>();
            int[] first = { cell, 0 };
            bursts.Add(first);
            queue.Enqueue(first);
            while (queue.Count > 0)
            {
                int[] b = queue.Dequeue();
                int burstPower = power[b[0]];
                foreach (int j in neighbors[b[0]])
                {
                    for (int k = 0; k < burstPower; k++)
                    {
                        if (r[j] <= 0) break;
                        r[j]--;
                        hits.Add(new[] { j, r[j], b[1] + 1 });
                        if (r[j] == 0)
                        {
                            int[] nb = { j, b[1] + 1 };
                            bursts.Add(nb);
                            queue.Enqueue(nb);
                            break;
                        }
                    }
                }
            }
            return r;
        }

        // ------------------------------------------------------------------ geometry

        [Test]
        public void HexShape_Radii_CountsAndAdjacency()
        {
            Assert.AreEqual(7, HexShape.CellCountFor(1));
            Assert.AreEqual(19, HexShape.CellCountFor(2));
            Assert.AreEqual(37, HexShape.CellCountFor(3));
            Assert.AreEqual(61, HexShape.CellCountFor(4));
            Assert.AreEqual(91, HexShape.CellCountFor(5));

            Assert.AreSame(HexShape.ForRadius(3), HexShape.ForRadius(3), "shapes are cached per radius");
            Assert.Throws<ArgumentOutOfRangeException>(() => HexShape.ForRadius(6));
            Assert.Throws<ArgumentOutOfRangeException>(() => HexShape.ForRadius(0));

            foreach (int radius in new[] { 2, 3, 4, 5 })
            {
                HexShape shape = HexShape.ForRadius(radius);
                Assert.AreEqual(HexShape.CellCountFor(radius), shape.CellCount);
                int[][] nb = shape.AllNeighbors();
                Assert.AreEqual(shape.CellCount, nb.Length);

                int corners = 0, degree4 = 0, interior = 0;
                for (int i = 0; i < shape.CellCount; i++)
                {
                    Assert.IsFalse(nb[i].Contains(i), "no self loops");
                    Assert.IsTrue(nb[i].Length == 3 || nb[i].Length == 4 || nb[i].Length == 6, "degree " + nb[i].Length);
                    if (nb[i].Length == 3) corners++;
                    else if (nb[i].Length == 4) degree4++;
                    else interior++;
                    foreach (int j in nb[i])
                    {
                        Assert.IsTrue(j >= 0 && j < shape.CellCount);
                        Assert.IsTrue(nb[j].Contains(i), "adjacency must be symmetric");
                    }
                    // every neighbour sits one step away in axial coordinates
                    foreach (int j in nb[i])
                    {
                        int dq = shape.Q(j) - shape.Q(i);
                        int dr = shape.R(j) - shape.R(i);
                        Assert.IsTrue((Math.Abs(dq) == 1 && dr == 0) || (dq == 0 && Math.Abs(dr) == 1) || (dq == -dr && Math.Abs(dq) == 1));
                    }
                }
                Assert.AreEqual(6, corners, "six corners on radius " + radius);
                Assert.AreEqual(6 * (radius - 1), degree4, "edge gems on radius " + radius);
                Assert.AreEqual(shape.CellCount - corners - degree4, interior);
            }
        }

        // ------------------------------------------------------------------ exact solver

        [Test]
        public void Solver_Exact_MatchesBruteForce_OnSmallGraphs_WithBombsAndFours()
        {
            Rng rng = new Rng(20261225);
            int checkedCases = 0, bombCases = 0;

            int[][][] fixedGraphs =
            {
                PathNeighbors(5), StarNeighbors(5), PathNeighbors(6),
                new[] { new[] { 1, 2 }, new[] { 0, 2, 3 }, new[] { 0, 1, 3 }, new[] { 1, 2, 4 }, new[] { 3, 5 }, new[] { 4 } }
            };

            foreach (int[][] g in fixedGraphs)
            {
                for (int trial = 0; trial < 12; trial++)
                {
                    int[] th = RandomThresholds(rng, g.Length);
                    int[] pw = RandomPower(rng, g.Length, trial % 2 == 0 ? 0 : 35);
                    if (pw.Any(p => p > 1)) bombCases++;
                    int first;
                    int par = BoomSolver.Solve(th, pw, g, out first);
                    int expected = BruteForce(th, pw, g);
                    Assert.AreEqual(expected, par, "par mismatch, thresholds=" + string.Join("", th) + " power=" + string.Join("", pw));
                    Assert.IsTrue(first >= 0 && first < g.Length && th[first] > 0);
                    checkedCases++;
                }
            }

            for (int trial = 0; trial < 36; trial++)
            {
                int n = rng.Range(5, 8);
                int[][] g = RandomGraph(rng, n);
                int[] th = RandomThresholds(rng, n);
                int[] pw = RandomPower(rng, n, 30);
                if (pw.Any(p => p > 1)) bombCases++;
                int first;
                int par = BoomSolver.Solve(th, pw, g, out first);
                Assert.AreEqual(BruteForce(th, pw, g), par, "random graph " + trial);
                checkedCases++;
            }

            TestContext.Out.WriteLine("brute-force comparisons: " + checkedCases + " (with bombs: " + bombCases + ")");
            Assert.GreaterOrEqual(checkedCases, 80);
            Assert.Greater(bombCases, 20);
        }

        [Test]
        public void Solver_SolvePlan_OrderExecutesInExactlyItsTaps()
        {
            Rng rng = new Rng(4242);
            for (int trial = 0; trial < 40; trial++)
            {
                int n = rng.Range(5, 8);
                int[][] g = RandomGraph(rng, n);
                int[] th = RandomThresholds(rng, n);
                int[] pw = RandomPower(rng, n, 30);
                int[] order;
                int taps = BoomSolver.SolvePlan(th, pw, g, out order);
                Assert.AreEqual(BruteForce(th, pw, g), taps, "plan taps must equal the optimum");
                Assert.IsTrue(order.Length >= 1 && order.Length <= n);
                Assert.AreEqual(order.Length, order.Distinct().Count(), "every gem bursts once in the order");

                BoomSession s = new BoomSession(MakeLevel(th, pw, g, taps + 4));
                List<TapOutcome> outcomes;
                int used = ExecuteBurstOrder(s, order, out outcomes);
                Assert.IsTrue(s.IsSolved, "executing the plan order must clear the board");
                Assert.AreEqual(taps, used, "execution must use exactly the plan's taps");
            }
        }

        [Test]
        public void Solver_KnownPatterns_AllOnes_AllTwos_AllThrees()
        {
            HexShape shape = HexShape.ForRadius(2);
            int[][] nb = shape.AllNeighbors();
            int n = shape.CellCount;
            int[] pw = NoBombs(n);
            int first;

            Assert.AreEqual(1, BoomSolver.Solve(Enumerable.Repeat(1, n).ToArray(), pw, nb, out first), "all 1s: one tap starts a full-board chain");
            Assert.AreEqual(3, BoomSolver.Solve(Enumerable.Repeat(2, n).ToArray(), pw, nb, out first), "all 2s: 3 taps");
            Assert.AreEqual(15, BoomSolver.Solve(Enumerable.Repeat(3, n).ToArray(), pw, nb, out first), "all 3s: 15 taps");
        }

        // ------------------------------------------------------------------ planner

        [Test]
        public void Planner_NeverBeatsExact_AndStaysClose_On19CellBoards()
        {
            Rng rng = new Rng(777);
            HexShape shape = HexShape.ForRadius(2);
            int n = shape.CellCount;
            int[][] neighbors = shape.AllNeighbors();
            int trials = 120;
            double sumRatio = 0;
            double maxRatio = 0;

            for (int t = 0; t < trials; t++)
            {
                int[] th = new int[n];
                int[] pw = new int[n];
                for (int i = 0; i < n; i++)
                {
                    pw[i] = rng.Chance(8) ? 2 : 1;
                    int r = rng.Range(0, 100);
                    th[i] = r < 10 ? 1 : (r < 50 ? 2 : (r < 85 ? 3 : 4));
                }
                int first;
                int par = BoomSolver.Solve(th, pw, neighbors, out first);
                BoomPlanner.PlanResult plan = BoomPlanner.Plan(th, pw, neighbors);

                Assert.GreaterOrEqual(plan.Taps, par, "the planner can never beat the exact optimum");
                double ratio = plan.Taps / (double)Math.Max(1, par);
                sumRatio += ratio;
                if (ratio > maxRatio) maxRatio = ratio;

                // The planner's own order must clear the board in exactly its reported taps.
                BoomSession s = new BoomSession(MakeLevel(th, pw, neighbors, plan.Taps + 3));
                List<TapOutcome> outcomes;
                int used = ExecuteBurstOrder(s, plan.BurstOrder, out outcomes);
                Assert.IsTrue(s.IsSolved);
                Assert.AreEqual(plan.Taps, used, "planner order must replay in its reported taps");
            }

            double avgRatio = sumRatio / trials;
            TestContext.Out.WriteLine("planner vs exact on 19 cells: avg ratio=" + avgRatio.ToString("F3") + ", max ratio=" + maxRatio.ToString("F3"));
            Assert.LessOrEqual(avgRatio, 1.10, "greedy planner should stay very close to the optimum on small boards");
            Assert.LessOrEqual(maxRatio, 1.60, "worst case gap should stay reasonable");
        }

        [Test]
        public void Planner_OrderClearsBoardInExactlyItsTaps_OnRadii3to5()
        {
            Rng rng = new Rng(31415);
            foreach (int radius in new[] { 3, 4, 5 })
            {
                HexShape shape = HexShape.ForRadius(radius);
                int n = shape.CellCount;
                int[][] neighbors = shape.AllNeighbors();
                for (int trial = 0; trial < 5; trial++)
                {
                    int[] th = new int[n];
                    int[] pw = new int[n];
                    for (int i = 0; i < n; i++)
                    {
                        pw[i] = rng.Chance(8) ? 2 : 1;
                        int r = rng.Range(0, 100);
                        th[i] = r < 3 ? 0 : (r < 30 ? 2 : (r < 75 ? 3 : 4)); // some stones, no 1s
                    }
                    BoomPlanner.PlanResult plan = BoomPlanner.Plan(th, pw, neighbors);
                    Assert.Greater(plan.Taps, 0);
                    Assert.LessOrEqual(plan.Taps, th.Sum(), "the plan can never cost more than tapping every gem alone");

                    BoomSession s = new BoomSession(MakeLevel(th, pw, neighbors, plan.Taps + 5));
                    List<TapOutcome> outcomes;
                    int used = ExecuteBurstOrder(s, plan.BurstOrder, out outcomes);
                    Assert.IsTrue(s.IsSolved, "planner order must clear the board (radius " + radius + ")");
                    Assert.AreEqual(plan.Taps, used, "planner order must replay in exactly its reported taps");

                    // Determinism.
                    BoomPlanner.PlanResult again = BoomPlanner.Plan(th, pw, neighbors);
                    Assert.AreEqual(plan.Taps, again.Taps);
                    CollectionAssert.AreEqual(plan.BurstOrder, again.BurstOrder);
                }
            }
        }

        // ------------------------------------------------------------------ session rules

        [Test]
        public void Session_TapDecrementsOrBursts_WithExactWaves()
        {
            int[][] nb = PathNeighbors(4);
            BoomSession s = new BoomSession(MakeLevel(new[] { 1, 2, 1, 3 }, nb, 7));

            TapOutcome o = s.Tap(0);
            Assert.IsTrue(o.TappedBurst);
            Assert.AreEqual(0, o.TappedNewValue);
            Assert.AreEqual(1, o.Bursts.Length);
            Assert.AreEqual(0, o.Bursts[0].Cell);
            Assert.AreEqual(0, o.Bursts[0].Wave);
            Assert.AreEqual(1, o.NeighborHits.Length);
            Assert.AreEqual(1, o.NeighborHits[0].Cell);
            Assert.AreEqual(1, o.NeighborHits[0].NewValue);
            Assert.AreEqual(1, o.NeighborHits[0].Wave);
            Assert.AreEqual(1, o.MaxWave);
            Assert.AreEqual(1, o.TapsUsed);
            Assert.IsFalse(o.Solved);
            Assert.IsFalse(o.OutOfTaps);
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 3 }, s.Remaining);

            // Tap 2 -> it bursts (w0) and hits both neighbours (1 and 3) in wave 1; 1 bursts too.
            o = s.Tap(2);
            Assert.IsTrue(o.TappedBurst);
            Assert.AreEqual(2, o.Bursts.Length);
            Assert.AreEqual(2, o.Bursts[0].Cell); Assert.AreEqual(0, o.Bursts[0].Wave);
            Assert.AreEqual(1, o.Bursts[1].Cell); Assert.AreEqual(1, o.Bursts[1].Wave);
            Assert.AreEqual(2, o.NeighborHits.Length);
            Assert.AreEqual(1, o.NeighborHits[0].Cell); Assert.AreEqual(0, o.NeighborHits[0].NewValue); Assert.AreEqual(1, o.NeighborHits[0].Wave);
            Assert.AreEqual(3, o.NeighborHits[1].Cell); Assert.AreEqual(2, o.NeighborHits[1].NewValue); Assert.AreEqual(1, o.NeighborHits[1].Wave);
            Assert.AreEqual(1, o.MaxWave);
            Assert.AreEqual(2, o.TapsUsed);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 2 }, s.Remaining);

            Assert.IsNull(s.Tap(0), "tapping a gem that already burst is ignored");
            Assert.IsNull(s.Tap(1));
            Assert.AreEqual(2, s.TapsUsed);

            o = s.Tap(3);
            Assert.IsFalse(o.TappedBurst);
            Assert.AreEqual(1, o.TappedNewValue);
            Assert.AreEqual(0, o.Bursts.Length);
            Assert.AreEqual(0, o.NeighborHits.Length);
            Assert.AreEqual(3, o.TapsUsed);
            Assert.IsFalse(o.Solved);
            Assert.AreEqual(1, s.RemainingAt(3));

            o = s.Tap(3);
            Assert.IsTrue(o.TappedBurst);
            Assert.IsTrue(o.Solved);
            Assert.IsFalse(o.OutOfTaps);
            Assert.AreEqual(4, o.TapsUsed);
            Assert.AreEqual(0, s.AliveCount);
            Assert.AreEqual(3, s.TapsLeft, "budget 7 minus four taps");
            Assert.IsNull(s.Tap(0), "taps after the board is cleared are ignored");
        }

        [Test]
        public void Session_MultipleBurstsInTheSameWave_AndSequentialChainOnAPath()
        {
            int[][] star = StarNeighbors(4);
            BoomSession s = new BoomSession(MakeLevel(new[] { 1, 1, 1, 1 }, star, 4));
            TapOutcome o = s.Tap(0);
            Assert.IsTrue(o.Solved);
            Assert.AreEqual(4, o.Bursts.Length);
            Assert.AreEqual(1, o.Bursts.Count(b => b.Wave == 0));
            Assert.AreEqual(3, o.Bursts.Count(b => b.Wave == 1));
            Assert.AreEqual(1, o.MaxWave);
            Assert.AreEqual(1, o.TapsUsed);
            Assert.AreEqual(3, o.NeighborHits.Length);
            Assert.IsTrue(o.NeighborHits.All(h => h.Wave == 1 && h.NewValue == 0));

            BoomSession p = new BoomSession(MakeLevel(new[] { 1, 1, 1 }, PathNeighbors(3), 4));
            TapOutcome po = p.Tap(0);
            Assert.IsTrue(po.Solved);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, po.Bursts.Select(b => b.Wave).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, po.Bursts.Select(b => b.Cell).ToArray());
            Assert.AreEqual(2, po.MaxWave);
        }

        [Test]
        public void Session_BombBurst_HitsEveryNeighbourTwice_OneHitAtATime()
        {
            int[][] star = StarNeighbors(4);
            BoomSession s = new BoomSession(MakeLevel(new[] { 1, 2, 2, 2 }, new[] { 2, 1, 1, 1 }, star, 4));
            Assert.IsTrue(s.IsBomb(0));
            Assert.IsFalse(s.IsBomb(1));

            TapOutcome o = s.Tap(0);
            Assert.IsTrue(o.TappedBurst);
            Assert.IsTrue(o.Solved, "the bomb hits every 2-gem leaf twice, so all of them burst in wave 1");
            Assert.AreEqual(4, o.Bursts.Length);
            Assert.AreEqual(1, o.MaxWave);
            Assert.AreEqual(6, o.NeighborHits.Length, "3 leaves x 2 separate hits");
            Assert.AreEqual(3, o.NeighborHits.Count(h => h.NewValue == 1), "first hit on each leaf: 2 -> 1");
            Assert.AreEqual(3, o.NeighborHits.Count(h => h.NewValue == 0), "second hit on each leaf: 1 -> 0");
            Assert.AreEqual(1, s.TapsUsed);
        }

        [Test]
        public void Session_BombOverkill_OnAOneGem_IsWasted_AndDoesNotHitTwiceAfterItBurst()
        {
            BoomSession s = new BoomSession(MakeLevel(new[] { 1, 1, 2 }, new[] { 2, 1, 1 }, PathNeighbors(3), 5));
            TapOutcome o = s.Tap(0);

            Assert.AreEqual(1, o.Bursts.Count(b => b.Cell == 1 && b.Wave == 1));
            Assert.AreEqual(1, o.NeighborHits.Count(h => h.Cell == 1), "only one hit may be recorded on gem 1 before it bursts");
            Assert.AreEqual(0, s.RemainingAt(1));
            Assert.AreEqual(2, o.NeighborHits.Length);
            Assert.AreEqual(2, o.NeighborHits[1].Cell);
            Assert.AreEqual(1, o.NeighborHits[1].NewValue);
            Assert.AreEqual(2, o.NeighborHits[1].Wave);
            Assert.AreEqual(2, o.MaxWave);
            Assert.IsFalse(o.Solved);
            CollectionAssert.AreEqual(new[] { 0, 0, 1 }, s.Remaining);
            Assert.AreEqual(1, s.AliveCount);
        }

        [Test]
        public void Session_Stones_AreNeverTappedOrHit()
        {
            int[][] nb = PathNeighbors(3);
            BoomLevel cfg = MakeLevel(new[] { 1, 0, 1 }, nb, 5);
            BoomSession s = new BoomSession(cfg);
            Assert.AreEqual(2, s.AliveCount);
            Assert.IsTrue(s.IsStone(1));

            Assert.IsNull(s.Tap(1), "tapping a stone is ignored");
            Assert.AreEqual(0, s.TapsUsed);

            TapOutcome o = s.Tap(0);
            Assert.IsTrue(o.TappedBurst);
            Assert.AreEqual(1, o.Bursts.Length, "the stone neither bursts nor passes the hit on");
            Assert.AreEqual(0, o.NeighborHits.Length, "a stone swallows the hit");
            Assert.AreEqual(1, s.RemainingAt(2));
            Assert.IsFalse(o.Solved);

            o = s.Tap(2);
            Assert.IsTrue(o.Solved);
            Assert.AreEqual(2, s.TapsUsed);

            int first;
            Assert.AreEqual(2, BoomSolver.Solve(cfg.Thresholds, cfg.Power, nb, out first), "the stone splits the graph: 2 taps are required");
        }

        [Test]
        public void Scoring_TapPoints_ClearBonus_AndBombDouble()
        {
            // Path 0-1-2-3, thresholds [1,1,2,1], budget 6, par 2.
            int[][] nb = PathNeighbors(4);
            BoomSession s = new BoomSession(MakeLevel(new[] { 1, 1, 2, 1 }, nb, 6));

            // Tap 0: gem 0 (wave 0, 10) + gem 1 (wave 1, 20) = 30 points, no clear bonus yet.
            TapOutcome first = s.Tap(0);
            Assert.AreEqual(30, first.PointsGained);
            Assert.AreEqual(0, first.ClearBonus);
            Assert.IsFalse(first.Solved);

            // Tap 2: gems 2 (wave 0, 10) + 3 (wave 1, 20) = 30; clear bonus = 100 + 25 x 4 spare taps = 200.
            TapOutcome second = s.Tap(2);
            Assert.IsTrue(second.Solved);
            Assert.AreEqual(200, second.ClearBonus);
            Assert.AreEqual(230, second.PointsGained);

            // Plain hit: nothing.
            BoomSession plain = new BoomSession(MakeLevel(new[] { 2, 2 }, PathNeighbors(2), 5));
            TapOutcome hit = plain.Tap(0);
            Assert.IsFalse(hit.TappedBurst);
            Assert.AreEqual(0, hit.PointsGained);
            Assert.AreEqual(0, hit.ClearBonus);

            // Bomb path [1,2] power [2,1], budget 4: bomb 0 (10 x 2 = 20) + gem 1 in wave 1 (20)
            // + clear bonus 100 + 25 x 3 = 175 -> 215 points.
            BoomSession bomb = new BoomSession(MakeLevel(new[] { 1, 2 }, new[] { 2, 1 }, PathNeighbors(2), 4));
            TapOutcome boom = bomb.Tap(0);
            Assert.IsTrue(boom.Solved);
            Assert.AreEqual(175, boom.ClearBonus);
            Assert.AreEqual(215, boom.PointsGained);
        }

        [Test]
        public void Session_FailAtBudget_NoClearBonus_AndRescueGrantContinues()
        {
            // Bursting tap that runs out of budget without clearing: [1,2] with budget 1.
            BoomSession tight = new BoomSession(MakeLevel(new[] { 1, 2 }, PathNeighbors(2), 1));
            TapOutcome burstFail = tight.Tap(0);
            Assert.IsTrue(burstFail.TappedBurst);
            Assert.IsFalse(burstFail.Solved);
            Assert.IsTrue(burstFail.OutOfTaps);
            Assert.IsTrue(tight.IsFailed);
            Assert.AreEqual(10, burstFail.PointsGained, "burst points are still scored");
            Assert.AreEqual(0, burstFail.ClearBonus, "a failed board pays no clear bonus");
            Assert.IsNull(tight.Tap(1), "no taps are allowed while failed");

            // [3,3] with budget 2: two plain hits fail; a rescue grant revives the attempt.
            BoomSession s = new BoomSession(MakeLevel(new[] { 3, 3 }, PathNeighbors(2), 2));
            Assert.IsFalse(s.Tap(0).OutOfTaps);
            TapOutcome fail = s.Tap(0);
            Assert.IsTrue(fail.OutOfTaps);
            Assert.IsFalse(fail.Solved);
            Assert.IsTrue(s.IsFailed);
            Assert.IsNull(s.Tap(1));

            Assert.IsFalse(s.GrantExtraTaps(0), "a non-positive grant is rejected");
            Assert.IsTrue(s.GrantExtraTaps(3));
            Assert.AreEqual(5, s.TapBudget);
            Assert.AreEqual(3, s.TapsLeft);
            Assert.IsFalse(s.IsFailed, "after the rescue the same attempt continues");

            TapOutcome burst0 = s.Tap(0); // third hit on gem 0 -> bursts, hits gem 1 (3 -> 2)
            Assert.IsTrue(burst0.TappedBurst);
            Assert.IsFalse(burst0.Solved);
            Assert.AreEqual(2, s.RemainingAt(1));
            Assert.IsFalse(s.IsFailed);

            Assert.IsFalse(s.Tap(1).TappedBurst); // gem 1: 2 -> 1
            Assert.AreEqual(1, s.RemainingAt(1));
            TapOutcome last = s.Tap(1);       // 1 -> 0 bursts -> cleared on the 5th tap (budget exactly used)
            Assert.IsTrue(last.Solved);
            Assert.AreEqual(0, s.TapsLeft);
            Assert.AreEqual(BoomSession.ClearBonusBase, last.ClearBonus, "no spare taps left -> base bonus only");
            Assert.AreEqual(10 + BoomSession.ClearBonusBase, last.PointsGained);
            Assert.IsFalse(s.GrantExtraTaps(5), "a granted rescue is meaningless after the board is cleared");
            Assert.AreEqual(5, s.TapBudget);
        }

        [Test]
        public void Session_InvalidInput_ThrowsOrIsIgnored()
        {
            BoomSession s = new BoomSession(MakeLevel(new[] { 1, 2 }, PathNeighbors(2), 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Tap(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Tap(2));
            Assert.AreEqual(0, s.TapsUsed);
            Assert.Throws<ArgumentNullException>(() => new BoomSession(null));
            Assert.Throws<ArgumentException>(() => new BoomSession(MakeLevel(new[] { 5, 2 }, PathNeighbors(2), 3)));
            Assert.Throws<ArgumentException>(() => new BoomSession(MakeLevel(new[] { 1, 2 }, new[] { 3, 1 }, PathNeighbors(2), 3)));
            BoomLevel shortPower = MakeLevel(new[] { 0, 2 }, PathNeighbors(2), 3);
            shortPower.Power = new[] { 1 };
            Assert.Throws<ArgumentException>(() => new BoomSession(shortPower));
            BoomLevel noNeighbors = MakeLevel(new[] { 1, 2 }, PathNeighbors(2), 3);
            noNeighbors.Neighbors = null;
            Assert.Throws<ArgumentException>(() => new BoomSession(noNeighbors));
        }

        // ------------------------------------------------------------------ hints

        [Test]
        public void Hints_Exact_TapByTap_LowersOptimumByOne()
        {
            Rng rng = new Rng(555);
            int[][][] graphs = { PathNeighbors(7), StarNeighbors(6), RandomGraph(rng, 7) };

            foreach (int[][] g in graphs)
            {
                for (int trial = 0; trial < 5; trial++)
                {
                    int[] th = RandomThresholds(rng, g.Length);
                    int[] pw = RandomPower(rng, g.Length, 30);
                    int[] order;
                    int par = BoomSolver.SolvePlan(th, pw, g, out order);
                    BoomSession session = new BoomSession(MakeLevel(th, pw, g, par + 6));

                    int expected = par;
                    int steps = 0;
                    while (!session.IsOver && steps < 100)
                    {
                        int opt;
                        int cell = session.GetHint(out opt);
                        Assert.AreEqual(expected, opt);
                        Assert.IsTrue(cell >= 0 && session.RemainingAt(cell) > 0);
                        Assert.IsNotNull(session.Tap(cell));
                        steps++;
                        expected--;
                        if (!session.IsOver)
                        {
                            int optAfter;
                            session.GetHint(out optAfter);
                            Assert.AreEqual(expected, optAfter, "one tap on the hinted gem lowers the optimum by exactly one");
                        }
                    }
                    Assert.IsTrue(session.IsSolved);
                    Assert.AreEqual(par, session.TapsUsed);
                }
            }

            // One 19-cell board too (still exact).
            HexShape shape = HexShape.ForRadius(2);
            int n = shape.CellCount;
            int[] t19 = new int[n];
            int[] p19 = new int[n];
            for (int i = 0; i < n; i++) { p19[i] = 1; t19[i] = rng.Range(1, 4); }
            int plan19;
            int[] order19;
            plan19 = BoomSolver.SolvePlan(t19, p19, shape.AllNeighbors(), out order19);
            BoomSession big = new BoomSession(MakeLevel(t19, p19, shape.AllNeighbors(), plan19 + 8));
            int exp = plan19;
            while (!big.IsOver)
            {
                int opt;
                int cell = big.GetHint(out opt);
                Assert.AreEqual(exp, opt);
                big.Tap(cell);
                exp--;
            }
            Assert.AreEqual(plan19, big.TapsUsed);
        }

        [Test]
        public void Hints_BigBoards_FollowHintUntilBurst_ClearsInPlannedTaps()
        {
            ulong[] seeds = { 12345UL, 987654321UL };
            foreach (ulong seed in seeds)
            {
                foreach (int round in new[] { 2, 3, 5, 7, 9, 12, 16, 20 })
                {
                    BoomLevel cfg = LevelGenerator.Generate(seed, round);
                    BoomSession s = new BoomSession(cfg);
                    int optimal;
                    int cell = s.GetHint(out optimal);
                    Assert.AreEqual(cfg.PlannedTaps, optimal, "the first hint must match the board's planned length, round " + round);
                    Assert.GreaterOrEqual(cell, 0);

                    int total = 0;
                    int guard = 0;
                    while (!s.IsOver && guard++ < 300)
                    {
                        cell = s.GetHint(out optimal);
                        Assert.GreaterOrEqual(cell, 0);
                        Assert.Greater(s.RemainingAt(cell), 0, "the hint must point at a standing gem");
                        int tapsThisBurst = 0;
                        while (!s.IsOver && s.RemainingAt(cell) > 0)
                        {
                            TapOutcome o = s.Tap(cell);
                            Assert.IsNotNull(o);
                            total++;
                            tapsThisBurst++;
                            if (o.TappedBurst) break;
                        }
                        if (!s.IsOver)
                        {
                            int optAfter;
                            s.GetHint(out optAfter);
                            // While the board is still large the plan comes from the greedy planner; once
                            // 19 or fewer gems are left it switches to the exact solver, which can only
                            // improve on the planned remainder. So the value never drops by less.
                            Assert.LessOrEqual(optAfter, optimal - tapsThisBurst,
                                "after a planned burst the remaining plan may not shrink by less than what was paid");
                        }
                    }
                    Assert.IsTrue(s.IsSolved, "hint-following must clear the board (seed " + seed + ", round " + round + ")");
                    Assert.LessOrEqual(total, cfg.PlannedTaps, "hint-following can never need more than the board's planned taps");
                    Assert.LessOrEqual(total, cfg.TapBudget);
                    Assert.GreaterOrEqual(total, 1);
                }
            }
        }

        // ------------------------------------------------------------------ generator

        private static void AssertSameLevel(BoomLevel a, BoomLevel b, string what)
        {
            Assert.AreEqual(a.Round, b.Round, what);
            Assert.AreEqual(a.Radius, b.Radius, what);
            Assert.AreEqual(a.CellCount, b.CellCount, what + " cells");
            for (int i = 0; i < a.CellCount; i++)
            {
                Assert.AreEqual(a.Shape.Q(i), b.Shape.Q(i), what + " q of cell " + i);
                Assert.AreEqual(a.Shape.R(i), b.Shape.R(i), what + " r of cell " + i);
            }
            Assert.AreEqual(a.PlannedTaps, b.PlannedTaps, what + " planned");
            Assert.AreEqual(a.TapBudget, b.TapBudget, what + " budget");
            Assert.AreEqual(a.RescueTaps, b.RescueTaps, what + " rescue");
            Assert.AreEqual(a.ExactBudget, b.ExactBudget, what + " exact flag");
            CollectionAssert.AreEqual(a.Thresholds, b.Thresholds, what + " thresholds");
            CollectionAssert.AreEqual(a.Power, b.Power, what + " power");
        }

        [Test]
        public void Generator_Deterministic_AndInvariantsHold()
        {
            ulong[] seeds = { 1UL, 999UL, 12345UL, 987654321UL };
            foreach (ulong seed in seeds)
            {
                for (int round = 1; round <= 24; round++)
                {
                    LevelGenerator.Tier tier = LevelGenerator.GetTier(round);
                    BoomLevel a = LevelGenerator.Generate(seed, round);
                    BoomLevel b = LevelGenerator.Generate(seed, round);
                    string what = "seed " + seed + " round " + round;

                    AssertSameLevel(a, b, what);

                    // Random silhouettes: size inside the tier range, connected, neighbours match the geometry.
                    Assert.GreaterOrEqual(a.CellCount, tier.MinCells, what + " cells >= tier min");
                    Assert.LessOrEqual(a.CellCount, tier.MaxCells, what + " cells <= tier max");
                    Assert.GreaterOrEqual(a.CellCount, 19, what + " minimum board size");
                    Assert.LessOrEqual(a.CellCount, LevelGenerator.MaxBoardCells, what + " maximum board size");
                    Assert.IsTrue(a.Shape.IsConnected, what + " shape must be connected");
                    Assert.AreEqual(a.Shape.CellCount, a.CellCount, what);
                    Assert.AreSame(a.Shape.AllNeighbors(), a.Neighbors, what);
                    for (int c = 0; c < a.CellCount; c++)
                    {
                        Assert.LessOrEqual(a.Shape.Radius, LevelGenerator.UniverseRadius, what + " stays inside the working grid");
                        foreach (int nb in a.Neighbors[c])
                        {
                            Assert.IsTrue(nb >= 0 && nb < a.CellCount, what + " neighbour index");
                            Assert.IsTrue(System.Array.IndexOf(a.Neighbors[nb], c) >= 0, what + " adjacency symmetric");
                        }
                    }
                    Assert.AreEqual(a.CellCount, a.Thresholds.Length);
                    Assert.AreEqual(a.CellCount, a.Power.Length);

                    int stones = a.Thresholds.Count(t => t == 0);
                    Assert.AreEqual(tier.Holes, stones, what + " stones");
                    int bombs = 0;
                    for (int c = 0; c < a.CellCount; c++)
                    {
                        if (a.Thresholds[c] == 0) continue;
                        Assert.IsTrue(a.Thresholds[c] >= 1 && a.Thresholds[c] <= 4, what + " threshold");
                        Assert.IsTrue(a.Power[c] == 1 || a.Power[c] == 2, what + " power");
                        if (a.Power[c] == 2) bombs++;
                    }
                    Assert.AreEqual(tier.Bombs, bombs, what + " bombs");

                    if (round <= 4)
                    {
                        Assert.IsTrue(a.Thresholds.All(t => t <= 3), "early rounds never show 4s: " + what);
                    }
                    if (round <= 2)
                    {
                        Assert.AreEqual(0, a.BombCount, "the first two boards are plain");
                        Assert.AreEqual(0, a.StoneCount, "the first two boards are plain");
                    }

                    Assert.AreEqual(a.ActiveCount <= BoomSolver.MaxExactCells, a.ExactBudget, what + " exact flag");

                    // The planned length sits in the tier window (or is the closest candidate found).
                    Assert.GreaterOrEqual(a.PlannedTaps, Math.Max(1, tier.MinPlanned - 2), what + " planned lower sanity");
                    Assert.LessOrEqual(a.PlannedTaps, tier.MaxPlanned + 2, what + " planned upper sanity");

                    int slackPct = LevelGenerator.SlackPercentForRound(round);
                    int slack = Math.Max(2, (int)Math.Round(a.PlannedTaps * (slackPct / 100.0), MidpointRounding.AwayFromZero));
                    Assert.AreEqual(a.PlannedTaps + slack, a.TapBudget, what + " budget formula");
                    Assert.Greater(a.TapBudget, a.PlannedTaps, what + " budget must exceed the plan");
                    Assert.AreEqual(Math.Max(5, (int)Math.Round(a.TapBudget * 0.20, MidpointRounding.AwayFromZero)), a.RescueTaps, what + " rescue taps");
                }
            }
        }

        [Test]
        public void Generator_DifferentRunSeedsGiveDifferentBoards()
        {
            int differences = 0;
            for (int round = 1; round <= 12; round++)
            {
                BoomLevel a = LevelGenerator.Generate(1UL, round);
                BoomLevel b = LevelGenerator.Generate(2UL, round);
                if (!a.Thresholds.SequenceEqual(b.Thresholds) || !a.Power.SequenceEqual(b.Power)) differences++;
            }
            Assert.GreaterOrEqual(differences, 10, "different run seeds must produce different boards (random each run)");
        }

        [Test]
        public void Generator_PlansVerified_ForManySeedsAndRounds()
        {
            foreach (ulong seed in new[] { 1UL, 7UL, 12345UL, 987654321UL })
            {
                int maxRound = seed == 12345UL ? 24 : 10;
                for (int round = 1; round <= maxRound; round++)
                {
                    BoomLevel cfg = LevelGenerator.Generate(seed, round);
                    BoomSession s = new BoomSession(cfg);

                    int[] order;
                    int planTaps;
                    Assert.IsTrue(s.TryGetPlan(out order, out planTaps));
                    Assert.AreEqual(cfg.PlannedTaps, planTaps, "the plan from the session equals the board's PlannedTaps (seed " + seed + ", round " + round + ")");

                    List<TapOutcome> outcomes;
                    int used = ExecuteBurstOrder(s, order, out outcomes);
                    Assert.IsTrue(s.IsSolved, "plan must clear (seed " + seed + ", round " + round + ")");
                    Assert.AreEqual(cfg.PlannedTaps, used, "plan taps (seed " + seed + ", round " + round + ")");
                    Assert.LessOrEqual(used, cfg.TapBudget);
                    Assert.GreaterOrEqual(cfg.TapBudget - used, 2, "slack is at least 2");
                }
            }
        }

        // ------------------------------------------------------------------ random silhouettes + tutorial board

        [Test]
        public void HexShape_FromCells_ArbitrarySilhouettes()
        {
            // A 3-cell triangle inserted in scrambled order: sorted into reading order, connected, 2 neighbours each.
            HexShape shape = HexShape.FromCells(new[] { 0, 1, 0 }, new[] { 1, 0, 0 });
            Assert.AreEqual(3, shape.CellCount);
            Assert.IsTrue(shape.IsConnected);
            Assert.AreEqual(0, shape.Q(0)); Assert.AreEqual(0, shape.R(0));
            Assert.AreEqual(1, shape.Q(1)); Assert.AreEqual(0, shape.R(1));
            Assert.AreEqual(0, shape.Q(2)); Assert.AreEqual(1, shape.R(2));
            Assert.AreEqual(0, shape.MinQ); Assert.AreEqual(1, shape.MaxQ);
            Assert.AreEqual(0, shape.MinR); Assert.AreEqual(1, shape.MaxR);
            Assert.AreEqual(1, shape.Radius);
            for (int c = 0; c < 3; c++)
            {
                Assert.AreEqual(2, shape.Neighbors(c).Length, "triangle cell " + c + " degree");
                foreach (int nb in shape.Neighbors(c)) Assert.IsTrue(Array.IndexOf(shape.Neighbors(nb), c) >= 0, "symmetric adjacency");
            }

            Assert.Throws<ArgumentException>(() => HexShape.FromCells(new[] { 0, 0 }, new[] { 0, 0 }), "duplicate cells");
            Assert.Throws<ArgumentException>(() => HexShape.FromCells(new int[0], new int[0]), "empty shape");
            Assert.Throws<ArgumentException>(() => HexShape.FromCells(new[] { 0 }, new[] { 0, 1 }), "length mismatch");

            // Classic 30-cell ring (radius-3 hexagon minus radius-1 hexagon): connected, with an inner hole.
            List<int> qs = new List<int>();
            List<int> rs = new List<int>();
            for (int r = -3; r <= 3; r++)
            {
                for (int q = Math.Max(-3, -r - 3); q <= Math.Min(3, -r + 3); q++)
                {
                    if (Math.Abs(q) <= 1 && Math.Abs(r) <= 1 && Math.Abs(q + r) <= 1) continue; // drop the centre 7
                    qs.Add(q);
                    rs.Add(r);
                }
            }
            HexShape ring = HexShape.FromCells(qs, rs);
            Assert.AreEqual(30, ring.CellCount);
            Assert.IsTrue(ring.IsConnected);
            Assert.AreEqual(3, ring.Radius);
            Assert.AreEqual(-3, ring.MinQ);
            Assert.AreEqual(3, ring.MaxQ);
        }

        [Test]
        public void Generator_RandomSilhouettes_AreVaried()
        {
            for (int round = 5; round <= 20; round += 5)
            {
                HashSet<string> shapes = new HashSet<string>();
                HashSet<int> sizes = new HashSet<int>();
                HashSet<string> boxes = new HashSet<string>();
                for (ulong s = 1; s <= 24; s++)
                {
                    BoomLevel cfg = LevelGenerator.Generate(s * 977UL + 13UL, round);
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    for (int i = 0; i < cfg.CellCount; i++) sb.Append(cfg.Shape.Q(i)).Append(':').Append(cfg.Shape.R(i)).Append(';');
                    shapes.Add(sb.ToString());
                    sizes.Add(cfg.CellCount);
                    boxes.Add(cfg.Shape.MinQ + "," + cfg.Shape.MaxQ + "," + cfg.Shape.MinR + "," + cfg.Shape.MaxR);
                }
                Assert.GreaterOrEqual(shapes.Count, 20, "round " + round + " should give varied silhouettes");
                Assert.GreaterOrEqual(sizes.Count, 4, "round " + round + " should vary the board size inside its tier");
                Assert.GreaterOrEqual(boxes.Count, 6, "round " + round + " should vary the bounding boxes");
            }

            // Boards grow smoothly with the round and never exceed the readable maximum.
            double early = 0, late = 0;
            for (ulong s = 1; s <= 16; s++)
            {
                early += LevelGenerator.Generate(s * 31UL + 5UL, 3).CellCount;
                late += LevelGenerator.Generate(s * 31UL + 5UL, 20).CellCount;
            }
            early /= 16;
            late /= 16;
            Assert.GreaterOrEqual(early, 22);
            Assert.Less(early, late, "boards must grow with the round");
            Assert.LessOrEqual(late, LevelGenerator.MaxBoardCells);
            Assert.LessOrEqual(LevelGenerator.MaxBoardCells, 48, "boards stay readable without zooming");
        }

        [Test]
        public void Generator_TutorialBoard_IsSolvedByTwoTapsOnTheHighlightedGem()
        {
            BoomLevel t = LevelGenerator.GenerateTutorial();
            Assert.AreEqual(19, t.CellCount);
            Assert.AreSame(HexShape.ForRadius(2), t.Shape);
            Assert.AreEqual(0, t.BombCount);
            Assert.AreEqual(0, t.StoneCount);
            Assert.AreEqual(2, t.PlannedTaps);
            Assert.AreEqual(4, t.TapBudget);
            Assert.AreEqual(5, t.RescueTaps);
            Assert.IsTrue(t.ExactBudget);

            int target = LevelGenerator.TutorialTargetCell;
            Assert.AreEqual(2, t.Thresholds[target], "the highlighted gem needs two taps");
            BoomSession probe = new BoomSession(t);
            int hinted = probe.GetHint(out int optimal);
            Assert.AreEqual(target, hinted, "the hint points at the tutorial gem");
            Assert.AreEqual(2, optimal);

            BoomSession sim = new BoomSession(t);
            TapOutcome first = sim.Tap(target);
            Assert.IsFalse(first.TappedBurst);
            Assert.AreEqual(1, first.TappedNewValue);
            Assert.IsFalse(sim.IsSolved);
            TapOutcome second = sim.Tap(target);
            Assert.IsTrue(second.TappedBurst);
            Assert.IsTrue(second.Solved, "the second tap on the highlighted gem clears the whole board");
            Assert.AreEqual(19, second.ChainCount, "every gem of the tutorial board bursts in that chain");
            Assert.AreEqual(2, sim.TapsUsed);
            Assert.Greater(second.PointsGained, 0);
        }

        // ------------------------------------------------------------------ fuzzing

        [Test]
        public void Fuzz_RandomGames_MatchIndependentSimulation_WithRescues_AndReplayDeterministically()
        {
            Rng rng = new Rng(31337);
            int games = 90, totalTaps = 0, totalRescues = 0, totalBigChains = 0, bombBursts = 0;

            for (int game = 0; game < games; game++)
            {
                ulong seed = (ulong)rng.Range(1, int.MaxValue);
                int round = rng.Range(1, 13);
                BoomLevel cfg = LevelGenerator.Generate(seed, round);
                BoomSession s = new BoomSession(cfg);
                int[] mirror = (int[])cfg.Thresholds.Clone();
                int grantsUsed = 0;
                var actions = new List<int>(); // >= 0: tap that cell, -1: grant rescue taps
                var transcript = new StringBuilder();

                int guard = 0;
                while (guard++ < 600)
                {
                    if (s.IsFailed)
                    {
                        if (grantsUsed < 2 && rng.Chance(60))
                        {
                            grantsUsed++;
                            totalRescues++;
                            Assert.IsTrue(s.GrantExtraTaps(cfg.RescueTaps));
                            actions.Add(-1);
                            transcript.Append("G").Append(grantsUsed).Append('|');
                            continue;
                        }
                        break;
                    }
                    if (s.IsOver) break;

                    int cell;
                    // Only 25% of the taps follow the hint: the rest is random, so boards fail
                    // often enough to exercise the rescue grants as well as long chains.
                    if (rng.Chance(25))
                    {
                        cell = s.GetHint(out int opt);
                        Assert.GreaterOrEqual(cell, 0);
                    }
                    else
                    {
                        do { cell = rng.Range(0, cfg.CellCount); } while (s.RemainingAt(cell) <= 0);
                    }

                    int beforeTaps = s.TapsUsed;
                    int budgetNow = cfg.TapBudget + grantsUsed * cfg.RescueTaps;
                    int[] before = (int[])mirror.Clone();
                    TapOutcome o = s.Tap(cell);
                    Assert.IsNotNull(o);
                    actions.Add(cell);
                    totalTaps++;

                    List<int[]> expBursts, expHits;
                    int[] expRemaining = SimulateTap(before, cfg.Power, cfg.Neighbors, cell, out expBursts, out expHits);
                    CollectionAssert.AreEqual(expRemaining, s.Remaining, "remaining mismatch, game " + game);

                    Assert.AreEqual(expBursts.Count, o.Bursts.Length, "burst count, game " + game);
                    for (int i = 0; i < expBursts.Count; i++)
                    {
                        Assert.AreEqual(expBursts[i][0], o.Bursts[i].Cell);
                        Assert.AreEqual(expBursts[i][1], o.Bursts[i].Wave);
                    }
                    Assert.AreEqual(expHits.Count, o.NeighborHits.Length, "hit count, game " + game);
                    for (int i = 0; i < expHits.Count; i++)
                    {
                        Assert.AreEqual(expHits[i][0], o.NeighborHits[i].Cell);
                        Assert.AreEqual(expHits[i][1], o.NeighborHits[i].NewValue);
                        Assert.AreEqual(expHits[i][2], o.NeighborHits[i].Wave);
                    }
                    foreach (int[] b in expBursts) if (cfg.Power[b[0]] >= 2) bombBursts++;

                    Assert.AreEqual(beforeTaps + 1, o.TapsUsed);
                    bool expSolved = expRemaining.All(v => v == 0);
                    bool expFailed = !expSolved && o.TapsUsed >= budgetNow;
                    Assert.AreEqual(expSolved, o.Solved, "Solved flag, game " + game);
                    Assert.AreEqual(expFailed, o.OutOfTaps, "OutOfTaps flag, game " + game);
                    Assert.AreEqual(expSolved, s.IsSolved);
                    Assert.AreEqual(expFailed, s.IsFailed);

                    int expBurstPoints = 0;
                    foreach (int[] eb in expBursts) expBurstPoints += 10 * (1 + eb[1]) * (cfg.Power[eb[0]] >= 2 ? 2 : 1);
                    int expBonus = expSolved ? 100 + 25 * (budgetNow - o.TapsUsed) : 0;
                    Assert.AreEqual(expBonus, o.ClearBonus, "clear bonus, game " + game);
                    Assert.AreEqual(expBurstPoints + expBonus, o.PointsGained, "points, game " + game);
                    Assert.AreEqual(expRemaining.Count(v => v > 0), s.AliveCount, "alive count, game " + game);
                    Assert.AreEqual(budgetNow, s.TapBudget);
                    Assert.IsTrue(o.TapsUsed <= budgetNow, "never more taps than the current budget");
                    if (o.Bursts.Length >= 3) totalBigChains++;

                    mirror = expRemaining;
                    transcript.Append(cell).Append(':').Append(o.Bursts.Length).Append(':').Append(o.TapsUsed).Append('|');
                }

                Assert.IsTrue(s.IsOver, "the attempt must end (solved or failed) within the guard, game " + game);

                // Replay: identical transcript and final state.
                BoomSession replay = new BoomSession(cfg);
                var replayTranscript = new StringBuilder();
                foreach (int a in actions)
                {
                    if (a < 0)
                    {
                        Assert.IsTrue(replay.GrantExtraTaps(cfg.RescueTaps));
                        replayTranscript.Append("G").Append(replay.ExtraTaps / cfg.RescueTaps).Append('|');
                    }
                    else
                    {
                        TapOutcome o = replay.Tap(a);
                        Assert.IsNotNull(o);
                        replayTranscript.Append(a).Append(':').Append(o.Bursts.Length).Append(':').Append(o.TapsUsed).Append('|');
                    }
                }
                Assert.AreEqual(transcript.ToString(), replayTranscript.ToString(), "replay must be deterministic");
                CollectionAssert.AreEqual(s.Remaining, replay.Remaining);
                Assert.AreEqual(s.IsSolved, replay.IsSolved);
                Assert.AreEqual(s.IsFailed, replay.IsFailed);
                Assert.AreEqual(s.TapBudget, replay.TapBudget);
            }

            TestContext.Out.WriteLine("fuzz: games=" + games + " taps=" + totalTaps + " rescues=" + totalRescues +
                                      " bigChains=" + totalBigChains + " bombBursts=" + bombBursts);
            Assert.Greater(totalBigChains, 20);
            Assert.Greater(totalRescues, 5, "rescues must be exercised");
        }

        // ------------------------------------------------------------------ alpha 0.7: daily, achievements, warmup

        [Test]
        public void Daily_DateKeys_AndSeeds_AreDeterministic()
        {
            Assert.AreEqual(20261225, DailyChallenge.DateKey(new DateTime(2026, 12, 25)));
            Assert.AreEqual(20261224, DailyChallenge.PrevDateKey(20261225));
            Assert.AreEqual(20261225, DailyChallenge.NextDateKey(20261224));
            Assert.AreEqual(20251231, DailyChallenge.PrevDateKey(20260101), "year rollover");
            Assert.AreEqual(20260228, DailyChallenge.PrevDateKey(20260301), "non-leap February");
            Assert.AreEqual(20240229, DailyChallenge.PrevDateKey(20240301), "leap February");
            Assert.AreEqual("Dec 25", DailyChallenge.ShortDate(20261225));
            Assert.AreEqual("Jan 1", DailyChallenge.ShortDate(20260101));

            ulong a = DailyChallenge.SeedFor(20261225);
            Assert.AreEqual(a, DailyChallenge.SeedFor(20261225), "same day -> same seed");
            Assert.AreNotEqual(a, DailyChallenge.SeedFor(20261226));
            Assert.AreNotEqual(DailyChallenge.SeedFor(20261225), 12345UL, "daily seed differs from the classic test seed");

            // A bit more than a year of dates must all produce distinct seeds.
            HashSet<ulong> seeds = new HashSet<ulong>();
            DateTime start = new DateTime(2026, 1, 1);
            for (int d = 0; d < 400; d++) Assert.IsTrue(seeds.Add(DailyChallenge.SeedFor(DailyChallenge.DateKey(start.AddDays(d)))), "duplicate daily seed at +" + d);

            // The same daily seed yields the same board sequence (deterministic on every device).
            BoomLevel l1 = LevelGenerator.Generate(a, 1);
            BoomLevel l2 = LevelGenerator.Generate(a, 1);
            CollectionAssert.AreEqual(l1.Thresholds, l2.Thresholds);
            CollectionAssert.AreEqual(l1.Power, l2.Power);
            Assert.AreEqual(l1.CellCount, l2.CellCount);
            for (int i = 0; i < l1.CellCount; i++)
            {
                Assert.AreEqual(l1.Shape.Q(i), l2.Shape.Q(i));
                Assert.AreEqual(l1.Shape.R(i), l2.Shape.R(i));
            }
        }

        [Test]
        public void Daily_Streak_Rules_AndShareText()
        {
            int streak = 0, last = 0, best = 0;
            DailyChallenge.RegisterCompleted(20261225, ref streak, ref last, ref best);
            Assert.AreEqual(1, streak);
            Assert.AreEqual(20261225, last);
            Assert.AreEqual(1, best);

            // A second attempt on the same day never touches the streak.
            DailyChallenge.RegisterCompleted(20261225, ref streak, ref last, ref best);
            Assert.AreEqual(1, streak);
            Assert.AreEqual(1, best);

            // Next day continues the streak.
            DailyChallenge.RegisterCompleted(20261226, ref streak, ref last, ref best);
            Assert.AreEqual(2, streak);
            Assert.AreEqual(2, best);
            DailyChallenge.RegisterCompleted(20261227, ref streak, ref last, ref best);
            Assert.AreEqual(3, streak);

            // Alive today and on the following day (one-day grace), dead after a gap.
            Assert.AreEqual(3, DailyChallenge.AliveStreak(20261227, streak, last));
            Assert.AreEqual(3, DailyChallenge.AliveStreak(20261228, streak, last));
            Assert.AreEqual(0, DailyChallenge.AliveStreak(20261229, streak, last));

            // Skipping day 28 and coming back on the 29th restarts at 1, lifetime best kept.
            DailyChallenge.RegisterCompleted(20261229, ref streak, ref last, ref best);
            Assert.AreEqual(1, streak);
            Assert.AreEqual(3, best);

            // Month/year rollover continues the streak.
            streak = 4; last = 20261231; best = 4;
            DailyChallenge.RegisterCompleted(20270101, ref streak, ref last, ref best);
            Assert.AreEqual(5, streak);
            Assert.AreEqual(5, best);

            // Simulating 14 consecutive days reaches the top theme milestone.
            streak = 0; last = 0; best = 0;
            DateTime day = new DateTime(2027, 3, 1);
            for (int i = 0; i < 14; i++)
            {
                DailyChallenge.RegisterCompleted(DailyChallenge.DateKey(day.AddDays(i)), ref streak, ref last, ref best);
                Assert.AreEqual(i + 1, streak);
            }
            Assert.AreEqual(14, best);

            string share = DailyChallenge.ShareText(20261225, 12340, 7, 14, 2, 5);
            Assert.IsTrue(share.Contains("Chainoku Daily"));
            Assert.IsTrue(share.Contains("Dec 25"));
            Assert.IsTrue(share.Contains("12,340"));
            Assert.IsTrue(share.Contains("Level 7"));
            Assert.IsTrue(share.Contains("×14"));
            Assert.IsTrue(share.Contains("Tries used: 2/3"));
            Assert.IsTrue(share.Contains("Daily streak 5"));
            string noStreak = DailyChallenge.ShareText(20261225, 0, 1, 0, 1, 0);
            Assert.IsFalse(noStreak.Contains("Daily streak"));

            string run = RunShare.Text(98765, 12, 11, 9);
            Assert.IsTrue(run.Contains("98,765"));
            Assert.IsTrue(run.Contains("Level 12"));
            Assert.IsTrue(run.Contains("11 boards cleared"));
            Assert.IsTrue(run.Contains("×9"));
            Assert.IsTrue(run.Contains("#Chainoku"));
            Assert.IsTrue(RunShare.Text(5, 1, 1, 0).Contains("1 board cleared"));
        }

        [Test]
        public void Achievements_Evaluate_AllThresholds_AndBits()
        {
            Assert.AreEqual(18, BoomAchievements.All.Length);
            Assert.AreEqual(18, BoomAchievements.Count);
            Assert.AreEqual(18, BoomAchievements.All.Select(a => a.Id).Distinct().Count());
            Assert.AreEqual(18, BoomAchievements.All.Select(a => a.Title).Distinct().Count(), "titles must be unique for the profile list");
            foreach (AchievementDef a in BoomAchievements.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(a.Title));
                Assert.IsFalse(string.IsNullOrEmpty(a.Desc));
                Assert.LessOrEqual(a.Title.Length, 16, "title too long: " + a.Title);
                Assert.LessOrEqual(a.Desc.Length, 46, "description too long: " + a.Desc);
            }

            Func<Action<BoomAchievements.Stats>, ulong> ev = act =>
            {
                BoomAchievements.Stats st = new BoomAchievements.Stats();
                act(st);
                return BoomAchievements.Evaluate(st, 0UL);
            };

            Assert.AreEqual(0UL, ev(s => { }), "a fresh profile unlocks nothing");
            // Thresholds unlock exactly their own bit; higher tiers unlock the lower tiers of the family.
            Assert.AreEqual(1UL << 0, ev(s => s.BoardsCleared = 1));
            Assert.AreEqual(0UL, ev(s => s.BoardsCleared = 0));
            Assert.AreEqual(1UL << 1, ev(s => s.BestChain = 5));
            Assert.AreEqual(0UL, ev(s => s.BestChain = 4));
            Assert.AreEqual((1UL << 1) | (1UL << 2), ev(s => s.BestChain = 10));
            Assert.AreEqual((1UL << 1) | (1UL << 2) | (1UL << 3), ev(s => s.BestChain = 15));
            Assert.AreEqual((1UL << 1) | (1UL << 2) | (1UL << 3) | (1UL << 4), ev(s => s.BestChain = 20));
            Assert.AreEqual(1UL << 5, ev(s => s.BestLevel = 5));
            Assert.AreEqual(0UL, ev(s => s.BestLevel = 4));
            Assert.AreEqual((1UL << 5) | (1UL << 6), ev(s => s.BestLevel = 10));
            Assert.AreEqual((1UL << 5) | (1UL << 6) | (1UL << 7), ev(s => s.BestLevel = 15));
            Assert.AreEqual((1UL << 5) | (1UL << 6) | (1UL << 7) | (1UL << 8), ev(s => s.BestLevel = 20));
            Assert.AreEqual(1UL << 9, ev(s => s.BestScore = 10000));
            Assert.AreEqual(0UL, ev(s => s.BestScore = 9999));
            Assert.AreEqual((1UL << 9) | (1UL << 10), ev(s => s.BestScore = 50000));
            Assert.AreEqual(1UL << 11, ev(s => s.BestStreak = 3));
            Assert.AreEqual(0UL, ev(s => s.BestStreak = 2));
            Assert.AreEqual((1UL << 11) | (1UL << 12), ev(s => s.BestStreak = 5));
            Assert.AreEqual(1UL << 13, ev(s => s.CleanBoards = 5));
            Assert.AreEqual(0UL, ev(s => s.CleanBoards = 4));
            Assert.AreEqual(1UL << 14, ev(s => s.BestLevelNoRescue = 5));
            Assert.AreEqual(0UL, ev(s => s.BestLevelNoRescue = 4));
            Assert.AreEqual(1UL << 15, ev(s => s.DailyFinished = 1));
            Assert.AreEqual(1UL << 16, ev(s => s.DailyBestStreak = 3));
            Assert.AreEqual(0UL, ev(s => s.DailyBestStreak = 2));
            Assert.AreEqual((1UL << 16) | (1UL << 17), ev(s => s.DailyBestStreak = 7));

            // Exceeding one threshold unlocks every lower tier of the same family too.
            ulong big = ev(s => { s.BoardsCleared = 99; s.BestChain = 99; s.BestLevel = 99; s.BestScore = 999999; s.BestStreak = 99; s.CleanBoards = 99; s.BestLevelNoRescue = 99; s.DailyFinished = 99; s.DailyBestStreak = 99; });
            Assert.AreEqual((1UL << BoomAchievements.Count) - 1, big, "all 18 bits, nothing above bit 17");
            Assert.AreEqual(18, BoomAchievements.CountUnlocked(big));
            Assert.IsFalse(BoomAchievements.IsUnlocked(big, -1));
            Assert.IsFalse(BoomAchievements.IsUnlocked(big, 18));

            // Evaluate is monotonic: existing bits are kept and only missing ones are added.
            BoomAchievements.Stats low = new BoomAchievements.Stats { BoardsCleared = 1 };
            Assert.AreEqual((1UL << 0) | (1UL << 15), BoomAchievements.Evaluate(low, (1UL << 15)), "passing in an existing bit keeps it");
        }

        [Test]
        public void Warmup_Board_IsCleanClassicHexagon_SolvableInFourTaps()
        {
            BoomLevel lvl = LevelGenerator.GenerateWarmup();
            Assert.AreEqual(19, lvl.CellCount);
            Assert.AreEqual(2, lvl.Round);
            Assert.IsTrue(lvl.Shape.Equals(HexShape.ForRadius(2)), "the warmup board is the classic 19-cell hexagon");
            Assert.AreEqual(0, lvl.BombCount);
            Assert.AreEqual(0, lvl.StoneCount);
            Assert.IsTrue(lvl.ExactBudget);
            Assert.AreEqual(4, lvl.PlannedTaps);
            Assert.AreEqual(7, lvl.TapBudget, "planned 4 + 3 spare taps");
            Assert.GreaterOrEqual(lvl.RescueTaps, 5);
            Assert.IsFalse(lvl.Thresholds.SequenceEqual(LevelGenerator.GenerateTutorial().Thresholds), "warmup is a different board than the tutorial");
            Assert.IsTrue(lvl.Shape.IsConnected);

            BoomSession session = new BoomSession(lvl);
            int taps = 0;
            while (!session.IsOver && taps < 20)
            {
                int cell = session.GetHint(out int optimal);
                Assert.GreaterOrEqual(cell, 0);
                Assert.IsNotNull(session.Tap(cell));
                Assert.Greater(optimal, 0);
                taps++;
            }
            Assert.IsTrue(session.IsSolved, "the warmup board must be solvable");
            Assert.AreEqual(4, taps, "hint play clears it in the optimal 4 taps");
        }

        [Test]
        public void Themes_UnlockRules_FollowDailyStreakAndAchievementMilestones()
        {
            Assert.AreEqual(6, BoomThemeRules.Count);
            Assert.AreEqual(0, BoomThemeRules.DefaultTheme);
            Assert.AreEqual("MIDNIGHT", BoomThemeRules.Names[0]);
            Assert.AreEqual(6, BoomThemeRules.Names.Distinct().Count());
            Assert.AreEqual(6, BoomThemeRules.UnlockTexts.Distinct().Count());
            Assert.IsTrue(BoomThemeRules.IsUnlocked(0, 0, 0), "the default theme is always unlocked");
            for (int i = 1; i < BoomThemeRules.Count; i++) Assert.IsFalse(BoomThemeRules.IsUnlocked(i, 0, 0), "other themes start locked: " + BoomThemeRules.Names[i]);
            Assert.AreEqual(1UL, BoomThemeRules.UnlockedMask(0, 0));

            // Daily streak milestones: 2 -> SUNSET, 3 -> OCEAN, 7 -> FOREST, 14 -> ROYAL.
            Assert.IsTrue(BoomThemeRules.IsUnlocked(1, 2, 0));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(1, 1, 0));
            Assert.IsTrue(BoomThemeRules.IsUnlocked(2, 3, 0));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(2, 2, 0));
            Assert.IsTrue(BoomThemeRules.IsUnlocked(4, 7, 0));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(4, 6, 0));
            Assert.IsTrue(BoomThemeRules.IsUnlocked(5, 14, 0));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(5, 13, 0));
            Assert.AreEqual("SUNSET", BoomThemeRules.Names[1]);
            Assert.AreEqual("OCEAN", BoomThemeRules.Names[2]);
            Assert.AreEqual("FOREST", BoomThemeRules.Names[4]);
            Assert.AreEqual("ROYAL", BoomThemeRules.Names[5]);

            // NEON comes from achievements instead of a streak.
            Assert.AreEqual("NEON", BoomThemeRules.Names[3]);
            Assert.IsTrue(BoomThemeRules.IsUnlocked(3, 0, 8));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(3, 30, 7));
            Assert.IsTrue(BoomThemeRules.IsUnlocked(3, 0, 9), "NEON needs only achievements, not a streak");
            Assert.AreEqual(8, BoomThemeRules.NeonAchievementsNeeded);

            ulong mask = BoomThemeRules.UnlockedMask(7, 8);
            Assert.AreEqual((1UL << 0) | (1UL << 1) | (1UL << 2) | (1UL << 3) | (1UL << 4), mask);
            Assert.IsTrue(BoomThemeRules.IsUnlocked(4, mask));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(5, mask));
            Assert.IsTrue(BoomThemeRules.IsUnlocked(0, mask));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(-1, mask));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(6, mask));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(-1, 14, 18));
            Assert.IsFalse(BoomThemeRules.IsUnlocked(6, 14, 18));
        }

        // ------------------------------------------------------------------ diagnostics

        [Test]
        [Category("Stats")]
        public void Stats_GenerationAndPlannerTiming()
        {
            Stopwatch total = Stopwatch.StartNew();
            foreach (ulong seed in new[] { 12345UL, 777UL })
            {
                for (int round = 1; round <= 24; round++)
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    BoomLevel cfg = LevelGenerator.Generate(seed, round);
                    sw.Stop();
                    if (seed != 12345UL) continue;
                    StringBuilder counts = new StringBuilder();
                    for (int v = 1; v <= 4; v++) counts.Append(v).Append("x").Append(cfg.Thresholds.Count(t => t == v)).Append(' ');
                    TestContext.Out.WriteLine(string.Format(
                        "R{0,2} rad={1} cells={2,2} planned={3,2}{4} budget={5,2} rescue={6} stones={7} bombs={8} [{9}] gen={10}ms",
                        round, cfg.Radius, cfg.CellCount, cfg.PlannedTaps, cfg.ExactBudget ? "*" : " ", cfg.TapBudget, cfg.RescueTaps,
                        cfg.StoneCount, cfg.BombCount, counts.ToString().Trim(), sw.ElapsedMilliseconds));
                }
            }
            total.Stop();
            TestContext.Out.WriteLine("generation of 48 boards: " + total.ElapsedMilliseconds + " ms");
        }
    }
}
