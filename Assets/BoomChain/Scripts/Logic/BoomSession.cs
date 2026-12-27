using System;
using System.Collections.Generic;

namespace BoomChain.Logic
{
    public struct BurstInfo
    {
        public int Cell;
        public int Wave; // 0 = the tapped gem, 1 = its neighbours, 2 = theirs, ...
    }

    public struct HitInfo
    {
        public int Cell;
        public int NewValue; // remaining hits after this one (0 means the gem bursts in this wave)
        public int Wave;
    }

    public sealed class TapOutcome
    {
        public int TappedCell;
        public int TappedNewValue; // 0 when the tapped gem burst
        public bool TappedBurst;
        public BurstInfo[] Bursts;      // every burst of this tap, waves ascending
        public HitInfo[] NeighborHits;  // every single neighbour hit caused by those bursts (a bomb emits two per neighbour)
        public int MaxWave;
        public int TapsUsed;
        public bool Solved;
        public bool OutOfTaps;
        public int PointsGained;        // burst points (+ ClearBonus on the solving tap)
        public int ClearBonus;          // base clear bonus of the solving tap (before the streak multiplier)

        public int ChainCount { get { return Bursts == null ? 0 : Bursts.Length; } }
    }

    /// <summary>
    /// State of one board attempt inside a run. Single source of truth for the rules; the view
    /// only replays the outcome it returns.
    ///
    /// Rules: tap a standing gem -> it loses 1 hit. At 0 it bursts and every still-standing
    /// neighbour loses Power (1 normally, 2 for a bomb gem) hits, one by one; neighbours that
    /// reach 0 burst as well, and so on (cascade). Tapping a gem that already burst (or a stone)
    /// is ignored and costs nothing.
    ///
    /// Tap budget: the board allows Level.TapBudget taps. Reaching the budget without clearing
    /// the board means OUT OF TAPS; a rewarded rescue can grant extra taps (GrantExtraTaps) and
    /// the same attempt continues.
    ///
    /// Scoring: every burst gem is worth 10 x (1 + wave), a bomb counts double. The tap that
    /// clears the board adds ClearBonus = 100 + 25 x taps left. (The run's streak multiplier is
    /// applied by the caller on top of ClearBonus.)
    /// </summary>
    public sealed class BoomSession
    {
        public const int ClearBonusBase = 100;
        public const int ClearBonusPerSpareTap = 25;
        public const int MaxStreakMultiplier = 5;

        /// <summary>Clear bonus multiplier for a run streak: 1 at streak 0, then +1 per clean board, capped at ×5.</summary>
        public static int StreakMultiplier(int streak)
        {
            return Math.Min(MaxStreakMultiplier, 1 + Math.Max(0, streak));
        }

        private static readonly BurstInfo[] NoBursts = new BurstInfo[0];
        private static readonly HitInfo[] NoHits = new HitInfo[0];
        private static readonly int[] EmptyOrder = new int[0];

        public readonly BoomLevel Level;

        private readonly int[] _remaining;
        private readonly int[] _power;
        private int _aliveCount;
        private int _tapsUsed;
        private int _extraTaps;
        private bool _solved;

        public BoomSession(BoomLevel level)
        {
            if (level == null) throw new ArgumentNullException("level");
            if (level.Thresholds == null) throw new ArgumentException("Level has no thresholds.", "level");
            if (level.Power == null || level.Power.Length != level.Thresholds.Length)
                throw new ArgumentException("Level power table missing or wrong length.", "level");
            if (level.Neighbors == null || level.Neighbors.Length != level.Thresholds.Length)
                throw new ArgumentException("Level neighbour table missing or wrong length.", "level");
            Level = level;
            _remaining = (int[])level.Thresholds.Clone();
            _power = (int[])level.Power.Clone();
            for (int i = 0; i < _remaining.Length; i++)
            {
                if (_remaining[i] < 0 || _remaining[i] > 4) throw new ArgumentException("Thresholds must be 0 (stone) or 1..4.", "level");
                if (_remaining[i] > 0)
                {
                    if (_power[i] < 1 || _power[i] > 2) throw new ArgumentException("Power must be 1 or 2.", "level");
                    _aliveCount++;
                }
                else
                {
                    _power[i] = 1; // stones have no power
                }
            }
        }

        public int CellCount { get { return _remaining.Length; } }
        public int RemainingAt(int cell) { return _remaining[cell]; }
        public int PowerAt(int cell) { return _power[cell]; }
        public bool IsBomb(int cell) { return _remaining[cell] > 0 && _power[cell] >= 2; }
        public bool IsStone(int cell) { return Level.Thresholds[cell] <= 0; }
        public int[] Remaining { get { return (int[])_remaining.Clone(); } }
        public int AliveCount { get { return _aliveCount; } }
        public int TapsUsed { get { return _tapsUsed; } }
        public int ExtraTaps { get { return _extraTaps; } }
        public int TapBudget { get { return Level.TapBudget + _extraTaps; } }
        public int TapsLeft { get { return Math.Max(0, TapBudget - _tapsUsed); } }
        public bool IsSolved { get { return _solved; } }
        public bool IsFailed { get { return !_solved && _tapsUsed >= TapBudget; } }
        public bool IsOver { get { return _solved || IsFailed; } }

