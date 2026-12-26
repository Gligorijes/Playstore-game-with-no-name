using System;

namespace BoomChain.Logic
{
    /// <summary>Immutable description of one board (round) of an endless run.</summary>
    public sealed class BoomLevel
    {
        public int Round;                 // 1-based round inside the run
        public ulong Seed;                // derived from (run seed, round)
        public int Radius;
        public HexShape Shape;            // geometry for the view (null only in synthetic rule tests)

        /// <summary>[cell] -> neighbour cell indices (immutable by convention).</summary>
        public int[][] Neighbors;

        /// <summary>
        /// [cell] -> hits needed before it bursts: 1..4, or 0 for a stone cell (blocked: it has
        /// no gem, can never be tapped, hit or burst, and does not take part in cascades).
        /// </summary>
        public int[] Thresholds;

        /// <summary>[cell] -> burst power: 1 for a normal gem, 2 for a bomb gem (hits every neighbour twice).</summary>
        public int[] Power;

        /// <summary>Tap budget of the board (planned taps plus slack). Exceeding it means OUT OF TAPS.</summary>
        public int TapBudget;

        /// <summary>Verified number of taps that clears the board (exact optimum or planner result).</summary>
        public int PlannedTaps;

        /// <summary>True when PlannedTaps is the exact optimum (at most 19 standing gems).</summary>
        public bool ExactBudget;

        /// <summary>Extra taps granted by one rewarded rescue on this board.</summary>
        public int RescueTaps;

        public int CellCount { get { return Thresholds.Length; } }

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Thresholds.Length; i++) if (Thresholds[i] > 0) n++;
                return n;
            }
        }

        public int BombCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Thresholds.Length; i++) if (Thresholds[i] > 0 && Power[i] >= 2) n++;
                return n;
            }
        }

        public int StoneCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Thresholds.Length; i++) if (Thresholds[i] <= 0) n++;
                return n;
            }
        }

        public BoomLevel Clone()
        {
            return new BoomLevel
            {
                Round = Round,
                Seed = Seed,
                Radius = Radius,
                Shape = Shape,
                Neighbors = Neighbors,
                Thresholds = (int[])Thresholds.Clone(),
                Power = (int[])Power.Clone(),
                TapBudget = TapBudget,
                PlannedTaps = PlannedTaps,
                ExactBudget = ExactBudget,
                RescueTaps = RescueTaps
            };
        }
    }
}
