using System;
using System.Globalization;
using System.Text;

namespace BoomChain.Logic
{
    /// <summary>
    /// Puzzle mode: 12 deterministic fixed boards shared by every install (per-puzzle seed +
    /// fixed generator rounds for a steady difficulty ramp from a clean 19-cell hexagon up to a
    /// 44-cell board with bombs, stones and 4-gems). Three stars per board:
    ///   3 stars = clear in PlannedTaps or fewer, WITHOUT using a hint (par / verified optimum or planner length)
    ///   2 stars = clear within PlannedTaps + half of the board's slack, without a hint
    ///   1 star  = clear anywhere within the tap budget, or any clear that used a hint
    /// Clearing a board with at least one star unlocks the next puzzle; best stars are kept.
    /// </summary>
    public static class PuzzleMode
    {
        public const int Count = 12;
        public const int MaxStarsPerPuzzle = 3;
        public const int MaxStars = Count * MaxStarsPerPuzzle; // 36

        private static readonly int[] GeneratorRounds = { 1, 2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 20 };

        private static int Clamp(int index)
        {
            if (index < 0) return 0;
            if (index >= Count) return Count - 1;
            return index;
        }

        /// <summary>Deterministic seed for puzzle `index` (0-based), invariant across platforms.</summary>
        public static ulong SeedFor(int index)
        {
            int i = Clamp(index);
            ulong h = 14695981039346656037UL;
            string tag = "chainoku-puzzle-v1-" + (i + 1).ToString(CultureInfo.InvariantCulture);
            for (int k = 0; k < tag.Length; k++)
            {
                h ^= tag[k];
                h *= 1099511628211UL;
            }
            unchecked
            {
                h ^= h >> 30;
                h *= 0xBF58476D1CE4E5B9UL;
                h ^= h >> 27;
                h *= 0x94D049BB133111EBUL;
                h ^= h >> 31;
            }
            return h;
        }

        /// <summary>Generator round (tier) used to build the puzzle board.</summary>
        public static int GeneratorRound(int index)
        {
            return GeneratorRounds[Clamp(index)];
        }

        /// <summary>Builds the immutable puzzle board for `index` (0-based); Round is 1-based.</summary>
        public static BoomLevel Generate(int index)
        {
            int i = Clamp(index);
            BoomLevel level = LevelGenerator.Generate(SeedFor(i), GeneratorRounds[i]);
            level.Round = i + 1;
            return level;
        }

        /// <summary>Tap count for the 3-star clear (planned taps).</summary>
        public static int ParTaps(BoomLevel level)
        {
            return level == null ? 0 : Math.Max(1, level.PlannedTaps);
        }

        /// <summary>Largest tap count that still earns 2 stars (strictly below the budget).</summary>
        public static int TwoStarTaps(BoomLevel level)
        {
            if (level == null) return 0;
            int planned = Math.Max(1, level.PlannedTaps);
            int slack = Math.Max(0, level.TapBudget - planned);
            return planned + Math.Max(1, slack / 2);
        }

        /// <summary>
        /// 0 for a failed / over-budget attempt, else 1, 2 or 3 stars. A clear that used a hint is
        /// worth at most 1 star — hints show the path, so they cannot earn par or 2-star credit.
        /// </summary>
        public static int StarsForTaps(BoomLevel level, int tapsUsed, bool hintUsed = false)
        {
            if (level == null || tapsUsed <= 0 || tapsUsed > level.TapBudget) return 0;
            if (hintUsed) return 1;
            if (tapsUsed <= level.PlannedTaps) return 3;
            if (tapsUsed <= TwoStarTaps(level)) return 2;
            return 1;
        }

        private static int StarAt(int[] stars, int index)
        {
            if (stars == null || index < 0 || index >= stars.Length) return 0;
            int s = stars[index];
            if (s < 0) return 0;
            if (s > MaxStarsPerPuzzle) return MaxStarsPerPuzzle;
            return s;
        }

