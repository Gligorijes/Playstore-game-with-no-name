using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BoomChain.Logic
{
    /// <summary>
    /// Date-seeded Daily Challenge rules (pure logic, no Unity time): same local calendar day ->
    /// same board sequence on every device, 3 tries per day, consecutive-day streak with a one-day
    /// grace (playing today keeps yesterday's streak alive). Scoring/attempts live in BoomApp.
    /// </summary>
    public static class DailyChallenge
    {
        public const int MaxAttempts = 3;

        /// <summary>Calendar key yyyyMMdd in local time (e.g. 20261225).</summary>
        public static int DateKey(DateTime localDate)
        {
            return localDate.Year * 10000 + localDate.Month * 100 + localDate.Day;
        }

        public static int PrevDateKey(int dateKey)
        {
            DateTime day = FromKey(dateKey);
            return DateKey(day.AddDays(-1));
        }

        public static int NextDateKey(int dateKey)
        {
            DateTime day = FromKey(dateKey);
            return DateKey(day.AddDays(1));
        }

        public static DateTime FromKey(int dateKey)
        {
            int year = dateKey / 10000;
            int month = (dateKey / 100) % 100;
            int day = dateKey % 100;
            if (month < 1 || month > 12 || day < 1 || day > 31) return new DateTime(2000, 1, 1);
            if (day > DateTime.DaysInMonth(Math.Max(1, year), month)) day = DateTime.DaysInMonth(Math.Max(1, year), month);
            return new DateTime(Math.Max(1, year), month, day);
        }

        /// <summary>Deterministic run seed for the day (FNV-1a 64 + SplitMix finalizer; invariant across platforms).</summary>
        public static ulong SeedFor(int dateKey)
        {
            ulong h = 14695981039346656037UL;
            string tag = "chainoku-daily-" + dateKey.ToString(CultureInfo.InvariantCulture);
            for (int i = 0; i < tag.Length; i++)
            {
                h ^= tag[i];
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

        private static readonly string[] MonthNames =
        {
            "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"
        };

        public static string ShortDate(int dateKey)
        {
            int month = (dateKey / 100) % 100;
            int day = dateKey % 100;
            if (month < 1 || month > 12) return dateKey.ToString(CultureInfo.InvariantCulture);
            return MonthNames[month - 1] + " " + day.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Counts one finished Daily attempt for `todayKey`: the first finished attempt of a day
        /// updates the streak (yesterday -> +1, gap or first ever -> 1). Later same-day attempts
        /// leave the streak alone. Also maintains the lifetime best streak.
        /// </summary>
        public static void RegisterCompleted(int todayKey, ref int streak, ref int lastCountedKey, ref int bestStreak)
        {
            if (lastCountedKey == todayKey) return;
            if (lastCountedKey == PrevDateKey(todayKey)) streak = Math.Max(0, streak) + 1;
            else streak = 1;
            lastCountedKey = todayKey;
            if (streak > bestStreak) bestStreak = streak;
        }

        /// <summary>Streak shown to the player: still alive today and tomorrow (one-day grace), else 0.</summary>
        public static int AliveStreak(int todayKey, int streak, int lastCountedKey)
        {
            if (lastCountedKey == todayKey || lastCountedKey == PrevDateKey(todayKey)) return Math.Max(0, streak);
            return 0;
        }

        /// <summary>Wordle-style result text (no board spoilers) for the share sheet.</summary>
        public static string ShareText(int dateKey, int score, int levelReached, int bestChain, int attemptsUsed, int aliveStreak)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("Chainoku Daily \u2022 ").Append(ShortDate(dateKey)).Append('\n');
            sb.Append("Score ").Append(Math.Max(0, score).ToString("N0", CultureInfo.InvariantCulture));
            sb.Append(" \u2022 Level ").Append(Math.Max(1, levelReached));
            sb.Append(" \u2022 Best chain \u00D7").Append(Math.Max(0, bestChain)).Append('\n');
            sb.Append("Tries used: ").Append(Math.Min(Math.Max(attemptsUsed, 1), MaxAttempts)).Append("/").Append(MaxAttempts);
            if (aliveStreak > 0) sb.Append(" \u2022 Daily streak ").Append(aliveStreak);
            sb.Append("\nCan you beat today's Chainoku Daily?");
            return ShareLinks.WithStore(sb.ToString());
        }
    }

    /// <summary>Plain-text share message for a finished endless or tutorial run.</summary>
    public static class RunShare
    {
        public static string Text(int score, int levelReached, int boardsCleared, int bestChain)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("I scored ").Append(Math.Max(0, score).ToString("N0", CultureInfo.InvariantCulture)).Append(" in Chainoku!\n");
            sb.Append("Level ").Append(Math.Max(1, levelReached));
            sb.Append(" \u2022 ").Append(Math.Max(0, boardsCleared)).Append(Math.Max(0, boardsCleared) == 1 ? " board" : " boards").Append(" cleared");
            if (bestChain > 0) sb.Append(" \u2022 Best chain \u00D7").Append(bestChain);
            sb.Append("\nHow long can you keep the chain going? #Chainoku");
            return ShareLinks.WithStore(sb.ToString());
        }
    }

    /// <summary>
    /// Pure unlock rules for the cosmetic colour themes (the actual colours live in BoomChain.View).
    /// Unlocks are permanent and based on lifetime bests: 2/3/7/14-day Daily streaks open
    /// SUNSET / OCEAN / FOREST / ROYAL, and 8 achievements open NEON. MIDNIGHT is always available.
    /// </summary>
    public static class BoomThemeRules
    {
        public const int Count = 6;
        public const int DefaultTheme = 0;
        public const int NeonTheme = 3;
        public const int NeonAchievementsNeeded = 8;

        public static readonly string[] Names = { "MIDNIGHT", "SUNSET", "OCEAN", "NEON", "FOREST", "ROYAL" };
        public static readonly string[] UnlockTexts =
        {
            "Unlocked from the start", "Reach a 2-day Daily streak", "Reach a 3-day Daily streak",
            "Unlock 8 achievements", "Reach a 7-day Daily streak", "Reach a 14-day Daily streak"
        };
        private static readonly int[] DailyNeeded = { 0, 2, 3, 0, 7, 14 };
        private static readonly int[] AchievementsNeeded = { 0, 0, 0, NeonAchievementsNeeded, 0, 0 };

        public static int RequiredDailyStreak(int index)
        {
            return index >= 0 && index < Count ? DailyNeeded[index] : 0;
        }

        public static int RequiredAchievements(int index)
        {
            return index >= 0 && index < Count ? AchievementsNeeded[index] : 0;
        }

        public static bool IsUnlocked(int index, int lifetimeDailyBestStreak, int achievementsUnlocked)
        {
            if (index < 0 || index >= Count) return false;
            if (DailyNeeded[index] > 0 && lifetimeDailyBestStreak < DailyNeeded[index]) return false;
            if (AchievementsNeeded[index] > 0 && achievementsUnlocked < AchievementsNeeded[index]) return false;
            return true;
        }

        /// <summary>Bit i set = theme i is unlocked by the lifetime bests.</summary>
        public static ulong UnlockedMask(int lifetimeDailyBestStreak, int achievementsUnlocked)
        {
            ulong mask = 0;
            for (int i = 0; i < Count; i++)
            {
                if (IsUnlocked(i, lifetimeDailyBestStreak, achievementsUnlocked)) mask |= 1UL << i;
            }
            return mask;
        }

        public static bool IsUnlocked(int index, ulong unlockedMask)
        {
            return index >= 0 && index < Count && (unlockedMask & (1UL << index)) != 0;
        }
    }

    /// <summary>Shared share-message footer: the Play Store page lets a friend install the game.</summary>
    public static class ShareLinks
    {
        // The package is fixed (com.hexflow.chainoku); the listing goes live when the app is published.
        public const string PlayStore = "https://play.google.com/store/apps/details?id=com.hexflow.chainoku";

        public static string WithStore(string text)
        {
            return (text ?? string.Empty) + "\n" + PlayStore;
        }
    }

    /// <summary>
    /// Weekly Gauntlet: 5 date-week-seeded boards shared by every install, 3 tries per week, no
    /// rescues. The week key is the Monday date (yyyyMMdd) of the local week, so the rollover is
    /// Monday 00:00 local time and the Wednesday/any-day key is always the same Monday.
    /// </summary>
    public static class WeeklyChallenge
    {
        public const int Boards = 5;
        public const int MaxAttempts = 3;

        /// <summary>Monday date key (yyyyMMdd) of the local week containing `localDate`.</summary>
        public static int WeekKey(DateTime localDate)
        {
            DateTime d = localDate.Date;
            int offsetFromMonday = ((int)d.DayOfWeek + 6) % 7; // Monday 0 ... Sunday 6
            return DailyChallenge.DateKey(d.AddDays(-offsetFromMonday));
        }

        public static int NextWeekKey(int weekKey)
        {
            return DailyChallenge.DateKey(DailyChallenge.FromKey(weekKey).AddDays(7));
        }

        public static int PrevWeekKey(int weekKey)
        {
            return DailyChallenge.DateKey(DailyChallenge.FromKey(weekKey).AddDays(-7));
        }

        /// <summary>Deterministic run seed for the week (FNV-1a 64 + SplitMix finalizer).</summary>
        public static ulong SeedFor(int weekKey)
        {
            ulong h = 14695981039346656037UL;
            string tag = "chainoku-weekly-" + weekKey.ToString(CultureInfo.InvariantCulture);
            for (int i = 0; i < tag.Length; i++)
            {
                h ^= tag[i];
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

        public static string WeekLabel(int weekKey)
        {
            return "Week of " + DailyChallenge.ShortDate(weekKey);
        }

        /// <summary>Time left until next Monday 00:00 local time (never negative).</summary>
        public static TimeSpan TimeUntilNextWeek(DateTime now)
        {
            DateTime weekStart = DailyChallenge.FromKey(WeekKey(now));
            DateTime next = weekStart.AddDays(7);
            TimeSpan left = next - now;
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }

        /// <summary>Wordle-style gauntlet result for the share sheet (score, boards cleared, tries used).</summary>
        public static string ShareText(int weekKey, int score, int boardsCleared, int bestChain, int attemptsUsed, int attemptsMax = MaxAttempts)
        {
            int max = Math.Max(1, attemptsMax);
            int cleared = Math.Max(0, Math.Min(Boards, boardsCleared));
            StringBuilder sb = new StringBuilder();
            sb.Append("Chainoku Weekly Gauntlet \u2022 ").Append(WeekLabel(weekKey)).Append('\n');
            sb.Append("Score ").Append(Math.Max(0, score).ToString("N0", CultureInfo.InvariantCulture));
            sb.Append(" \u2022 ").Append(cleared).Append('/').Append(Boards).Append(cleared == 1 ? " board cleared" : " boards cleared");
            if (bestChain > 0) sb.Append(" \u2022 Best chain \u00D7").Append(bestChain);
            sb.Append('\n');
            sb.Append("Tries used: ").Append(Math.Min(Math.Max(attemptsUsed, 1), max)).Append('/').Append(max).Append('\n');
            sb.Append("Can you beat this week's Gauntlet? #Chainoku");
            return ShareLinks.WithStore(sb.ToString());
        }
    }

    /// <summary>
    /// Personal best-run pace: the cumulative banked score after each cleared board of the best
    /// scoring run (stored as a comma separated list). During later runs the HUD compares the
    /// current banked score with this pace at the same completed-board count — an offline ghost
    /// that gives every run a concrete rival even before any online features.
    /// </summary>
    public static class BestRunPace
    {
        public const int MaxSplits = 400;

        public static string Encode(IList<int> splits)
        {
            if (splits == null || splits.Count == 0) return string.Empty;
            StringBuilder sb = new StringBuilder();
            int n = Math.Min(splits.Count, MaxSplits);
            for (int i = 0; i < n; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Math.Max(0, splits[i]).ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static int[] Decode(string encoded)
        {
            if (string.IsNullOrEmpty(encoded)) return new int[0];
            string[] parts = encoded.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            int[] buffer = new int[Math.Min(parts.Length, MaxSplits)];
            int count = 0;
            for (int i = 0; i < parts.Length && count < MaxSplits; i++)
            {
                int parsed;
                if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) continue;
                buffer[count++] = Math.Max(0, parsed);
            }
            if (count == buffer.Length) return buffer;
            int[] trimmed = new int[count];
            Array.Copy(buffer, trimmed, count);
            return trimmed;
        }

        /// <summary>
        /// HUD line for the best-run pace. While the best run is still in progress the comparison
        /// index clamps to its last split; once the current run passes the old total, the app
        /// promotes the current run to the new best pace (so it becomes DEAD EVEN, then AHEAD).
        /// </summary>
        public static string Describe(int[] pace, int completedBoards, int bankedScore, int bestToBeat, out bool ahead)
        {
            ahead = false;
            bool hasPace = pace != null && pace.Length > 0;
            if (!hasPace)
            {
                if (bestToBeat > 0) return "VS BEST RUN  \u2022  " + bestToBeat.ToString("N0", CultureInfo.InvariantCulture) + " TO BEAT";
                return "BEST RUN PACE  \u2022  SET IT WITH YOUR FIRST CLEAR";
            }
            if (completedBoards <= 0)
                return "VS BEST RUN  \u2022  " + Math.Max(0, bestToBeat).ToString("N0", CultureInfo.InvariantCulture) + " TO BEAT";
            int idx = Math.Min(completedBoards, pace.Length) - 1;
            int delta = bankedScore - pace[idx];
            if (delta > 0)
            {
                ahead = true;
                return "VS BEST RUN  \u2022  +" + delta.ToString("N0", CultureInfo.InvariantCulture) + " AHEAD";
            }
            if (delta < 0) return "VS BEST RUN  \u2022  \u2212" + (-delta).ToString("N0", CultureInfo.InvariantCulture) + " BEHIND";
            return "VS BEST RUN  \u2022  DEAD EVEN";
        }
    }

    /// <summary>
    /// Offline mastery ladder: ten ranks keyed to the lifetime best score. The best never drops
    /// (only RESET PROGRESS clears it), so ranks are permanent milestones and every run has a
    /// visible next target. Pure logic shared by the menu pill, PROFILE and the game-over panel.
    /// </summary>
    public static class ChainRank
    {
        public const int Count = 10;

        public static readonly string[] Names =
        {
            "ROOKIE", "SPARK", "CHAINER", "TACTICIAN", "ORBITER",
            "MASTER", "GRANDMASTER", "ARCHITECT", "COSMIC LEGEND", "CHAIN LEGEND"
        };

        /// <summary>
        /// Minimum best score for each rank (strictly ascending; rank 0 starts at 0). Recalibrated
        /// for the tightened tap-budget curve and the ×5 streak cap (a perfect run reaches ~35,000
        /// around board 20 and ~51,000 at board 30 in simulation).
        /// </summary>
        public static readonly int[] Thresholds = { 0, 400, 1200, 3000, 5000, 8000, 12000, 17000, 25000, 35000 };

        public static int IndexFor(int bestScore)
        {
            int s = Math.Max(0, bestScore);
            int idx = 0;
            for (int i = 1; i < Thresholds.Length; i++)
            {
                if (s >= Thresholds[i]) idx = i;
                else break;
            }
            return idx;
        }

        public static string NameFor(int bestScore)
        {
            return Names[IndexFor(bestScore)];
        }

        public static bool IsTop(int bestScore)
        {
            return IndexFor(bestScore) >= Count - 1;
        }

        /// <summary>Minimum best score for the next rank, or 0 when the top rank is already reached.</summary>
        public static int NextThreshold(int bestScore)
        {
            int idx = IndexFor(bestScore);
            return idx >= Count - 1 ? 0 : Thresholds[idx + 1];
        }

        public static int PointsToNext(int bestScore)
        {
            int idx = IndexFor(bestScore);
            if (idx >= Count - 1) return 0;
            return Math.Max(0, Thresholds[idx + 1] - Math.Max(0, bestScore));
        }

        /// <summary>Progress within the current rank toward the next: 0..1 (1 at the top rank).</summary>
        public static float Progress(int bestScore)
        {
            int s = Math.Max(0, bestScore);
            int idx = IndexFor(s);
            if (idx >= Count - 1) return 1f;
            int lo = Thresholds[idx];
            int hi = Thresholds[idx + 1];
            float p = hi > lo ? (float)(s - lo) / (hi - lo) : 1f;
            if (p < 0f) p = 0f;
            if (p > 1f) p = 1f;
            return p;
        }

        /// <summary>Menu pill title, e.g. "CHAIN RANK  •  SPARK".</summary>
        public static string MenuTitle(int bestScore)
        {
            return "CHAIN RANK  \u2022  " + NameFor(bestScore);
        }

        /// <summary>Menu pill detail, e.g. "1,490 / 3,000  •  NEXT: TACTICIAN".</summary>
        public static string MenuDetail(int bestScore)
        {
            int idx = IndexFor(bestScore);
            if (idx >= Count - 1)
                return "TOP RANK REACHED  \u2022  BEST " + Math.Max(0, bestScore).ToString("N0", CultureInfo.InvariantCulture);
            int s = Math.Max(0, bestScore);
            return s.ToString("N0", CultureInfo.InvariantCulture) + " / " + Thresholds[idx + 1].ToString("N0", CultureInfo.InvariantCulture) +
                   "  \u2022  NEXT: " + Names[idx + 1];
        }

        /// <summary>One-line rank status used on PROFILE and the game-over panel.</summary>
        public static string Line(int bestScore)
        {
            int idx = IndexFor(bestScore);
            if (idx >= Count - 1) return "CHAIN RANK  \u2022  " + Names[idx] + "  \u2022  TOP RANK REACHED";
            return "CHAIN RANK  \u2022  " + Names[idx] + "  \u2022  NEXT: " + Names[idx + 1] + " AT " + Thresholds[idx + 1].ToString("N0", CultureInfo.InvariantCulture);
        }

        /// <summary>Index of the newly reached rank when the best crossed one or more thresholds, else -1.</summary>
        public static int RankUpIndex(int previousBest, int newBest)
        {
            int before = IndexFor(previousBest);
            int after = IndexFor(newBest);
            return after > before ? after : -1;
        }

        public static string RankUpTitle(int rankIndex)
        {
            int idx = Math.Max(0, Math.Min(Count - 1, rankIndex));
            return "RANK UP  \u2022  " + Names[idx];
        }

        public static string RankUpDetail(int rankIndex)
        {
            int idx = Math.Max(0, Math.Min(Count - 1, rankIndex));
            if (idx >= Count - 1) return "Top rank reached \u2014 you are a Chain Legend";
            return "Next: " + Names[idx + 1] + " at " + Thresholds[idx + 1].ToString("N0", CultureInfo.InvariantCulture);
        }
    }

    public sealed class AchievementDef
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Desc;

        public AchievementDef(string id, string title, string desc)
        {
            Id = id;
            Title = title;
            Desc = desc;
        }
    }

    /// <summary>
    /// 18 lifetime achievements stored as bits of one ulong. Evaluation is pure: the app keeps the
    /// persisted stat counters, calls Evaluate after every meaningful event and toasts new bits.
    /// </summary>
    public static class BoomAchievements
    {
        public const int Count = 18;

        /// <summary>Lifetime counters (persisted by the app; zeros = fresh profile).</summary>
        public sealed class Stats
        {
            public int BestScore;
            public int BestLevel;
            public int Games;
            public int BoardsCleared;
            public int BestChain;
            public int BestStreak;
            public int CleanBoards;         // cleared without a hint and without a rescue on that board
            public int BestLevelNoRescue;   // highest level reached in a run that used no rescue
            public int DailyFinished;       // finished Daily Challenge attempts
            public int DailyBestStreak;     // lifetime best consecutive-day Daily streak
        }

        public static readonly AchievementDef[] All =
        {
            new AchievementDef("first_clear", "FIRST CLEAR", "Clear your first board"),
            new AchievementDef("chain_5", "CHAIN \u00D75", "Burst 5 gems with one tap"),
            new AchievementDef("chain_10", "CHAIN \u00D710", "Burst 10 gems with one tap"),
            new AchievementDef("chain_15", "CHAIN \u00D715", "Burst 15 gems with one tap"),
            new AchievementDef("chain_20", "MEGA CHAIN \u00D720", "Burst 20 gems with one tap"),
            new AchievementDef("level_5", "LEVEL 5", "Reach level 5"),
            new AchievementDef("level_10", "LEVEL 10", "Reach level 10"),
            new AchievementDef("level_15", "LEVEL 15", "Reach level 15"),
            new AchievementDef("level_20", "LEVEL 20", "Reach level 20"),
            new AchievementDef("score_10k", "SCORE 10K", "Score 10,000 in one run"),
            new AchievementDef("score_50k", "SCORE 50K", "Score 50,000 in one run"),
            new AchievementDef("streak_3", "STREAK \u00D73", "Clear 3 boards in a row"),
            new AchievementDef("streak_5", "STREAK \u00D75", "Clear 5 boards in a row"),
            new AchievementDef("clean_5", "CLEAN SWEEP", "Clear 5 boards with no hint and no rescue"),
            new AchievementDef("untouched_5", "UNTOUCHED", "Reach level 5 in a run with no rescue"),
            new AchievementDef("daily_1", "DAILY PLAYER", "Finish a Daily Challenge"),
            new AchievementDef("daily_streak_3", "DAILY STREAK 3", "Play the Daily Challenge 3 days in a row"),
            new AchievementDef("daily_streak_7", "DAILY STREAK 7", "Play the Daily Challenge 7 days in a row")
        };

        /// <summary>Returns the unlocked mask extended with every achievement whose condition is met.</summary>
        public static ulong Evaluate(Stats s, ulong unlocked)
        {
            if (s == null) return unlocked;
            ulong result = unlocked;
            if (s.BoardsCleared >= 1) result |= 1UL << 0;
            if (s.BestChain >= 5) result |= 1UL << 1;
            if (s.BestChain >= 10) result |= 1UL << 2;
            if (s.BestChain >= 15) result |= 1UL << 3;
            if (s.BestChain >= 20) result |= 1UL << 4;
            if (s.BestLevel >= 5) result |= 1UL << 5;
            if (s.BestLevel >= 10) result |= 1UL << 6;
            if (s.BestLevel >= 15) result |= 1UL << 7;
            if (s.BestLevel >= 20) result |= 1UL << 8;
            if (s.BestScore >= 10000) result |= 1UL << 9;
            if (s.BestScore >= 50000) result |= 1UL << 10;
            if (s.BestStreak >= 3) result |= 1UL << 11;
            if (s.BestStreak >= 5) result |= 1UL << 12;
            if (s.CleanBoards >= 5) result |= 1UL << 13;
            if (s.BestLevelNoRescue >= 5) result |= 1UL << 14;
            if (s.DailyFinished >= 1) result |= 1UL << 15;
            if (s.DailyBestStreak >= 3) result |= 1UL << 16;
            if (s.DailyBestStreak >= 7) result |= 1UL << 17;
            return result;
        }

        public static int CountUnlocked(ulong mask)
        {
            int n = 0;
            for (int i = 0; i < Count; i++) if ((mask & (1UL << i)) != 0) n++;
            return n;
        }

        public static bool IsUnlocked(ulong mask, int index)
        {
            return index >= 0 && index < Count && (mask & (1UL << index)) != 0;
        }
    }
}
