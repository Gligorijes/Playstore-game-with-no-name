using System;
using System.Collections.Generic;

namespace BoomChain.Logic
{
    /// <summary>
    /// Deterministic endless-round generator: every (run seed, round) yields one board.
    ///
    /// Boards are no longer a fixed hexagon: each one is a random connected silhouette inside a
    /// 61-cell hexagonal working grid (blobs, ragged slabs, rings/donuts, crosses/T bars), from 19
    /// cells at the start up to 38-44 cells later on. That keeps every cell readable without
    /// zooming while still being a big board that needs planning.
    ///
    /// Growth schedule (round -> cells, base mix):
    ///   rounds 1-2:  19 cells, no bombs/stones             rounds 3-4:  22-26 cells, 2 bombs
    ///   rounds 5-6:  26-30 cells, 3 bombs + 2 stones       rounds 7-8:  29-33 cells, 3 + 2
    ///   rounds 9-11: 32-36 cells, 4 + 3                    rounds 12-15: 34-39 cells, 5 + 4
    ///   rounds 16-19: 36-41 cells, 5 + 4 + 4-gems start    round 20+: 38-44 cells, 6 + 4, tighter budget
    ///
    /// A tier fixes the cell range, W1..W4 (how often gems need 1..4 hits), bombs, stones and the
    /// target window for the verified clearing length. The tap-budget slack is no longer a tier
    /// percentage: SlackFor(round, plan) tightens it from +70% (rounds 1-2) to +4 / +3 / +2 taps.
    ///
    /// Because the board is drawn again (new attempt seed) until its planned length falls into the
    /// tier window, pacing stays smooth. Generation is fully deterministic.
    ///
    /// The tap budget is PlannedTaps + SlackFor(round, PlannedTaps), where PlannedTaps is a
    /// verified clearing length (exact optimum for boards with at most 19 standing gems,
    /// BoomPlanner result otherwise), so every board is always solvable within its budget.
    /// </summary>
    public static class LevelGenerator
    {
        public const int UniverseRadius = 4;     // 61-cell hexagonal working grid for random silhouettes
        public const int MaxBoardCells = 46;     // biggest silhouette (readable without zooming)
        public const int TutorialTargetCell = 5; // the "2" gem whose two taps clear the tutorial board

        public struct Tier
        {
            public int MinCells, MaxCells;       // silhouette size range
            public int W1, W2, W3, W4;           // percent (sum 100)
            public int Bombs, Holes;             // bomb gems (Power 2) and stones (blocked cells)
            public int MinPlanned, MaxPlanned;   // target window for the verified clearing length
            public int SlackPercent;
        }

        // ---- universe (radius 4 hexagon, 61 cells) shared by the shape generator
        private const int UCount = 61;
        private static readonly int[] UQ = new int[UCount];
        private static readonly int[] UR = new int[UCount];
        private static readonly int[] UCol = new int[UCount]; // col = 2q + r: screen x = 86.6 * col
        private static readonly int[] URow = new int[UCount]; // row = r:      screen y = 150 * row
        private static readonly int[][] UNb = new int[UCount][];
        private static readonly Dictionary<int, int> UIndex = new Dictionary<int, int>(UCount);
        private static readonly int[] Ring30 = new int[30];   // cells at hex distance 2..3 from the centre
        private static readonly int[] Ring42 = new int[42];   // cells at hex distance 3..4 from the centre

        static LevelGenerator()
        {
            HexShape shape = HexShape.ForRadius(UniverseRadius);
            for (int i = 0; i < UCount; i++)
            {
                int q = shape.Q(i), r = shape.R(i);
                UQ[i] = q;
                UR[i] = r;
                UCol[i] = 2 * q + r;
                URow[i] = r;
                UIndex[Key(UCol[i], URow[i])] = i;
            }

            // Neighbour offsets in (col,row) space: axial dirs (1,0),(1,-1),(0,-1),(-1,0),(-1,1),(0,1).
            int[][] offsets =
            {
                new[] { 2, 0 }, new[] { 1, -1 }, new[] { -1, -1 },
                new[] { -2, 0 }, new[] { -1, 1 }, new[] { 1, 1 }
            };
            for (int i = 0; i < UCount; i++)
            {
                List<int> nb = new List<int>(6);
                for (int d = 0; d < offsets.Length; d++)
                {
                    int j;
                    if (UIndex.TryGetValue(Key(UCol[i] + offsets[d][0], URow[i] + offsets[d][1]), out j)) nb.Add(j);
                }
                nb.Sort();
                UNb[i] = nb.ToArray();
            }

            int r30 = 0, r42 = 0;
            for (int i = 0; i < UCount; i++)
            {
                int d = HexDist(UQ[i], UR[i]);
                if (d == 2 || d == 3) Ring30[r30++] = i;
                if (d == 3 || d == 4) Ring42[r42++] = i;
            }
        }