        /// <summary>Puzzle 0 is always open; every later puzzle unlocks once the previous one was cleared (1+ star).</summary>
        public static bool IsUnlocked(int index, int[] stars)
        {
            if (index < 0 || index >= Count) return false;
            if (index == 0) return true;
            return StarAt(stars, index - 1) >= 1;
        }

        public static int TotalStars(int[] stars)
        {
            int total = 0;
            for (int i = 0; i < Count; i++) total += StarAt(stars, i);
            return total;
        }

        public static int TotalStars(int[] stars, int count)
        {
            int n = Math.Max(0, Math.Min(Count, count));
            int total = 0;
            for (int i = 0; i < n; i++) total += StarAt(stars, i);
            return total;
        }

        /// <summary>Best stars never go down: max(previous, earned), clamped to 0..3.</summary>
        public static int MergeStars(int previous, int earned)
        {
            int p = Math.Max(0, Math.Min(MaxStarsPerPuzzle, previous));
            int e = Math.Max(0, Math.Min(MaxStarsPerPuzzle, earned));
            return Math.Max(p, e);
        }

        /// <summary>Next puzzle worth playing: first unlocked board without a clear, else first unlocked board below 3 stars, else -1.</summary>
        public static int NextToPlay(int[] stars)
        {
            for (int i = 0; i < Count; i++)
            {
                if (IsUnlocked(i, stars) && StarAt(stars, i) == 0) return i;
            }
            for (int i = 0; i < Count; i++)
            {
                if (IsUnlocked(i, stars) && StarAt(stars, i) < MaxStarsPerPuzzle) return i;
            }
            return -1;
        }

        /// <summary>Encodes the 12 star counts as 12 digits (0..3), e.g. "320000000000".</summary>
        public static string Encode(int[] stars)
        {
            StringBuilder sb = new StringBuilder(Count);
            for (int i = 0; i < Count; i++) sb.Append((char)('0' + StarAt(stars, i)));
            return sb.ToString();
        }

        /// <summary>Decodes an Encode() string; missing or malformed entries become 0.</summary>
        public static int[] Decode(string encoded)
        {
            int[] stars = new int[Count];
            if (string.IsNullOrEmpty(encoded)) return stars;
            for (int i = 0; i < Count && i < encoded.Length; i++)
            {
                char c = encoded[i];
                if (c < '0' || c > '9') continue;
                int v = c - '0';
                stars[i] = Math.Max(0, Math.Min(MaxStarsPerPuzzle, v));
            }
            return stars;
        }

        /// <summary>Unicode stars for share text, e.g. "★★☆" (full U+2605, empty U+2606).</summary>
        public static string StarGlyphs(int stars)
        {
            int n = Math.Max(0, Math.Min(MaxStarsPerPuzzle, stars));
            StringBuilder sb = new StringBuilder(MaxStarsPerPuzzle);
            for (int i = 0; i < MaxStarsPerPuzzle; i++) sb.Append(i < n ? '\u2605' : '\u2606');
            return sb.ToString();
        }

        public static string ShareText(int index, int stars, int tapsUsed, int parTaps, int totalStars)
        {
            int i = Clamp(index);
            StringBuilder sb = new StringBuilder();
            sb.Append("Chainoku Puzzle ").Append(i + 1).Append('/').Append(Count).Append(" \u2014 ").Append(StarGlyphs(stars)).Append('\n');
            sb.Append(Math.Max(1, tapsUsed)).Append(" taps used (par ").Append(Math.Max(1, parTaps)).Append(")  \u2022  ")
              .Append(Math.Max(0, Math.Min(MaxStars, totalStars))).Append('/').Append(MaxStars).Append(" stars\n");
            sb.Append("Can you beat it? #Chainoku");
            return ShareLinks.WithStore(sb.ToString());
        }
    }
}
