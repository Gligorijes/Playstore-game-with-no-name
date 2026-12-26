using BoomChain.Logic;
using UnityEngine;

namespace BoomChain.View
{
    /// <summary>One unlockable colour theme: four gem colours (4/3/2/1 hits left), accent, bomb gold and backdrop gradient.</summary>
    public sealed class BoomTheme
    {
        public string Name;
        public int RequiredDailyStreak; // 0 = no streak requirement
        public int RequiredAchievements; // 0 = no achievement requirement
        public string UnlockText;
        public Color Tile4, Tile3, Tile2, Tile1, Gold, BombGold, BgBottom, BgTop;
    }

    /// <summary>
    /// Cosmetic themes unlocked by Daily streaks and achievements. Unlocks are permanent (based on
    /// lifetime bests). Applying a theme rewrites the palette; the app then rebuilds its UI from
    /// the menu so every cached colour picks up the look.
    /// </summary>
    public static class BoomThemes
    {
        public const int Count = BoomThemeRules.Count;
        public const int DefaultTheme = BoomThemeRules.DefaultTheme;
        public const int NeonTheme = BoomThemeRules.NeonTheme;
        public const int NeonAchievementsNeeded = BoomThemeRules.NeonAchievementsNeeded;

        private static Color C(float r, float g, float b)
        {
            return new Color(r, g, b, 1f);
        }

        public static readonly BoomTheme[] All =
        {
            new BoomTheme
            {
                Name = BoomThemeRules.Names[0], RequiredDailyStreak = BoomThemeRules.RequiredDailyStreak(0),
                RequiredAchievements = BoomThemeRules.RequiredAchievements(0), UnlockText = BoomThemeRules.UnlockTexts[0],
                Tile4 = C(0.18f, 0.90f, 1.00f), Tile3 = C(0.47f, 0.42f, 1.00f), Tile2 = C(1.00f, 0.78f, 0.24f), Tile1 = C(1.00f, 0.24f, 0.58f),
                Gold = C(1.00f, 0.86f, 0.45f), BombGold = C(1.00f, 0.85f, 0.32f),
                BgBottom = C(0.035f, 0.022f, 0.100f), BgTop = C(0.150f, 0.075f, 0.330f)
            },
            new BoomTheme
            {
                Name = BoomThemeRules.Names[1], RequiredDailyStreak = BoomThemeRules.RequiredDailyStreak(1),
                RequiredAchievements = BoomThemeRules.RequiredAchievements(1), UnlockText = BoomThemeRules.UnlockTexts[1],
                Tile4 = C(0.44f, 0.56f, 1.00f), Tile3 = C(0.98f, 0.36f, 0.70f), Tile2 = C(1.00f, 0.68f, 0.26f), Tile1 = C(1.00f, 0.26f, 0.40f),
                Gold = C(1.00f, 0.88f, 0.58f), BombGold = C(1.00f, 0.92f, 0.52f),
                BgBottom = C(0.090f, 0.025f, 0.105f), BgTop = C(0.260f, 0.075f, 0.200f)
            },
            new BoomTheme
            {
                Name = BoomThemeRules.Names[2], RequiredDailyStreak = BoomThemeRules.RequiredDailyStreak(2),
                RequiredAchievements = BoomThemeRules.RequiredAchievements(2), UnlockText = BoomThemeRules.UnlockTexts[2],
                Tile4 = C(0.20f, 0.94f, 0.80f), Tile3 = C(0.24f, 0.62f, 1.00f), Tile2 = C(1.00f, 0.82f, 0.34f), Tile1 = C(1.00f, 0.36f, 0.54f),
                Gold = C(0.76f, 0.95f, 1.00f), BombGold = C(0.72f, 0.94f, 1.00f),
                BgBottom = C(0.010f, 0.060f, 0.125f), BgTop = C(0.030f, 0.190f, 0.300f)
            },
            new BoomTheme
            {
                Name = BoomThemeRules.Names[3], RequiredDailyStreak = BoomThemeRules.RequiredDailyStreak(3),
                RequiredAchievements = BoomThemeRules.RequiredAchievements(3), UnlockText = BoomThemeRules.UnlockTexts[3],
                Tile4 = C(0.20f, 0.98f, 0.84f), Tile3 = C(0.66f, 0.42f, 1.00f), Tile2 = C(1.00f, 0.30f, 0.86f), Tile1 = C(1.00f, 0.88f, 0.24f),
                Gold = C(0.40f, 1.00f, 0.88f), BombGold = C(1.00f, 0.92f, 0.30f),
                BgBottom = C(0.035f, 0.010f, 0.110f), BgTop = C(0.145f, 0.035f, 0.285f)
            },
            new BoomTheme
            {
                Name = BoomThemeRules.Names[4], RequiredDailyStreak = BoomThemeRules.RequiredDailyStreak(4),
                RequiredAchievements = BoomThemeRules.RequiredAchievements(4), UnlockText = BoomThemeRules.UnlockTexts[4],
                Tile4 = C(0.38f, 0.88f, 0.58f), Tile3 = C(0.16f, 0.72f, 0.64f), Tile2 = C(0.98f, 0.80f, 0.32f), Tile1 = C(1.00f, 0.44f, 0.34f),
                Gold = C(0.98f, 0.88f, 0.50f), BombGold = C(0.98f, 0.86f, 0.40f),
                BgBottom = C(0.012f, 0.062f, 0.045f), BgTop = C(0.045f, 0.165f, 0.105f)
            },
            new BoomTheme
            {
                Name = BoomThemeRules.Names[5], RequiredDailyStreak = BoomThemeRules.RequiredDailyStreak(5),
                RequiredAchievements = BoomThemeRules.RequiredAchievements(5), UnlockText = BoomThemeRules.UnlockTexts[5],
                Tile4 = C(0.70f, 0.58f, 1.00f), Tile3 = C(0.50f, 0.38f, 0.96f), Tile2 = C(1.00f, 0.78f, 0.36f), Tile1 = C(1.00f, 0.32f, 0.66f),
                Gold = C(1.00f, 0.88f, 0.46f), BombGold = C(1.00f, 0.92f, 0.56f),
                BgBottom = C(0.050f, 0.025f, 0.115f), BgTop = C(0.155f, 0.075f, 0.285f)
            }
        };

        public static bool IsUnlocked(int index, int lifetimeDailyBestStreak, int achievementsUnlocked)
        {
            return BoomThemeRules.IsUnlocked(index, lifetimeDailyBestStreak, achievementsUnlocked);
        }

        /// <summary>Bit i set = theme i is unlocked by the lifetime bests.</summary>
        public static ulong UnlockedMask(int lifetimeDailyBestStreak, int achievementsUnlocked)
        {
            return BoomThemeRules.UnlockedMask(lifetimeDailyBestStreak, achievementsUnlocked);
        }

        public static bool IsUnlocked(int index, ulong unlockedMask)
        {
            return BoomThemeRules.IsUnlocked(index, unlockedMask);
        }

        public static void Apply(int index)
        {
            if (index < 0 || index >= Count) index = DefaultTheme;
            BoomTheme t = All[index];
            BoomPalette.Tile4Cool = t.Tile4;
            BoomPalette.Tile3Cool = t.Tile3;
            BoomPalette.Tile2Warm = t.Tile2;
            BoomPalette.Tile1Hot = t.Tile1;
            BoomPalette.Gold = t.Gold;
            BoomPalette.BombGold = t.BombGold;
            BoomPalette.BgBottom = t.BgBottom;
            BoomPalette.BgTop = t.BgTop;
            ProcSprites.InvalidateBackground();
        }
    }
}