        /// <summary>
        /// Grants extra taps after an OUT OF TAPS rescue. Returns false when the board is already
        /// cleared or the amount is not positive.
        /// </summary>
        public bool GrantExtraTaps(int extra)
        {
            if (_solved || extra <= 0) return false;
            _extraTaps += extra;
            return true;
        }

        /// <summary>
        /// Taps a standing gem: -1 hit; at 0 it bursts and starts the cascade.
        /// Returns null when the attempt is over or the cell is not a standing gem (burst already
        /// or a stone): ignored and free.
        /// </summary>
        public TapOutcome Tap(int cell)
        {
            if (IsOver) return null;
            if (cell < 0 || cell >= _remaining.Length) throw new ArgumentOutOfRangeException("cell");
            if (_remaining[cell] <= 0) return null;

            _remaining[cell]--;
            _tapsUsed++;

            if (_remaining[cell] > 0)
            {
                return new TapOutcome
                {
                    TappedCell = cell,
                    TappedNewValue = _remaining[cell],
                    TappedBurst = false,
                    Bursts = NoBursts,
                    NeighborHits = NoHits,
                    MaxWave = 0,
                    TapsUsed = _tapsUsed,
                    Solved = false,
                    OutOfTaps = _tapsUsed >= TapBudget,
                    PointsGained = 0,
                    ClearBonus = 0
                };
            }

            // The tapped gem bursts (wave 0) and the cascade unfolds breadth-first.
            List<BurstInfo> bursts = new List<BurstInfo>(8);
            List<HitInfo> hits = new List<HitInfo>(16);
            Queue<BurstInfo> queue = new Queue<BurstInfo>(8);
            int[][] neighbors = Level.Neighbors;

            BurstInfo first = new BurstInfo { Cell = cell, Wave = 0 };
            bursts.Add(first);
            queue.Enqueue(first);
            _aliveCount--;

            int maxWave = 0;
            while (queue.Count > 0)
            {
                BurstInfo burst = queue.Dequeue();
                int power = _power[burst.Cell];
                int[] nb = neighbors[burst.Cell];
                for (int j = 0; j < nb.Length; j++)
                {
                    int ncell = nb[j];
                    if (_remaining[ncell] <= 0) continue; // gone (or a stone): hits are wasted

                    int wave = burst.Wave + 1;
                    if (wave > maxWave) maxWave = wave;

                    // A bomb delivers its hits one by one; a gem that bursts on one of them is
                    // gone before the remaining hits arrive.
                    for (int k = 0; k < power; k++)
                    {
                        if (_remaining[ncell] <= 0) break;
                        _remaining[ncell]--;
                        hits.Add(new HitInfo { Cell = ncell, NewValue = _remaining[ncell], Wave = wave });
                        if (_remaining[ncell] == 0)
                        {
                            BurstInfo next = new BurstInfo { Cell = ncell, Wave = wave };
                            bursts.Add(next);
                            queue.Enqueue(next);
                            _aliveCount--;
                            break;
                        }
                    }
                }
            }

            _solved = _aliveCount == 0;

            // Scoring: deeper waves and bombs are worth more; clearing pays a bonus for spare taps.
            int points = 0;
            for (int i = 0; i < bursts.Count; i++)
            {
                BurstInfo b = bursts[i];
                points += 10 * (1 + b.Wave) * (_power[b.Cell] >= 2 ? 2 : 1);
            }
            int clearBonus = 0;
            if (_solved)
            {
                clearBonus = ClearBonusBase + ClearBonusPerSpareTap * TapsLeft;
                points += clearBonus;
            }

            return new TapOutcome
            {
                TappedCell = cell,
                TappedNewValue = 0,
                TappedBurst = true,
                Bursts = bursts.ToArray(),
                NeighborHits = hits.ToArray(),
                MaxWave = maxWave,
                TapsUsed = _tapsUsed,
                Solved = _solved,
                OutOfTaps = !_solved && _tapsUsed >= TapBudget,
                PointsGained = points,
                ClearBonus = clearBonus
            };
        }

        /// <summary>
        /// A verified plan from the current position: a burst order and the number of taps it
        /// takes to execute it. Exact (subset DP) for at most 19 standing gems, planner otherwise.
        /// Returns false when the attempt is over.
        /// </summary>
        public bool TryGetPlan(out int[] burstOrder, out int planTaps)
        {
            if (IsOver)
            {
                burstOrder = EmptyOrder;
                planTaps = 0;
                return false;
            }
            if (_aliveCount == 0)
            {
                burstOrder = EmptyOrder;
                planTaps = 0;
                return false;
            }
            if (_aliveCount <= BoomSolver.MaxExactCells)
            {
                planTaps = BoomSolver.SolvePlan(_remaining, _power, Level.Neighbors, out burstOrder);
                return true;
            }
            BoomPlanner.PlanResult plan = BoomPlanner.Plan(_remaining, _power, Level.Neighbors);
            burstOrder = plan.BurstOrder;
            planTaps = plan.Taps;
            return true;
        }

        /// <summary>
        /// Cell recommended by the planner/solver, plus the optimal (or planned) number of taps
        /// remaining from here. (-1, 0) when the attempt is over.
        /// </summary>
        public int GetHint(out int optimalTaps)
        {
            int[] order;
            if (!TryGetPlan(out order, out optimalTaps)) return -1;
            return order.Length > 0 ? order[0] : -1;
        }
    }
}
