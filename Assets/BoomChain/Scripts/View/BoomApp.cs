using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using BoomChain.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomChain.View
{
    /// <summary>
    /// Entry point of the alpha. The whole game lives in code: an empty scene is enough.
    ///
    /// Flow: MAIN MENU (play, daily challenge, how to play, settings, profile) -> the first PLAY
    /// of a fresh profile starts the GUIDED TUTORIAL run: a hand-made 19-cell board where an arrow
    /// points at a 2-gem; tap it twice and it bursts into a 19-gem chain that clears the whole
    /// board, then the same run continues on a clean hand-made warmup board (round 2) before
    /// random silhouettes (19 -> ~44 cells) take over. The DAILY CHALLENGE uses a date-derived
    /// seed, gives 3 tries per day, has no rescues and feeds a consecutive-day streak.
    /// In a run: PAUSE (resume / new run / main menu / sound) or OUT OF TAPS (simulated rewarded
    /// ad for +taps, or end the run; Daily ends straight away) -> GAME OVER (play again / share /
    /// replay best chain / main menu, confetti and achievement toasts on a new best).
    ///
    /// Saved profile (PlayerPrefs, skipped in batch mode): best score/level, runs, sound,
    /// vibration, theme, achievements, daily streak and per-day daily state, recent run scores,
    /// one-time tip flags and whether the tutorial was finished. Every important step is also
    /// appended to a local JSONL playtest log (BoomTelemetry) - nothing leaves the device unless
    /// the player taps SHARE.
    ///
    /// Player command line switches:
    ///   -seed N    deterministic run seed and skip the menu (identical sequence of boards)
    ///   -round N   first run starts at round N and skips the menu (handy for testing a tier)
    ///   -reset     forget the saved profile (scores, progress, daily state, settings)
    /// </summary>
    public static class BoomBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (Object.FindFirstObjectByType<BoomApp>() != null) return;

            GameObject go = new GameObject("BoomApp");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<BoomApp>();
        }
    }

    public enum AppScreen { Menu, Game }

    public sealed class BoomApp : MonoBehaviour
    {
        public const int MaxStandardRescues = SavedRunCodec.MaxStandardRescues; // per run, each costs one rewarded ad
        public const int MaxRescuesPerRun = 3;   // 2 standard + 1 bonus rescue
        public const float MaxZoom = 2.4f;
        public const int MaxFreeHints = SavedRunCodec.MaxHints; // free hints per run; more via simulated rewarded ad (not in Daily/Weekly)
        public const string Version = "0.12.1-alpha";

        private enum StartRequest { None, Endless, Daily, Weekly }
        private const float DragThresholdPx = 14f;
        private const string RulesLine1 = "Tap a gem to hit it. At 0 it bursts and hits every neighbour by 1.";
        private const string RulesLine2 = "Clear each board before its taps run out  \u2022  clean clears build your streak";

        private const string PrefBest = "Chainoku.Best";
        private const string PrefBestLevel = "Chainoku.BestLevel";
        private const string PrefGames = "Chainoku.Games";
        private const string PrefSound = "Chainoku.Sound";
        private const string PrefTutorialDone = "Chainoku.TutorialDone";
        private const string PrefVibration = "Chainoku.Vibration";
        private const string PrefTheme = "Chainoku.Theme";
        private const string PrefAchievements = "Chainoku.Achievements";
        private const string PrefBoards = "Chainoku.Boards";
        private const string PrefBestChain = "Chainoku.BestChain";
        private const string PrefBestStreak = "Chainoku.BestStreak";
        private const string PrefCleanBoards = "Chainoku.CleanBoards";
        private const string PrefBestLevelNoRescue = "Chainoku.BestLevelNoRescue";
        private const string PrefDailyFinished = "Chainoku.DailyFinished";
        private const string PrefDailyBestStreak = "Chainoku.DailyBestStreak";
        private const string PrefDailyBestAllTime = "Chainoku.DailyBestAllTime";
        private const string PrefDailyDate = "Chainoku.Daily.Date";
        private const string PrefDailyUsed = "Chainoku.Daily.Used";
        private const string PrefDailyBest = "Chainoku.Daily.Best";
        private const string PrefDailyStreak = "Chainoku.Daily.Streak";
        private const string PrefDailyLastCounted = "Chainoku.Daily.LastCounted";
        private const string PrefRecent = "Chainoku.RecentRuns";
        private const string PrefReduceFx = "Chainoku.ReduceFx";
        private const string PrefPuzzleStars = "Chainoku.Puzzle.Stars";
        private const string PrefWeeklyKey = "Chainoku.Weekly.Key";
        private const string PrefWeeklyUsed = "Chainoku.Weekly.Used";
        private const string PrefWeeklyBest = "Chainoku.Weekly.Best";
        private const string PrefBestPace = "Chainoku.BestPace";
        private const string PrefSavedRun = "Chainoku.SavedRun";
        private const string PrefTipBomb = "Chainoku.Tip.Bomb";
        private const string PrefTipStone = "Chainoku.Tip.Stone";
        private const string PrefTipStreak = "Chainoku.Tip.Streak";
        private const string LegacyPrefSeenHelp = "BoomChain.SeenHelp";

        private static readonly string[] AllPrefKeys =
        {
            PrefBest, PrefBestLevel, PrefGames, PrefSound, PrefTutorialDone, PrefVibration, PrefTheme, PrefAchievements,
            PrefBoards, PrefBestChain, PrefBestStreak, PrefCleanBoards, PrefBestLevelNoRescue, PrefDailyFinished,
            PrefDailyBestStreak, PrefDailyBestAllTime, PrefDailyDate, PrefDailyUsed, PrefDailyBest, PrefDailyStreak,
            PrefDailyLastCounted, PrefRecent, PrefTipBomb, PrefTipStone, PrefTipStreak, PrefReduceFx, PrefPuzzleStars,
            PrefWeeklyKey, PrefWeeklyUsed, PrefWeeklyBest, PrefBestPace, PrefSavedRun
        };

        private static bool SaveEnabled { get { return !Application.isBatchMode; } }

        private GameObject _canvasGo;
        private RectTransform _canvasRect;
        private Image _bgGlowA;
        private Image _bgGlowB;
        private Image _bgGlowC;
        private RectTransform _matOrbitDot;
        private Image _matOrbitDotGlow;
        private Image _matOrbitDotCore;
        private readonly List<StarDot> _stars = new List<StarDot>();
        private RectTransform _boardMatRoot;
        private RectTransform _hudRect;
        private RectTransform _menuRect;
        private Rect _lastSafeArea;
        private bool _hasSafeArea;
        private Image _matGlow;
        private float _bgTime;
        private float _matTime;

        private sealed class StarDot
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Pos;
            public Vector2 Home;
            public float Phase;
            public float Twinkle;
            public float Drift;
            public float Alpha;
            public Color Color;
        }
        private RectTransform _boardHolder;
        private BoomBoardView _board;
        private BoomHud _hud;
        private BoomMenu _menu;
        private BoomConfirm _confirm;   // modal confirm drawn above both the menu and the HUD
        private StartRequest _confirmAction = StartRequest.None;
        private ProcAudio _audio;
        private BoomTelemetry _telemetry;
        private bool _devLaunch;

        // profile
        private int _best;         // best score ever (saved)
        private int _bestLevel;    // highest level reached (saved)
        private int _games;        // finished runs (saved)
        private bool _soundOn = true;
        private bool _vibrationOn = true;
        private bool _reduceFx;   // LITE mode: calmer effects, persisted in prefs
        private bool _tutorialDone;
        private int _theme;        // equipped cosmetic theme index
        private ulong _achMask;    // unlocked achievements bitmask (18 bits)
        private int _lifetimeBoards;
        private int _lifetimeBestChain;
        private int _lifetimeBestStreak;
        private int _lifetimeCleanBoards;       // boards cleared with no hint and no rescue on them
        private int _lifetimeBestLevelNoRescue; // highest level reached in a run that used no rescue
        private int _lifetimeDailyFinished;
        private int _lifetimeDailyBestStreak;
        private int _dailyBestAllTime;
        private readonly List<int> _recentScores = new List<int>();

        // daily challenge (per-day fields roll over at local midnight)
        private int _dailyDateKey;       // yyyyMMdd the per-day fields below belong to (saved)
        private int _dailyUsed;          // attempts used today (saved)
        private int _dailyBest;          // best score today (saved)
        private int _dailyStreak;        // consecutive-day streak (saved)
        private int _dailyLastCounted;   // last calendar day that counted toward the streak (saved)
        private int _testTodayKey;       // test seam: 0 = real local date
        private int _lastDailyInfoSecond = -1;

        // weekly gauntlet (per-week fields roll over Monday 00:00 local time)
        private int _weeklyKey;          // Monday date key (yyyyMMdd) of the week below (saved)
        private int _weeklyUsed;         // attempts used this week (saved)
        private int _weeklyBest;         // best score this week (saved)

        // personal best-run pace: cumulative banked score after each cleared board of the best run
        private readonly List<int> _bestPace = new List<int>();
        private readonly List<int> _runPace = new List<int>();

        // puzzle mode (fixed star-rated boards, one board per run, no rescues, best stars saved)
        private bool _puzzleMode;
        private int _puzzleIndex = -1;
        private readonly int[] _puzzleStars = new int[PuzzleMode.Count];
        private bool _puzzleSolvedRef;    // last result shown on the puzzle overlay
        private int _puzzleEarnedStars;
        private int _puzzleBestStars;
        private bool _puzzleNewBestStars;
        private int _puzzleTapsUsed;
        private int _puzzlePar;
        private int _puzzleTwoStar;
        private int _puzzleBudget;
        private bool _puzzleEndLogged;

        // one-time onboarding tips
        private bool _tipBombSeen;
        private bool _tipStoneSeen;
        private bool _tipStreakSeen;
        private bool _tipActive;
        private int _tipCell = -1;
        private Coroutine _tipCo;

        // achievements waiting to be toasted (shown when no tutorial card / tip is in the way)
        private readonly List<int> _pendingAchToasts = new List<int>();

        // run state
        private AppScreen _screen = AppScreen.Menu;
        private ulong _runSeed;
        private int _hintsLeft;        // free hints remaining in this run (Daily/Weekly disable hints)
        private bool _hintAdPending;   // the running simulated ad rewards a hint (not a rescue)
        private string _savedRunBlob = string.Empty; // resumable run (endless / Daily / Weekly)
        private bool _hasSavedRun;
        private string _savedRunSummary = string.Empty;
        private int _round = 1;
        private bool _dailyMode;   // current run is a Daily Challenge attempt
        private int _dailyStartBest;
        private bool _weeklyMode;      // current run is a Weekly Gauntlet attempt
        private bool _weeklyCompleted; // current weekly run cleared all 5 boards
        private int _weeklyStartBest;
        private BoomLevel _level;
        private BoomSession _session;
        private int _score;        // banked score of this run (cleared boards only)
        private int _pending;      // points collected on the current board
        private int _streak;       // consecutive boards cleared without a rescue
        private int _runStartBest;
        private int _rescuesUsed;  // standard rescues used in this run
        private bool _bonusRescueUsed;
        private bool _rescueUsedOnBoard;
        private bool _adPending;

        // best-chain replay snapshot (cells tapped on the board before the best-chain tap)
        private BoomLevel _bestChainLevel;
        private int _bestChainTapCell = -1;
        private int _bestChainRound = 1;
        private readonly List<int> _boardTaps = new List<int>();
        private readonly List<int> _bestChainPriorTaps = new List<int>();
        private bool _replaying;
        private Coroutine _replayCo;

        // remembered game-over panel arguments (re-shown after a replay)
        private bool _gameOverNewBest;
        private bool _gameOverCelebrate;
        private int _gameOverPanelBest;
        private string _gameOverTitle;
        private string _gameOverPrimaryLabel;
        private int _gameOverReplayChain;
        private string _gameOverRankLine;
        private float _gameOverRankProgress;

        // run stats (shown on the game-over panel and in the playtest log)
        private int _runBoardsCleared;
        private int _runBestChain;
        private int _runTaps;
        private int _runRescuesOffered;
        private bool _runWasTutorial;
        private bool _runLogged;
        private string _runEndCause;
        private float _runStartTime;
        private float _boardStartTime;
        private bool _boardHintUsed;

        // guided tutorial (first run of a fresh profile)
        private bool _tutorialPendingBoard;   // the next LoadRound(1) builds the hand-made tutorial board
        private bool _tutorialActive;         // currently on that board, overlay + marker visible
        private int _tutorialStep = -1;       // 0 tap the gem, 1 tap it again, 2 watch the chain
        private int _tutorialTarget = -1;
        private bool _tutorialResolvePending; // tutorial board cleared; finish once the next board loads
        private float _tutorialStartTime;

        private bool _busy;        // cascade / transition running: board taps are locked
        private bool _paused;
        private bool _nextRoundPending;
        private int _hintCell = -1;

        // zoom & pan on the board holder
        private float _zoom = 1f;
        private float _zoomTarget = 1f;
        private Vector2 _pan;
        private Coroutine _zoomCo;

        // pointer press tracking (tap vs drag-to-pan)
        private bool _pressActive;
        private bool _dragging;
        private Vector2 _pressScreen;
        private int _pressCell = -1;
        private Vector2 _panAtPress;

        // two-finger pinch/pan and auto-pause (focus loss)
        private bool _pinching;
        private Vector2 _pinchPrevMid;
        private Vector2 _pinchPrevVec;
        private bool _autoPausePending;

        // ---- read-only state and seams used by the PlayMode tests
        public AppScreen CurrentScreen { get { return _screen; } }
        public bool Pinching { get { return _pinching; } }
        public bool InMenu { get { return _screen == AppScreen.Menu; } }
        public ulong RunSeed { get { return _runSeed; } }
        public int RoundNumber { get { return _round; } }
        public int CommittedScore { get { return _score; } }
        public int PendingScore { get { return _pending; } }
        public int Score { get { return _score + _pending; } }
        public int Streak { get { return _streak; } }
        public int Best { get { return _puzzleMode ? _best : Mathf.Max(_best, _score + _pending); } }
        public int BestLevel { get { return _bestLevel; } }
        public int GamesPlayed { get { return _games; } }
        public bool SoundOn { get { return _soundOn; } }
        public bool AudioMuted { get { return _audio != null && _audio.Muted; } }
        public bool TutorialDone { get { return _tutorialDone; } }
        public bool TutorialActive { get { return _tutorialActive; } }
        public int TutorialStep { get { return _tutorialStep; } }
        public int TutorialTarget { get { return _tutorialTarget; } }
        public BoomTelemetry Telemetry { get { return _telemetry; } }
        public int RescuesUsed { get { return _rescuesUsed; } }
        public bool BonusRescueUsed { get { return _bonusRescueUsed; } }
        public int RescuesLeft
        {
            get
            {
                int standardLeft = Mathf.Max(0, MaxStandardRescues - _rescuesUsed);
                return standardLeft + (_bonusRescueUsed ? 0 : 1);
            }
        }
        public int BoardsCleared { get { return _runBoardsCleared; } }
        public int BestChain { get { return _runBestChain; } }
        public int RunTaps { get { return _runTaps; } }
        public BoomLevel Level { get { return _level; } }
        public BoomSession Session { get { return _session; } }
        public BoomBoardView Board { get { return _board; } }
        public BoomHud Hud { get { return _hud; } }
        public BoomMenu Menu { get { return _menu; } }
        public BoomConfirm Confirm { get { return _confirm; } }
        public bool ConfirmVisible { get { return _confirm != null && _confirm.Visible; } }
        public bool IsBusy { get { return _busy; } }
        public bool Paused { get { return _paused; } }
        public bool OverlayVisible { get { return _hud != null && _hud.OverlayActive; } }
        public BoomHud.OverlayKind OverlayKind { get { return _hud != null ? _hud.Overlay : BoomHud.OverlayKind.None; } }
        public bool AdPlaying { get { return _hud != null && _hud.AdActive; } }
        public float Zoom { get { return _zoom; } }
        public Vector2 Pan { get { return _pan; } }

        // alpha 0.7 seams: daily, meta progression, share, replay, music; alpha 0.10: ranks + puzzles
        public bool DailyMode { get { return _dailyMode; } }
        public bool PuzzleModeOn { get { return _puzzleMode; } }
        public int HintsLeft { get { return _hintsLeft; } }
        public bool HintsAllowed { get { return !_dailyMode && !_weeklyMode; } }
        public bool SavedRunAvailable { get { return _hasSavedRun; } }
        public string SavedRunSummary { get { return _savedRunSummary; } }
        public int PuzzleIndex { get { return _puzzleIndex; } }
        public int PuzzleTotalStars { get { return PuzzleMode.TotalStars(_puzzleStars); } }
        public int PuzzleStarsFor(int index) { return index >= 0 && index < PuzzleMode.Count ? _puzzleStars[index] : 0; }
        public bool PuzzleSolvedResult { get { return _puzzleSolvedRef; } }
        public int RankIndex { get { return ChainRank.IndexFor(_best); } }
        public int DailyAttemptsLeft { get { return Mathf.Max(0, DailyChallenge.MaxAttempts - _dailyUsed); } }
        public int DailyUsed { get { return _dailyUsed; } }
        public int DailyBest { get { return _dailyBest; } }
        public int DailyStreakAlive { get { return DailyChallenge.AliveStreak(TodayKey, _dailyStreak, _dailyLastCounted); } }
        public int DailyBestStreakLifetime { get { return _lifetimeDailyBestStreak; } }
        public int DailyBestScoreLifetime { get { return _dailyBestAllTime; } }
        public bool WeeklyMode { get { return _weeklyMode; } }
        public bool WeeklyCompleted { get { return _weeklyCompleted; } }
        public int WeeklyAttemptsLeft { get { return Mathf.Max(0, WeeklyChallenge.MaxAttempts - _weeklyUsed); } }
        public int WeeklyUsed { get { return _weeklyUsed; } }
        public int WeeklyBest { get { return _weeklyBest; } }
        public int WeeklyWeekKey { get { return _weeklyKey; } }
        public int[] BestPace { get { return _bestPace.ToArray(); } }
        public int[] CurrentRunPace { get { return _runPace.ToArray(); } }
        public bool FirstRunTutorialFlow { get { return _runWasTutorial; } }
        public bool VibrationOn { get { return _vibrationOn; } }
        public bool ReduceEffectsOn { get { return _reduceFx; } }
        public int ThemeId { get { return _theme; } }
        public ulong Achievements { get { return _achMask; } }
        public int AchievementsCount { get { return BoomAchievements.CountUnlocked(_achMask); } }
        public ulong UnlockedThemes { get { return BoomThemes.UnlockedMask(_lifetimeDailyBestStreak, AchievementsCount); } }
        public int LifetimeBoards { get { return _lifetimeBoards; } }
        public int LifetimeBestChain { get { return _lifetimeBestChain; } }
        public int LifetimeBestStreak { get { return _lifetimeBestStreak; } }
        public string LastShareText { get; private set; }
        public bool Replaying { get { return _replaying; } }
        public bool MusicActive { get { return _audio != null && _audio.MusicActive; } }
        public GameOverSnapshot LastGameOver { get; private set; }

        public struct GameOverSnapshot
        {
            public int Score, Level, BoardsCleared, BestChain, ReplayChain;
        }

        private System.DateTime TodayDate { get { return _testTodayKey != 0 ? DailyChallenge.FromKey(_testTodayKey) : System.DateTime.Now; } }
        private int TodayKey { get { return DailyChallenge.DateKey(TodayDate); } }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            EnsureAudioListener();

            int roundOverride;
            ulong seedOverride;
            bool hasSeed, reset;
            ParseArgs(out roundOverride, out seedOverride, out hasSeed, out reset);
            _devLaunch = hasSeed || roundOverride > 0;

            if (reset) ClearSavedProfile();
            LoadProfile();
            BoomThemes.Apply(_theme); // palette must be ready before any UI is built

            BuildCanvas();
            _audio = new ProcAudio(gameObject);
            _telemetry = new BoomTelemetry(Application.persistentDataPath, SaveEnabled);

            _audio.SetMuted(!_soundOn);
            RefreshMenuData();
            _hud.SetBest(_best);
            _hud.SetSoundLabel(_soundOn);
            _runStartBest = _best;
            _telemetry.Event("app_open", BoomTelemetry.Kv("version", Version, "best", _best, "best_level", _bestLevel, "runs", _games,
                "tutorial_done", _tutorialDone, "sound", _soundOn, "vibration", _vibrationOn, "lite", _reduceFx,
                "theme", BoomThemes.All[Mathf.Clamp(_theme, 0, BoomThemes.Count - 1)].Name,
                "achievements", AchievementsCount, "daily_streak", DailyStreakAlive, "rank", ChainRank.NameFor(_best),
                "puzzle_stars", PuzzleTotalStars, "weekly_best", _weeklyBest, "weekly_used", _weeklyUsed,
                "pace_splits", _bestPace.Count, "dev", _devLaunch));

            if (_devLaunch)
            {
                // Dev launch: -seed / -round jump straight into a normal run and skip the menu/tutorial.
                ulong seed = hasSeed ? seedOverride : MakeRandomSeed();
                NewRun(seed, roundOverride > 0 ? roundOverride : 1, false, false);
            }
            else if (!_tutorialDone)
            {
                // First launch of a fresh profile: straight into the guided tutorial (no menu detour).
                _telemetry.Event("first_launch");
                StartRunFromUi();
            }
            else
            {
                // Regular launch: show the menu WITHOUT discarding a saved run (CONTINUE is offered).
                ShowMenuInternal(false, false);
            }
        }

        private void EnsureAudioListener()
        {
            if (FindFirstObjectByType<AudioListener>() == null)
            {
                GameObject go = new GameObject("BoomAudioListener");
                go.transform.SetParent(transform, false);
                go.AddComponent<AudioListener>();
            }
        }

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("BoomCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            _canvasGo = canvasGo;

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            // Match width: the 1080-wide reference always fits, taller phones simply get more
            // room at the top and bottom.
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Reference canvas is 1080x1920 (9:16). In portrait, wider devices (tablets) match height
            // (extra width, never shorter than 1920) so top/bottom anchored HUD/menu cards are never
            // clipped; taller phones match width (extra height, never narrower than 1080). Landscape
            // (desktop test runner) keeps the old width match.
            float screenAspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 1080f / 1920f;
            bool portrait = Screen.height >= Screen.width;
            scaler.matchWidthOrHeight = portrait && screenAspect >= 1080f / 1920f ? 1f : 0f;
            scaler.referencePixelsPerUnit = 100f;

            _canvasRect = (RectTransform)canvasGo.transform;

            Image bg = UiKit.NewImage(_canvasRect, "Background", ProcSprites.Background, Color.white);
            bg.rectTransform.AnchorStretch();

            // ---- starfield: dozens of tiny twinkling stars plus a few four-point sparkles
            _stars.Clear();
            RectTransform starLayer = UiKit.Rect("Starfield", _canvasRect).AnchorStretch();
            System.Random starRng = new System.Random(8128);
            Color[] starCols = { Color.white, BoomPalette.NeonCyan, BoomPalette.NeonViolet, BoomPalette.NeonPink, BoomPalette.Tile2Warm };
            int starCount = BoomSettings.ReduceEffects ? 34 : 84;
            for (int i = 0; i < starCount; i++)
            {
                double roll = starRng.NextDouble();
                bool sparkle = roll < 0.16;
                bool bigStar = !sparkle && roll > 0.90;
                Color col = starCols[starRng.Next(starCols.Length)];
                if (starRng.NextDouble() < 0.45) col = Color.white;
                float size = sparkle ? 20f + 18f * (float)starRng.NextDouble()
                    : bigStar ? 28f + 20f * (float)starRng.NextDouble()
                    : 8f + 9f * (float)starRng.NextDouble();
                float x = -540f + 1080f * (float)starRng.NextDouble();
                float y = -960f + 1920f * (float)starRng.NextDouble();
                float alpha = sparkle ? 0.22f + 0.26f * (float)starRng.NextDouble()
                    : bigStar ? 0.36f + 0.26f * (float)starRng.NextDouble()
                    : 0.30f + 0.45f * (float)starRng.NextDouble();
                Image img = UiKit.NewImage(starLayer, sparkle ? "BgSparkle" : "BgStar", sparkle ? ProcSprites.Sparkle : ProcSprites.Glow,
                    BoomPalette.WithAlpha(col, alpha));
                img.rectTransform.PlaceInCenter(new Vector2(x, y), new Vector2(size, size));
                if (sparkle) img.rectTransform.localEulerAngles = new Vector3(0f, 0f, (float)starRng.NextDouble() * 45f);
                _stars.Add(new StarDot
                {
                    Rect = img.rectTransform, Img = img, Pos = new Vector2(x, y), Home = new Vector2(x, y),
                    Phase = (float)starRng.NextDouble() * 6.28f,
                    Twinkle = 0.35f + 1.15f * (float)starRng.NextDouble(),
                    Drift = 1.5f + 5.5f * (float)starRng.NextDouble(),
                    Alpha = alpha, Color = col
                });
            }

            // Three slow colour blooms (cyan, magenta and violet nebula clouds) give the screen depth.
            _bgGlowA = UiKit.NewImage(_canvasRect, "BgGlowA", ProcSprites.Glow,
                BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile4Cool, BoomPalette.Tile3Cool, 0.38f), 0.22f));
            _bgGlowA.rectTransform.PlaceInCenter(new Vector2(-320f, 600f), new Vector2(1750f, 1750f));
            _bgGlowB = UiKit.NewImage(_canvasRect, "BgGlowB", ProcSprites.Glow,
                BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile1Hot, BoomPalette.Tile2Warm, 0.22f), 0.14f));
            _bgGlowB.rectTransform.PlaceInCenter(new Vector2(380f, -540f), new Vector2(1850f, 1850f));
            _bgGlowC = UiKit.NewImage(_canvasRect, "BgGlowC", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile3Cool, 0.16f));
            _bgGlowC.rectTransform.PlaceInCenter(new Vector2(60f, -40f), new Vector2(1450f, 1450f));

            // Faint floating neon hexagon outlines: a subtle "hex galaxy" texture in every screen.
            AddBackdropHex(new Vector2(-470f, 790f), 250f, 18f, BoomPalette.NeonCyan, 0.065f);
            AddBackdropHex(new Vector2(430f, 640f), 170f, 42f, BoomPalette.NeonViolet, 0.085f);
            AddBackdropHex(new Vector2(-420f, 300f), 140f, 8f, BoomPalette.TextMain, 0.040f);
            AddBackdropHex(new Vector2(480f, 120f), 260f, 22f, BoomPalette.NeonPink, 0.055f);
            AddBackdropHex(new Vector2(-490f, -170f), 190f, 30f, BoomPalette.NeonViolet, 0.070f);
            AddBackdropHex(new Vector2(430f, -340f), 300f, 12f, BoomPalette.Gold, 0.042f);
            AddBackdropHex(new Vector2(-430f, -650f), 230f, 40f, BoomPalette.Tile4Cool, 0.060f);
            AddBackdropHex(new Vector2(390f, -800f), 180f, 15f, BoomPalette.TextMain, 0.045f);
            AddBackdropHex(new Vector2(60f, 860f), 120f, 25f, BoomPalette.Gold, 0.045f);
            AddBackdropHex(new Vector2(-70f, -890f), 150f, 35f, BoomPalette.NeonPink, 0.045f);
            AddBackdropHex(new Vector2(510f, 890f), 110f, 50f, BoomPalette.NeonCyan, 0.065f);
            AddBackdropHex(new Vector2(-520f, -900f), 130f, 5f, BoomPalette.Tile2Warm, 0.050f);

            // Soft vignette darkens the screen edges (drawn above the decor, below board/HUD/menu).
            Image vignette = UiKit.NewImage(_canvasRect, "Vignette", ProcSprites.Vignette, new Color(0.006f, 0.004f, 0.030f, 0.88f));
            vignette.rectTransform.AnchorStretch();

            // Play mat behind the board: only visible during a run, it anchors the gems on a
            // glassy deep-space plate with neon orbit lines and a breathing aurora glow.
            _boardMatRoot = UiKit.Rect("BoardMatRoot", _canvasRect).AnchorStretch();

            // Tilted orbital paths framing the mat (they peek out around the glass plate).
            Image matOrbitA = UiKit.NewImage(_boardMatRoot, "MatOrbitA", ProcSprites.RingOutline,
                BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile4Cool, BoomPalette.TextMain, 0.25f), 0.20f));
            matOrbitA.rectTransform.PlaceInCenter(new Vector2(0f, 14f), new Vector2(1320f, 560f));
            matOrbitA.rectTransform.localEulerAngles = new Vector3(0f, 0f, -20f);
            Image matOrbitB = UiKit.NewImage(_boardMatRoot, "MatOrbitB", ProcSprites.RingOutline,
                BoomPalette.WithAlpha(BoomPalette.Tile1Hot, 0.11f));
            matOrbitB.rectTransform.PlaceInCenter(new Vector2(0f, 14f), new Vector2(1280f, 520f));
            matOrbitB.rectTransform.localEulerAngles = new Vector3(0f, 0f, 24f);

            // A tiny glowing planet that slowly circles the mat along orbit A.
            _matOrbitDot = UiKit.Rect("MatOrbitDot", _boardMatRoot);
            _matOrbitDot.PlaceInCenter(new Vector2(600f, 100f), new Vector2(10f, 10f));
            _matOrbitDotGlow = UiKit.NewImage(_matOrbitDot, "MatOrbitDotGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile4Cool, 0.70f));
            _matOrbitDotGlow.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(64f, 64f));
            Image dotCore = UiKit.NewImage(_matOrbitDot, "MatOrbitDotCore", ProcSprites.Disc, BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile4Cool, Color.white, 0.55f), 0.95f));
            dotCore.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(18f, 18f));
            _matOrbitDotCore = dotCore;
            _matOrbitDot.SetAsFirstSibling(); // keep the line behind the dot (dot was added last of the orbit layer)

            _matGlow = UiKit.NewImage(_boardMatRoot, "MatGlow", ProcSprites.Glow,
                BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile3Cool, BoomPalette.Tile4Cool, 0.35f), 0.26f));
            _matGlow.rectTransform.PlaceInCenter(new Vector2(0f, 14f), new Vector2(1560f, 1560f));
            Image matShadow = UiKit.NewImage(_boardMatRoot, "MatShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.66f), true);
            matShadow.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(1110f, 1150f));
            Image mat = UiKit.NewImage(_boardMatRoot, "BoardMat", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(29, 22, 86, 214), true);
            mat.rectTransform.PlaceInCenter(new Vector2(0f, 14f), new Vector2(1000f, 1040f));
            // Nebula blooms laid over the glass plate (still behind the gems) so the board glows from within.
            Image matNebA = UiKit.NewImage(_boardMatRoot, "MatNebulaA", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile4Cool, 0.17f));
            matNebA.rectTransform.PlaceInCenter(new Vector2(-280f, 320f), new Vector2(640f, 640f));
            Image matNebB = UiKit.NewImage(_boardMatRoot, "MatNebulaB", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile1Hot, 0.13f));
            matNebB.rectTransform.PlaceInCenter(new Vector2(300f, -320f), new Vector2(700f, 700f));
            Image matGloss = UiKit.NewImage(_boardMatRoot, "BoardMatGloss", ProcSprites.RoundedRect, new Color(1f, 1f, 1f, 0.070f), true);
            matGloss.rectTransform.PlaceInCenter(new Vector2(0f, 14f + 520f - 150f), new Vector2(976f, 250f));
            Image matRim = UiKit.NewImage(_boardMatRoot, "BoardMatRim", ProcSprites.RoundedRectOutline,
                BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile4Cool, BoomPalette.TextMain, 0.45f), 0.54f), true);
            matRim.rectTransform.PlaceInCenter(new Vector2(0f, 14f), new Vector2(1000f, 1040f));
            Image matRimInner = UiKit.NewImage(_boardMatRoot, "BoardMatRimInner", ProcSprites.RoundedRectOutline,
                BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile3Cool, BoomPalette.TextMain, 0.25f), 0.22f), true);
            matRimInner.rectTransform.PlaceInCenter(new Vector2(0f, 14f), new Vector2(968f, 1008f));
            AddMatSpark(new Vector2(-456f, 472f), 32f, BoomPalette.NeonCyan, 0.82f);
            AddMatSpark(new Vector2(452f, 438f), 24f, BoomPalette.NeonPink, 0.72f);
            AddMatSpark(new Vector2(-444f, -408f), 24f, BoomPalette.Gold, 0.72f);
            AddMatSpark(new Vector2(456f, -448f), 30f, BoomPalette.NeonViolet, 0.78f);

            // Fixed container for the board so it always stays below the HUD in draw order.
            // Zoom is a scale on this holder, pan is its anchoredPosition.
            _boardHolder = UiKit.Rect("BoardHolder", _canvasRect);
            _boardHolder.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 1000f));

            // The game HUD lives in its own child so the whole layer can be hidden in the menu.
            GameObject hudGo = new GameObject("Hud", typeof(RectTransform));
            hudGo.transform.SetParent(canvasGo.transform, false);
            _hudRect = (RectTransform)hudGo.transform;
            _hudRect.AnchorStretch();
            _hud = hudGo.AddComponent<BoomHud>();
            _hud.Build();

            // The menu layer is created last so it draws above the HUD and the board.
            GameObject menuGo = new GameObject("Menu", typeof(RectTransform));
            menuGo.transform.SetParent(canvasGo.transform, false);
            _menuRect = (RectTransform)menuGo.transform;
            _menuRect.AnchorStretch();
            _menu = menuGo.AddComponent<BoomMenu>();
            _menu.Build();
            _menu.SetEffects(_reduceFx);

            // Modal confirm lives on the canvas root, above both the HUD and the menu.
            GameObject confirmGo = new GameObject("Confirm", typeof(RectTransform));
            confirmGo.transform.SetParent(canvasGo.transform, false);
            _confirm = confirmGo.AddComponent<BoomConfirm>();
            _confirm.Build();

            // Keep the interactive layers inside the phone's safe area (notches, rounded corners, gesture bar).
            _hasSafeArea = false;
            UpdateSafeArea();
        }

        /// <summary>
        /// Anchors the HUD and menu layers inside Screen.safeArea so top cards never sit under a
        /// camera cutout and bottom buttons clear the gesture bar on notched / tall phones.
        /// Full-screen desktop and the test runner are unaffected (safe area == full screen).
        /// </summary>
        private void UpdateSafeArea()
        {
            Rect sa = Screen.safeArea;
            if (_hasSafeArea && Mathf.Approximately(sa.x, _lastSafeArea.x) && Mathf.Approximately(sa.y, _lastSafeArea.y) &&
                Mathf.Approximately(sa.width, _lastSafeArea.width) && Mathf.Approximately(sa.height, _lastSafeArea.height)) return;
            _lastSafeArea = sa;
            _hasSafeArea = true;
            float sw = Mathf.Max(1f, Screen.width), sh = Mathf.Max(1f, Screen.height);
            Vector2 min = new Vector2(Mathf.Clamp01(sa.xMin / sw), Mathf.Clamp01(sa.yMin / sh));
            Vector2 max = new Vector2(Mathf.Clamp01(sa.xMax / sw), Mathf.Clamp01(sa.yMax / sh));
            if (max.x - min.x < 0.5f || max.y - min.y < 0.5f) { min = Vector2.zero; max = Vector2.one; }
            ApplySafeAreaTo(_hudRect, min, max);
            ApplySafeAreaTo(_menuRect, min, max);
        }

        private static void ApplySafeAreaTo(RectTransform rt, Vector2 min, Vector2 max)
        {
            if (rt == null) return;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void AddBackdropHex(Vector2 pos, float size, float rotation, Color color, float alpha)
        {
            Image hex = UiKit.NewImage(_canvasRect, "BgHex", ProcSprites.HexOutline, BoomPalette.WithAlpha(color, alpha));
            hex.rectTransform.PlaceInCenter(pos, new Vector2(size, size));
            hex.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotation);
        }

        private void AddMatSpark(Vector2 pos, float size, Color color, float alpha)
        {
            Image sp = UiKit.NewImage(_boardMatRoot, "MatSpark", ProcSprites.Sparkle, BoomPalette.WithAlpha(color, alpha));
            sp.rectTransform.PlaceInCenter(pos, new Vector2(size, size));
        }

        // ------------------------------------------------------------------ screens: menu / run

        /// <summary>Leaves the run (if any), discards the resumable run and shows the main menu. Leaving a puzzle keeps the saved run.</summary>
        public void ShowMainMenu()
        {
            ShowMenuInternal(!_puzzleMode, true);
        }

        /// <summary>Shared menu reset. `clearSaved` = false keeps a resumable run (puzzles, rebuilds, simulated app kills).</summary>
        private void ShowMenuInternal(bool clearSaved, bool logRun)
        {
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            if (logRun) LogRunEndIfNeeded("quit");
            StopAllCoroutines();
            HideTip();
            CancelConfirm();
            _hud.CancelAd();
            _hud.ClearCelebration();
            _hud.ClearToasts();
            _hud.HideOverlay();
            _hud.HideTutorialCard();
            _hud.HideReplayEndCard();
            _pendingAchToasts.Clear();
            _zoomCo = null;
            _adPending = false;
            _hintAdPending = false;
            _nextRoundPending = false;
            _busy = false;
            _paused = false;
            _pressActive = false;
            _dragging = false;
            _pressCell = -1;
            _hintCell = -1;
            _pinching = false;
            _autoPausePending = false;
            _tutorialActive = false;
            _tutorialStep = -1;
            _tutorialTarget = -1;
            _tutorialPendingBoard = false;
            _tutorialResolvePending = false;
            _replaying = false;
            _replayCo = null;
            _bestChainLevel = null;
            _bestChainTapCell = -1;
            _bestChainPriorTaps.Clear();
            _boardTaps.Clear();
            _session = null;
            _level = null;
            _score = 0;
            _pending = 0;
            _streak = 0;
            _rescuesUsed = 0;
            _bonusRescueUsed = false;
            _rescueUsedOnBoard = false;
            _runBoardsCleared = 0;
            _runBestChain = 0;
            _runTaps = 0;
            _runLogged = false;
            _runRescuesOffered = 0;
            _runEndCause = null;
            _dailyMode = false;
            _weeklyMode = false;
            _weeklyCompleted = false;
            _weeklyStartBest = 0;
            _runPace.Clear();
            _puzzleMode = false;
            _puzzleIndex = -1;
            _puzzleSolvedRef = false;
            _puzzleEndLogged = true;
            _hintsLeft = MaxFreeHints;
            DestroyBoard();
            ResetView();
            _screen = AppScreen.Menu;
            _hud.gameObject.SetActive(false);
            if (_boardMatRoot != null) _boardMatRoot.gameObject.SetActive(false);
            if (clearSaved) ClearSavedRun();
            EnsureDailyRollover();
            EnsureWeeklyRollover();
            RefreshMenuData();
            _lastDailyInfoSecond = NowSecondsOfDay();
            _menu.Show(false);
        }

        /// <summary>Starts a run from the UI (PLAY / PLAY AGAIN / NEW RUN): the guided tutorial while it is not done yet.</summary>
        public void StartRunFromUi()
        {
            LogRunEndIfNeeded("new_run");
            NewRun(MakeRandomSeed(), 1, !_tutorialDone, false);
        }

        /// <summary>
        /// User-initiated start from the menu or pause panel. When a saved run would be deleted the
        /// modal asks first ("DISCARD SAVED RUN?"); confirming or having nothing to lose starts at once.
        /// </summary>
        private void RequestStart(StartRequest request)
        {
            if (request == StartRequest.None) return;
            if (_confirm == null || !_hasSavedRun)
            {
                ExecuteStart(request);
                return;
            }
            _confirmAction = request;
            string message = request == StartRequest.Daily ? "Starting DAILY CHALLENGE deletes this saved run."
                : request == StartRequest.Weekly ? "Starting WEEKLY GAUNTLET deletes this saved run."
                : "A NEW RUN starts fresh and deletes this saved run.";
            _confirm.Show("DISCARD SAVED RUN?", _savedRunSummary, message, "DISCARD & START", "KEEP RUN");
        }

        /// <summary>Performs a previously requested run start (after confirmation, if one was needed).</summary>
        private void ExecuteStart(StartRequest request)
        {
            if (request == StartRequest.Daily)
            {
                _telemetry.Event("daily_open", BoomTelemetry.Kv("date", _dailyDateKey, "used", _dailyUsed, "streak", DailyStreakAlive));
                StartDailyRun();
            }
            else if (request == StartRequest.Weekly)
            {
                _telemetry.Event("weekly_open", BoomTelemetry.Kv("week", _weeklyKey, "used", _weeklyUsed, "best", _weeklyBest));
                StartWeeklyRun();
            }
            else if (request == StartRequest.Endless)
            {
                StartRunFromUi();
            }
        }

        private void OnConfirmPointerDown(Vector2 screenPos)
        {
            if (_confirm == null || !_confirm.Visible) return;
            if (_confirm.ConfirmButton.Contains(screenPos))
            {
                StartRequest request = _confirmAction;
                _confirmAction = StartRequest.None;
                _confirm.Hide();
                _audio.Click();
                ExecuteStart(request);
                return;
            }
            if (_confirm.CancelButton.Contains(screenPos))
            {
                CancelConfirm();
                if (_audio != null) _audio.Click();
            }
            // Any other tap is swallowed: the dialog is modal.
        }

        private void CancelConfirm()
        {
            _confirmAction = StartRequest.None;
            if (_confirm != null) _confirm.Hide();
        }

        /// <summary>Starts today's Daily Challenge attempt (date-seeded, no rescues, one of 3 tries).</summary>
        public void StartDailyRun()
        {
            LogRunEndIfNeeded("new_run");
            EnsureDailyRollover();
            if (DailyAttemptsLeft <= 0) return;
            // Tries are spent up front: killing the app can no longer refund a Daily attempt.
            _dailyUsed = Mathf.Min(DailyChallenge.MaxAttempts, _dailyUsed + 1);
            SaveProfile();
            NewRun(DailyChallenge.SeedFor(_dailyDateKey), 1, false, true);
        }

        /// <summary>Starts this week's Weekly Gauntlet attempt (week-seeded 5-board run, 3 tries, no rescues).</summary>
        public void StartWeeklyRun()
        {
            LogRunEndIfNeeded("new_run");
            EnsureWeeklyRollover();
            if (WeeklyAttemptsLeft <= 0) return;
            // Tries are spent up front: closing the app mid-gauntlet never refunds a weekly try.
            _weeklyUsed = Mathf.Min(WeeklyChallenge.MaxAttempts, _weeklyUsed + 1);
            SaveProfile();
            NewRun(WeeklyChallenge.SeedFor(_weeklyKey), 1, false, false, -1, true);
        }

        /// <summary>Starts puzzle `index` (0-based) when it is unlocked: a single fixed board, no rescues.</summary>
        public void StartPuzzle(int index)
        {
            if (index < 0 || index >= PuzzleMode.Count) return;
            if (!PuzzleMode.IsUnlocked(index, _puzzleStars)) return;
            LogRunEndIfNeeded("new_run");
            NewRun(PuzzleMode.SeedFor(index), index + 1, false, false, index);
        }

        /// <summary>Starts a fresh run: score, streak, rescues and run stats reset, boards come from `seed`.</summary>
        public void NewRun(ulong seed, int startRound = 1, bool tutorial = false, bool daily = false, int puzzle = -1, bool weekly = false)
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            StopAllCoroutines();
            HideTip();
            _hud.CancelAd();
            _hud.ClearCelebration();
            _hud.ClearToasts();
            _hud.HideTutorialCard();
            _hud.HideReplayEndCard();
            _zoomCo = null;
            _adPending = false;
            _hintAdPending = false;
            _nextRoundPending = false;
            _paused = false;
            _pinching = false;
            _autoPausePending = false;
            _replaying = false;
            _replayCo = null;
            _bestChainLevel = null;
            _bestChainTapCell = -1;
            _bestChainRound = 1;
            _bestChainPriorTaps.Clear();
            _boardTaps.Clear();
            _hintsLeft = MaxFreeHints;
            // Puzzles never touch the saved endless/Daily/Weekly run; every other mode replaces it.
            if (puzzle < 0) ClearSavedRun();
            CancelConfirm();
            _screen = AppScreen.Game;
            if (_menu != null) _menu.Hide();
            if (_hud != null && !_hud.gameObject.activeSelf) _hud.gameObject.SetActive(true);
            if (_boardMatRoot != null) _boardMatRoot.gameObject.SetActive(true);
            _puzzleMode = puzzle >= 0;
            _weeklyMode = weekly && !_puzzleMode;
            _puzzleIndex = _puzzleMode ? Mathf.Clamp(puzzle, 0, PuzzleMode.Count - 1) : -1;
            _puzzleSolvedRef = false;
            _puzzleEarnedStars = 0;
            _puzzleNewBestStars = false;
            _puzzleBestStars = _puzzleIndex >= 0 ? _puzzleStars[_puzzleIndex] : 0;
            _puzzleTapsUsed = 0;
            _puzzlePar = 0;
            _puzzleTwoStar = 0;
            _puzzleBudget = 0;
            _puzzleEndLogged = false;
            _weeklyCompleted = false;
            _weeklyStartBest = _weeklyMode ? _weeklyBest : 0;
            _runPace.Clear();
            if (_puzzleMode || _weeklyMode)
            {
                daily = false;
                tutorial = false;
            }
            _runSeed = seed;
            _dailyMode = daily;
            _dailyStartBest = daily ? _dailyBest : 0;
            _score = 0;
            _pending = 0;
            _streak = 0;
            _rescuesUsed = 0;
            _bonusRescueUsed = false;
            _rescueUsedOnBoard = false;
            _runStartBest = _best;
            _runBoardsCleared = 0;
            _runBestChain = 0;
            _runTaps = 0;
            _runRescuesOffered = 0;
            _runLogged = false;
            _runEndCause = null;
            _runStartTime = Time.unscaledTime;
            _tutorialPendingBoard = tutorial && !_tutorialDone && startRound <= 1 && !daily;
            _runWasTutorial = _tutorialPendingBoard;
            _tutorialActive = false;
            _tutorialStep = -1;
            _tutorialTarget = -1;
            _tutorialResolvePending = false;
            _telemetry.Event("run_start", BoomTelemetry.Kv("seed", seed, "round", startRound, "tutorial", _tutorialPendingBoard,
                "daily", daily, "date", daily ? _dailyDateKey : 0, "best", _best, "puzzle", _puzzleMode, "puzzle_index", _puzzleIndex,
                "weekly", _weeklyMode, "week", _weeklyMode ? _weeklyKey : 0));
            LoadRound(_puzzleMode ? _puzzleIndex + 1 : startRound);
        }

        private void DestroyBoard()
        {
            if (_board != null)
            {
                _board.gameObject.SetActive(false);
                Destroy(_board.gameObject);
                _board = null;
            }
        }

        /// <summary>Loads the given round of the current run (same run seed, score and streak kept).</summary>
        public void LoadRound(int round)
        {
            if (_zoomCo != null) StopCoroutine(_zoomCo);
            _zoomCo = null;
            HideTip();
            _hud.CancelAd();
            _adPending = false;
            _nextRoundPending = false;
            _busy = false;
            _paused = false;
            _pending = 0;
            _rescueUsedOnBoard = false;
            _pressActive = false;
            _dragging = false;
            _pressCell = -1;
            _hintCell = -1;
            _pinching = false;

            ResetView();
            DestroyBoard();

            bool enterTutorial = _tutorialPendingBoard && round <= 1;
            _tutorialPendingBoard = false;
            bool leavingTutorial = _tutorialResolvePending;
            _tutorialResolvePending = false;
            _tutorialActive = false;
            _tutorialStep = -1;
            _tutorialTarget = -1;

            _round = _puzzleMode ? _puzzleIndex + 1 : Mathf.Max(1, round);
            if (!_puzzleMode)
            {
                if (_round > _bestLevel)
                {
                    _bestLevel = _round;
                    SaveProfile();
                }
                // "Reach level N without a rescue": Daily runs simply never offer a rescue.
                if (_rescuesUsed == 0 && !_bonusRescueUsed && _round > _lifetimeBestLevelNoRescue)
                {
                    _lifetimeBestLevelNoRescue = _round;
                    SaveProfile();
                }
            }

            // The first run after the guided tutorial gets one clean hand-made hexagon (no bombs,
            // no stones) before random silhouettes take over from level 3 on.
            bool useWarmup = !_puzzleMode && leavingTutorial && _round == 2;
            _level = enterTutorial ? LevelGenerator.GenerateTutorial()
                : (_puzzleMode ? PuzzleMode.Generate(_puzzleIndex)
                : (useWarmup ? LevelGenerator.GenerateWarmup() : LevelGenerator.Generate(_runSeed, _round)));
            _session = new BoomSession(_level);
            _boardStartTime = Time.unscaledTime;
            _boardHintUsed = false;
            _boardTaps.Clear();

            RectTransform boardRect = UiKit.Rect("Board", _boardHolder);
            boardRect.AnchorStretch();
            _board = boardRect.gameObject.AddComponent<BoomBoardView>();
            _board.Build(_level);

            _hud.HideOverlay();
            _hud.HideTutorialCard();
            _hud.SetHintText("");
            _hud.SetSpecialRule(_puzzleMode ? DescribePuzzleRule(_level) : DescribeSpecials(_level));
            _hud.SetLevel(_round, _dailyMode, _puzzleMode, _weeklyMode ? WeeklyChallenge.Boards : 0);
            _hud.SetTaps(0, _level.TapBudget);
            RefreshScoreHud();

            if (leavingTutorial) MarkTutorialDone();
            if (enterTutorial)
            {
                BeginTutorial();
            }
            else
            {
                TryShowSpecialTip();
                if (_puzzleMode)
                {
                    _puzzlePar = PuzzleMode.ParTaps(_level);
                    _puzzleTwoStar = PuzzleMode.TwoStarTaps(_level);
                    _puzzleBudget = _level.TapBudget;
                    _puzzleBestStars = _puzzleStars[_puzzleIndex];
                    _telemetry.Event("puzzle_start", BoomTelemetry.Kv("index", _puzzleIndex, "number", _puzzleIndex + 1, "cells", _level.CellCount,
                        "planned", _level.PlannedTaps, "two_star", _puzzleTwoStar, "budget", _level.TapBudget,
                        "bombs", _level.BombCount, "stones", _level.StoneCount, "seed", _level.Seed));
                }
                else
                {
                    _telemetry.Event("board_start", BoomTelemetry.Kv("round", _round, "cells", _level.CellCount, "planned", _level.PlannedTaps,
                        "budget", _level.TapBudget, "bombs", _level.BombCount, "stones", _level.StoneCount, "exact", _level.ExactBudget,
                        "warmup", useWarmup, "daily", _dailyMode, "weekly", _weeklyMode, "week", _weeklyMode ? _weeklyKey : 0));
                }
            }
            RefreshHudInfo();
            UpdateHintHud();
            MaybeShowStreakTip();
            CheckAchievements();
            FlushAchievementToasts();
            SaveRunState();
        }

        /// <summary>Updates the bottom-left HINT button for the current mode and free-hint budget.</summary>
        private void UpdateHintHud()
        {
            if (_hud != null) _hud.SetHintState(HintsAllowed, _hintsLeft);
        }

        /// <summary>Fills the top HUD card: rules during the tutorial run, live rank/pace/puzzle info afterwards.</summary>
        private void RefreshHudInfo()
        {
            if (_hud == null) return;
            if (_tutorialActive || _runWasTutorial)
            {
                _hud.SetInfoLines(RulesLine1, RulesLine2, false);
                return;
            }
            if (_puzzleMode)
            {
                int best = _puzzleIndex >= 0 && _puzzleIndex < _puzzleStars.Length ? _puzzleStars[_puzzleIndex] : 0;
                int par = _puzzlePar > 0 ? _puzzlePar : (_level != null ? PuzzleMode.ParTaps(_level) : 0);
                _hud.SetInfoLines("PUZZLE " + (_puzzleIndex + 1) + " / " + PuzzleMode.Count + "  \u2022  BEST " + best + " / 3 STARS",
                    "TOTAL STARS " + PuzzleTotalStars + " / " + PuzzleMode.MaxStars + "  \u2022  PAR " + par + " TAPS", false);
                return;
            }
            string line1;
            if (ChainRank.IsTop(_best))
            {
                line1 = "CHAIN RANK  \u2022  " + ChainRank.NameFor(_best) + "  \u2022  TOP RANK";
            }
            else
            {
                int rankIndex = ChainRank.IndexFor(_best);
                line1 = "NEXT RANK  \u2022  " + ChainRank.Names[rankIndex + 1] + " AT " +
                        ChainRank.Thresholds[rankIndex + 1].ToString("N0", CultureInfo.InvariantCulture) +
                        "  (" + ChainRank.PointsToNext(_best).ToString("N0", CultureInfo.InvariantCulture) + " TO GO)";
            }
            bool ahead;
            string line2 = BestRunPace.Describe(_bestPace.ToArray(), _runBoardsCleared, _score, _best, out ahead);
            _hud.SetInfoLines(line1, line2, ahead);
        }

        private void CopyRunPaceToBest()
        {
            _bestPace.Clear();
            for (int i = 0; i < _runPace.Count && _bestPace.Count < BestRunPace.MaxSplits; i++) _bestPace.Add(_runPace[i]);
        }

        /// <summary>Puzzle rule line: par for 3 stars and the two lower thresholds.</summary>
        private static string DescribePuzzleRule(BoomLevel level)
        {
            int par = PuzzleMode.ParTaps(level);
            int two = PuzzleMode.TwoStarTaps(level);
            int budget = Mathf.Max(1, level.TapBudget);
            return "3 STARS IN " + par + (par == 1 ? " TAP" : " TAPS") + "  \u2022  2 STARS IN " + two + "  \u2022  1 STAR IN " + budget;
        }

        private static string DescribeSpecials(BoomLevel level)
        {
            bool bombs = false, stones = false;
            for (int i = 0; i < level.CellCount; i++)
            {
                if (level.Thresholds[i] <= 0) stones = true;
                else if (level.Power[i] >= 2) bombs = true;
            }
            if (bombs && stones) return "Gold ×2 bombs hit neighbours twice   •   grey cells are stone";
            if (bombs) return "Gold ×2 bombs hit every neighbour twice";
            if (stones) return "Grey cells are stone: they never burst and block the chain";
            return string.Empty;
        }

        private void RefreshScoreHud()
        {
            int live = _score + _pending;
            int shownStreak = _puzzleMode ? 0 : _streak; // puzzle runs are scored in stars, not streak multipliers
            _hud.SetScore(live, shownStreak);
            _hud.SetBest(_puzzleMode ? _best : Mathf.Max(_best, live));
            if (_audio != null) _audio.SetStreak(shownStreak);
        }

        // ------------------------------------------------------------------ onboarding tips (bomb / stone / streak)

        private void TryShowSpecialTip()
        {
            if (_level == null || _hud == null || _tutorialActive || _tipActive || _hud.OverlayActive) return;
            if (!_tipBombSeen)
            {
                int bombCell = FindSpecialCell(true);
                if (bombCell >= 0)
                {
                    ShowSpecialTip(true, bombCell);
                    return;
                }
            }
            if (!_tipStoneSeen)
            {
                int stoneCell = FindSpecialCell(false);
                if (stoneCell >= 0) ShowSpecialTip(false, stoneCell);
            }
        }

        private int FindSpecialCell(bool bomb)
        {
            for (int i = 0; i < _level.CellCount; i++)
            {
                if (bomb && _level.Thresholds[i] > 0 && _level.Power[i] >= 2) return i;
                if (!bomb && _level.Thresholds[i] <= 0) return i;
            }
            return -1;
        }

        private void ShowSpecialTip(bool bomb, int cell)
        {
            if (bomb) _tipBombSeen = true;
            else _tipStoneSeen = true;
            SaveProfile();
            _tipActive = true;
            _tipCell = cell;
            if (_board != null) _board.ShowTutorialMarker(cell);
            _hud.ShowTutorialCard(bomb ? "GOLD ×2 BOMBS" : "GREY STONES",
                bomb ? "They hit every neighbour TWICE when they burst" : "Grey stones never burst and block the chain", false);
            _telemetry.Event("tip", BoomTelemetry.Kv("kind", bomb ? "bomb" : "stone", "round", _round));
            if (_tipCo != null) StopCoroutine(_tipCo);
            _tipCo = null;
            if (isActiveAndEnabled) _tipCo = StartCoroutine(TipCo());
        }

        private IEnumerator TipCo()
        {
            yield return UiKit.WaitSeconds(6.5f);
            _tipCo = null;
            if (!_tipActive) yield break;
            HideTip();
            FlushAchievementToasts();
        }

        /// <summary>Hides the one-time bomb/stone tip card and its marker (never touches the guided tutorial while inactive).</summary>
        private void HideTip()
        {
            if (_tipCo != null)
            {
                StopCoroutine(_tipCo);
                _tipCo = null;
            }
            if (!_tipActive) return;
            _tipActive = false;
            _tipCell = -1;
            if (_board != null) _board.HideTutorialMarker();
            if (_hud != null) _hud.HideTutorialCard();
        }

        /// <summary>One-time hint after the first cleared board: the next clear pays a ×2 streak bonus.</summary>
        private void MaybeShowStreakTip()
        {
            if (_tipStreakSeen || _streak < 1 || _hud == null) return;
            _tipStreakSeen = true;
            SaveProfile();
            _hud.ShowToast("STREAK STARTED", "Clear the next board for a ×2 bonus");
            _telemetry.Event("tip", BoomTelemetry.Kv("kind", "streak", "round", _round, "streak", _streak));
        }

        // ------------------------------------------------------------------ achievements

        private BoomAchievements.Stats BuildAchStats()
        {
            return new BoomAchievements.Stats
            {
                BestScore = _best,
                BestLevel = _bestLevel,
                Games = _games,
                BoardsCleared = _lifetimeBoards,
                BestChain = _lifetimeBestChain,
                BestStreak = _lifetimeBestStreak,
                CleanBoards = _lifetimeCleanBoards,
                BestLevelNoRescue = _lifetimeBestLevelNoRescue,
                DailyFinished = _lifetimeDailyFinished,
                DailyBestStreak = _lifetimeDailyBestStreak
            };
        }

        private void CheckAchievements()
        {
            ulong before = _achMask;
            ulong after = BoomAchievements.Evaluate(BuildAchStats(), _achMask);
            if (after == before) return;
            _achMask = after;
            SaveProfile();
            for (int i = 0; i < BoomAchievements.Count; i++)
            {
                bool was = (before & (1UL << i)) != 0;
                bool now = (after & (1UL << i)) != 0;
                if (!was && now)
                {
                    _pendingAchToasts.Add(i);
                    _telemetry.Event("achievement", BoomTelemetry.Kv("id", BoomAchievements.All[i].Id, "n", i));
                }
            }
        }

        private void FlushAchievementToasts()
        {
            if (_pendingAchToasts.Count == 0 || _hud == null) return;
            if (_screen != AppScreen.Game || _tutorialActive || _tutorialResolvePending || _hud.AdActive) return;
            for (int i = 0; i < _pendingAchToasts.Count; i++)
            {
                int idx = _pendingAchToasts[i];
                if (idx >= 0 && idx < BoomAchievements.Count) _hud.ShowAchievementToast(BoomAchievements.All[idx].Title, BoomAchievements.All[idx].Desc);
            }
            _pendingAchToasts.Clear();
        }

        // ------------------------------------------------------------------ daily challenge state + menu data

        private void EnsureDailyRollover()
        {
            int today = TodayKey;
            if (_dailyDateKey == today) return;
            _dailyDateKey = today;
            _dailyUsed = 0;
            _dailyBest = 0;
            SaveProfile();
        }

        private void EnsureWeeklyRollover()
        {
            int week = WeeklyChallenge.WeekKey(TodayDate);
            if (_weeklyKey == week) return;
            _weeklyKey = week;
            _weeklyUsed = 0;
            _weeklyBest = 0;
            SaveProfile();
        }

        private static int NowSecondsOfDay()
        {
            System.DateTime now = System.DateTime.Now;
            return now.Hour * 3600 + now.Minute * 60 + now.Second;
        }

        /// <summary>Two compact lines for the DAILY card: tries/streak or countdown, then best.</summary>
        private string[] BuildDailyInfo()
        {
            int left = DailyAttemptsLeft;
            int alive = DailyStreakAlive;
            string line1;
            if (left > 0)
            {
                line1 = left + (left == 1 ? " TRY" : " TRIES");
                if (alive > 0) line1 += "  \u2022  STREAK " + alive;
                else line1 += " LEFT";
            }
            else
            {
                System.DateTime now = System.DateTime.Now;
                System.TimeSpan until = now.Date.AddDays(1) - now;
                if (until < System.TimeSpan.Zero) until = System.TimeSpan.Zero;
                string countdown = ((int)until.TotalHours).ToString("00") + ":" + until.Minutes.ToString("00") + ":" + until.Seconds.ToString("00");
                line1 = "DONE  \u2022  NEXT " + countdown;
            }
            string line2 = _dailyBest > 0 ? "BEST " + _dailyBest.ToString("N0", CultureInfo.InvariantCulture) : "NO SCORE YET";
            return new[] { line1, line2 };
        }

        /// <summary>Compact countdown for the WEEKLY card: "2d 05h" when at least a day is left, else HH:MM:SS.</summary>
        private static string FormatWeeklyCountdown(System.TimeSpan until)
        {
            if (until < System.TimeSpan.Zero) until = System.TimeSpan.Zero;
            if (until.TotalDays >= 1) return ((int)until.TotalDays) + "d " + until.Hours.ToString("00") + "h";
            return until.Hours.ToString("00") + ":" + until.Minutes.ToString("00") + ":" + until.Seconds.ToString("00");
        }

        /// <summary>Two compact lines for the WEEKLY card: tries left or countdown to Monday, then weekly best.</summary>
        private string[] BuildWeeklyInfo()
        {
            int left = WeeklyAttemptsLeft;
            string line1;
            if (left > 0) line1 = left + (left == 1 ? " TRY LEFT" : " TRIES LEFT");
            else line1 = "DONE  \u2022  NEXT " + FormatWeeklyCountdown(WeeklyChallenge.TimeUntilNextWeek(TodayDate));
            string line2 = _weeklyBest > 0 ? "BEST " + _weeklyBest.ToString("N0", CultureInfo.InvariantCulture) : "NO SCORE YET";
            return new[] { line1, line2 };
        }

        /// <summary>Second line of the PUZZLES card: what to play next.</summary>
        private string BuildPuzzleInfo()
        {
            if (PuzzleTotalStars >= PuzzleMode.MaxStars) return "ALL 36 STARS!";
            int next = PuzzleMode.NextToPlay(_puzzleStars);
            return next >= 0 ? "NEXT: PUZZLE " + (next + 1) : "12 PUZZLES";
        }

        private string[] BuildProfileStats()
        {
            return new[]
            {
                _best.ToString("N0", CultureInfo.InvariantCulture),
                _bestLevel.ToString(CultureInfo.InvariantCulture),
                _lifetimeBestChain.ToString(CultureInfo.InvariantCulture),
                _lifetimeBoards.ToString(CultureInfo.InvariantCulture),
                _games.ToString(CultureInfo.InvariantCulture),
                DailyStreakAlive.ToString(CultureInfo.InvariantCulture),
                _dailyBestAllTime.ToString("N0", CultureInfo.InvariantCulture),
                AchievementsCount + "/" + BoomAchievements.Count
            };
        }

        private string BuildThemeNote()
        {
            BoomTheme t = BoomThemes.All[Mathf.Clamp(_theme, 0, BoomThemes.Count - 1)];
            return t.Name + " equipped  •  tap an unlocked theme to switch";
        }

        private void RefreshMenuData()
        {
            if (_menu == null) return;
            _menu.SetStats(_best, _bestLevel, _games);
            _menu.SetSound(_soundOn);
            _menu.SetVibration(_vibrationOn);
            _menu.SetRank(ChainRank.MenuTitle(_best), ChainRank.Progress(_best), ChainRank.MenuDetail(_best));
            string[] daily = BuildDailyInfo();
            _menu.SetDaily(daily[0], daily[1]);
            string[] weekly = BuildWeeklyInfo();
            _menu.SetWeekly(weekly[0], weekly[1]);
            _menu.SetPuzzlesInfo(PuzzleTotalStars + " / " + PuzzleMode.MaxStars + " STARS", BuildPuzzleInfo());
            _menu.SetPuzzles(_puzzleStars, PuzzleTotalStars);
            _menu.SetProfile(BuildProfileStats(), _recentScores.ToArray(), _achMask, _theme, UnlockedThemes, BuildThemeNote(), ChainRank.Line(_best));
            UpdateSavedRunHeader();
            _menu.SetResume(_hasSavedRun, _savedRunSummary);
        }

        private void UpdateMenuDailyCountdown()
        {
            if (_menu == null || !_menu.Visible) return;
            int sec = NowSecondsOfDay();
            if (sec == _lastDailyInfoSecond) return;
            _lastDailyInfoSecond = sec;
            if (_dailyDateKey != TodayKey) EnsureDailyRollover();
            if (_weeklyKey != WeeklyChallenge.WeekKey(TodayDate)) EnsureWeeklyRollover();
            string[] daily = BuildDailyInfo();
            _menu.SetDaily(daily[0], daily[1]);
            string[] weekly = BuildWeeklyInfo();
            _menu.SetWeekly(weekly[0], weekly[1]);
        }

        // ------------------------------------------------------------------ saved run (continue after an app kill)

        /// <summary>Collects the fields of the current run into a codec state (pending points are replayed, not stored).</summary>
        private SavedRunState CaptureSavedRun()
        {
            SavedRunState st = new SavedRunState();
            st.Mode = _dailyMode ? 'D' : _weeklyMode ? 'W' : 'E';
            st.Seed = _runSeed;
            st.Round = _round;
            st.DateKey = _dailyDateKey;
            st.WeekKey = _weeklyKey;
            st.Score = _score;
            st.Streak = _streak;
            st.RescuesUsed = _rescuesUsed;
            st.BonusRescueUsed = _bonusRescueUsed;
            st.RescueUsedOnBoard = _rescueUsedOnBoard;
            st.BoardsCleared = _runBoardsCleared;
            st.BestChain = _runBestChain;
            st.RunTaps = _runTaps;
            st.RunStartBest = _runStartBest;
            st.DailyStartBest = _dailyStartBest;
            st.WeeklyStartBest = _weeklyStartBest;
            st.HintsLeft = _hintsLeft;
            st.BoardHintUsed = _boardHintUsed;
            st.BoardTaps = _boardTaps.ToArray();
            st.RunPace = _runPace.ToArray();
            st.ExtraTaps = _session != null ? _session.ExtraTaps : 0;
            return st;
        }

        private string EncodeSavedRun()
        {
            return SavedRunCodec.Encode(CaptureSavedRun());
        }

        /// <summary>Persists only the resumable-run key (called on every settled change, not the whole profile).</summary>
        private void PersistSavedRun()
        {
            if (!SaveEnabled) return;
            if (string.IsNullOrEmpty(_savedRunBlob)) PlayerPrefs.DeleteKey(PrefSavedRun);
            else PlayerPrefs.SetString(PrefSavedRun, _savedRunBlob);
            PlayerPrefs.Save();
        }

        private void ClearSavedRun()
        {
            _savedRunBlob = string.Empty;
            _hasSavedRun = false;
            _savedRunSummary = string.Empty;
            PersistSavedRun();
        }

        /// <summary>Refreshes the parsed saved-run header/summary; expired Daily/Weekly saves are dropped.</summary>
        private void UpdateSavedRunHeader()
        {
            _hasSavedRun = false;
            _savedRunSummary = string.Empty;
            if (string.IsNullOrEmpty(_savedRunBlob)) return;
            SavedRunState st;
            if (!SavedRunCodec.TryDecode(_savedRunBlob, out st))
            {
                _savedRunBlob = string.Empty;
                PersistSavedRun();
                return;
            }
            if (st.Mode == 'D' && st.DateKey != _dailyDateKey)
            {
                _savedRunBlob = string.Empty;
                PersistSavedRun();
                return;
            }
            if (st.Mode == 'W' && st.WeekKey != _weeklyKey)
            {
                _savedRunBlob = string.Empty;
                PersistSavedRun();
                return;
            }
            _hasSavedRun = true;
            string score = st.Score.ToString("N0", CultureInfo.InvariantCulture);
            if (st.Mode == 'D') _savedRunSummary = "DAILY " + st.Round + "  \u2022  SCORE " + score;
            else if (st.Mode == 'W') _savedRunSummary = "WEEKLY " + st.Round + "/" + WeeklyChallenge.Boards + "  \u2022  SCORE " + score;
            else _savedRunSummary = "LEVEL " + st.Round + "  \u2022  SCORE " + score;
        }

        /// <summary>
        /// Snapshots the current endless / Daily / Weekly run after every settled change so a
        /// killed app can offer CONTINUE on the next launch. A failed board (0 taps left, rescue
        /// pending) is saved too: CONTINUE must reopen the rescue / game-over offer instead of
        /// refunding the last tap. Only a cleared board is skipped (the next round snapshots it).
        /// Puzzles and the first tutorial run are never saved.
        /// </summary>
        private void SaveRunState()
        {
            if (_screen != AppScreen.Game || _session == null || _session.IsSolved) return;
            if (_puzzleMode || _replaying || _runWasTutorial || _runLogged) return;
            if (_dailyMode && _dailyDateKey != TodayKey) return;
            if (_weeklyMode && _weeklyKey != WeeklyChallenge.WeekKey(TodayDate)) return;
            _savedRunBlob = EncodeSavedRun();
            _hasSavedRun = true;
            string score = _score.ToString("N0", CultureInfo.InvariantCulture);
            if (_dailyMode) _savedRunSummary = "DAILY " + _round + "  \u2022  SCORE " + score;
            else if (_weeklyMode) _savedRunSummary = "WEEKLY " + _round + "/" + WeeklyChallenge.Boards + "  \u2022  SCORE " + score;
            else _savedRunSummary = "LEVEL " + _round + "  \u2022  SCORE " + score;
            PersistSavedRun();
        }

        /// <summary>
        /// Resumes the saved run (endless, Daily or Weekly): rebuilds the board, replays the taps
        /// of the current board silently and restores pending score, streak, rescues, hint budget,
        /// pace splits and stats. Returns false when there is nothing valid to resume.
        /// </summary>
        public bool ContinueSavedRun()
        {
            if (string.IsNullOrEmpty(_savedRunBlob) && _hasSavedRun) _savedRunBlob = EncodeSavedRun();
            if (string.IsNullOrEmpty(_savedRunBlob)) return false;
            SavedRunState st;
            if (!SavedRunCodec.TryDecode(_savedRunBlob, out st))
            {
                ClearSavedRun();
                RefreshMenuData();
                return false;
            }
            EnsureDailyRollover();
            EnsureWeeklyRollover();
            if ((st.Mode == 'D' && st.DateKey != _dailyDateKey) || (st.Mode == 'W' && st.WeekKey != _weeklyKey))
            {
                ClearSavedRun();
                RefreshMenuData();
                return false;
            }

            CancelConfirm();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            StopAllCoroutines();
            HideTip();
            _hud.CancelAd();
            _hud.ClearCelebration();
            _hud.ClearToasts();
            _hud.HideReplayEndCard();
            _zoomCo = null;
            _adPending = false;
            _hintAdPending = false;
            _nextRoundPending = false;
            _busy = false;
            _paused = false;
            _pinching = false;
            _autoPausePending = false;
            _replaying = false;
            _replayCo = null;
            _bestChainLevel = null;
            _bestChainTapCell = -1;
            _bestChainRound = 1;
            _bestChainPriorTaps.Clear();
            _boardTaps.Clear();
            _screen = AppScreen.Game;
            if (_menu != null) _menu.Hide();
            if (_hud != null && !_hud.gameObject.activeSelf) _hud.gameObject.SetActive(true);
            if (_boardMatRoot != null) _boardMatRoot.gameObject.SetActive(true);

            _runSeed = st.Seed;
            _puzzleMode = false;
            _puzzleIndex = -1;
            _puzzleSolvedRef = false;
            _puzzleEndLogged = true;
            _dailyMode = st.Mode == 'D';
            _weeklyMode = st.Mode == 'W';
            _weeklyCompleted = false;
            _dailyStartBest = st.DailyStartBest;
            _weeklyStartBest = st.WeeklyStartBest;
            _runStartBest = st.RunStartBest;
            _score = st.Score;
            _pending = 0;
            _streak = st.Streak;
            _rescuesUsed = st.RescuesUsed;
            _bonusRescueUsed = st.BonusRescueUsed;
            _rescueUsedOnBoard = st.RescueUsedOnBoard;
            _runBoardsCleared = st.BoardsCleared;
            _runBestChain = st.BestChain;
            _runTaps = st.RunTaps;
            _runRescuesOffered = 0;
            _runLogged = false;
            _runEndCause = null;
            _runStartTime = Time.unscaledTime;
            _runWasTutorial = false;
            _tutorialPendingBoard = false;
            _tutorialActive = false;
            _tutorialStep = -1;
            _tutorialTarget = -1;
            _tutorialResolvePending = false;
            _hintsLeft = st.HintsLeft;
            _runPace.Clear();
            for (int i = 0; i < st.RunPace.Length && _runPace.Count < BestRunPace.MaxSplits; i++) _runPace.Add(Mathf.Max(0, st.RunPace[i]));

            LoadRound(st.Round);

            // LoadRound starts a clean board: re-grant any rescue taps of this board first (a failed
            // session ignores Tap while out of taps), then replay the saved taps silently.
            int extraTaps = Mathf.Clamp(st.ExtraTaps, 0, SavedRunCodec.MaxExtraTaps);
            if (extraTaps > 0) _session.GrantExtraTaps(extraTaps);
            _boardHintUsed = st.BoardHintUsed;
            _rescueUsedOnBoard = st.RescueUsedOnBoard;
            _boardTaps.Clear();
            int pending = 0;
            for (int i = 0; i < st.BoardTaps.Length; i++)
            {
                int cell = st.BoardTaps[i];
                if (_session == null || _session.IsOver) break;
                TapOutcome o = _session.Tap(cell);
                if (o == null) continue;
                _boardTaps.Add(cell);
                pending += o.PointsGained;
                if (o.Solved) break;
            }
            _pending = pending;
            if (_board != null) _board.SyncSilent(_session);
            _hud.SetTaps(_session.TapsUsed, _session.TapBudget);
            RefreshScoreHud();
            RefreshHudInfo();
            UpdateHintHud();
            ClearHintState();
            SaveRunState();
            bool failed = _session.IsOver && !_session.IsSolved;
            _telemetry.Event("run_continue", BoomTelemetry.Kv("mode", st.Mode.ToString(), "round", _round, "score", _score, "pending", _pending,
                "board_taps", _boardTaps.Count, "hints_left", _hintsLeft, "extra_taps", _session.ExtraTaps, "failed", failed));
            if (failed)
            {
                // The run was killed on its last tap or at the rescue offer: the restored board has
                // 0 taps left and reopens the same rescue / game-over flow.
                _busy = false;
                ShowFailOverlay();
            }
            return true;
        }

        /// <summary>Test seam: mimics Android killing the app (drops the live run but keeps the saved-run blob).</summary>
        public void SimulateAppRestartForTests()
        {
            ShowMenuInternal(false, false);
            UpdateSavedRunHeader();
            RefreshMenuData();
        }

        // ------------------------------------------------------------------ guided tutorial

        private void BeginTutorial()
        {
            _tutorialActive = true;
            _tutorialStep = 0;
            _tutorialTarget = LevelGenerator.TutorialTargetCell;
            _tutorialStartTime = Time.unscaledTime;
            _tutorialResolvePending = false;
            if (_board != null) _board.ShowTutorialMarker(_tutorialTarget);
            ShowTutorialStep(0);
            _telemetry.Event("tutorial_start");
        }

        private void ShowTutorialStep(int step)
        {
            if (step == 0) _hud.ShowTutorialCard("TAP THE GEM", "Every tap lowers its number by 1", true);
            else if (step == 1) _hud.ShowTutorialCard("TAP IT AGAIN", "At 0 it bursts and hits every neighbour by 1", true);
            else _hud.ShowTutorialCard("CHAIN REACTION!", "Bursts hit neighbours — at 0 they burst too!", false);
        }

        private void MarkTutorialDone()
        {
            _tutorialActive = false;
            _tutorialStep = -1;
            _tutorialTarget = -1;
            _hud.HideTutorialCard();
            bool first = !_tutorialDone;
            _tutorialDone = true;
            if (first) SaveProfile();
            _telemetry.Event("tutorial_done", BoomTelemetry.Kv("sec", Time.unscaledTime - _tutorialStartTime));
        }

        private void OnTutorialSkip()
        {
            if (!_tutorialActive) return;
            _telemetry.Event("tutorial_skip", BoomTelemetry.Kv("step", _tutorialStep, "sec", Time.unscaledTime - _tutorialStartTime));
            LogRunEndIfNeeded("tutorial_skip");
            _tutorialActive = false;
            _tutorialStep = -1;
            _tutorialTarget = -1;
            _tutorialPendingBoard = false;
            _tutorialResolvePending = false;
            _tutorialDone = true;
            _hud.HideTutorialCard();
            SaveProfile();
            NewRun(MakeRandomSeed(), 1, false);
        }

        // ------------------------------------------------------------------ frame loop: pointer + wheel + escape

        private void Update()
        {
            if (_audio != null) _audio.Tick(Time.unscaledDeltaTime);
            UpdateSafeArea();

            // Slow breathing of the backdrop blooms (menu and game share it); LITE mode keeps
            // the backdrop static and calm.
            float dt = Time.unscaledDeltaTime;
            if (!BoomSettings.ReduceEffects)
            {
            _bgTime += dt;
            if (_bgGlowA != null)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(_bgTime * 0.35f);
                _bgGlowA.rectTransform.localScale = Vector3.one * (0.94f + 0.10f * w);
                _bgGlowA.rectTransform.anchoredPosition = new Vector2(-320f + 70f * Mathf.Sin(_bgTime * 0.16f), 600f + 40f * Mathf.Cos(_bgTime * 0.13f));
                Color glowCol = Color.Lerp(BoomPalette.Tile4Cool, BoomPalette.Tile3Cool, 0.38f);
                _bgGlowA.color = BoomPalette.WithAlpha(glowCol, 0.17f + 0.11f * w);
            }
            if (_bgGlowB != null)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(_bgTime * 0.27f + 1.4f);
                _bgGlowB.rectTransform.localScale = Vector3.one * (0.92f + 0.12f * w);
                _bgGlowB.rectTransform.anchoredPosition = new Vector2(380f + 60f * Mathf.Cos(_bgTime * 0.14f), -540f + 32f * Mathf.Sin(_bgTime * 0.12f));
                Color glowCol = Color.Lerp(BoomPalette.Tile1Hot, BoomPalette.Tile2Warm, 0.22f);
                _bgGlowB.color = BoomPalette.WithAlpha(glowCol, 0.11f + 0.08f * w);
            }
            if (_bgGlowC != null)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(_bgTime * 0.21f + 0.8f);
                _bgGlowC.rectTransform.localScale = Vector3.one * (0.92f + 0.10f * w);
                _bgGlowC.rectTransform.anchoredPosition = new Vector2(60f + 90f * Mathf.Sin(_bgTime * 0.11f), -40f + 70f * Mathf.Cos(_bgTime * 0.09f));
                _bgGlowC.color = BoomPalette.WithAlpha(BoomPalette.Tile3Cool, 0.13f + 0.09f * w);
            }
            for (int i = 0; i < _stars.Count; i++)
            {
                StarDot s = _stars[i];
                if (s.Rect == null) continue;
                s.Rect.anchoredPosition = s.Home + new Vector2(Mathf.Sin(_bgTime * 0.12f + s.Phase) * s.Drift, Mathf.Cos(_bgTime * 0.09f + s.Phase) * s.Drift * 0.7f);
                float tw = 0.5f + 0.5f * Mathf.Sin(_bgTime * s.Twinkle + s.Phase * 1.7f);
                s.Img.color = BoomPalette.WithAlpha(s.Color, s.Alpha * (0.30f + 0.70f * tw));
            }
            if (_matGlow != null)
            {
                _matGlow.color = BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile3Cool, BoomPalette.Tile4Cool, 0.35f),
                    0.22f + 0.08f * Mathf.Sin(_bgTime * 0.6f));
            }
            if (_boardMatRoot != null && _boardMatRoot.gameObject.activeInHierarchy && _matOrbitDot != null)
            {
                _matTime += dt;
                float ang = _matTime * 0.38f + 0.7f;
                float ea = 567f * Mathf.Cos(ang), eb = 240f * Mathf.Sin(ang);
                float phi = -20f * Mathf.Deg2Rad;
                float cphi = Mathf.Cos(phi), sphi = Mathf.Sin(phi);
                _matOrbitDot.anchoredPosition = new Vector2(ea * cphi - eb * sphi, 14f + ea * sphi + eb * cphi);
                float pulse = 0.72f + 0.28f * Mathf.Sin(_bgTime * 2.6f);
                if (_matOrbitDotGlow != null) _matOrbitDotGlow.color = BoomPalette.WithAlpha(BoomPalette.Tile4Cool, 0.55f * pulse);
                if (_matOrbitDotCore != null) _matOrbitDotCore.color = BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile4Cool, Color.white, 0.55f), 0.95f);
            }
            }

            // A lost focus / backgrounded app asked for a pause mid-cascade: do it as soon as the
            // animation settles (and only if the board is still live).
            if (_autoPausePending && _screen == AppScreen.Game && !_busy && !_hud.OverlayActive && _session != null && !_session.IsOver)
            {
                _autoPausePending = false;
                PauseGame();
            }

            // Best-chain replay: the HUD is hidden, any tap or Escape returns to the game-over panel.
            if (_replaying)
            {
                PointerState rp = PointerInput.Poll();
                if (PointerInput.EscapePressed() || rp.Pressed) FinishReplay();
                return;
            }

            if (_screen == AppScreen.Game && _nextRoundPending)
            {
                _nextRoundPending = false;
                LoadRound(_round + 1);
                return;
            }

            if (_screen == AppScreen.Menu) UpdateMenuDailyCountdown();

            if (_hud.AdActive) return; // simulated ad: ignore all input until it finishes

            if (PointerInput.EscapePressed()) HandleEscape();

            PointerState p = PointerInput.Poll();
            if (_confirm != null && _confirm.Visible)
            {
                // The confirm modal is modal: it swallows board gestures, scroll and menu taps.
                if (p.Pressed) OnConfirmPointerDown(p.Position);
                return;
            }
            if (_screen == AppScreen.Menu)
            {
                if (p.Pressed) OnMenuPointerDown(p.Position);
                return;
            }

            // Two fingers: pinch zoom + pan. A pinch never produces a tap.
            if (p.Down && p.SecondDown)
            {
                Vector2 mid = (p.Position + p.SecondPosition) * 0.5f;
                Vector2 vec = p.SecondPosition - p.Position;
                if (!_pinching)
                {
                    _pinching = true;
                    _pressActive = false;
                    _dragging = false;
                    _pressCell = -1;
                }
                else
                {
                    ApplyPinch(_pinchPrevMid, _pinchPrevVec.magnitude, mid, vec.magnitude);
                }
                _pinchPrevMid = mid;
                _pinchPrevVec = vec;
                return;
            }
            if (_pinching)
            {
                // One finger lifted mid-pinch: swallow the rest of the gesture until every finger is up.
                if (!p.Down) _pinching = false;
                return;
            }

            if (p.Pressed) OnPointerDown(p.Position);
            if (!p.Pressed && p.Down && _pressActive) OnPointerMove(p.Position);
            if (p.Released) OnPointerUp(p.Position);

            if (!_hud.OverlayActive && _board != null && !_tutorialActive)
            {
                float scroll = PointerInput.GetScroll();
                if (scroll > 0.01f) ZoomBy(1.25f);
                else if (scroll < -0.01f) ZoomBy(0.8f);
            }
        }

        private void HandleEscape()
        {
            if (_confirm != null && _confirm.Visible)
            {
                CancelConfirm();
                if (_audio != null) _audio.Click();
                return;
            }
            if (_replaying)
            {
                FinishReplay();
                return;
            }
            if (_screen == AppScreen.Menu)
            {
                if (_menu.Page == BoomMenu.MenuPage.HowTo) OnMenuHowToClose();
                else if (_menu.Page == BoomMenu.MenuPage.Settings) OnMenuSettingsClose();
                else if (_menu.Page == BoomMenu.MenuPage.Profile) OnMenuProfileClose();
                else if (_menu.Page == BoomMenu.MenuPage.Puzzles) OnPuzzlesClose();
                else if (_menu.Page == BoomMenu.MenuPage.Main)
                {
                    // Android Back on the top-level menu leaves the game (no-op in editor / test batch).
                    if (!Application.isEditor && !Application.isBatchMode) Application.Quit();
                }
                return;
            }

            if (_hud.OverlayActive)
            {
                if (_hud.Overlay == BoomHud.OverlayKind.Pause) ResumeFromPause();
                else if (_hud.Overlay == BoomHud.OverlayKind.Puzzle) OpenPuzzles();
                return;
            }
            if (_busy) return;
            PauseGame();
        }

        // ------------------------------------------------------------------ menu pointer handling

        private void OnMenuPointerDown(Vector2 screenPos)
        {
            if (_menu == null || !_menu.Visible) return;
            switch (_menu.Page)
            {
                case BoomMenu.MenuPage.Main:
                    if (_menu.ContinueButton.Contains(screenPos))
                    {
                        _menu.PulseButton(_menu.ContinueButton);
                        _audio.Click();
                        ContinueSavedRun();
                    }
                    else if (_menu.NewRunButton.Contains(screenPos))
                    {
                        _menu.PulseButton(_menu.NewRunButton);
                        _audio.Click();
                        RequestStart(StartRequest.Endless);
                    }
                    else if (_menu.PlayButton.Contains(screenPos))
                    {
                        _menu.PulseButton(_menu.PlayButton);
                        _audio.Click();
                        RequestStart(StartRequest.Endless);
                    }
                    else if (_menu.DailyButton.Contains(screenPos))
                    {
                        _menu.PulseButton(_menu.DailyButton);
                        _audio.Click();
                        OnMenuDailyPressed();
                    }
                    else if (_menu.WeeklyButton.Contains(screenPos))
                    {
                        _menu.PulseButton(_menu.WeeklyButton);
                        _audio.Click();
                        OnMenuWeeklyPressed();
                    }
                    else if (_menu.PuzzlesButton.Contains(screenPos))
                    {
                        _menu.PulseButton(_menu.PuzzlesButton);
                        _audio.Click();
                        OpenPuzzles();
                    }
                    else if (_menu.HowToButton.Contains(screenPos))
                    {
                        _menu.PulseButton(_menu.HowToButton);
                        _audio.Click();
                        _menu.ShowHowTo();
                    }
                    else if (_menu.SettingsButton.Contains(screenPos))
                    {
                        _menu.PulseButton(_menu.SettingsButton);
                        _audio.Click();
                        _menu.ShowSettings();
                    }
                    else if (_menu.ProfileButton.Contains(screenPos))
                    {
                        _menu.PulseButton(_menu.ProfileButton);
                        _audio.Click();
                        OpenProfile();
                    }
                    break;

                case BoomMenu.MenuPage.HowTo:
                    if (_menu.HowToCloseButton.Contains(screenPos)) OnMenuHowToClose();
                    break;

                case BoomMenu.MenuPage.Settings:
                    if (_menu.SoundButton.Contains(screenPos))
                    {
                        ToggleSound();
                        _menu.PulseButton(_menu.SoundButton);
                    }
                    else if (_menu.VibrationButton.Contains(screenPos))
                    {
                        ToggleVibration();
                        _menu.PulseButton(_menu.VibrationButton);
                    }
                    else if (_menu.EffectsButton.Contains(screenPos))
                    {
                        ToggleReduceFx();
                    }
                    else if (_menu.ExportButton.Contains(screenPos))
                    {
                        _telemetry.Event("stats_open", BoomTelemetry.Kv("events", _telemetry.Events.Length));
                        if (!Application.isBatchMode) _telemetry.OpenStatsFolder();
                        _menu.SetExportLabel(true);
                        _menu.PulseButton(_menu.ExportButton);
                        _audio.Click();
                    }
                    else if (_menu.ResetButton.Contains(screenPos))
                    {
                        OnMenuResetPressed();
                    }
                    else if (_menu.SettingsCloseButton.Contains(screenPos))
                    {
                        OnMenuSettingsClose();
                    }
                    break;

                case BoomMenu.MenuPage.Profile:
                    if (_menu.ProfileCloseButton.Contains(screenPos))
                    {
                        OnMenuProfileClose();
                    }
                    else
                    {
                        for (int i = 0; i < BoomThemes.Count; i++)
                        {
                            BoomHud.HudButton btn = _menu.ThemeButton(i);
                            if (btn != null && btn.Contains(screenPos))
                            {
                                OnThemePressed(i);
                                break;
                            }
                        }
                    }
                    break;

                case BoomMenu.MenuPage.Puzzles:
                    if (_menu.PuzzlesCloseButton.Contains(screenPos))
                    {
                        OnPuzzlesClose();
                    }
                    else
                    {
                        for (int i = 0; i < PuzzleMode.Count; i++)
                        {
                            BoomHud.HudButton chip = _menu.PuzzleButton(i);
                            if (chip != null && chip.Contains(screenPos))
                            {
                                OnPuzzlePressed(i);
                                break;
                            }
                        }
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ puzzles page

        /// <summary>Opens the PUZZLES page from the menu or straight from a puzzle-result overlay.</summary>
        private void OpenPuzzles()
        {
            if (_menu == null) return;
            if (_screen != AppScreen.Menu) ShowMainMenu();
            _menu.SetPuzzleNote("Tap an unlocked puzzle to play  \u2022  each clear unlocks the next");
            RefreshMenuData();
            _menu.ShowPuzzles();
            _telemetry.Event("puzzles_open", BoomTelemetry.Kv("stars", PuzzleTotalStars));
        }

        private void OnPuzzlesClose()
        {
            if (_menu == null || _menu.Page != BoomMenu.MenuPage.Puzzles) return;
            _menu.PulseButton(_menu.PuzzlesCloseButton);
            _audio.Click();
            _menu.ShowMain();
            RefreshMenuData();
        }

        private void OnPuzzlePressed(int index)
        {
            if (_menu == null || index < 0 || index >= PuzzleMode.Count) return;
            BoomHud.HudButton chip = _menu.PuzzleButton(index);
            if (!PuzzleMode.IsUnlocked(index, _puzzleStars))
            {
                _menu.PulseButton(chip);
                _menu.SetPuzzleNote("LOCKED  \u2022  Clear Puzzle " + index + " to unlock Puzzle " + (index + 1));
                _telemetry.Event("puzzle_locked", BoomTelemetry.Kv("index", index, "number", index + 1));
                return;
            }
            _menu.PulseButton(chip);
            _audio.Click();
            _telemetry.Event("puzzle_open", BoomTelemetry.Kv("index", index, "number", index + 1, "best_stars", _puzzleStars[index]));
            StartPuzzle(index);
        }

        private void OnMenuDailyPressed()
        {
            EnsureDailyRollover();
            if (DailyAttemptsLeft <= 0) return; // today's 3 tries are used: the button shows the countdown
            RequestStart(StartRequest.Daily);
        }

        private void OnMenuWeeklyPressed()
        {
            EnsureWeeklyRollover();
            if (WeeklyAttemptsLeft <= 0) return; // this week's 3 tries are used: the card shows the countdown
            RequestStart(StartRequest.Weekly);
        }

        private void OpenProfile()
        {
            RefreshMenuData();
            _menu.ShowProfile();
            _telemetry.Event("profile_open");
        }

        private void OnMenuProfileClose()
        {
            if (_menu == null || _menu.Page != BoomMenu.MenuPage.Profile) return;
            _menu.PulseButton(_menu.ProfileCloseButton);
            _audio.Click();
            _menu.ShowMain();
            RefreshMenuData();
        }

        private void OnThemePressed(int index)
        {
            if (_menu == null) return;
            if (!BoomThemes.IsUnlocked(index, UnlockedThemes))
            {
                // Locked: wiggle the chip and explain the requirement in the note line.
                _menu.PulseButton(_menu.ThemeButton(index));
                _menu.SetProfile(BuildProfileStats(), _recentScores.ToArray(), _achMask, _theme, UnlockedThemes,
                    "LOCKED  \u2022  " + BoomThemes.All[index].UnlockText, ChainRank.Line(_best));
                _telemetry.Event("theme_locked", BoomTelemetry.Kv("theme", BoomThemes.All[index].Name));
                return;
            }
            _menu.PulseButton(_menu.ThemeButton(index));
            if (index == _theme) return;
            _audio.Click();
            _theme = index;
            BoomThemes.Apply(index);
            SaveProfile();
            _telemetry.Event("theme", BoomTelemetry.Kv("theme", BoomThemes.All[index].Name));
            // Every widget caches its colours at build time, so rebuild the canvas and come back to PROFILE.
            RebuildCanvas();
            _menu.ShowProfile();
        }

        /// <summary>Rebuilds the whole canvas (colours / LITE mode are baked at build time) and returns to the menu.</summary>
        private void RebuildCanvas()
        {
            if (_canvasGo != null)
            {
                _canvasGo.SetActive(false);
                Destroy(_canvasGo);
                _canvasGo = null;
            }
            _hasSafeArea = false;
            BuildCanvas();
            _hud.SetBest(_best);
            _hud.SetSoundLabel(_soundOn);
            ShowMenuInternal(false, false); // rebuilding from the menu (theme / LITE) must keep a saved run
            RefreshMenuData();
            UpdateSafeArea();
        }

        private void ToggleReduceFx()
        {
            _reduceFx = !_reduceFx;
            BoomSettings.ReduceEffects = _reduceFx;
            SaveProfile();
            _audio.Click();
            _telemetry.Event("effects", BoomTelemetry.Kv("lite", _reduceFx));
            // Rebuild so the starfield, glows and menu particles all pick up LITE/FULL immediately.
            RebuildCanvas();
            _menu.ShowSettings();
        }

        private void OnMenuHowToClose()
        {
            if (_menu == null || _menu.Page != BoomMenu.MenuPage.HowTo) return;
            _menu.PulseButton(_menu.HowToCloseButton);
            _audio.Click();
            _menu.ShowMain();
            _telemetry.Event("howto_close");
        }

        private void OnMenuSettingsClose()
        {
            if (_menu == null || _menu.Page != BoomMenu.MenuPage.Settings) return;
            _menu.PulseButton(_menu.SettingsCloseButton);
            _audio.Click();
            _menu.SetResetConfirm(false);
            _menu.ShowMain();
        }

        private void OnMenuResetPressed()
        {
            if (!_menu.ResetConfirm)
            {
                _menu.SetResetConfirm(true);
                _menu.PulseButton(_menu.ResetButton);
                _audio.Click();
                return;
            }
            ResetProgress();
            _menu.SetResetConfirm(false);
            _menu.PulseButton(_menu.ResetButton);
            _audio.Click();
        }

        /// <summary>Clears scores, achievements, streaks, lifetime stats, recent runs and tips (keeps theme and settings).</summary>
        private void ResetProgress()
        {
            _best = 0;
            _bestLevel = 0;
            _games = 0;
            _runStartBest = 0;
            _achMask = 0;
            _lifetimeBoards = 0;
            _lifetimeBestChain = 0;
            _lifetimeBestStreak = 0;
            _lifetimeCleanBoards = 0;
            _lifetimeBestLevelNoRescue = 0;
            _lifetimeDailyFinished = 0;
            _lifetimeDailyBestStreak = 0;
            _dailyBestAllTime = 0;
            for (int i = 0; i < _puzzleStars.Length; i++) _puzzleStars[i] = 0;
            _puzzleSolvedRef = false;
            _recentScores.Clear();
            _dailyUsed = 0;
            _dailyBest = 0;
            _dailyStreak = 0;
            _dailyLastCounted = 0;
            _weeklyUsed = 0;
            _weeklyBest = 0;
            _weeklyKey = WeeklyChallenge.WeekKey(TodayDate);
            _bestPace.Clear();
            _runPace.Clear();
            ClearSavedRun();
            _hintsLeft = MaxFreeHints;
            _tipBombSeen = false;
            _tipStoneSeen = false;
            _tipStreakSeen = false;
            _pendingAchToasts.Clear();
            _hud.SetBest(0);
            _hud.SetScore(0, 0);
            RefreshMenuData();
            _telemetry.Event("reset_progress");
            SaveProfile();
        }

        private void ToggleSound()
        {
            _soundOn = !_soundOn;
            _audio.SetMuted(!_soundOn);
            if (_soundOn) _audio.Click();
            SaveProfile();
            _telemetry.Event("sound", BoomTelemetry.Kv("on", _soundOn));
            if (_menu != null) _menu.SetSound(_soundOn);
            if (_hud != null) _hud.SetSoundLabel(_soundOn);
        }

        private void ToggleVibration()
        {
            _vibrationOn = !_vibrationOn;
            SaveProfile();
            _telemetry.Event("vibration", BoomTelemetry.Kv("on", _vibrationOn));
            if (_menu != null) _menu.SetVibration(_vibrationOn);
            if (_vibrationOn) Vibrate(30);
        }

        /// <summary>Haptic feedback respecting the VIBRATION setting (Android/iOS; silent on desktop and batch).</summary>
        private void Vibrate(int milliseconds)
        {
            if (!_vibrationOn) return;
            BoomHaptics.Vibrate(milliseconds, true);
        }

        // ------------------------------------------------------------------ game pointer handling

        private void PauseGame()
        {
            if (_screen != AppScreen.Game || _busy || _hud.OverlayActive || _hud.AdActive) return;
            if (_session == null || _session.IsOver) return;

            _paused = true;
            _pressActive = false;
            _dragging = false;
            _pressCell = -1;
            _telemetry.Event("pause", BoomTelemetry.Kv("round", _round, "taps", _session.TapsUsed, "tutorial", _tutorialActive, "daily", _dailyMode,
                "puzzle", _puzzleMode, "puzzle_index", _puzzleIndex, "weekly", _weeklyMode, "week", _weeklyMode ? _weeklyKey : 0));
            int panelBest = _puzzleMode ? _best : Mathf.Max(_best, _score + _pending);
            string pauseLabel = null, pauseLevel = null, pauseTertiary = null;
            if (_puzzleMode)
            {
                pauseLabel = "Puzzle " + (_puzzleIndex + 1) + "  \u2022  leaving abandons the try";
                pauseLevel = "Puzzle " + (_puzzleIndex + 1);
                pauseTertiary = "RETRY";
            }
            else if (_weeklyMode)
            {
                pauseLabel = "Weekly Gauntlet  \u2022  leaving ends this try";
                pauseLevel = "Weekly " + _round + " / " + WeeklyChallenge.Boards;
            }
            _hud.ShowPause(_round, _score + _pending, _streak, panelBest, RescuesLeft, _soundOn, _dailyMode,
                pauseLabel, pauseLevel, pauseTertiary);
        }

        private void ResumeFromPause()
        {
            _paused = false;
            _hud.HideOverlay();
        }

        private void OnPointerDown(Vector2 screenPos)
        {
            if (_replaying)
            {
                FinishReplay(); // any tap skips the replay
                return;
            }
            if (_screen != AppScreen.Game) return;
            if (_hud != null && _hud.AdActive) return; // simulated ad on screen: ignore taps
            if (_hud.OverlayActive)
            {
                if (_hud.OverlayButton.Contains(screenPos))
                {
                    _hud.PulseButton(_hud.OverlayButton);
                    _audio.Click();
                    OnOverlayPrimary();
                    return;
                }
                if (_hud.OverlaySecondaryButton.Contains(screenPos))
                {
                    _hud.PulseButton(_hud.OverlaySecondaryButton);
                    _audio.Click();
                    OnOverlaySecondary();
                    return;
                }
                if (_hud.OverlayTertiaryButton.Contains(screenPos))
                {
                    _hud.PulseButton(_hud.OverlayTertiaryButton);
                    _audio.Click();
                    OnOverlayTertiary();
                    return;
                }
                if (_hud.OverlayShareButton.Contains(screenPos))
                {
                    _hud.PulseButton(_hud.OverlayShareButton);
                    _audio.Click();
                    OnOverlayShare();
                    return;
                }
                if (_hud.OverlaySoundButton.Contains(screenPos))
                {
                    ToggleSound();
                    _hud.PulseButton(_hud.OverlaySoundButton);
                }
                return;
            }

            if (_tutorialActive && _hud.TutorialSkipButton.Contains(screenPos))
            {
                _hud.PulseButton(_hud.TutorialSkipButton);
                _audio.Click();
                OnTutorialSkip();
                return;
            }
            if (_hud.PauseButton.Contains(screenPos)) { _hud.PulseButton(_hud.PauseButton); _audio.Click(); PauseGame(); return; }

            // During the tutorial the regular HUD helpers (zoom, hint) are ignored: only the
            // highlighted gem, PAUSE and the tutorial's own SKIP button react.
            if (!_tutorialActive)
            {
                if (_hud.ZoomInButton.Contains(screenPos)) { _hud.PulseButton(_hud.ZoomInButton); ZoomBy(1.4f); return; }
                if (_hud.ZoomOutButton.Contains(screenPos)) { _hud.PulseButton(_hud.ZoomOutButton); ZoomBy(1f / 1.4f); return; }
                if (_hud.HintButton.Contains(screenPos))
                {
                    if (!HintsAllowed) return; // dimmed "NO HINTS" in Daily / Weekly
                    _hud.PulseButton(_hud.HintButton);
                    OnHint();
                    return;
                }
            }

            if (_busy || _session == null || _session.IsOver || _board == null) return;

            // Press somewhere on the board area: it becomes a tap on release unless it turns into a drag.
            _pressActive = true;
            _dragging = false;
            _pressScreen = screenPos;
            _panAtPress = _pan;
            _pressCell = CellAtScreen(screenPos);
        }

        private void OnPointerMove(Vector2 screenPos)
        {
            if (!_pressActive) return;
            if (_hud != null && _hud.AdActive) return;
            if (!_dragging)
            {
                if ((screenPos - _pressScreen).sqrMagnitude <= DragThresholdPx * DragThresholdPx) return;
                _dragging = true;
            }
            if (_zoom > 1.001f)
            {
                float canvasPerPixel = _canvasRect.rect.width / Mathf.Max(1f, Screen.width);
                Vector2 delta = (screenPos - _pressScreen) * canvasPerPixel;
                _pan = ClampPan(_panAtPress + delta, _zoom);
                _boardHolder.anchoredPosition = _pan;
            }
        }

        private void OnPointerUp(Vector2 screenPos)
        {
            if (!_pressActive) return;
            if (_hud != null && _hud.AdActive)
            {
                _pressActive = false;
                _dragging = false;
                _pressCell = -1;
                return;
            }
            _pressActive = false;
            bool wasDrag = _dragging;
            _dragging = false;
            int cell = _pressCell;
            _pressCell = -1;
            if (wasDrag) return; // it was a pan, not a tap
            if (cell < 0) return;
            if (_busy || _session == null || _session.IsOver) return;
            OnCellTap(cell);
        }

        private int CellAtScreen(Vector2 screenPos)
        {
            if (_board == null) return -1;
            RectTransform boardRect = (RectTransform)_board.transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, screenPos, null, out Vector2 local)) return -1;
            int cell = _board.CellAtBoardPosition(local);
            if (cell < 0) return -1;
            if (_session.RemainingAt(cell) <= 0) return -1; // stone or already burst
            return cell;
        }

        /// <summary>Test seam: a full press + release at one screen position (same path as real taps).</summary>
        public void PressAt(Vector2 screenPosition)
        {
            if (_confirm != null && _confirm.Visible)
            {
                OnConfirmPointerDown(screenPosition);
                return;
            }
            if (_screen == AppScreen.Menu)
            {
                OnMenuPointerDown(screenPosition);
                return;
            }
            OnPointerDown(screenPosition);
            OnPointerUp(screenPosition);
        }

        /// <summary>Test seam: press, drag to another screen position and release.</summary>
        public void DragFromTo(Vector2 fromScreen, Vector2 toScreen)
        {
            OnPointerDown(fromScreen);
            OnPointerMove(Vector2.Lerp(fromScreen, toScreen, 0.5f));
            OnPointerMove(toScreen);
            OnPointerUp(toScreen);
        }

        /// <summary>Test seam: the Escape key (pause / resume / close page).</summary>
        public void PressEscapeForTests()
        {
            HandleEscape();
        }

        // ------------------------------------------------------------------ zoom & pan

        public void ZoomBy(float factor)
        {
            float target = Mathf.Clamp(_zoomTarget * factor, 1f, MaxZoom);
            if (Mathf.Abs(target - _zoom) < 0.0005f && Mathf.Abs(target - _zoomTarget) < 0.0005f)
            {
                if (target <= 1.0001f) SnapPanToZero();
                return;
            }
            _zoomTarget = target;
            if (!isActiveAndEnabled) return;
            if (_zoomCo != null) StopCoroutine(_zoomCo);
            _zoomCo = StartCoroutine(ZoomCo());
        }

        private IEnumerator ZoomCo()
        {
            float from = _zoom;
            float to = _zoomTarget;
            Vector2 panFrom = _pan;
            bool resetPan = to <= 1.0001f; // zooming all the way out only: bring the board back to the centre
            yield return UiKit.Tween(0.14f, k =>
            {
                _zoom = Mathf.LerpUnclamped(from, to, k);
                if (resetPan) _pan = Vector2.LerpUnclamped(panFrom, Vector2.zero, k);
                ApplyView();
            }, UiKit.EaseOutCubic);
            _zoom = to;
            if (resetPan) _pan = Vector2.zero;
            ApplyView();
            _zoomCo = null;
        }

        private void SnapPanToZero()
        {
            _pan = Vector2.zero;
            ApplyView();
        }

        private void ResetView()
        {
            _zoom = 1f;
            _zoomTarget = 1f;
            _pan = Vector2.zero;
            ApplyView();
        }

        private void ApplyView()
        {
            if (_boardHolder == null) return;
            _zoom = Mathf.Clamp(_zoom, 1f, MaxZoom);
            _zoomTarget = Mathf.Clamp(_zoomTarget, 1f, MaxZoom);
            // While a zoom-in tween is still running the pan limit follows the target zoom, so a
            // pinch/pan that arrives early is not clamped away by the smaller current zoom.
            _pan = ClampPan(_pan, Mathf.Max(_zoom, _zoomTarget));
            _boardHolder.localScale = new Vector3(_zoom, _zoom, 1f);
            _boardHolder.anchoredPosition = _pan;
        }

        private Vector2 ClampPan(Vector2 pan, float zoom)
        {
            if (zoom <= 1.0001f || _canvasRect == null) return Vector2.zero;
            float halfW = _canvasRect.rect.width * 0.5f;
            float halfH = _canvasRect.rect.height * 0.5f;
            // Board content is about 1000 x 1000 units at zoom 1 (centred). Allow panning until only a
            // strip stays visible near the edges, but never drag the board away entirely.
            float limitX = Mathf.Max(0f, 500f * zoom - Mathf.Max(60f, halfW - 60f));
            float limitY = Mathf.Max(0f, 500f * zoom - Mathf.Max(80f, halfH - 300f));
            return new Vector2(Mathf.Clamp(pan.x, -limitX, limitX), Mathf.Clamp(pan.y, -limitY, limitY));
        }

        // ------------------------------------------------------------------ hint / taps

        private void ClearHintState()
        {
            _hintCell = -1;
            if (_board != null) _board.ClearHint();
            _hud.SetHintText("");
        }

        private void OnHint()
        {
            if (!HintsAllowed) return; // Daily / Weekly are hint-free competitions
            if (_busy || _paused || _tutorialActive || _session == null || _session.IsOver || _board == null) return;
            if (_hud == null || _hud.AdActive || _adPending || _hintAdPending) return;

            if (_hintsLeft > 0)
            {
                _hintsLeft = Mathf.Max(0, _hintsLeft - 1);
                UpdateHintHud();
                ShowHintNow(false);
                SaveRunState();
                return;
            }

            // All free hints are spent: the simulated rewarded ad grants one more hint.
            _hintAdPending = true;
            _adPending = true;
            _telemetry.Event("hint_ad", BoomTelemetry.Kv("round", _round, "puzzle", _puzzleMode));
            float seconds = SaveEnabled ? 1.8f : 0.25f;
            _hud.PlaySimulatedAd(seconds, OnAdFinished);
        }

        /// <summary>Shows the current hint on the board (free hint or after the simulated hint ad).</summary>
        private void ShowHintNow(bool viaAd)
        {
            if (_session == null || _session.IsOver || _board == null) return;
            int cell = _session.GetHint(out int optimalTaps);
            if (cell < 0) return;

            _hintCell = cell;
            _boardHintUsed = true;
            _board.ShowHint(cell);
            _audio.Hint();
            _hud.SetHintText("HINT  \u2022  keep tapping the glowing gem  \u2022  optimal: " + optimalTaps + " taps");
            _telemetry.Event("hint", BoomTelemetry.Kv("round", _round, "optimal", optimalTaps, "free_left", _hintsLeft,
                "ad", viaAd, "puzzle", _puzzleMode));
            RefreshHudInfo();
        }

        private void OnCellTap(int cell)
        {
            if (_busy || _session == null || _session.IsOver) return;

            // Guided tutorial: only the highlighted gem counts; anything else wiggles the arrow.
            if (_tutorialActive)
            {
                if (_tutorialStep >= 2) return;
                if (cell != _tutorialTarget)
                {
                    if (_board != null) _board.NudgeTutorialMarker();
                    return;
                }
            }

            TapOutcome outcome = _session.Tap(cell);
            if (outcome == null) return;

            // Snapshot the board state just before a new best chain so GAME OVER can replay it.
            if (outcome.TappedBurst && outcome.ChainCount > _runBestChain)
            {
                _bestChainLevel = _level;
                _bestChainTapCell = cell;
                _bestChainRound = _round;
                _bestChainPriorTaps.Clear();
                _bestChainPriorTaps.AddRange(_boardTaps);
            }
            _boardTaps.Add(cell);
            _runTaps++;
            if (outcome.ChainCount > _runBestChain) _runBestChain = outcome.ChainCount;

            // Persist right after every tap that does not clear the board - including the final
            // out-of-taps tap. The snapshot then replays the spent tap on CONTINUE and reopens the
            // rescue / game-over offer instead of refunding it. A clearing tap is saved by the
            // next round (LoadRound), once its points and streak are banked.
            if (!outcome.Solved) SaveRunState();

            if (_tutorialActive)
            {
                if (_tutorialStep == 0)
                {
                    _tutorialStep = 1;
                    ShowTutorialStep(1);
                    _telemetry.Event("tutorial_step", BoomTelemetry.Kv("step", 1, "cell", cell));
                }
                else if (_tutorialStep == 1)
                {
                    _tutorialStep = 2;
                    _tutorialTarget = -1;
                    if (_board != null) _board.HideTutorialMarker();
                    ShowTutorialStep(2);
                    _tutorialResolvePending = outcome.Solved;
                    _telemetry.Event("tutorial_step", BoomTelemetry.Kv("step", 2, "cell", cell, "solved", outcome.Solved));
                }
            }

            // Hint ring: keep it while the player keeps hitting the hinted gem; clear on a burst
            // or when another gem was tapped.
            if (_hintCell >= 0)
            {
                if (outcome.TappedBurst || outcome.TappedCell != _hintCell) ClearHintState();
                else _hud.SetHintText("");
            }

            // Scoring: burst points plus, on the clearing tap, the clear bonus multiplied by the streak (capped at ×5).
            int gained = outcome.PointsGained;
            int streakMultiplier = BoomSession.StreakMultiplier(_streak);
            if (outcome.Solved && streakMultiplier > 1) gained += outcome.ClearBonus * (streakMultiplier - 1);
            if (gained > 0)
            {
                _pending += gained;
                _board.ShowPointsPopup(outcome.TappedCell, gained, outcome.Solved || outcome.ChainCount >= 3 || outcome.MaxWave >= 3);
            }
            RefreshScoreHud();

            if (!outcome.TappedBurst)
            {
                _audio.Tick(outcome.TappedNewValue);
                _board.PlayQuickHit(outcome.TappedCell, outcome.TappedNewValue);
                _hud.SetTaps(outcome.TapsUsed, _session.TapBudget);
                if (outcome.OutOfTaps)
                {
                    _busy = true;
                    StartCoroutine(FailSequence(0.26f));
                }
                return;
            }

            if (_tipActive && cell == _tipCell) HideTip(); // the tip gem just burst and the card did its job
            if (outcome.ChainCount >= 10) Vibrate(40);
            else if (outcome.ChainCount >= 5) Vibrate(24);
            else Vibrate(14);
            _busy = true;
            StartCoroutine(CascadeSequence(outcome));
        }

        // ------------------------------------------------------------------ one bursting tap / board clear

        private IEnumerator CascadeSequence(TapOutcome outcome)
        {
            _audio.Tick(1);
            _hud.SetTaps(outcome.TapsUsed, _session.TapBudget);
            ClearHintState();

            yield return _board.PlayCascade(outcome, OnWaveBurst);

            // A big chain that did NOT clear the board gets the floating CHAIN xN banner; the
            // clearing tap shows the LEVEL CLEAR banner instead.
            if (!outcome.Solved && outcome.ChainCount >= 3) _board.ShowChainBanner(outcome.ChainCount);

            if (outcome.Solved)
            {
                // Bank the board: pending points become score, the streak grows (unless a rescue was
                // needed on this board) and the clear banner rolls up the result.
                int multiplier = BoomSession.StreakMultiplier(_streak); // capped at ×5; applied to this board's clear bonus
                int levelPoints = _pending;
                _score += _pending;
                _pending = 0;
                _runBoardsCleared++;
                if (_rescueUsedOnBoard) _streak = 0;
                else _streak++;

                // Lifetime counters for achievements / profile.
                _lifetimeBoards++;
                if (outcome.ChainCount > _lifetimeBestChain) _lifetimeBestChain = outcome.ChainCount;
                if (_streak > _lifetimeBestStreak) _lifetimeBestStreak = _streak;
                if (!_boardHintUsed && !_rescueUsedOnBoard) _lifetimeCleanBoards++;

                if (_puzzleMode)
                {
                    // Puzzle: stars come from taps used vs par; the lifetime best score is untouched.
                    RefreshScoreHud();
                    RefreshHudInfo();
                    int stars = PuzzleMode.StarsForTaps(_level, outcome.TapsUsed, _boardHintUsed);
                    int par = PuzzleMode.ParTaps(_level);
                    _telemetry.Event("puzzle_solved", BoomTelemetry.Kv("index", _puzzleIndex, "number", _puzzleIndex + 1, "taps", outcome.TapsUsed,
                        "par", par, "budget", _session.TapBudget, "stars", stars, "chain", outcome.ChainCount, "hint", _boardHintUsed,
                        "sec", Time.unscaledTime - _boardStartTime));
                    _board.ShowPuzzleBanner(stars, outcome.TapsUsed, par);
                    _audio.Win();
                    Vibrate(stars >= 3 ? 46 : 26);
                    CheckAchievements();
                    FlushAchievementToasts();
                    yield return UiKit.WaitSeconds(1.06f); // let all three stars pop before the result panel
                    if (_board == null) yield break;
                    _busy = false;
                    ShowPuzzleResult(true);
                    yield break;
                }

                // Best-run pace: cumulative banked score after every cleared board of this run.
                _runPace.Add(_score);
                int bestBefore = _best;
                bool newBestLive = _score > _best;
                if (newBestLive)
                {
                    _best = _score;
                    CopyRunPaceToBest();
                }
                SaveProfile();
                RefreshScoreHud();
                RefreshHudInfo();
                _telemetry.Event("board_clear", BoomTelemetry.Kv("round", _round, "cells", _level.CellCount, "taps", outcome.TapsUsed,
                    "budget", _session.TapBudget, "sec", Time.unscaledTime - _boardStartTime, "hint", _boardHintUsed,
                    "rescued", _rescueUsedOnBoard, "points", levelPoints, "streak", _streak, "banner_mult", multiplier,
                    "new_best", newBestLive, "chain", outcome.ChainCount, "daily", _dailyMode,
                    "weekly", _weeklyMode, "week", _weeklyMode ? _weeklyKey : 0));

                // Chain Rank: crossing a lifetime-best threshold is a celebration toast (the rank
                // is derived from the best score, so it can never drop on a later run).
                int rankUp = newBestLive ? ChainRank.RankUpIndex(bestBefore, _best) : -1;
                if (rankUp >= 0)
                {
                    if (!_tutorialActive && !_tutorialResolvePending) _hud.ShowToast(ChainRank.RankUpTitle(rankUp), ChainRank.RankUpDetail(rankUp));
                    _telemetry.Event("rank_up", BoomTelemetry.Kv("index", rankUp, "rank", ChainRank.Names[rankUp], "from", bestBefore, "best", _best,
                        "round", _round, "daily", _dailyMode, "weekly", _weeklyMode));
                }

                string clearTag = !_boardHintUsed && outcome.TapsUsed <= _level.PlannedTaps && _streak <= 2 && outcome.ChainCount < 12 ? "PAR!" : null;
                _board.ShowClearBanner(levelPoints, multiplier, outcome.ChainCount, clearTag);
                _audio.Win();
                Vibrate(rankUp >= 0 ? 60 : (_streak >= 2 ? 28 : 18));
                if (!_tutorialActive) MaybeShowStreakTip();
                CheckAchievements();
                FlushAchievementToasts();
                yield return UiKit.WaitSeconds(0.92f); // let the full roll-up banner play before the next board drops
                if (_board == null) yield break;
                if (_weeklyMode && _round >= WeeklyChallenge.Boards)
                {
                    // Gauntlet complete: all five boards cleared, settle the weekly run on the game-over panel.
                    _weeklyCompleted = true;
                    _busy = false;
                    _runEndCause = "gauntlet_cleared";
                    ShowGameOverPanel();
                    yield break;
                }
                _nextRoundPending = true; // the next board drops in on the next frame
                yield break;
            }

            if (outcome.OutOfTaps)
            {
                _busy = false;
                _audio.Fail();
                yield return UiKit.WaitSeconds(0.18f);
                if (_board == null) yield break;
                ShowFailOverlay();
                yield break;
            }

            _busy = false;
        }

        private void OnWaveBurst(int wave, int burstsInWave, bool bombInWave)
        {
            _audio.Burst(wave, burstsInWave, bombInWave);
            if (bombInWave) Vibrate(36);
        }

        private IEnumerator FailSequence(float delay)
        {
            yield return UiKit.WaitSeconds(delay);
            if (_board == null) yield break;
            _busy = false;
            _audio.Fail();
            ShowFailOverlay();
        }

        // ------------------------------------------------------------------ puzzle results (stars / fail)

        /// <summary>Logs the end of the current puzzle attempt exactly once (solved, failed or abandoned).</summary>
        private void LogPuzzleEndIfNeeded(bool solved, string cause)
        {
            if (!_puzzleMode || _puzzleEndLogged) return;
            _puzzleEndLogged = true;
            _runLogged = true;
            if (_session != null && _puzzleEarnedStars <= 0 && !solved)
            {
                _puzzleTapsUsed = _session.TapsUsed;
                if (_level != null)
                {
                    _puzzlePar = PuzzleMode.ParTaps(_level);
                    _puzzleBudget = _level.TapBudget;
                }
            }
            if (_puzzleBestStars <= 0 && _puzzleIndex >= 0 && _puzzleIndex < _puzzleStars.Length) _puzzleBestStars = _puzzleStars[_puzzleIndex];
            _telemetry.Event("puzzle_end", BoomTelemetry.Kv("index", _puzzleIndex, "number", _puzzleIndex + 1, "solved", solved, "cause", cause,
                "stars", _puzzleEarnedStars, "best_stars", _puzzleBestStars, "new_best_stars", _puzzleNewBestStars,
                "taps", _puzzleTapsUsed, "par", _puzzlePar, "budget", _puzzleBudget, "total_stars", PuzzleTotalStars,
                "sec", Time.unscaledTime - _runStartTime));
        }

        /// <summary>Banks the puzzle result (best stars kept) and shows the star panel (solved or out of taps).</summary>
        private void ShowPuzzleResult(bool solved)
        {
            _busy = false;
            HideTip();
            _puzzleSolvedRef = solved;
            _puzzleTapsUsed = _session != null ? _session.TapsUsed : 0;
            _puzzlePar = PuzzleMode.ParTaps(_level);
            _puzzleTwoStar = PuzzleMode.TwoStarTaps(_level);
            _puzzleBudget = _level != null ? _level.TapBudget : 0;
            int earned = solved ? PuzzleMode.StarsForTaps(_level, _puzzleTapsUsed, _boardHintUsed) : 0;
            int prevBest = _puzzleIndex >= 0 && _puzzleIndex < _puzzleStars.Length ? _puzzleStars[_puzzleIndex] : 0;
            int merged = PuzzleMode.MergeStars(prevBest, earned);
            _puzzleEarnedStars = earned;
            _puzzleBestStars = merged;
            _puzzleNewBestStars = earned > prevBest;
            if (_puzzleIndex >= 0 && _puzzleIndex < _puzzleStars.Length) _puzzleStars[_puzzleIndex] = merged;
            SaveProfile();
            LogPuzzleEndIfNeeded(solved, solved ? "solved" : "out_of_taps");
            int total = PuzzleTotalStars;
            bool nextExists = _puzzleIndex + 1 < PuzzleMode.Count && PuzzleMode.IsUnlocked(_puzzleIndex + 1, _puzzleStars);
            CheckAchievements();
            FlushAchievementToasts();
            RefreshMenuData();
            _hud.ShowPuzzleResult(_puzzleIndex, solved, earned, merged, _puzzleNewBestStars && solved, _puzzleTapsUsed, _puzzlePar, _puzzleTwoStar,
                _puzzleBudget, total, PuzzleMode.MaxStars, nextExists);
            if (solved && _puzzleNewBestStars && earned >= 2) _hud.PlayCelebration();
            Vibrate(solved ? (earned >= 3 ? 60 : 36) : 24);
        }

        // ------------------------------------------------------------------ out of taps: rescue or game over

        private bool CanOfferRescue
        {
            get { return _rescuesUsed < MaxStandardRescues || !_bonusRescueUsed; }
        }

        private void ShowFailOverlay()
        {
            _autoPausePending = false;
            if (_puzzleMode)
            {
                // Puzzles never offer a rescue: out of taps shows the result panel with 0 stars.
                _telemetry.Event("puzzle_fail", BoomTelemetry.Kv("index", _puzzleIndex, "number", _puzzleIndex + 1, "taps", _session.TapsUsed,
                    "budget", _session.TapBudget, "sec", Time.unscaledTime - _boardStartTime, "alive", _session.AliveCount, "hint", _boardHintUsed));
                _pending = 0; // unfinished board points are forfeited, score does not matter for stars
                ShowPuzzleResult(false);
                return;
            }
            _telemetry.Event("board_fail", BoomTelemetry.Kv("round", _round, "cells", _level.CellCount, "taps", _session.TapsUsed,
                "budget", _session.TapBudget, "sec", Time.unscaledTime - _boardStartTime, "alive", _session.AliveCount,
                "pending_lost", _pending, "hint", _boardHintUsed, "rescued", _rescueUsedOnBoard, "streak", _streak, "daily", _dailyMode,
                "weekly", _weeklyMode, "week", _weeklyMode ? _weeklyKey : 0));

            if (_dailyMode)
            {
                // Daily Challenge is a fair 3-try sprint: the run ends here, no rescue ads.
                _runEndCause = "out_of_taps";
                ShowGameOverPanel();
                return;
            }
            if (_weeklyMode)
            {
                // Weekly Gauntlet is a fair 3-try, 5-board run: no rescue ads, the attempt ends here.
                _runEndCause = "out_of_taps";
                ShowGameOverPanel();
                return;
            }

            if (CanOfferRescue)
            {
                _runRescuesOffered++;
                bool bonus = _rescuesUsed >= MaxStandardRescues;
                string tag = bonus ? "Bonus rescue" : "Rescue " + (_rescuesUsed + 1) + " / " + MaxStandardRescues;
                _telemetry.Event("rescue_offer", BoomTelemetry.Kv("round", _round, "index", _runRescuesOffered, "bonus", bonus,
                    "alive", _session.AliveCount, "pending_lost_if_end", _pending, "taps_grant", _level.RescueTaps));
                _hud.ShowRescue(_session.TapsUsed, _session.TapBudget, _session.AliveCount,
                    _score + _pending, _level.RescueTaps, tag);
                return;
            }
            _runEndCause = "out_of_taps";
            ShowGameOverPanel();
        }

        private void OnOverlayPrimary()
        {
            if (_hud.Overlay == BoomHud.OverlayKind.Rescue)
            {
                if (_adPending) return;
                _adPending = true;
                _telemetry.Event("rescue_ad", BoomTelemetry.Kv("round", _round, "index", _runRescuesOffered));
                float seconds = SaveEnabled ? 1.8f : 0.25f; // the simulated ad is short in batch mode (tests)
                _hud.PlaySimulatedAd(seconds, OnAdFinished);
            }
            else if (_hud.Overlay == BoomHud.OverlayKind.GameOver)
            {
                if (_weeklyMode)
                {
                    // Weekly Gauntlet: next try while this week's 3 attempts last, otherwise back to endless.
                    if (WeeklyAttemptsLeft > 0) StartWeeklyRun();
                    else StartRunFromUi();
                }
                else if (_dailyMode)
                {
                    // Daily: next try while today's 3 attempts last, otherwise back to the classic run.
                    if (DailyAttemptsLeft > 0) StartDailyRun();
                    else StartRunFromUi();
                }
                else
                {
                    StartRunFromUi();
                }
            }
            else if (_hud.Overlay == BoomHud.OverlayKind.Puzzle)
            {
                if (_puzzleSolvedRef)
                {
                    if (_puzzleIndex + 1 < PuzzleMode.Count && PuzzleMode.IsUnlocked(_puzzleIndex + 1, _puzzleStars)) StartPuzzle(_puzzleIndex + 1);
                    else OpenPuzzles();
                }
                else
                {
                    StartPuzzle(_puzzleIndex); // RETRY PUZZLE
                }
            }
            else if (_hud.Overlay == BoomHud.OverlayKind.Pause)
            {
                ResumeFromPause();
            }
        }

        private void OnOverlaySecondary()
        {
            if (_hud.Overlay == BoomHud.OverlayKind.Rescue)
            {
                _telemetry.Event("rescue_decline", BoomTelemetry.Kv("round", _round, "index", _runRescuesOffered, "score", _score, "pending_lost", _pending));
                _runEndCause = "end_run";
                ShowGameOverPanel();
            }
            else if (_hud.Overlay == BoomHud.OverlayKind.GameOver)
            {
                ShowMainMenu();
            }
            else if (_hud.Overlay == BoomHud.OverlayKind.Puzzle)
            {
                bool nextExists = _puzzleIndex + 1 < PuzzleMode.Count && PuzzleMode.IsUnlocked(_puzzleIndex + 1, _puzzleStars);
                if (_puzzleSolvedRef && !nextExists) ShowMainMenu(); // last puzzle solved: secondary says MAIN MENU
                else OpenPuzzles();
            }
            else if (_hud.Overlay == BoomHud.OverlayKind.Pause)
            {
                ShowMainMenu();
            }
        }

        private void OnOverlayTertiary()
        {
            if (_hud.Overlay == BoomHud.OverlayKind.Pause)
            {
                if (_puzzleMode) StartPuzzle(_puzzleIndex);
                else RequestStart(StartRequest.Endless); // NEW RUN: asks before discarding a saved run
            }
            else if (_hud.Overlay == BoomHud.OverlayKind.GameOver) StartReplay();
        }

        /// <summary>SHARE on the game-over / puzzle-result panel: native Android share sheet, clipboard elsewhere.</summary>
        private void OnOverlayShare()
        {
            string text;
            if (_puzzleMode && _puzzleSolvedRef)
                text = PuzzleMode.ShareText(_puzzleIndex, _puzzleEarnedStars, _puzzleTapsUsed, _puzzlePar, PuzzleTotalStars);
            else if (_weeklyMode)
                text = WeeklyChallenge.ShareText(_weeklyKey, _score, _runBoardsCleared, _runBestChain, Mathf.Max(1, _weeklyUsed));
            else if (_dailyMode)
                text = DailyChallenge.ShareText(_dailyDateKey, _score, _round, _runBestChain, Mathf.Max(1, _dailyUsed), DailyStreakAlive);
            else
                text = RunShare.Text(_score, _round, _runBoardsCleared, _runBestChain);
            LastShareText = text;
            bool native = BoomShare.Share(text, "Share Chainoku");
            _telemetry.Event("share", BoomTelemetry.Kv("daily", _dailyMode, "weekly", _weeklyMode, "week", _weeklyMode ? _weeklyKey : 0,
                "puzzle", _puzzleMode, "puzzle_index", _puzzleIndex, "round", _round, "score", _score, "best_chain", _runBestChain,
                "stars", _puzzleEarnedStars));
            _hud.ShowToast("SHARE READY", native ? "Pick an app to share your run" : "Result copied to clipboard");
        }

        // ------------------------------------------------------------------ best-chain replay

        /// <summary>
        /// Rebuilds the board on which the run's best chain happened, fast-forwards the taps that
        /// came before it (no animations), then plays that final tap in full - a deterministic clip
        /// the player can screen-record right from the game-over panel.
        /// </summary>
        private void StartReplay()
        {
            if (_replaying) return;
            if (_bestChainLevel == null || _bestChainTapCell < 0 || _runBestChain < 2) return;
            _replaying = true;
            _paused = false;
            _hud.HideReplayEndCard();
            _hud.HideOverlay();
            _hud.ClearToasts();
            _hud.HideTutorialCard();
            _hud.SetHintText("");
            _hud.SetLevel(_bestChainRound, _dailyMode);
            _hud.SetScore(_score, 0);
            _hud.SetBest(_best);
            _hud.SetSpecialRule(string.Empty);

            ResetView();
            DestroyBoard();
            _level = _bestChainLevel;
            _session = new BoomSession(_level);
            for (int i = 0; i < _bestChainPriorTaps.Count; i++) _session.Tap(_bestChainPriorTaps[i]);

            RectTransform boardRect = UiKit.Rect("Board", _boardHolder);
            boardRect.AnchorStretch();
            _board = boardRect.gameObject.AddComponent<BoomBoardView>();
            _board.Build(_level);
            _board.SyncSilent(_session);
            _hud.SetTaps(_bestChainPriorTaps.Count, Mathf.Max(1, _level.TapBudget));
            _hud.ShowTutorialCard("REPLAY  •  BEST CHAIN ×" + _runBestChain, "Round " + _bestChainRound + "  —  tap to skip", false);
            _telemetry.Event("replay", BoomTelemetry.Kv("round", _bestChainRound, "chain", _runBestChain, "prior_taps", _bestChainPriorTaps.Count));
            if (_replayCo != null) StopCoroutine(_replayCo);
            _replayCo = StartCoroutine(ReplayCo());
        }

        private IEnumerator ReplayCo()
        {
            yield return UiKit.WaitSeconds(0.95f); // board drop-in and gem pop
            if (!_replaying || _board == null || _session == null)
            {
                _replayCo = null;
                yield break;
            }
            TapOutcome outcome = _session.Tap(_bestChainTapCell);
            if (outcome == null)
            {
                _replayCo = null;
                FinishReplay();
                yield break;
            }
            _hud.SetTaps(outcome.TapsUsed, _session.TapBudget);
            yield return _board.PlayCascade(outcome, OnWaveBurst);
            if (!_replaying)
            {
                _replayCo = null;
                yield break;
            }
            if (outcome.ChainCount >= 3) _board.ShowChainBanner(outcome.ChainCount);
            _audio.Chain();
            Vibrate(outcome.ChainCount >= 10 ? 45 : 22);
            yield return UiKit.WaitSeconds(1.45f);
            if (!_replaying)
            {
                _replayCo = null;
                yield break;
            }
            // Clip-friendly end card: clean logo/title/score frame the player can screen-record for TikTok/Shorts.
            _hud.HideTutorialCard();
            _hud.ShowReplayEndCard("BEST CHAIN ×" + _runBestChain,
                "ROUND " + _bestChainRound + "  •  " + _runBestChain + " GEMS IN ONE TAP",
                "SCORE " + Mathf.Max(0, _score).ToString("N0", CultureInfo.InvariantCulture));
            yield return UiKit.WaitSeconds(1.55f);
            _replayCo = null;
            FinishReplay();
        }

        /// <summary>Leaves the replay (finished or skipped by a tap / Escape) and shows the game-over panel again.</summary>
        private void FinishReplay()
        {
            if (!_replaying) return;
            _replaying = false;
            if (_replayCo != null)
            {
                StopCoroutine(_replayCo);
                _replayCo = null;
            }
            _hud.HideReplayEndCard();
            _hud.HideTutorialCard();
            _hud.SetLevel(_round, _dailyMode);
            _hud.SetScore(_score, 0);
            _hud.SetBest(_best);
            _hud.SetSpecialRule(string.Empty);
            ShowGameOverOverlayAgain();
        }

        private void OnAdFinished()
        {
            _adPending = false;
            if (_hintAdPending)
            {
                _hintAdPending = false;
                if (_screen == AppScreen.Game && _session != null && !_session.IsOver && _board != null)
                {
                    ShowHintNow(true);
                    SaveRunState();
                }
                return;
            }
            if (_hud.Overlay == BoomHud.OverlayKind.Rescue) GrantRescue();
        }

        private void GrantRescue()
        {
            if (_session == null || _session.IsSolved)
            {
                _hud.HideOverlay();
                return;
            }

            bool bonus = _rescuesUsed >= MaxStandardRescues;
            if (bonus) _bonusRescueUsed = true;
            else _rescuesUsed++;

            _session.GrantExtraTaps(_level.RescueTaps);
            _rescueUsedOnBoard = true;
            _streak = 0; // a rescue breaks the streak
            _telemetry.Event("rescue_grant", BoomTelemetry.Kv("round", _round, "std_used", _rescuesUsed, "bonus_used", _bonusRescueUsed,
                "taps_granted", _level.RescueTaps, "budget", _session.TapBudget, "used", _session.TapsUsed));
            _autoPausePending = false;

            _hud.HideOverlay();
            _hud.SetTaps(_session.TapsUsed, _session.TapBudget);
            RefreshScoreHud();
            _busy = false;
            SaveRunState();
        }

        private void ShowGameOverPanel()
        {
            HideTip();
            _pending = 0; // points of the unfinished board are forfeited
            _streak = 0;
            _paused = false;
            ClearSavedRun(); // the run is settled: nothing to resume any more
            _games++;
            if (_round > _bestLevel) _bestLevel = _round;
            bool allTimeNewBest = _score > _runStartBest;
            SaveProfile();
            RefreshScoreHud();
            _runEndCause = string.IsNullOrEmpty(_runEndCause) ? "out_of_taps" : _runEndCause;
            LogRunEndIfNeeded(_runEndCause); // logs run_end, stores the recent score, ends the Daily attempt

            bool dailyNewBest = _dailyMode && _score > _dailyStartBest;
            bool weeklyNewBest = _weeklyMode && _score > _weeklyStartBest;
            _gameOverCelebrate = _weeklyMode ? weeklyNewBest : (_dailyMode ? dailyNewBest : allTimeNewBest);
            _gameOverNewBest = _gameOverCelebrate;
            _gameOverPanelBest = _weeklyMode ? _weeklyBest : (_dailyMode ? _dailyBest : _best);
            _gameOverTitle = _weeklyMode ? (_weeklyCompleted ? "GAUNTLET CLEARED" : "WEEKLY DONE") : (_dailyMode ? "DAILY DONE" : null);
            _gameOverReplayChain = _runBestChain >= 2 && _bestChainLevel != null && _bestChainTapCell >= 0 ? _runBestChain : 0;
            _gameOverRankLine = ChainRank.Line(_best);
            _gameOverRankProgress = ChainRank.Progress(_best);
            if (_weeklyMode)
            {
                int left = WeeklyAttemptsLeft;
                _gameOverPrimaryLabel = left > 0 ? "NEXT TRY  \u2022  " + left + " LEFT" : "PLAY ENDLESS";
            }
            else if (_dailyMode)
            {
                int left = DailyAttemptsLeft;
                _gameOverPrimaryLabel = left > 0 ? "NEXT TRY  \u2022  " + left + " LEFT" : "PLAY ENDLESS";
            }
            else
            {
                _gameOverPrimaryLabel = null;
            }
            LastGameOver = new GameOverSnapshot
            {
                Score = _score, Level = _round, BoardsCleared = _runBoardsCleared, BestChain = _runBestChain, ReplayChain = _gameOverReplayChain
            };

            CheckAchievements();
            SaveProfile();
            RefreshMenuData();
            _hud.ShowGameOver(_score, _gameOverPanelBest, _gameOverNewBest, _round, _runBoardsCleared, _runBestChain,
                _gameOverTitle, _gameOverReplayChain, _gameOverPrimaryLabel, _gameOverRankLine, _gameOverRankProgress);
            FlushAchievementToasts();
            if (_gameOverCelebrate) _hud.PlayCelebration();
            Vibrate(_gameOverCelebrate ? 60 : 24);
        }

        /// <summary>Re-shows the game-over panel with the stored results (after a replay) without touching any stats.</summary>
        private void ShowGameOverOverlayAgain()
        {
            _hud.ShowGameOver(_score, _gameOverPanelBest, _gameOverNewBest, _round, _runBoardsCleared, _runBestChain,
                _gameOverTitle, _gameOverReplayChain, _gameOverPrimaryLabel, _gameOverRankLine, _gameOverRankProgress);
        }

        // ------------------------------------------------------------------ telemetry

        private void LogRunEndIfNeeded(string cause)
        {
            if (_runLogged || _screen != AppScreen.Game || _session == null) return;
            _runLogged = true;
            if (_puzzleMode)
            {
                // Puzzle attempts log their own puzzle_end and never touch recent run scores or Daily stats.
                LogPuzzleEndIfNeeded(false, cause);
                return;
            }
            _telemetry.Event("run_end", BoomTelemetry.Kv("score", _score, "round", _round, "boards", _runBoardsCleared, "taps", _runTaps,
                "sec", Time.unscaledTime - _runStartTime, "cause", cause, "new_best", _score > _runStartBest, "best", _best,
                "best_chain", _runBestChain, "rescues_offered", _runRescuesOffered, "tutorial_run", _runWasTutorial,
                "daily", _dailyMode, "weekly", _weeklyMode, "week", _weeklyMode ? _weeklyKey : 0, "weekly_completed", _weeklyCompleted));
            _recentScores.Add(Mathf.Max(0, _score));
            while (_recentScores.Count > 10) _recentScores.RemoveAt(0);
            if (_dailyMode) EndDailyAttempt(_score);
            if (_weeklyMode) EndWeeklyAttempt(_score);
        }

        /// <summary>Settles a finished Weekly Gauntlet attempt: the try was already spent at run start.</summary>
        private void EndWeeklyAttempt(int score)
        {
            EnsureWeeklyRollover();
            if (score > _weeklyBest) _weeklyBest = score;
            _telemetry.Event("weekly_end", BoomTelemetry.Kv("week", _weeklyKey, "score", score, "used", _weeklyUsed, "best_week", _weeklyBest,
                "boards", _runBoardsCleared, "completed", _weeklyCompleted));
            SaveProfile();
        }

        /// <summary>Settles a finished Daily attempt: the try was already spent at run start; tracks best, lifetime stats and streak.</summary>
        private void EndDailyAttempt(int score)
        {
            EnsureDailyRollover();
            if (score > _dailyBest) _dailyBest = score;
            if (score > _dailyBestAllTime) _dailyBestAllTime = score;
            _lifetimeDailyFinished++;
            DailyChallenge.RegisterCompleted(_dailyDateKey, ref _dailyStreak, ref _dailyLastCounted, ref _lifetimeDailyBestStreak);
            _telemetry.Event("daily_end", BoomTelemetry.Kv("date", _dailyDateKey, "score", score, "used", _dailyUsed,
                "best_today", _dailyBest, "streak", _dailyStreak, "best_streak", _lifetimeDailyBestStreak));
            SaveProfile();
        }

        // ------------------------------------------------------------------ touch pinch, auto pause

        private void ApplyPinch(Vector2 midFrom, float distFrom, Vector2 midTo, float distTo)
        {
            if (_hud == null || _hud.OverlayActive || _tutorialActive || _board == null) return;
            if (distFrom > 1f && distTo > 1f)
            {
                float ratio = distTo / distFrom;
                if (Mathf.Abs(ratio - 1f) > 0.0005f) ZoomBy(ratio);
            }
            float canvasPerPixel = _canvasRect.rect.width / Mathf.Max(1f, Screen.width);
            Vector2 dm = (midTo - midFrom) * canvasPerPixel;
            float zoomLimit = Mathf.Max(_zoom, _zoomTarget);
            if (zoomLimit > 1.001f && dm.sqrMagnitude > 0.0001f)
            {
                _pan = ClampPan(_pan + dm, zoomLimit);
                _boardHolder.anchoredPosition = _pan;
            }
        }

        /// <summary>Test seam: a two-finger pinch/pan from one pair of screen points to another.</summary>
        public void PinchForTests(Vector2 firstStart, Vector2 secondStart, Vector2 firstEnd, Vector2 secondEnd)
        {
            Vector2 midFrom = (firstStart + secondStart) * 0.5f;
            Vector2 midTo = (firstEnd + secondEnd) * 0.5f;
            ApplyPinch(midFrom, (secondStart - firstStart).magnitude, midTo, (secondEnd - firstEnd).magnitude);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) RequestAutoPause();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) RequestAutoPause();
        }

        /// <summary>Losing focus / the app going to the background pauses a live run (never during ads or dialogs).</summary>
        private void RequestAutoPause()
        {
            if (_screen != AppScreen.Game || _hud == null || _session == null) return;
            if (_replaying || _hud.AdActive || _paused || _hud.OverlayActive || _session.IsOver) return;
            if (_busy)
            {
                _autoPausePending = true;
                return;
            }
            _autoPausePending = false;
            PauseGame();
        }

        /// <summary>Test seam: same path as the OS focus-loss / app-pause callbacks.</summary>
        public void NotifyFocusLostForTests()
        {
            RequestAutoPause();
        }

        // ------------------------------------------------------------------ test seams

        public void ResetBestForTests()
        {
            // Drop any live run silently first (a fresh app start may already be in the auto-tutorial):
            // keeps tests deterministic and prevents a stale run_end from leaking into the log.
            if (_screen == AppScreen.Game) ShowMenuInternal(false, false);
            CancelConfirm();
            _best = 0;
            _runStartBest = 0;
            _bestLevel = 0;
            _games = 0;
            _tutorialDone = true; // menu tests start normal runs unless they explicitly enable the tutorial
            _vibrationOn = true;
            _soundOn = true;
            _reduceFx = false;
            BoomSettings.ReduceEffects = false;
            if (_menu != null) _menu.SetEffects(false);
            _theme = 0;
            BoomThemes.Apply(0);
            _achMask = 0;
            _lifetimeBoards = 0;
            _lifetimeBestChain = 0;
            _lifetimeBestStreak = 0;
            _lifetimeCleanBoards = 0;
            _lifetimeBestLevelNoRescue = 0;
            _lifetimeDailyFinished = 0;
            _lifetimeDailyBestStreak = 0;
            _dailyBestAllTime = 0;
            for (int i = 0; i < _puzzleStars.Length; i++) _puzzleStars[i] = 0;
            _puzzleMode = false;
            _puzzleIndex = -1;
            _puzzleSolvedRef = false;
            _puzzleEarnedStars = 0;
            _puzzleBestStars = 0;
            _puzzleNewBestStars = false;
            _puzzleTapsUsed = 0;
            _puzzlePar = 0;
            _puzzleTwoStar = 0;
            _puzzleBudget = 0;
            _puzzleEndLogged = true;
            _recentScores.Clear();
            _dailyDateKey = 0;
            _dailyUsed = 0;
            _dailyBest = 0;
            _dailyStreak = 0;
            _dailyLastCounted = 0;
            _weeklyMode = false;
            _weeklyCompleted = false;
            _weeklyStartBest = 0;
            _weeklyKey = 0;
            _weeklyUsed = 0;
            _weeklyBest = 0;
            _bestPace.Clear();
            _runPace.Clear();
            _savedRunBlob = string.Empty;
            _hasSavedRun = false;
            _savedRunSummary = string.Empty;
            _hintsLeft = MaxFreeHints;
            _hintAdPending = false;
            _testTodayKey = 0;
            _tipBombSeen = true; // tests never get one-time tips unless they ask for them explicitly
            _tipStoneSeen = true;
            _tipStreakSeen = true;
            _pendingAchToasts.Clear();
            _lastDailyInfoSecond = -1;
            LastShareText = null;
            LastGameOver = default(GameOverSnapshot);
            EnsureDailyRollover();
            EnsureWeeklyRollover();
            if (_hud != null)
            {
                _hud.SetBest(Mathf.Max(0, _score + _pending));
                _hud.ClearToasts();
            }
            RefreshMenuData();
        }

        /// <summary>Test seam: make the one-time bomb / stone / streak tips eligible again.</summary>
        public void SetTipsUnseenForTests()
        {
            _tipBombSeen = false;
            _tipStoneSeen = false;
            _tipStreakSeen = false;
        }

        /// <summary>Test seam: pin "today" to a yyyyMMdd calendar day (0 = real local date) and roll the daily state over.</summary>
        public void SetTodayForTests(int dateKey)
        {
            _testTodayKey = dateKey;
            _dailyDateKey = 0;
            EnsureDailyRollover();
            EnsureWeeklyRollover(); // same week keeps weekly tries/best; a new Monday resets them
            _lastDailyInfoSecond = -1;
            RefreshMenuData();
        }

        public void SetRescuesUsedForTests(int standardUsed, bool bonusUsed)
        {
            _rescuesUsed = standardUsed;
            _bonusRescueUsed = bonusUsed;
        }

        public void SetTutorialDoneForTests(bool done)
        {
            _tutorialDone = done;
        }

        /// <summary>Test seam: set the lifetime best score (drives Chain Rank on menu / profile / game over).</summary>
        public void SetBestForTests(int score)
        {
            _best = Mathf.Max(0, score);
            _runStartBest = _best;
            if (_hud != null) _hud.SetBest(_best);
            RefreshMenuData();
        }

        /// <summary>Test seam: replace the stored best-run pace splits and refresh the HUD info card.</summary>
        public void SetBestPaceForTests(params int[] pace)
        {
            _bestPace.Clear();
            if (pace != null)
            {
                for (int i = 0; i < pace.Length && _bestPace.Count < BestRunPace.MaxSplits; i++) _bestPace.Add(Mathf.Max(0, pace[i]));
            }
            RefreshHudInfo();
        }

        /// <summary>Test seam: set the saved stars of one puzzle and refresh the menu.</summary>
        public void SetPuzzleStarsForTests(int index, int stars)
        {
            if (index < 0 || index >= PuzzleMode.Count) return;
            _puzzleStars[index] = Mathf.Clamp(stars, 0, PuzzleMode.MaxStarsPerPuzzle);
            RefreshMenuData();
        }

        // ------------------------------------------------------------------ command line, saved profile

        private static void ParseArgs(out int roundOverride, out ulong seedOverride, out bool hasSeed, out bool reset)
        {
            roundOverride = -1;
            seedOverride = 0;
            hasSeed = false;
            reset = false;
            try
            {
                string[] args = System.Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "-reset") reset = true;
                    if (args[i] == "-round" && i + 1 < args.Length)
                    {
                        int parsed;
                        if (int.TryParse(args[i + 1], out parsed)) roundOverride = Mathf.Clamp(parsed, 1, 9999);
                    }
                    if (args[i] == "-seed" && i + 1 < args.Length)
                    {
                        ulong parsed;
                        if (ulong.TryParse(args[i + 1], out parsed)) { seedOverride = parsed; hasSeed = true; }
                    }
                }
            }
            catch { }
        }

        private static ulong MakeRandomSeed()
        {
            ulong z = (ulong)System.DateTime.UtcNow.Ticks;
            unchecked { z = z * 0x9E3779B97F4A7C15UL + (ulong)System.Environment.TickCount; }
            z ^= z >> 30;
            z *= 0xBF58476D1CE4E5B9UL;
            z ^= z >> 27;
            z *= 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return z;
        }

        private void LoadProfile()
        {
            _best = 0;
            _bestLevel = 0;
            _games = 0;
            _soundOn = true;
            _tutorialDone = false;
            _vibrationOn = true;
            _reduceFx = false;
            _theme = 0;
            _achMask = 0;
            _lifetimeBoards = 0;
            _lifetimeBestChain = 0;
            _lifetimeBestStreak = 0;
            _lifetimeCleanBoards = 0;
            _lifetimeBestLevelNoRescue = 0;
            _lifetimeDailyFinished = 0;
            _lifetimeDailyBestStreak = 0;
            _dailyBestAllTime = 0;
            for (int i = 0; i < _puzzleStars.Length; i++) _puzzleStars[i] = 0;
            _recentScores.Clear();
            _dailyDateKey = 0;
            _dailyUsed = 0;
            _dailyBest = 0;
            _dailyStreak = 0;
            _dailyLastCounted = 0;
            _weeklyKey = 0;
            _weeklyUsed = 0;
            _weeklyBest = 0;
            _bestPace.Clear();
            _runPace.Clear();
            _savedRunBlob = string.Empty;
            _hasSavedRun = false;
            _savedRunSummary = string.Empty;
            _tipBombSeen = false;
            _tipStoneSeen = false;
            _tipStreakSeen = false;

            if (SaveEnabled)
            {
                _best = Mathf.Max(0, PlayerPrefs.GetInt(PrefBest, 0));
                _bestLevel = Mathf.Max(0, PlayerPrefs.GetInt(PrefBestLevel, 0));
                _games = Mathf.Max(0, PlayerPrefs.GetInt(PrefGames, 0));
                _soundOn = PlayerPrefs.GetInt(PrefSound, 1) != 0;
                _tutorialDone = PlayerPrefs.GetInt(PrefTutorialDone, 0) != 0;
                _vibrationOn = PlayerPrefs.GetInt(PrefVibration, 1) != 0;
                _reduceFx = PlayerPrefs.GetInt(PrefReduceFx, 0) != 0;
                _theme = Mathf.Clamp(PlayerPrefs.GetInt(PrefTheme, 0), 0, BoomThemes.Count - 1);
                ulong parsedAch;
                if (ulong.TryParse(PlayerPrefs.GetString(PrefAchievements, "0"), out parsedAch)) _achMask = parsedAch;
                _lifetimeBoards = Mathf.Max(0, PlayerPrefs.GetInt(PrefBoards, 0));
                _lifetimeBestChain = Mathf.Max(0, PlayerPrefs.GetInt(PrefBestChain, 0));
                _lifetimeBestStreak = Mathf.Max(0, PlayerPrefs.GetInt(PrefBestStreak, 0));
                _lifetimeCleanBoards = Mathf.Max(0, PlayerPrefs.GetInt(PrefCleanBoards, 0));
                _lifetimeBestLevelNoRescue = Mathf.Max(0, PlayerPrefs.GetInt(PrefBestLevelNoRescue, 0));
                _lifetimeDailyFinished = Mathf.Max(0, PlayerPrefs.GetInt(PrefDailyFinished, 0));
                _lifetimeDailyBestStreak = Mathf.Max(0, PlayerPrefs.GetInt(PrefDailyBestStreak, 0));
                _dailyBestAllTime = Mathf.Max(0, PlayerPrefs.GetInt(PrefDailyBestAllTime, 0));
                _dailyDateKey = PlayerPrefs.GetInt(PrefDailyDate, 0);
                _dailyUsed = Mathf.Clamp(PlayerPrefs.GetInt(PrefDailyUsed, 0), 0, DailyChallenge.MaxAttempts);
                _dailyBest = Mathf.Max(0, PlayerPrefs.GetInt(PrefDailyBest, 0));
                _dailyStreak = Mathf.Max(0, PlayerPrefs.GetInt(PrefDailyStreak, 0));
                _dailyLastCounted = PlayerPrefs.GetInt(PrefDailyLastCounted, 0);
                _tipBombSeen = PlayerPrefs.GetInt(PrefTipBomb, 0) != 0;
                _tipStoneSeen = PlayerPrefs.GetInt(PrefTipStone, 0) != 0;
                _tipStreakSeen = PlayerPrefs.GetInt(PrefTipStreak, 0) != 0;
                string recent = PlayerPrefs.GetString(PrefRecent, string.Empty);
                string[] parts = recent.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    int parsed;
                    if (int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) _recentScores.Add(Mathf.Max(0, parsed));
                }
                while (_recentScores.Count > 10) _recentScores.RemoveAt(0);
                int[] savedStars = PuzzleMode.Decode(PlayerPrefs.GetString(PrefPuzzleStars, string.Empty));
                for (int i = 0; i < _puzzleStars.Length && i < savedStars.Length; i++) _puzzleStars[i] = savedStars[i];
                _weeklyKey = Mathf.Max(0, PlayerPrefs.GetInt(PrefWeeklyKey, 0));
                _weeklyUsed = Mathf.Clamp(PlayerPrefs.GetInt(PrefWeeklyUsed, 0), 0, WeeklyChallenge.MaxAttempts);
                _weeklyBest = Mathf.Max(0, PlayerPrefs.GetInt(PrefWeeklyBest, 0));
                int[] pace = BestRunPace.Decode(PlayerPrefs.GetString(PrefBestPace, string.Empty));
                for (int i = 0; i < pace.Length && _bestPace.Count < BestRunPace.MaxSplits; i++) _bestPace.Add(pace[i]);
                _savedRunBlob = PlayerPrefs.GetString(PrefSavedRun, string.Empty) ?? string.Empty;
            }
            BoomSettings.ReduceEffects = _reduceFx;
            EnsureDailyRollover();
            EnsureWeeklyRollover();
            UpdateSavedRunHeader();
        }

        private void ClearSavedProfile()
        {
            if (!SaveEnabled) return;
            for (int i = 0; i < AllPrefKeys.Length; i++) PlayerPrefs.DeleteKey(AllPrefKeys[i]);
            PlayerPrefs.DeleteKey(LegacyPrefSeenHelp);
            PlayerPrefs.Save();
        }

        private void SaveProfile()
        {
            if (!SaveEnabled) return;
            PlayerPrefs.SetInt(PrefBest, Mathf.Max(0, _best));
            PlayerPrefs.SetInt(PrefBestLevel, Mathf.Max(0, _bestLevel));
            PlayerPrefs.SetInt(PrefGames, Mathf.Max(0, _games));
            PlayerPrefs.SetInt(PrefSound, _soundOn ? 1 : 0);
            PlayerPrefs.SetInt(PrefTutorialDone, _tutorialDone ? 1 : 0);
            PlayerPrefs.SetInt(PrefVibration, _vibrationOn ? 1 : 0);
            PlayerPrefs.SetInt(PrefReduceFx, _reduceFx ? 1 : 0);
            PlayerPrefs.SetInt(PrefTheme, Mathf.Clamp(_theme, 0, BoomThemes.Count - 1));
            PlayerPrefs.SetString(PrefAchievements, _achMask.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.SetInt(PrefBoards, Mathf.Max(0, _lifetimeBoards));
            PlayerPrefs.SetInt(PrefBestChain, Mathf.Max(0, _lifetimeBestChain));
            PlayerPrefs.SetInt(PrefBestStreak, Mathf.Max(0, _lifetimeBestStreak));
            PlayerPrefs.SetInt(PrefCleanBoards, Mathf.Max(0, _lifetimeCleanBoards));
            PlayerPrefs.SetInt(PrefBestLevelNoRescue, Mathf.Max(0, _lifetimeBestLevelNoRescue));
            PlayerPrefs.SetInt(PrefDailyFinished, Mathf.Max(0, _lifetimeDailyFinished));
            PlayerPrefs.SetInt(PrefDailyBestStreak, Mathf.Max(0, _lifetimeDailyBestStreak));
            PlayerPrefs.SetInt(PrefDailyBestAllTime, Mathf.Max(0, _dailyBestAllTime));
            PlayerPrefs.SetInt(PrefDailyDate, _dailyDateKey);
            PlayerPrefs.SetInt(PrefDailyUsed, Mathf.Clamp(_dailyUsed, 0, DailyChallenge.MaxAttempts));
            PlayerPrefs.SetInt(PrefDailyBest, Mathf.Max(0, _dailyBest));
            PlayerPrefs.SetInt(PrefDailyStreak, Mathf.Max(0, _dailyStreak));
            PlayerPrefs.SetInt(PrefDailyLastCounted, _dailyLastCounted);
            PlayerPrefs.SetInt(PrefTipBomb, _tipBombSeen ? 1 : 0);
            PlayerPrefs.SetInt(PrefTipStone, _tipStoneSeen ? 1 : 0);
            PlayerPrefs.SetInt(PrefTipStreak, _tipStreakSeen ? 1 : 0);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < _recentScores.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(_recentScores[i].ToString(CultureInfo.InvariantCulture));
            }
            PlayerPrefs.SetString(PrefRecent, sb.ToString());
            PlayerPrefs.SetString(PrefPuzzleStars, PuzzleMode.Encode(_puzzleStars));
            PlayerPrefs.SetInt(PrefWeeklyKey, _weeklyKey);
            PlayerPrefs.SetInt(PrefWeeklyUsed, Mathf.Clamp(_weeklyUsed, 0, WeeklyChallenge.MaxAttempts));
            PlayerPrefs.SetInt(PrefWeeklyBest, Mathf.Max(0, _weeklyBest));
            PlayerPrefs.SetString(PrefBestPace, BestRunPace.Encode(_bestPace));
            PlayerPrefs.SetString(PrefSavedRun, _savedRunBlob ?? string.Empty);
            PlayerPrefs.Save();
        }
    }
}
