using System;
using System.Globalization;
using System.Text;

namespace BoomChain.Logic
{
    /// <summary>
    /// Snapshot of an in-progress run (endless / Daily / Weekly) that survives an app kill, so the
    /// next launch can offer CONTINUE. Only the inputs that cannot be recomputed are stored:
    /// pending board points are rebuilt by replaying BoardTaps on a fresh session.
    /// </summary>
    public struct SavedRunState
    {
        public char Mode; // 'E' endless, 'D' daily, 'W' weekly
        public ulong Seed;
        public int Round, DateKey, WeekKey, Score, Streak, RescuesUsed;
        public bool BonusRescueUsed, RescueUsedOnBoard;
        public int BoardsCleared, BestChain, RunTaps, RunStartBest, DailyStartBest, WeeklyStartBest, HintsLeft;
        public bool BoardHintUsed;
        public int[] BoardTaps, RunPace;
        public int ExtraTaps; // rescue taps granted on the current board (re-granted before replaying taps)
    }

    /// <summary>
    /// Text codec for the CONTINUE snapshot: a pipe-separated v1 blob small enough for PlayerPrefs.
    /// 21 fields are the original 0.12 layout; the optional 22nd field carries ExtraTaps, so older
    /// blobs still decode (with 0 extra taps).
    /// </summary>
    public static class SavedRunCodec
    {
        public const string VersionTag = "v1";
        public const int LegacyFieldCount = 21;
        public const int FieldCount = 22;
        public const int MaxStandardRescues = 2;
        public const int MaxHints = 3;
        public const int MaxExtraTaps = 99;

        public static string Encode(SavedRunState st)
        {
            StringBuilder sb = new StringBuilder(128);
            sb.Append(VersionTag).Append('|').Append(st.Mode)
              .Append('|').Append(st.Seed.ToString(CultureInfo.InvariantCulture))
              .Append('|').Append(st.Round)
              .Append('|').Append(st.DateKey)
              .Append('|').Append(st.WeekKey)
              .Append('|').Append(st.Score)
              .Append('|').Append(st.Streak)
              .Append('|').Append(st.RescuesUsed)
              .Append('|').Append(st.BonusRescueUsed ? 1 : 0)
              .Append('|').Append(st.RescueUsedOnBoard ? 1 : 0)
              .Append('|').Append(st.BoardsCleared)
              .Append('|').Append(st.BestChain)
              .Append('|').Append(st.RunTaps)
              .Append('|').Append(st.RunStartBest)
              .Append('|').Append(st.DailyStartBest)
              .Append('|').Append(st.WeeklyStartBest)
              .Append('|').Append(st.HintsLeft)
              .Append('|').Append(st.BoardHintUsed ? 1 : 0)
              .Append('|');
            AppendCsv(sb, st.BoardTaps);
            sb.Append('|');
            AppendCsv(sb, st.RunPace);
            // ExtraTaps is appended last so 0.12.0 blobs (21 fields) still decode.
            sb.Append('|').Append(Math.Max(0, st.ExtraTaps));
            return sb.ToString();
        }

        public static bool TryDecode(string blob, out SavedRunState st)
        {
            st = default(SavedRunState);
            if (string.IsNullOrEmpty(blob)) return false;
            string[] p = blob.Split('|');
            if (p.Length < LegacyFieldCount || p[0] != VersionTag || p[1].Length != 1) return false;
            char mode = p[1][0];
            if (mode != 'E' && mode != 'D' && mode != 'W') return false;

            ulong seed;
            if (!ulong.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out seed)) return false;
            int round, dateKey, weekKey, score, streak, rescues, bonus, rescBoard, boards, bestChain, runTaps, startBest, dsb, wsb, hints, hintBoard;
            if (!TryParseInt(p[3], out round) || round < 1) return false;
            if (!TryParseInt(p[4], out dateKey) || !TryParseInt(p[5], out weekKey)) return false;
            if (!TryParseInt(p[6], out score) || !TryParseInt(p[7], out streak) || !TryParseInt(p[8], out rescues)) return false;
            if (!TryParseInt(p[9], out bonus) || !TryParseInt(p[10], out rescBoard)) return false;
            if (!TryParseInt(p[11], out boards) || !TryParseInt(p[12], out bestChain) || !TryParseInt(p[13], out runTaps)) return false;
            if (!TryParseInt(p[14], out startBest) || !TryParseInt(p[15], out dsb) || !TryParseInt(p[16], out wsb)) return false;
            if (!TryParseInt(p[17], out hints) || !TryParseInt(p[18], out hintBoard)) return false;

            st.Mode = mode;
            st.Seed = seed;
            st.Round = round;
            st.DateKey = dateKey;
            st.WeekKey = weekKey;
            st.Score = Math.Max(0, score);
            st.Streak = Math.Max(0, streak);
            st.RescuesUsed = Clamp(rescues, 0, MaxStandardRescues);
            st.BonusRescueUsed = bonus != 0;
            st.RescueUsedOnBoard = rescBoard != 0;
            st.BoardsCleared = Math.Max(0, boards);
            st.BestChain = Math.Max(0, bestChain);
            st.RunTaps = Math.Max(0, runTaps);
            st.RunStartBest = Math.Max(0, startBest);
            st.DailyStartBest = Math.Max(0, dsb);
            st.WeeklyStartBest = Math.Max(0, wsb);
            st.HintsLeft = Clamp(hints, 0, MaxHints);
            st.BoardHintUsed = hintBoard != 0;
            st.BoardTaps = ParseCsvInts(p[19]);
            st.RunPace = ParseCsvInts(p[20]);
            st.ExtraTaps = 0;
            if (p.Length > 21)
            {
                int extra;
                if (TryParseInt(p[21], out extra)) st.ExtraTaps = Clamp(extra, 0, MaxExtraTaps);
            }
            return true;
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        private static bool TryParseInt(string s, out int value)
        {
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static void AppendCsv(StringBuilder sb, int[] values)
        {
            if (values == null) return;
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(values[i].ToString(CultureInfo.InvariantCulture));
            }
        }

        private static int[] ParseCsvInts(string s)
        {
            if (string.IsNullOrEmpty(s)) return new int[0];
            string[] parts = s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            int[] buffer = new int[parts.Length];
            int count = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                int v;
                if (TryParseInt(parts[i], out v)) buffer[count++] = Math.Max(0, v);
            }
            if (count == buffer.Length) return buffer;
            int[] result = new int[count];
            Array.Copy(buffer, result, count);
            return result;
        }
    }
}