        public static Tier GetTier(int round)
        {
            if (round <= 2)  return TierOf(19, 19, 14, 50, 36,  0, 0, 0,  2,  4, 70);
            if (round <= 4)  return TierOf(22, 26,  0, 30, 70,  0, 2, 0,  6, 11, 60);
            if (round <= 6)  return TierOf(26, 30,  0, 34, 58,  8, 3, 2, 10, 15, 55);
            if (round <= 8)  return TierOf(29, 33,  0, 32, 60,  8, 3, 2, 12, 17, 50);
            if (round <= 11) return TierOf(32, 36,  0, 28, 58, 14, 4, 3, 15, 21, 46);
            if (round <= 15) return TierOf(34, 39,  0, 26, 56, 18, 5, 4, 17, 23, 42);
            if (round <= 19) return TierOf(36, 41,  2, 22, 54, 22, 5, 4, 20, 26, 38);
            return TierOf(38, 44, 2, 20, 52, 26, 6, 4, 22, 30, 34);
        }

        /// <summary>
        /// Extra taps granted above the verified clearing plan. Tightened after playtest
        /// simulation: rounds 1-2 keep the generous +70% onboarding slack (min 2), rounds 3-6 get
        /// +4, rounds 7-14 +3 and rounds 15+ +2. The old percentage curve let a "tap the smallest
        /// number" bot cruise past level 25; this curve makes planning matter from level 3 on.
        /// </summary>
        public static int SlackFor(int round, int plannedTaps)
        {
            int planned = Math.Max(1, plannedTaps);
            if (round <= 2) return Math.Max(2, (int)Math.Round(planned * 0.70, MidpointRounding.AwayFromZero));
            if (round <= 6) return 4;
            if (round <= 14) return 3;
            return 2;
        }

        /// <summary>Extra taps granted by one rewarded rescue: max(3, 15% of the board budget).</summary>
        public static int RescueTapsFor(int budget)
        {
            int b = Math.Max(1, budget);
            return Math.Max(3, (int)Math.Round(b * 0.15, MidpointRounding.AwayFromZero));
        }

        private static Tier TierOf(int minCells, int maxCells, int w1, int w2, int w3, int w4, int bombs, int holes,
            int minPlanned, int maxPlanned, int slackPercent)
        {
            return new Tier
            {
                MinCells = Math.Min(minCells, MaxBoardCells),
                MaxCells = Math.Min(maxCells, MaxBoardCells),
                W1 = w1, W2 = w2, W3 = w3, W4 = w4,
                Bombs = bombs, Holes = holes,
                MinPlanned = minPlanned, MaxPlanned = maxPlanned,
                SlackPercent = slackPercent
            };
        }

        // ------------------------------------------------------------------ public generation

        public static BoomLevel Generate(ulong runSeed, int round)
        {
            if (round < 1) round = 1;
            Tier tier = GetTier(round);
            int attempts = tier.MinCells <= 19 && tier.MaxCells <= 19 ? 24 : 48;

            BoomLevel best = null;
            int bestDistance = int.MaxValue;

            for (int attempt = 0; attempt < attempts; attempt++)
            {
                BoomLevel candidate = TryBuild(runSeed, round, attempt, tier);
                int distance = candidate.PlannedTaps < tier.MinPlanned
                    ? tier.MinPlanned - candidate.PlannedTaps
                    : (candidate.PlannedTaps > tier.MaxPlanned ? candidate.PlannedTaps - tier.MaxPlanned : 0);
                if (distance == 0) return Finish(FinalizeExact(candidate), round);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            // No candidate hit the window: keep the closest one (still a valid, solvable board).
            return Finish(FinalizeExact(best), round);
        }

        /// <summary>
        /// Candidates are filtered with the fast planner; the exact subset DP only runs once, on
        /// the chosen board, to get the true optimum (and exact hint) when it has at most 19 gems.
        /// </summary>
        private static BoomLevel FinalizeExact(BoomLevel level)
        {
            int active = level.ActiveCount;
            level.ExactBudget = active <= BoomSolver.MaxExactCells;
            if (level.ExactBudget)
            {
                int first;
                level.PlannedTaps = BoomSolver.Solve(level.Thresholds, level.Power, level.Neighbors, out first);
            }
            return level;
        }

        /// <summary>
        /// Hand-made first board of the guided tutorial: a classic 19-cell hexagon with no bombs or
        /// stones. Tapping the 2-gem at TutorialTargetCell twice bursts it and starts a 19-gem chain
        /// that clears the whole board (planned 2 taps, budget 4, rescue 5).
        /// </summary>
        public static BoomLevel GenerateTutorial()
        {
            HexShape shape = HexShape.ForRadius(2);
            int[] thresholds = { 2, 3, 3, 2, 2, 2, 3, 3, 2, 2, 1, 2, 3, 2, 3, 2, 2, 2, 3 };
            int[] power = new int[shape.CellCount];
            for (int i = 0; i < power.Length; i++) power[i] = 1;
            int[][] neighbors = shape.AllNeighbors();
            int first;
            int planned = BoomSolver.Solve(thresholds, power, neighbors, out first);
            BoomLevel level = new BoomLevel
            {
                Round = 1,
                Seed = 12345UL,
                Radius = shape.Radius,
                Shape = shape,
                Neighbors = neighbors,
                Thresholds = thresholds,
                Power = power,
                PlannedTaps = planned,
                ExactBudget = true
            };
            return Finish(level, 1);
        }

        /// <summary>
        /// Hand-made second board of the first run (right after the guided tutorial): a clean,
        /// classic 19-cell hexagon without bombs or stones so the first impression stays simple.
        /// </summary>
        public static BoomLevel GenerateWarmup()
        {
            HexShape shape = HexShape.ForRadius(2);
            int[] thresholds = { 2, 3, 2, 3, 2, 2, 3, 2, 2, 3, 2, 2, 3, 1, 2, 3, 2, 3, 2 };
            int[] power = new int[shape.CellCount];
            for (int i = 0; i < power.Length; i++) power[i] = 1;
            int[][] neighbors = shape.AllNeighbors();
            int first;
            int planned = BoomSolver.Solve(thresholds, power, neighbors, out first);
            BoomLevel level = new BoomLevel
            {
                Round = 2,
                Seed = 777001UL,
                Radius = shape.Radius,
                Shape = shape,
                Neighbors = neighbors,
                Thresholds = thresholds,
                Power = power,
                PlannedTaps = planned,
                ExactBudget = true
            };
            return Finish(level, 2);
        }

        private static BoomLevel Finish(BoomLevel level, int round)
        {
            int slack = SlackFor(round, level.PlannedTaps);
            int budget = level.PlannedTaps + slack;
            level.TapBudget = budget;
            level.RescueTaps = RescueTapsFor(budget);
            return level;
        }

        // ------------------------------------------------------------------ one attempt: shape + gems + plan

        private static BoomLevel TryBuild(ulong runSeed, int round, int attempt, Tier tier)
        {
            Rng rng = new Rng(MixSeed(runSeed, round, attempt));
            int targetCells = rng.Range(tier.MinCells, tier.MaxCells + 1);
            bool[] mask = BuildShapeMask(rng, targetCells);

            // Cells in universe order = reading order (row ascending, col ascending -> q ascending).
            int n = 0;
            for (int u = 0; u < UCount; u++) if (mask[u]) n++;
            int[] qs = new int[n];
            int[] rs = new int[n];
            int idx = 0;
            for (int u = 0; u < UCount; u++)
            {
                if (!mask[u]) continue;
                qs[idx] = UQ[u];
                rs[idx] = UR[u];
                idx++;
            }
            HexShape shape = HexShape.FromCells(qs, rs);

            // Shuffled cells: the first `holes` become stones, the next `bombs` become bombs.
            int[] order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            rng.Shuffle(order);

            int[] thresholds = new int[n];
            int[] power = new int[n];
            for (int i = 0; i < n; i++) power[i] = 1;

            int holes = Math.Min(Math.Max(0, tier.Holes), n - 4);
            for (int h = 0; h < holes; h++) thresholds[order[h]] = 0;

            int bombs = Math.Min(Math.Max(0, tier.Bombs), n - holes);
            for (int b = 0; b < bombs; b++) power[order[holes + b]] = 2;

            for (int k = holes; k < n; k++)
            {
                int cell = order[k];
                int roll = rng.Range(0, 100);
                int acc = tier.W1;
                if (roll < acc) { thresholds[cell] = 1; continue; }
                acc += tier.W2;
                if (roll < acc) { thresholds[cell] = 2; continue; }
                acc += tier.W3;
                if (roll < acc) { thresholds[cell] = 3; continue; }
                thresholds[cell] = 4;
            }

            // Verified clearing length: fast planner while filtering, exact optimum later on the chosen board.
            int[][] neighbors = shape.AllNeighbors();
            int planned = BoomPlanner.Plan(thresholds, power, neighbors).Taps;

            return new BoomLevel
            {
                Round = round,
                Seed = MixSeed(runSeed, round, attempt),
                Radius = shape.Radius,
                Shape = shape,
                Neighbors = neighbors,
                Thresholds = thresholds,
                Power = power,
                PlannedTaps = planned,
                ExactBudget = false
            };
        }

        // ------------------------------------------------------------------ random silhouettes

        private static bool[] BuildShapeMask(Rng rng, int target)
        {
            int familyRoll = rng.Range(0, 100);
            bool[] mask = null;

            if (target >= 26 && familyRoll >= 72 && familyRoll < 86)
            {
                mask = DonutTemplate(rng, target);
            }
            else if (target >= 24 && familyRoll >= 86)
            {
                mask = BarTemplate(rng);
            }
            else if (target >= 20 && familyRoll >= 56)
            {
                mask = SlabTemplate(rng, target);
            }

            // Anything that came out far from the target size falls back to the organic blob.
            if (mask == null)
            {
                mask = BlobTemplate(rng, target);
            }
            else
            {
                int c = MaskCount(mask);
                if (c < target - 8 || c > target + 16) mask = BlobTemplate(rng, target);
            }

            AdjustSize(mask, target, rng);
            if (!IsMaskConnected(mask))
            {
                // Safety net: templates are built to be connected, but never trust a silhouette blindly.
                mask = BlobTemplate(rng, target);
                AdjustSize(mask, target, rng);
            }
            return mask;
        }

        private static bool IsMaskConnected(bool[] mask)
        {
            int start = -1, total = 0;
            for (int u = 0; u < UCount; u++)
            {
                if (!mask[u]) continue;
                total++;
                if (start < 0) start = u;
            }
            if (total <= 1) return true;
            bool[] seen = new bool[UCount];
            int[] stack = new int[UCount];
            int top = 0, reached = 0;
            stack[top++] = start;
            seen[start] = true;
            while (top > 0)
            {
                int c = stack[--top];
                reached++;
                int[] nb = UNb[c];
                for (int k = 0; k < nb.Length; k++)
                {
                    int j = nb[k];
                    if (seen[j] || !mask[j]) continue;
                    seen[j] = true;
                    stack[top++] = j;
                }
            }
            return reached == total;
        }

        /// <summary>Organic blob: random compact growth from the middle with a directional bias and optional cut-out holes.</summary>
        private static bool[] BlobTemplate(Rng rng, int target)
        {
            bool[] mask = new bool[UCount];
            int start = -1;
            for (int tries = 0; tries < 60 && start < 0; tries++)
            {
                int u = rng.Range(0, UCount);
                if (Math.Abs(UCol[u]) <= 4 && Math.Abs(URow[u]) <= 2) start = u;
            }
            if (start < 0) start = 30;
            mask[start] = true;

            float angle = rng.Unit() * 6.2831853f;
            float strength = rng.Chance(70) ? 1.5f : 0f;
            float bx = (float)Math.Cos(angle) * strength;
            float by = (float)Math.Sin(angle) * strength;

            int holesWanted = 0;
            if (target >= 24 && rng.Chance(45)) holesWanted = target >= 34 && rng.Chance(40) ? 2 : 1;

            Grow(mask, target + holesWanted, rng, bx, by);
            RemoveInteriorHoles(mask, holesWanted);
            return mask;
        }

        /// <summary>Ragged slab: a hex-packed rectangle in screen space (|col| &lt;= w, |row| &lt;= h), peeled ragged later.</summary>
        private static bool[] SlabTemplate(Rng rng, int target)
        {
            int[] widths = { 4, 5, 6, 7, 8 };
            int[] heights = { 1, 2, 3 };
            bool[] fallback = null;
            for (int tries = 0; tries < 14; tries++)
            {
                int wc = widths[rng.Range(0, widths.Length)];
                int hr = heights[rng.Range(0, heights.Length)];
                bool[] m = new bool[UCount];
                for (int i = 0; i < UCount; i++) m[i] = Math.Abs(UCol[i]) <= wc && Math.Abs(URow[i]) <= hr;
                int c = MaskCount(m);
                if (c < target) continue;
                if (c <= target + 14) return m;
                if (fallback == null || c < MaskCount(fallback)) fallback = m;
            }
            return fallback;
        }

        /// <summary>Ring / donut silhouette: hex distance 2..3 (30 cells) or 3..4 (42 cells) from the centre.</summary>
        private static bool[] DonutTemplate(Rng rng, int target)
        {
            int[] ring = target >= 36 ? Ring42 : Ring30;
            bool[] mask = new bool[UCount];
            for (int i = 0; i < ring.Length; i++) mask[ring[i]] = true;
            return mask;
        }

        /// <summary>Cross / plus or T silhouette built from a horizontal bar and a stem bar.</summary>
        private static bool[] BarTemplate(Rng rng)
        {
            bool[] mask = new bool[UCount];
            if (rng.Chance(62))
            {
                // Plus / cross: horizontal bar (3 rows) crossed by a vertical bar (zigzag of 3 or 5 columns).
                int halfLen = rng.Range(4, 8);       // |col| <= 4..7 on the horizontal bar
                int vHalf = rng.Chance(60) ? 2 : 1;  // vertical bar: |col| <= 1 (thin) or 2 (thick)
                int vRows = rng.Chance(50) ? 4 : 3;  // |row| <= 3..4 on the vertical bar
                for (int i = 0; i < UCount; i++)
                {
                    int c = UCol[i], r = URow[i];
                    bool horiz = Math.Abs(r) <= 1 && Math.Abs(c) <= halfLen;
                    bool vert = Math.Abs(c) <= vHalf && Math.Abs(r) <= vRows;
                    if (horiz || vert) mask[i] = true;
                }
            }
            else
            {
                // T: wide top bar + centred stem running down.
                int halfLen = rng.Range(4, 7);
                int barBottom = rng.Chance(50) ? 3 : 2;
                for (int i = 0; i < UCount; i++)
                {
                    int c = UCol[i], r = URow[i];
                    bool bar = r >= 1 && r <= barBottom && Math.Abs(c) <= halfLen + 1;
                    bool stem = Math.Abs(c) <= 1 && r <= 0 && r >= -4;
                    if (bar || stem) mask[i] = true;
                }
            }
            return MaskCount(mask) >= 12 ? mask : null;
        }

        // ------------------------------------------------------------------ mask operations

        private static int Key(int col, int row) { return (col + 20) * 100 + (row + 20); }
        private static int HexDist(int q, int r) { return (Math.Abs(q) + Math.Abs(r) + Math.Abs(q + r)) / 2; }

        private static int MaskCount(bool[] mask)
        {
            int c = 0;
            for (int i = 0; i < UCount; i++) if (mask[i]) c++;
            return c;
        }

        /// <summary>Grows the mask one cell at a time: prefers cells touching more of the shape, optionally biased in one direction.</summary>
        private static void Grow(bool[] mask, int target, Rng rng, float biasX, float biasY)
        {
            int count = MaskCount(mask);
            int[] frontier = new int[UCount];
            float[] weights = new float[UCount];
            while (count < target)
            {
                int nf = 0;
                float total = 0f;
                for (int u = 0; u < UCount; u++)
                {
                    if (mask[u]) continue;
                    int deg = 0;
                    int[] nb = UNb[u];
                    for (int k = 0; k < nb.Length; k++) if (mask[nb[k]]) deg++;
                    if (deg == 0) continue;
                    float w = 1f + 2.2f * (deg - 1);
                    if (biasX != 0f || biasY != 0f)
                    {
                        float nx = UCol[u] / 8f;
                        float ny = URow[u] / 4f;
                        float b = nx * biasX + ny * biasY;
                        w *= Math.Max(0.22f, 1f + b);
                    }
                    frontier[nf] = u;
                    weights[nf] = w;
                    total += w;
                    nf++;
                }
                if (nf == 0) break;
                float pick = rng.Unit() * total;
                int chosen = frontier[nf - 1];
                for (int i = 0; i < nf; i++)
                {
                    pick -= weights[i];
                    if (pick <= 0f) { chosen = frontier[i]; break; }
                }
                mask[chosen] = true;
                count++;
            }
        }

        /// <summary>Removes up to `holes` cells that are fully surrounded (creates a visible cut-out inside the silhouette).</summary>
        private static void RemoveInteriorHoles(bool[] mask, int holes)
        {
            for (int h = 0; h < holes; h++)
            {
                int found = -1;
                int seen = 0;
                for (int u = 0; u < UCount; u++)
                {
                    if (!mask[u]) continue;
                    int[] nb = UNb[u];
                    if (nb.Length < 6) continue;
                    bool interior = true;
                    for (int k = 0; k < nb.Length; k++)
                    {
                        if (!mask[nb[k]]) { interior = false; break; }
                    }
                    if (!interior) continue;
                    seen++;
                    if (found < 0) found = u; // deterministic: the first by index...
                }
                if (found < 0) break;
                // ...or a random one when several cells qualify (re-roll by fixed hash so no extra RNG state is needed).
                int pickIndex = seen > 1 ? (int)((uint)(found * 2654435761u + h * 40503) % (uint)seen) : 0;
                int pick = -1, idx = 0;
                for (int u = 0; u < UCount; u++)
                {
                    if (!mask[u]) continue;
                    int[] nb = UNb[u];
                    if (nb.Length < 6) continue;
                    bool interior = true;
                    for (int k = 0; k < nb.Length; k++)
                    {
                        if (!mask[nb[k]]) { interior = false; break; }
                    }
                    if (!interior) continue;
                    if (idx == pickIndex) { pick = u; break; }
                    idx++;
                }
                if (pick < 0) pick = found;
                mask[pick] = false;
            }
        }

        /// <summary>Brings the mask to exactly `target` cells: grows compactly or peels boundary cells (keeping it connected).</summary>
        private static void AdjustSize(bool[] mask, int target, Rng rng)
        {
            int count = MaskCount(mask);
            if (count < target)
            {
                Grow(mask, target, rng, 0f, 0f);
                count = MaskCount(mask);
            }
            if (count > target) Prune(mask, target, rng);
        }

        /// <summary>Peels the lowest-degree removable cell until `target` cells remain.</summary>
        private static void Prune(bool[] mask, int target, Rng rng)
        {
            int count = MaskCount(mask);
            int[] candidates = new int[UCount];
            while (count > target)
            {
                int nCand = 0;
                int minDeg = int.MaxValue;
                for (int i = 0; i < UCount; i++)
                {
                    if (!mask[i]) continue;
                    int deg = 0;
                    int[] nb = UNb[i];
                    for (int k = 0; k < nb.Length; k++) if (mask[nb[k]]) deg++;
                    if (deg > minDeg) continue;
                    if (!RemovableKeepingConnected(mask, i)) continue;
                    if (deg < minDeg)
                    {
                        minDeg = deg;
                        nCand = 0;
                    }
                    candidates[nCand++] = i;
                }
                if (nCand == 0) break;
                int pick = candidates[rng.Range(0, nCand)];
                mask[pick] = false;
                count--;
            }
        }

        /// <summary>True when removing `cell` leaves the remaining mask connected.</summary>
        private static bool RemovableKeepingConnected(bool[] mask, int cell)
        {
            int total = 0, start = -1;
            for (int i = 0; i < UCount; i++)
            {
                if (!mask[i] || i == cell) continue;
                total++;
                if (start < 0) start = i;
            }
            if (total <= 1) return true;
            if (UNb[cell].Length <= 1) return true; // dangling tip, never a cut vertex

            bool[] seen = new bool[UCount];
            int[] stack = new int[UCount];
            int top = 0, reached = 0;
            stack[top++] = start;
            seen[start] = true;
            while (top > 0)
            {
                int c = stack[--top];
                reached++;
                int[] nb = UNb[c];
                for (int k = 0; k < nb.Length; k++)
                {
                    int j = nb[k];
                    if (j == cell || seen[j] || !mask[j]) continue;
                    seen[j] = true;
                    stack[top++] = j;
                }
            }
            return reached == total;
        }

        private static ulong MixSeed(ulong runSeed, int round, int attempt)
        {
            ulong z = runSeed ^ ((ulong)round * 0x9E3779B97F4A7C15UL) ^ ((ulong)(attempt + 1) * 0xD1B54A32D192ED03UL);
            z ^= z >> 30;
            z *= 0xBF58476D1CE4E5B9UL;
            z ^= z >> 27;
            z *= 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return z;
        }
    }
}
