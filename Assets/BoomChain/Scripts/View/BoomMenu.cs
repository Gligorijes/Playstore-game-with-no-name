using System;
using System.Collections;
using System.Collections.Generic;
using BoomChain.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomChain.View
{
    /// <summary>
    /// Title screen: Chain Rank pill, animated crest + wordmark over rotating emblem rings and
    /// orbiting planets, three glass stat cards, a big glossy PLAY button, a three-card mode row
    /// (DAILY | WEEKLY | PUZZLES), HOW TO PLAY, SETTINGS and PROFILE. Sub-pages: HOW TO PLAY,
    /// SETTINGS (sound, vibration, effects, export, reset), PROFILE (rank line, extended stats,
    /// last-10 run bars, 18 achievements, 6 unlockable colour themes) and PUZZLES (12 star-rated
    /// boards, locked/unlocked/cleared states and total stars). Everything is built from code
    /// and laid out around the canvas centre.
    /// </summary>
    public sealed class BoomMenu : MonoBehaviour
    {
        public enum MenuPage { Main, HowTo, Settings, Profile, Puzzles }

        private sealed class Particle
        {
            public Image Img;
            public RectTransform Rect;
            public Vector2 Pos;
            public float Speed;
            public float Drift;
            public float RotSpeed;
            public float Rotation;
            public float Alpha;
            public float Phase;
            public Color Color;
        }

        private static readonly Color DimColor = new Color(0.008f, 0.006f, 0.035f, 0.86f);
        private static readonly Color CardFill = BoomPalette.Rgb(20, 17, 60, 252);
        private static readonly Color CardBorder = BoomPalette.Rgb(126, 168, 255, 205);
        private static readonly Color PrimaryBlue = BoomPalette.Rgb(78, 74, 255, 255);
        private static readonly Color PrimaryInk = BoomPalette.Rgb(246, 248, 255, 255);
        private static readonly Color PrimaryShadow = BoomPalette.Rgb(26, 20, 116, 255);
        private static readonly Color DarkButton = BoomPalette.Rgb(28, 22, 72, 255);
        private static readonly Color DarkShadow = BoomPalette.Rgb(10, 7, 34, 255);
        private static readonly Color DarkInk = BoomPalette.Rgb(226, 232, 255, 255);

        private RectTransform _root;
        private RectTransform _particleLayer;
        private readonly List<Particle> _particles = new List<Particle>();

        private RectTransform _mainRoot;
        private CanvasGroup _mainGroup;
        private RectTransform _howToRoot;
        private CanvasGroup _howToGroup;
        private RectTransform _howToCard;
        private RectTransform _settingsRoot;
        private CanvasGroup _settingsGroup;
        private RectTransform _settingsCard;

        private Image _playGlow;
        private Image _logoGlow;
        private RectTransform _playIcon;
        private Vector2 _playIconHome;
        private RectTransform _crestRing;
        private RectTransform _menuRing2;
        private Image _crestGlow;
        private RectTransform _orbitDotA;
        private RectTransform _orbitDotB;
        private Image _orbitGlowA;
        private Image _orbitGlowB;
        private float _menuTime;
        private Coroutine _pageCo;

        private Text _bestScoreValue;
        private Text _bestLevelValue;
        private Text _runsValue;

        private BoomHud.HudButton _playButton;
        private RectTransform _playAltRoot;
        private BoomHud.HudButton _continueButton;
        private BoomHud.HudButton _newRunButton;
        private Text _continueSub;
        private BoomHud.HudButton _howToButton;
        private BoomHud.HudButton _settingsButton;
        private BoomHud.HudButton _howToCloseButton;
        private BoomHud.HudButton _soundButton;
        private BoomHud.HudButton _vibrationButton;
        private BoomHud.HudButton _effectsButton;
        private BoomHud.HudButton _exportButton;
        private BoomHud.HudButton _resetButton;
        private BoomHud.HudButton _settingsCloseButton;
        private BoomHud.HudButton _dailyButton;
        private Text _dailyInfo;
        private Text _dailyInfo2;
        private BoomHud.HudButton _weeklyButton;
        private Text _weeklyInfo;
        private Text _weeklyInfo2;
        private Text _rankTitle;
        private Text _rankDetail;
        private Image _rankFill;
        private BoomHud.HudButton _puzzlesButton;
        private Text _puzzleInfo;
        private Text _puzzleInfo2;
        private BoomHud.HudButton _profileButton;
        private RectTransform _puzzlesRoot;
        private CanvasGroup _puzzlesGroup;
        private RectTransform _puzzlesCard;
        private BoomHud.HudButton _puzzlesCloseButton;
        private readonly BoomHud.HudButton[] _puzzleChips = new BoomHud.HudButton[PuzzleMode.Count];
        private readonly Image[,] _puzzleChipStars = new Image[PuzzleMode.Count, PuzzleMode.MaxStarsPerPuzzle];
        private readonly Image[] _puzzleChipRings = new Image[PuzzleMode.Count];
        private readonly Text[] _puzzleChipInfo = new Text[PuzzleMode.Count];
        private Text _puzzleSummary;
        private Image _puzzleSummaryFill;
        private Text _puzzleNote;
        private Text _profileRank;
        private RectTransform _profileRoot;
        private CanvasGroup _profileGroup;
        private RectTransform _profileCard;
        private BoomHud.HudButton _profileCloseButton;
        private readonly Text[] _profileStats = new Text[8];
        private readonly Text[] _profileAch = new Text[BoomAchievements.Count];
        private readonly Text[] _profileAchDesc = new Text[BoomAchievements.Count];
        private readonly Image[] _achIcons = new Image[BoomAchievements.Count];
        private readonly Image[] _recentBars = new Image[10];
        private readonly BoomHud.HudButton[] _themeButtons = new BoomHud.HudButton[BoomThemes.Count];
        private readonly Image[,] _themeSwatches = new Image[BoomThemes.Count, 4];
        private readonly Image[] _themeRings = new Image[BoomThemes.Count];
        private Text _profileAchHeader;
        private Text _themeNote;

        public bool Visible { get; private set; }
        public MenuPage Page { get; private set; }
        public bool ResetConfirm { get; private set; }
        public BoomHud.HudButton PlayButton { get { return _playButton; } }
        public BoomHud.HudButton ContinueButton { get { return _continueButton; } }
        public BoomHud.HudButton NewRunButton { get { return _newRunButton; } }
        public string ContinueSubText { get { return _continueSub != null ? _continueSub.text : string.Empty; } }
        public bool ResumeVisible { get { return _playAltRoot != null && _playAltRoot.gameObject.activeSelf; } }
        public BoomHud.HudButton DailyButton { get { return _dailyButton; } }
        public BoomHud.HudButton WeeklyButton { get { return _weeklyButton; } }
        public BoomHud.HudButton HowToButton { get { return _howToButton; } }
        public BoomHud.HudButton SettingsButton { get { return _settingsButton; } }
        public BoomHud.HudButton ProfileButton { get { return _profileButton; } }
        public BoomHud.HudButton ProfileCloseButton { get { return _profileCloseButton; } }
        public BoomHud.HudButton HowToCloseButton { get { return _howToCloseButton; } }
        public BoomHud.HudButton SoundButton { get { return _soundButton; } }
        public BoomHud.HudButton VibrationButton { get { return _vibrationButton; } }
        public BoomHud.HudButton EffectsButton { get { return _effectsButton; } }
        public BoomHud.HudButton ExportButton { get { return _exportButton; } }
        public BoomHud.HudButton ResetButton { get { return _resetButton; } }
        public BoomHud.HudButton SettingsCloseButton { get { return _settingsCloseButton; } }
        public BoomHud.HudButton PuzzlesButton { get { return _puzzlesButton; } }
        public BoomHud.HudButton PuzzlesCloseButton { get { return _puzzlesCloseButton; } }
        public BoomHud.HudButton PuzzleButton(int index)
        {
            return index >= 0 && index < _puzzleChips.Length ? _puzzleChips[index] : null;
        }
        public Image PuzzleChipStar(int index, int star)
        {
            return index >= 0 && index < PuzzleMode.Count && star >= 0 && star < PuzzleMode.MaxStarsPerPuzzle ? _puzzleChipStars[index, star] : null;
        }
        /// <summary>Both Daily info lines joined (kept for tests/quick checks).</summary>
        public string DailyInfoText
        {
            get { return ((_dailyInfo != null ? _dailyInfo.text : string.Empty) + "   " + (_dailyInfo2 != null ? _dailyInfo2.text : string.Empty)).Trim(); }
        }
        public string DailyInfoText1 { get { return _dailyInfo != null ? _dailyInfo.text : string.Empty; } }
        public string DailyInfoText2 { get { return _dailyInfo2 != null ? _dailyInfo2.text : string.Empty; } }
        public string WeeklyInfoText
        {
            get { return ((_weeklyInfo != null ? _weeklyInfo.text : string.Empty) + "   " + (_weeklyInfo2 != null ? _weeklyInfo2.text : string.Empty)).Trim(); }
        }
        public string WeeklyInfoText1 { get { return _weeklyInfo != null ? _weeklyInfo.text : string.Empty; } }
        public string WeeklyInfoText2 { get { return _weeklyInfo2 != null ? _weeklyInfo2.text : string.Empty; } }
        public string RankTitleText { get { return _rankTitle != null ? _rankTitle.text : string.Empty; } }
        public string RankDetailText { get { return _rankDetail != null ? _rankDetail.text : string.Empty; } }
        public string PuzzleInfoText { get { return _puzzleInfo != null ? _puzzleInfo.text : string.Empty; } }
        public string PuzzleInfoText2 { get { return _puzzleInfo2 != null ? _puzzleInfo2.text : string.Empty; } }
        public string PuzzleSummaryText { get { return _puzzleSummary != null ? _puzzleSummary.text : string.Empty; } }
        public string PuzzleNoteText { get { return _puzzleNote != null ? _puzzleNote.text : string.Empty; } }
        public string ProfileRankText { get { return _profileRank != null ? _profileRank.text : string.Empty; } }
        public string ProfileAchHeaderText { get { return _profileAchHeader != null ? _profileAchHeader.text : string.Empty; } }
        public string ThemeNoteText { get { return _themeNote != null ? _themeNote.text : string.Empty; } }
        public BoomHud.HudButton ThemeButton(int index)
        {
            return index >= 0 && index < _themeButtons.Length ? _themeButtons[index] : null;
        }

        // ------------------------------------------------------------------ construction

        public void Build()
        {
            _root = (RectTransform)transform;
            _root.AnchorStretch();

            BuildParticles();
            BuildMain();
            BuildHowTo();
            BuildSettings();
            BuildProfile();
            BuildPuzzles();

            _howToRoot.gameObject.SetActive(false);
            _settingsRoot.gameObject.SetActive(false);
            _profileRoot.gameObject.SetActive(false);
            _puzzlesRoot.gameObject.SetActive(false);
            Page = MenuPage.Main;
            Visible = false;
            gameObject.SetActive(false);
        }

        private void BuildParticles()
        {
            _particleLayer = UiKit.Rect("MenuParticles", _root).AnchorStretch();
            Color[] cols =
            {
                BoomPalette.NeonCyan, BoomPalette.NeonViolet, BoomPalette.NeonPink,
                BoomPalette.Tile2Warm, BoomPalette.NeonCyan, Color.white
            };
            // Menu ambience: drifting star dust, tiny four-point glints and a few ghostly hex crystals.
            int count = BoomSettings.ReduceEffects ? 12 : 28;
            for (int i = 0; i < count; i++)
            {
                Color col = cols[i % cols.Length];
                int kind = i % 7;
                bool crystal = kind == 3 || kind == 4;
                bool sparkle = kind == 5;
                float size = crystal ? UnityEngine.Random.Range(46f, 104f)
                    : sparkle ? UnityEngine.Random.Range(22f, 42f)
                    : UnityEngine.Random.Range(9f, 19f);
                Vector2 pos = new Vector2(UnityEngine.Random.Range(-560f, 560f), UnityEngine.Random.Range(-1040f, 1040f));
                float alpha = crystal ? UnityEngine.Random.Range(0.055f, 0.12f)
                    : sparkle ? UnityEngine.Random.Range(0.20f, 0.36f)
                    : UnityEngine.Random.Range(0.32f, 0.62f);
                Sprite sprite = crystal ? ProcSprites.Hex : sparkle ? ProcSprites.Sparkle : ProcSprites.Glow;
                Image img = UiKit.NewImage(_particleLayer, crystal ? "MenuHex" : sparkle ? "MenuSparkle" : "MenuStar", sprite,
                    BoomPalette.WithAlpha(col, alpha));
                img.rectTransform.PlaceInCenter(pos, new Vector2(size, size));
                float rot = crystal || sparkle ? UnityEngine.Random.Range(0f, 360f) : 0f;
                img.rectTransform.localEulerAngles = new Vector3(0f, 0f, rot);
                _particles.Add(new Particle
                {
                    Img = img,
                    Rect = img.rectTransform,
                    Pos = pos,
                    Speed = crystal ? UnityEngine.Random.Range(6f, 14f) : sparkle ? UnityEngine.Random.Range(12f, 28f) : UnityEngine.Random.Range(9f, 24f),
                    Drift = crystal ? UnityEngine.Random.Range(2f, 6f) : UnityEngine.Random.Range(4f, 11f),
                    RotSpeed = crystal ? UnityEngine.Random.Range(-10f, 10f) : sparkle ? UnityEngine.Random.Range(-14f, 14f) : 0f,
                    Rotation = rot,
                    Alpha = alpha,
                    Phase = UnityEngine.Random.Range(0f, 6.28f),
                    Color = col
                });
            }
        }

        private void BuildMain()
        {
            _mainRoot = UiKit.Rect("MenuMain", _root).AnchorStretch();
            _mainGroup = _mainRoot.gameObject.AddComponent<CanvasGroup>();

            // ---- backdrop behind the wordmark: nebula halo, two counter-rotating hex rings and
            //      two tilted orbital paths with tiny planets circling the logo.
            _logoGlow = UiKit.NewImage(_mainRoot, "LogoGlow", ProcSprites.Glow,
                BoomPalette.WithAlpha(Color.Lerp(BoomPalette.NeonCyan, BoomPalette.NeonViolet, 0.45f), 0.24f));
            _logoGlow.rectTransform.PlaceInCenter(new Vector2(0f, 210f), new Vector2(1340f, 680f));
            Image ringA = UiKit.NewImage(_mainRoot, "EmblemRingA", ProcSprites.HexOutline, BoomPalette.WithAlpha(BoomPalette.Gold, 0.09f));
            ringA.rectTransform.PlaceInCenter(new Vector2(0f, 216f), new Vector2(690f, 690f));
            _crestRing = ringA.rectTransform;
            Image ringB = UiKit.NewImage(_mainRoot, "EmblemRingB", ProcSprites.HexOutline, BoomPalette.WithAlpha(BoomPalette.NeonViolet, 0.15f));
            ringB.rectTransform.PlaceInCenter(new Vector2(0f, 216f), new Vector2(510f, 510f));
            ringB.rectTransform.localEulerAngles = new Vector3(0f, 0f, 30f);
            _menuRing2 = ringB.rectTransform;

            Image orbitLineA = UiKit.NewImage(_mainRoot, "MenuOrbitA", ProcSprites.RingOutline,
                BoomPalette.WithAlpha(BoomPalette.NeonCyan, 0.18f));
            orbitLineA.rectTransform.PlaceInCenter(new Vector2(0f, 216f), new Vector2(900f, 300f));
            orbitLineA.rectTransform.localEulerAngles = new Vector3(0f, 0f, -18f);
            Image orbitLineB = UiKit.NewImage(_mainRoot, "MenuOrbitB", ProcSprites.RingOutline,
                BoomPalette.WithAlpha(BoomPalette.NeonPink, 0.13f));
            orbitLineB.rectTransform.PlaceInCenter(new Vector2(0f, 216f), new Vector2(780f, 240f));
            orbitLineB.rectTransform.localEulerAngles = new Vector3(0f, 0f, 26f);

            _orbitDotA = UiKit.Rect("MenuOrbitDotA", _mainRoot);
            _orbitDotA.PlaceInCenter(new Vector2(386f, 216f), new Vector2(10f, 10f));
            _orbitGlowA = UiKit.NewImage(_orbitDotA, "MenuOrbitGlowA", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.NeonCyan, 0.60f));
            _orbitGlowA.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(70f, 70f));
            Image coreA = UiKit.NewImage(_orbitDotA, "MenuOrbitCoreA", ProcSprites.Disc, BoomPalette.WithAlpha(Color.Lerp(BoomPalette.NeonCyan, Color.white, 0.55f), 0.96f));
            coreA.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(22f, 22f));

            _orbitDotB = UiKit.Rect("MenuOrbitDotB", _mainRoot);
            _orbitDotB.PlaceInCenter(new Vector2(-334f, 216f), new Vector2(10f, 10f));
            _orbitGlowB = UiKit.NewImage(_orbitDotB, "MenuOrbitGlowB", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.NeonPink, 0.50f));
            _orbitGlowB.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(56f, 56f));
            Image coreB = UiKit.NewImage(_orbitDotB, "MenuOrbitCoreB", ProcSprites.Disc, BoomPalette.WithAlpha(Color.Lerp(BoomPalette.NeonPink, Color.white, 0.50f), 0.94f));
            coreB.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(16f, 16f));

            // ---- crest: hot magenta crystal in a gold hex ring, neon sparkles around it
            _crestGlow = UiKit.NewImage(_mainRoot, "CrestGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile1Hot, 0.38f));
            _crestGlow.rectTransform.PlaceInCenter(new Vector2(0f, 352f), new Vector2(226f, 226f));
            Image wingL = UiKit.NewImage(_mainRoot, "CrestWingL", ProcSprites.RoundedRect, BoomPalette.WithAlpha(BoomPalette.Gold, 0.40f), true);
            wingL.rectTransform.PlaceInCenter(new Vector2(-174f, 352f), new Vector2(152f, 4f));
            Image wingR = UiKit.NewImage(_mainRoot, "CrestWingR", ProcSprites.RoundedRect, BoomPalette.WithAlpha(BoomPalette.Gold, 0.40f), true);
            wingR.rectTransform.PlaceInCenter(new Vector2(174f, 352f), new Vector2(152f, 4f));
            Image crestShadow = UiKit.NewImage(_mainRoot, "CrestShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.6f), true);
            crestShadow.rectTransform.PlaceInCenter(new Vector2(0f, 343f), new Vector2(190f, 190f));
            Image crestGem = UiKit.NewImage(_mainRoot, "CrestGem", ProcSprites.Hex, BoomPalette.Tile1Hot);
            crestGem.rectTransform.PlaceInCenter(new Vector2(0f, 352f), new Vector2(94f, 94f));
            Image crestRim = UiKit.NewImage(_mainRoot, "CrestRim", ProcSprites.HexOutline, BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile1Hot, Color.white, 0.65f), 0.42f));
            crestRim.rectTransform.PlaceInCenter(new Vector2(0f, 352f), new Vector2(90f, 90f));
            Image crestRing = UiKit.NewImage(_mainRoot, "CrestRing", ProcSprites.HexOutline, BoomPalette.WithAlpha(BoomPalette.Gold, 0.96f));
            crestRing.rectTransform.PlaceInCenter(new Vector2(0f, 352f), new Vector2(136f, 136f));
            Image sparkL = UiKit.NewImage(_mainRoot, "CrestSparkL", ProcSprites.Sparkle, BoomPalette.WithAlpha(BoomPalette.NeonCyan, 0.90f));
            sparkL.rectTransform.PlaceInCenter(new Vector2(-270f, 352f), new Vector2(26f, 26f));
            Image sparkR = UiKit.NewImage(_mainRoot, "CrestSparkR", ProcSprites.Sparkle, BoomPalette.WithAlpha(BoomPalette.NeonPink, 0.80f));
            sparkR.rectTransform.PlaceInCenter(new Vector2(270f, 352f), new Vector2(21f, 21f));
            Image sparkTop = UiKit.NewImage(_mainRoot, "CrestSparkTop", ProcSprites.Sparkle, BoomPalette.WithAlpha(BoomPalette.TextMain, 0.82f));
            sparkTop.rectTransform.PlaceInCenter(new Vector2(38f, 408f), new Vector2(17f, 17f));

            // ---- decorative gems flanking the wordmark
            MakeMiniGem(_mainRoot, new Vector2(-458f, 216f), 3, 104f, -14f, false, false, false, "MenuGemLeft");
            MakeMiniGem(_mainRoot, new Vector2(460f, 222f), 1, 96f, 13f, false, false, true, "MenuGemRight");

            // ---- wordmark: CHAIN (gold) + OKU (white), each with a dark drop shadow
            Text boomShadow = UiKit.NewText(_mainRoot, "TitleBoomShadow", "CHAIN", 104, new Color(0.01f, 0.01f, 0.05f, 0.92f), TextAnchor.MiddleRight, FontStyle.Bold);
            boomShadow.rectTransform.PlaceInCenter(new Vector2(-128f, 197f), new Vector2(380f, 140f));
            Text boom = UiKit.NewText(_mainRoot, "TitleBoom", "CHAIN", 104, BoomPalette.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            boom.rectTransform.PlaceInCenter(new Vector2(-128f, 205f), new Vector2(380f, 140f));
            Text chainShadow = UiKit.NewText(_mainRoot, "TitleChainShadow", "OKU", 104, new Color(0.01f, 0.01f, 0.05f, 0.92f), TextAnchor.MiddleLeft, FontStyle.Bold);
            chainShadow.rectTransform.PlaceInCenter(new Vector2(238f, 197f), new Vector2(320f, 140f));
            Text chain = UiKit.NewText(_mainRoot, "TitleChain", "OKU", 104, BoomPalette.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            chain.rectTransform.PlaceInCenter(new Vector2(238f, 205f), new Vector2(320f, 140f));

            UiStyle.Divider(_mainRoot, "TitleDivider", new Vector2(0f, 134f), 350f, BoomPalette.WithAlpha(BoomPalette.Gold, 0.55f));
            Text tagline = UiKit.NewText(_mainRoot, "Tagline", "G A L A C T I C   C H A I N   P U Z Z L E", 29, BoomPalette.Rgb(178, 202, 255, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            tagline.rectTransform.PlaceInCenter(new Vector2(0f, 102f), new Vector2(1000f, 40f));

            // ---- Chain Rank pill above the crest: title, progress bar toward the next rank, detail.
            RectTransform rankRoot = UiKit.Rect("MenuRankPill", _mainRoot);
            rankRoot.PlaceInCenter(new Vector2(0f, 800f), new Vector2(760f, 108f));
            Image rankShadow = UiKit.NewImage(rankRoot, "MenuRankShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.46f), true);
            rankShadow.rectTransform.PlaceInCenter(new Vector2(0f, -8f), new Vector2(806f, 142f));
            Image rankBg = UiKit.NewImage(rankRoot, "MenuRankBg", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(22, 18, 64, 236), true);
            rankBg.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(760f, 108f));
            UiStyle.GlossAndOutline(rankBg, new Vector2(760f, 108f), BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Gold, BoomPalette.NeonCyan, 0.35f), 0.52f), 0.06f);
            Image rankGlow = UiKit.NewImage(rankBg.transform, "MenuRankGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Gold, 0.26f));
            rankGlow.rectTransform.PlaceInCenter(new Vector2(-322f, 0f), new Vector2(96f, 96f));
            Image rankIcon = UiKit.NewImage(rankBg.transform, "MenuRankIcon", ProcSprites.Star, BoomPalette.Gold);
            rankIcon.rectTransform.PlaceInCenter(new Vector2(-322f, 0f), new Vector2(44f, 44f));
            _rankTitle = UiKit.NewText(rankBg.transform, "MenuRankName", "CHAIN RANK  \u2022  ROOKIE", 30, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _rankTitle.rectTransform.PlaceInCenter(new Vector2(20f, 25f), new Vector2(660f, 40f));
            Image rankTrack = UiKit.NewImage(rankBg.transform, "MenuRankTrack", ProcSprites.RoundedRect, BoomPalette.Rgb(7, 6, 28, 232), true);
            rankTrack.rectTransform.PlaceInCenter(new Vector2(20f, -3f), new Vector2(620f, 12f));
            _rankFill = UiKit.NewImage(rankTrack.transform, "MenuRankFill", ProcSprites.RoundedRect, BoomPalette.Gold, true);
            _rankFill.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 12f));
            _rankDetail = UiKit.NewText(rankBg.transform, "MenuRankNext", "", 21, BoomPalette.Rgb(186, 202, 240, 255), TextAnchor.MiddleCenter);
            _rankDetail.rectTransform.PlaceInCenter(new Vector2(20f, -30f), new Vector2(660f, 28f));

            // ---- three glass stat cards (best score, best level, runs)
            float[] xs = { -307f, 0f, 307f };
            Vector2 cardSize = new Vector2(300f, 148f);
            float cardY = 2f;
            Color[] accents = { BoomPalette.Gold, BoomPalette.Tile4Cool, BoomPalette.Tile1Hot };
            for (int i = 0; i < 3; i++)
            {
                Image cardShadow = UiKit.NewImage(_mainRoot, "StatCardShadow" + i, ProcSprites.Shadow, UiStyle.ShadowColor(0.52f), true);
                cardShadow.rectTransform.PlaceInCenter(new Vector2(xs[i], cardY - 9f), cardSize + new Vector2(46f, 46f));
                Image card = UiKit.NewImage(_mainRoot, "StatCard" + i, ProcSprites.RoundedRectGradient, BoomPalette.Rgb(20, 16, 58, 238), true);
                card.rectTransform.PlaceInCenter(new Vector2(xs[i], cardY), cardSize);
                UiStyle.GlossAndOutline(card, cardSize, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.32f), 0.07f);
            }

            // AddStat needs the card transforms; look them up by name so the loop above stays tidy.
            Transform card0 = _mainRoot.Find("StatCard0");
            Transform card1 = _mainRoot.Find("StatCard1");
            Transform card2 = _mainRoot.Find("StatCard2");
            AddStat(card0, "MenuBestScore", "BEST SCORE", BoomPalette.Gold, accents[0], out _bestScoreValue);
            AddStat(card1, "MenuBestLevel", "BEST LEVEL", BoomPalette.TextMain, accents[1], out _bestLevelValue);
            AddStat(card2, "MenuRuns", "RUNS", BoomPalette.TextMain, accents[2], out _runsValue);

            BuildPlayButton(_mainRoot);
            BuildDailyButton(_mainRoot);
            BuildWeeklyButton(_mainRoot);
            BuildPuzzlesButton(_mainRoot);

            _howToButton = MakeButton(_mainRoot, "HowTo", "HOW TO PLAY", 38, new Vector2(-240f, -604f), new Vector2(460f, 162f),
                BoomPalette.Rgb(28, 24, 78, 255), BoomPalette.Rgb(230, 236, 255, 255), null, null, true, new Vector2(24f, 0f));
            AddButtonIcon(_howToButton, "HowToIcon", ProcSprites.Sparkle, BoomPalette.NeonCyan, new Vector2(-152f, 1f), 36f);
            _settingsButton = MakeButton(_mainRoot, "Settings", "SETTINGS", 38, new Vector2(240f, -604f), new Vector2(460f, 162f),
                BoomPalette.Rgb(24, 20, 68, 255), BoomPalette.Rgb(218, 228, 255, 255), null, null, true, new Vector2(22f, 0f));
            AddButtonIcon(_settingsButton, "SettingsIcon", ProcSprites.Hex, BoomPalette.NeonPink, new Vector2(-124f, 1f), 34f);
            _profileButton = MakeButton(_mainRoot, "Profile", "PROFILE  •  STATS & ACHIEVEMENTS", 30, new Vector2(0f, -768f), new Vector2(940f, 132f),
                BoomPalette.Rgb(22, 18, 62, 255), BoomPalette.Rgb(206, 216, 250, 255), null, null, true, new Vector2(30f, 0f));
            AddButtonIcon(_profileButton, "ProfileIcon", ProcSprites.Star, BoomPalette.Gold, new Vector2(-276f, 0f), 34f);

            Text tipLine = UiKit.NewText(_mainRoot, "MenuTipLine", "Daily + Weekly  •  12 puzzles  •  10 ranks  •  plays offline", 26, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.84f), TextAnchor.MiddleCenter, FontStyle.Bold);
            tipLine.rectTransform.PlaceInCenter(new Vector2(0f, -870f), new Vector2(940f, 34f));

            Text footer = UiKit.NewText(_mainRoot, "MenuFooter", "CHAINOKU   •   ALPHA BUILD", 23, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.65f), TextAnchor.MiddleCenter, FontStyle.Bold);
            footer.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(900f, 30f));
        }

        private static void AddButtonIcon(BoomHud.HudButton button, string name, Sprite sprite, Color color, Vector2 pos, float size)
        {
            if (button == null || button.Background == null) return;
            Image icon = UiKit.NewImage(button.Background.transform, name, sprite, color);
            icon.rectTransform.PlaceInCenter(pos, new Vector2(size, size));
        }

        private static void AddFeaturePill(Transform parent, string name, Vector2 pos, string label, Color dotColor)
        {
            Vector2 size = new Vector2(300f, 56f);
            Image bg = UiKit.NewImage(parent, name, ProcSprites.RoundedRectGradient, BoomPalette.Rgb(18, 29, 56, 200), true);
            bg.rectTransform.PlaceInCenter(pos, size);
            UiStyle.GlossAndOutline(bg, size, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.22f), 0.055f);
            Image glow = UiKit.NewImage(bg.transform, name + "Glow", ProcSprites.Glow, BoomPalette.WithAlpha(dotColor, 0.40f));
            glow.rectTransform.PlaceInCenter(new Vector2(-112f, 0f), new Vector2(62f, 62f));
            Image dot = UiKit.NewImage(bg.transform, name + "Gem", ProcSprites.Hex, dotColor);
            dot.rectTransform.PlaceInCenter(new Vector2(-112f, 0f), new Vector2(22f, 22f));
            Text text = UiKit.NewText(bg.transform, name + "Text", label, 23, BoomPalette.Rgb(196, 210, 242, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.PlaceInCenter(new Vector2(14f, 0f), new Vector2(240f, 40f));
        }

        // ------------------------------------------------------------------ mode cards (Daily | Weekly | Puzzles)

        /// <summary>Shared shell for the three 300x186 competition cards under PLAY.</summary>
        private static Image BuildModeCard(RectTransform parent, string prefix, Vector2 pos, Color fill, Color accentColor)
        {
            Vector2 size = new Vector2(300f, 186f);
            Image shadow = UiKit.NewImage(parent, prefix + "ButtonShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.52f), true);
            shadow.rectTransform.PlaceInCenter(pos + new Vector2(0f, -12f), size + new Vector2(52f, 56f));
            Image bg = UiKit.NewImage(parent, prefix + "ButtonBg", ProcSprites.RoundedRectGradient, fill, true);
            bg.rectTransform.PlaceInCenter(pos, size);
            UiStyle.GlossAndOutline(bg, size, BoomPalette.WithAlpha(accentColor, 0.58f), 0.08f);
            Image accent = UiKit.NewImage(bg.transform, prefix + "Accent", ProcSprites.RoundedRect, accentColor, true);
            accent.rectTransform.PlaceInCenter(new Vector2(-142f, 0f), new Vector2(8f, 126f));
            return bg;
        }

        private void BuildDailyButton(RectTransform parent)
        {
            Vector2 pos = new Vector2(-320f, -420f);
            Image bg = BuildModeCard(parent, "Daily", pos, BoomPalette.Rgb(24, 22, 74, 255), BoomPalette.Gold);
            Image gemGlow = UiKit.NewImage(bg.transform, "DailyGemGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Gold, 0.30f));
            gemGlow.rectTransform.PlaceInCenter(new Vector2(-106f, 52f), new Vector2(84f, 84f));
            Image gem = UiKit.NewImage(bg.transform, "DailyGem", ProcSprites.Hex, BoomPalette.Tile2Warm);
            gem.rectTransform.PlaceInCenter(new Vector2(-106f, 52f), new Vector2(46f, 46f));
            Image gemStar = UiKit.NewImage(bg.transform, "DailyGemStar", ProcSprites.Star, BoomPalette.Rgb(255, 246, 218, 240));
            gemStar.rectTransform.PlaceInCenter(new Vector2(-106f, 52f), new Vector2(20f, 20f));
            Text title = UiKit.NewText(bg.transform, "DailyButtonText", "DAILY", 32, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.PlaceInCenter(new Vector2(14f, 50f), new Vector2(252f, 44f));
            UiStyle.TextShadow(title, new Vector2(1.5f, -2.5f), 0.42f);
            _dailyInfo = UiKit.NewText(bg.transform, "DailyInfoText", "", 22, BoomPalette.Rgb(226, 236, 255, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            _dailyInfo.rectTransform.PlaceInCenter(new Vector2(0f, 0f), new Vector2(272f, 32f));
            _dailyInfo2 = UiKit.NewText(bg.transform, "DailyInfoText2", "", 21, BoomPalette.Rgb(182, 200, 240, 255), TextAnchor.MiddleCenter);
            _dailyInfo2.rectTransform.PlaceInCenter(new Vector2(0f, -36f), new Vector2(272f, 28f));
            _dailyButton = new BoomHud.HudButton { Rect = bg.rectTransform, Background = bg, Label = title };
        }

        private void BuildWeeklyButton(RectTransform parent)
        {
            Vector2 pos = new Vector2(0f, -420f);
            Image bg = BuildModeCard(parent, "Weekly", pos, BoomPalette.Rgb(26, 20, 78, 255), Color.Lerp(BoomPalette.NeonViolet, BoomPalette.NeonPink, 0.35f));
            Image glow = UiKit.NewImage(bg.transform, "WeeklyIconGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.NeonPink, 0.32f));
            glow.rectTransform.PlaceInCenter(new Vector2(-106f, 52f), new Vector2(86f, 86f));
            Image icon = UiKit.NewImage(bg.transform, "WeeklyIcon", ProcSprites.Sparkle, BoomPalette.NeonPink);
            icon.rectTransform.PlaceInCenter(new Vector2(-106f, 52f), new Vector2(46f, 46f));
            Text title = UiKit.NewText(bg.transform, "WeeklyButtonText", "WEEKLY", 32, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.PlaceInCenter(new Vector2(14f, 50f), new Vector2(252f, 44f));
            UiStyle.TextShadow(title, new Vector2(1.5f, -2.5f), 0.42f);
            _weeklyInfo = UiKit.NewText(bg.transform, "WeeklyInfoText", "", 22, BoomPalette.Rgb(226, 236, 255, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            _weeklyInfo.rectTransform.PlaceInCenter(new Vector2(0f, 0f), new Vector2(272f, 32f));
            _weeklyInfo2 = UiKit.NewText(bg.transform, "WeeklyInfoText2", "", 21, BoomPalette.Rgb(182, 200, 240, 255), TextAnchor.MiddleCenter);
            _weeklyInfo2.rectTransform.PlaceInCenter(new Vector2(0f, -36f), new Vector2(272f, 28f));
            _weeklyButton = new BoomHud.HudButton { Rect = bg.rectTransform, Background = bg, Label = title };
        }

        private void BuildPuzzlesButton(RectTransform parent)
        {
            Vector2 pos = new Vector2(320f, -420f);
            Image bg = BuildModeCard(parent, "Puzzles", pos, BoomPalette.Rgb(22, 20, 76, 255), BoomPalette.NeonCyan);
            Image starGlow = UiKit.NewImage(bg.transform, "PuzzlesStarGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.NeonCyan, 0.34f));
            starGlow.rectTransform.PlaceInCenter(new Vector2(-106f, 52f), new Vector2(86f, 86f));
            Image star = UiKit.NewImage(bg.transform, "PuzzlesStar", ProcSprites.Star, BoomPalette.NeonCyan);
            star.rectTransform.PlaceInCenter(new Vector2(-106f, 52f), new Vector2(44f, 44f));
            Text title = UiKit.NewText(bg.transform, "PuzzlesButtonText", "PUZZLES", 32, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.PlaceInCenter(new Vector2(14f, 50f), new Vector2(252f, 44f));
            UiStyle.TextShadow(title, new Vector2(1.5f, -2.5f), 0.42f);
            _puzzleInfo = UiKit.NewText(bg.transform, "PuzzleInfoText", "", 22, BoomPalette.Rgb(226, 244, 255, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            _puzzleInfo.rectTransform.PlaceInCenter(new Vector2(0f, 0f), new Vector2(272f, 32f));
            _puzzleInfo2 = UiKit.NewText(bg.transform, "PuzzleInfoText2", "", 21, BoomPalette.Rgb(182, 200, 240, 255), TextAnchor.MiddleCenter);
            _puzzleInfo2.rectTransform.PlaceInCenter(new Vector2(0f, -36f), new Vector2(272f, 28f));
            _puzzlesButton = new BoomHud.HudButton { Rect = bg.rectTransform, Background = bg, Label = title };
        }

        private void BuildPlayButton(RectTransform parent)
        {
            Vector2 pos = new Vector2(0f, -196f);
            Vector2 size = new Vector2(940f, 232f);

            Image glow = UiKit.NewImage(parent, "PlayGlow", ProcSprites.Glow, BoomPalette.WithAlpha(Color.Lerp(BoomPalette.NeonCyan, BoomPalette.NeonViolet, 0.40f), 0.22f));
            glow.rectTransform.PlaceInCenter(pos, new Vector2(1480f, 590f));
            _playGlow = glow;

            Image shadow = UiKit.NewImage(parent, "PlayButtonShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.64f), true);
            shadow.rectTransform.PlaceInCenter(pos + new Vector2(0f, -16f), size + new Vector2(86f, 86f));

            Image bg = UiKit.NewImage(parent, "PlayButton", ProcSprites.RoundedRectGradient, PrimaryBlue, true);
            bg.rectTransform.PlaceInCenter(pos, size);
            UiStyle.GlossAndOutline(bg, size, BoomPalette.Rgb(196, 222, 255, 190), 0.16f);

            // Extra inner highlight strip for a candy-gloss look.
            Image innerShine = UiKit.NewImage(bg.transform, "PlayInnerShine", ProcSprites.RoundedRect, new Color(1f, 1f, 1f, 0.14f), true);
            innerShine.rectTransform.PlaceInCenter(new Vector2(0f, size.y * 0.5f - 38f), new Vector2(size.x - 130f, 16f));
            Image playSparkL = UiKit.NewImage(bg.transform, "PlaySparkL", ProcSprites.Sparkle, BoomPalette.WithAlpha(BoomPalette.NeonCyan, 0.85f));
            playSparkL.rectTransform.PlaceInCenter(new Vector2(-350f, 64f), new Vector2(32f, 32f));
            Image playSparkR = UiKit.NewImage(bg.transform, "PlaySparkR", ProcSprites.Sparkle, BoomPalette.WithAlpha(BoomPalette.NeonPink, 0.75f));
            playSparkR.rectTransform.PlaceInCenter(new Vector2(360f, -52f), new Vector2(24f, 24f));

            Image iconShadow = UiKit.NewImage(bg.transform, "PlayIconShadow", ProcSprites.Triangle, new Color(0.02f, 0.05f, 0.15f, 0.34f));
            iconShadow.rectTransform.PlaceInCenter(new Vector2(-168f, -2f), new Vector2(86f, 92f));

            Image icon = UiKit.NewImage(bg.transform, "PlayIcon", ProcSprites.Triangle, PrimaryInk);
            icon.rectTransform.PlaceInCenter(new Vector2(-172f, 3f), new Vector2(86f, 92f));
            _playIcon = icon.rectTransform;
            _playIconHome = _playIcon.anchoredPosition;

            Text label = UiKit.NewText(bg.transform, "PlayButtonText", "PLAY", 86, PrimaryInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.PlaceInCenter(new Vector2(54f, 4f), new Vector2(540f, 140f));
            UiStyle.TextShadow(label, new Vector2(2f, -4f), 0.36f);

            _playButton = new BoomHud.HudButton { Rect = bg.rectTransform, Background = bg, Label = label };
            BuildPlayAlternates(parent);
        }

        /// <summary>
        /// Alternate PLAY row shown when a saved run can be resumed: a wide CONTINUE button with a
        /// "LEVEL n • SCORE s" subtitle and a compact NEW RUN button next to it.
        /// </summary>
        private void BuildPlayAlternates(RectTransform parent)
        {
            _playAltRoot = UiKit.Rect("PlayAlternates", parent);
            _playAltRoot.PlaceInCenter(new Vector2(0f, -196f), new Vector2(940f, 232f));

            // --- CONTINUE (620x232, left) ---
            Image cShadow = UiKit.NewImage(_playAltRoot, "ContinueShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.60f), true);
            cShadow.rectTransform.PlaceInCenter(new Vector2(-160f, -14f), new Vector2(660f, 276f));
            Image cBg = UiKit.NewImage(_playAltRoot, "ContinueButtonBg", ProcSprites.RoundedRectGradient, PrimaryBlue, true);
            cBg.rectTransform.PlaceInCenter(new Vector2(-160f, 0f), new Vector2(620f, 232f));
            UiStyle.GlossAndOutline(cBg, new Vector2(620f, 232f), BoomPalette.Rgb(196, 222, 255, 190), 0.16f);
            Image cShine = UiKit.NewImage(cBg.transform, "ContinueShine", ProcSprites.RoundedRect, new Color(1f, 1f, 1f, 0.12f), true);
            cShine.rectTransform.PlaceInCenter(new Vector2(0f, 78f), new Vector2(500f, 14f));
            Image cIconShadow = UiKit.NewImage(cBg.transform, "ContinueIconShadow", ProcSprites.Triangle, new Color(0.02f, 0.05f, 0.15f, 0.32f));
            cIconShadow.rectTransform.PlaceInCenter(new Vector2(-232f, -2f), new Vector2(64f, 68f));
            Image cIcon = UiKit.NewImage(cBg.transform, "ContinueIcon", ProcSprites.Triangle, PrimaryInk);
            cIcon.rectTransform.PlaceInCenter(new Vector2(-236f, 2f), new Vector2(64f, 68f));
            Text cLabel = UiKit.NewText(cBg.transform, "ContinueButtonText", "CONTINUE", 68, PrimaryInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            cLabel.rectTransform.PlaceInCenter(new Vector2(44f, 28f), new Vector2(500f, 86f));
            UiStyle.TextShadow(cLabel, new Vector2(2f, -4f), 0.34f);
            _continueSub = UiKit.NewText(cBg.transform, "ContinueSubText", "LEVEL 1  \u2022  SCORE 0", 26, BoomPalette.Rgb(214, 228, 255, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            _continueSub.rectTransform.PlaceInCenter(new Vector2(44f, -46f), new Vector2(520f, 38f));
            _continueButton = new BoomHud.HudButton { Rect = cBg.rectTransform, Background = cBg, Label = cLabel };

            // --- NEW RUN (300x232, right) ---
            Image nShadow = UiKit.NewImage(_playAltRoot, "NewRunShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.52f), true);
            nShadow.rectTransform.PlaceInCenter(new Vector2(320f, -14f), new Vector2(338f, 276f));
            Image nBg = UiKit.NewImage(_playAltRoot, "NewRunButtonBg", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(34, 26, 88, 255), true);
            nBg.rectTransform.PlaceInCenter(new Vector2(320f, 0f), new Vector2(300f, 232f));
            UiStyle.GlossAndOutline(nBg, new Vector2(300f, 232f), BoomPalette.WithAlpha(BoomPalette.NeonCyan, 0.42f), 0.12f);
            Text nLabel = UiKit.NewText(nBg.transform, "NewRunButtonText", "NEW RUN", 40, BoomPalette.Rgb(232, 238, 255, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            nLabel.rectTransform.PlaceInCenter(new Vector2(0f, 0f), new Vector2(280f, 160f));
            UiStyle.TextShadow(nLabel, new Vector2(1.5f, -3f), 0.35f);
            _newRunButton = new BoomHud.HudButton { Rect = nBg.rectTransform, Background = nBg, Label = nLabel };

            _playAltRoot.gameObject.SetActive(false);
        }

        /// <summary>Switches the PLAY row between the single PLAY button and CONTINUE + NEW RUN.</summary>
        public void SetResume(bool hasSavedRun, string summary)
        {
            if (_playAltRoot == null) return;
            _playAltRoot.gameObject.SetActive(hasSavedRun);
            if (_playButton != null && _playButton.Background != null) _playButton.Background.gameObject.SetActive(!hasSavedRun);
            if (_continueSub != null) _continueSub.text = summary ?? string.Empty;
        }

        private static void AddStat(Transform card, string id, string caption, Color valueColor, Color accent, out Text valueText)
        {
            if (card == null) { valueText = null; return; }
            Text cap = UiKit.NewText(card, id + "Caption", caption, 25, BoomPalette.TextCaption, TextAnchor.MiddleCenter, FontStyle.Bold);
            cap.rectTransform.PlaceInCenter(new Vector2(0f, 42f), new Vector2(280f, 32f));
            valueText = UiKit.NewText(card, id + "Value", "0", 50, valueColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            valueText.rectTransform.PlaceInCenter(new Vector2(0f, -4f), new Vector2(280f, 64f));
            Image line = UiKit.NewImage(card, id + "Accent", ProcSprites.RoundedRect, BoomPalette.WithAlpha(accent, 0.85f), true);
            line.rectTransform.PlaceInCenter(new Vector2(0f, -54f), new Vector2(68f, 5f));
        }

        // ------------------------------------------------------------------ card shell

        /// <summary>Shadow + gradient fill + sheen + accent line for a centred page card.</summary>
        private static void BuildCardShell(RectTransform card, string prefix, Vector2 size)
        {
            Image shadow = UiKit.NewImage(card.parent, prefix + "CardShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.62f), true);
            shadow.rectTransform.PlaceInCenter(card.anchoredPosition + new Vector2(0f, -10f), size + new Vector2(124f, 124f));
            shadow.transform.SetSiblingIndex(card.GetSiblingIndex()); // behind the card

            Image border = UiKit.NewImage(card, prefix + "Border", ProcSprites.RoundedRectOutline, CardBorder, true);
            border.rectTransform.PlaceInCenter(Vector2.zero, size);
            Image fill = UiKit.NewImage(card, prefix + "Fill", ProcSprites.RoundedRectGradient, CardFill, true);
            fill.rectTransform.PlaceInCenter(Vector2.zero, size - new Vector2(8f, 8f));
            Image haloTop = UiKit.NewImage(card, prefix + "HaloTop", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile3Cool, 0.22f));
            haloTop.rectTransform.PlaceInCenter(new Vector2(0f, size.y * 0.5f - 230f), new Vector2(size.x * 0.94f, 420f));
            Image haloBottom = UiKit.NewImage(card, prefix + "HaloBottom", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile1Hot, 0.10f));
            haloBottom.rectTransform.PlaceInCenter(new Vector2(0f, -size.y * 0.5f + 240f), new Vector2(size.x * 0.90f, 380f));
            Image sheen = UiKit.NewImage(card, prefix + "Sheen", ProcSprites.RoundedRect, new Color(1f, 1f, 1f, 0.05f), true);
            sheen.rectTransform.PlaceInCenter(new Vector2(0f, size.y * 0.5f - size.y * 0.15f - 10f), new Vector2(size.x - 34f, size.y * 0.24f));
            Image accent = UiKit.NewImage(card, prefix + "TopAccent", ProcSprites.RoundedRect, BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Gold, BoomPalette.NeonCyan, 0.18f), 0.72f), true);
            accent.rectTransform.PlaceInCenter(new Vector2(0f, size.y * 0.5f - 4f), new Vector2(180f, 5f));
        }

        private void BuildHowTo()
        {
            _howToRoot = UiKit.Rect("HowToRoot", _root).AnchorStretch();
            _howToGroup = _howToRoot.gameObject.AddComponent<CanvasGroup>();
            Image dim = UiKit.NewImage(_howToRoot, "HowToDim", null, DimColor);
            dim.rectTransform.AnchorStretch();

            _howToCard = UiKit.Rect("HowToCard", _howToRoot);
            _howToCard.PlaceInCenter(Vector2.zero, new Vector2(1000f, 1240f));
            BuildCardShell(_howToCard, "HowTo", new Vector2(1000f, 1240f));

            Text title = UiKit.NewText(_howToCard, "HowToTitle", "HOW TO PLAY", 66, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.PlaceInCenter(new Vector2(0f, 536f), new Vector2(880f, 92f));
            UiStyle.TextShadow(title, new Vector2(0f, -5f), 0.5f);
            UiStyle.Divider(_howToCard, "HowToTitleDivider", new Vector2(0f, 472f), 330f, BoomPalette.WithAlpha(BoomPalette.Gold, 0.40f));

            float[] ys = { 392f, 238f, 84f, -70f, -224f };
            MakeMiniGem(_howToCard, new Vector2(-408f, ys[0]), 3, 112f, 0f, false, false, false, "HowToGem1");
            AddHowToRow(_howToCard, 1, ys[0], "Tap a gem to hit it", "Every tap lowers its number by 1.");
            MakeMiniGem(_howToCard, new Vector2(-408f, ys[1]), 1, 112f, 0f, false, false, true, "HowToGem2");
            AddHowToRow(_howToCard, 2, ys[1], "At 0 it bursts", "It hits every neighbour by 1. Neighbours that reach 0 burst too — chains react on their own!");
            MakeMiniGem(_howToCard, new Vector2(-408f, ys[2]), 3, 112f, 0f, true, false, false, "HowToGem3");
            AddHowToRow(_howToCard, 3, ys[2], "Gold ×2 bombs hit twice", "When a gold-rimmed gem bursts, every neighbour takes 2 hits.");
            MakeMiniGem(_howToCard, new Vector2(-408f, ys[3]), 0, 112f, 0f, false, true, false, "HowToGem4");
            AddHowToRow(_howToCard, 4, ys[3], "Grey stones block the chain", "They can't be tapped or hit and they stop the chain — plan around them.");
            MakeMiniGem(_howToCard, new Vector2(-408f, ys[4]), 2, 112f, 0f, false, false, false, "HowToGem5");
            AddHowToRow(_howToCard, 5, ys[4], "Beat the taps, build a streak", "Clear the board before its taps run out. Clean clears raise your STREAK. Out of taps? Watch an ad.");

            for (int i = 0; i < 4; i++)
            {
                float sepY = (ys[i] + ys[i + 1]) * 0.5f;
                Image sep = UiKit.NewImage(_howToCard, "HowToSep" + i, ProcSprites.RoundedRect, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.14f), true);
                sep.rectTransform.PlaceInCenter(new Vector2(90f, sepY), new Vector2(800f, 2f));
            }

            _howToCloseButton = MakeButton(_howToCard, "HowToClose", "GOT IT", 48, new Vector2(0f, -506f), new Vector2(720f, 164f),
                PrimaryBlue, PrimaryInk, new Vector2(0f, -12f), PrimaryShadow, true);
        }

        private static void AddHowToRow(RectTransform card, int index, float y, string head, string sub)
        {
            Text headText = UiKit.NewText(card, "HowToHead" + index, head, 36, BoomPalette.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            headText.rectTransform.PlaceInCenter(new Vector2(100f, y + 36f), new Vector2(790f, 50f));
            Text subText = UiKit.NewText(card, "HowToSub" + index, sub, 27, BoomPalette.Rgb(182, 198, 234, 255), TextAnchor.UpperLeft);
            subText.horizontalOverflow = HorizontalWrapMode.Wrap;
            subText.verticalOverflow = VerticalWrapMode.Overflow;
            subText.lineSpacing = 1.02f;
            subText.rectTransform.PlaceInCenter(new Vector2(100f, y - 42f), new Vector2(790f, 88f));
        }

        private void BuildSettings()
        {
            _settingsRoot = UiKit.Rect("SettingsRoot", _root).AnchorStretch();
            _settingsGroup = _settingsRoot.gameObject.AddComponent<CanvasGroup>();
            Image dim = UiKit.NewImage(_settingsRoot, "SettingsDim", null, DimColor);
            dim.rectTransform.AnchorStretch();

            _settingsCard = UiKit.Rect("SettingsCard", _settingsRoot);
            _settingsCard.PlaceInCenter(Vector2.zero, new Vector2(960f, 1180f));
            BuildCardShell(_settingsCard, "Settings", new Vector2(960f, 1180f));

            Text title = UiKit.NewText(_settingsCard, "SettingsTitle", "SETTINGS", 66, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.PlaceInCenter(new Vector2(0f, 528f), new Vector2(880f, 92f));
            UiStyle.TextShadow(title, new Vector2(0f, -5f), 0.5f);
            UiStyle.Divider(_settingsCard, "SettingsTitleDivider", new Vector2(0f, 466f), 290f, BoomPalette.WithAlpha(BoomPalette.Gold, 0.36f));

            // Row plates behind the three toggles (sound, vibration, effects).
            float[] rowY = { 356f, 214f, 72f };
            string[] rowNames = { "SettingsRowSound", "SettingsRowVibration", "SettingsRowEffects" };
            for (int i = 0; i < rowY.Length; i++)
            {
                Image row = UiKit.NewImage(_settingsCard, rowNames[i], ProcSprites.RoundedRectGradient, BoomPalette.Rgb(26, 22, 72, 185), true);
                row.rectTransform.PlaceInCenter(new Vector2(0f, rowY[i]), new Vector2(880f, 132f));
                UiStyle.GlossAndOutline(row, new Vector2(880f, 132f), BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.24f), 0.05f);
            }

            Text soundLabel = UiKit.NewText(_settingsCard, "SettingsSoundLabel", "SOUND", 38, BoomPalette.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            soundLabel.rectTransform.PlaceInCenter(new Vector2(-205f, rowY[0] + 24f), new Vector2(440f, 46f));
            Text soundNote = UiKit.NewText(_settingsCard, "SettingsSoundNote", "Taps, bursts, jingles and ambient music", 23, BoomPalette.TextCaption, TextAnchor.MiddleLeft);
            soundNote.rectTransform.PlaceInCenter(new Vector2(-205f, rowY[0] - 21f), new Vector2(450f, 32f));
            _soundButton = MakeButton(_settingsCard, "SoundToggle", "ON", 44, new Vector2(268f, rowY[0]), new Vector2(292f, 108f),
                PrimaryBlue, PrimaryInk, new Vector2(0f, -9f), PrimaryShadow);

            Text vibLabel = UiKit.NewText(_settingsCard, "SettingsVibrationLabel", "VIBRATION", 38, BoomPalette.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            vibLabel.rectTransform.PlaceInCenter(new Vector2(-205f, rowY[1] + 24f), new Vector2(440f, 46f));
            Text vibNote = UiKit.NewText(_settingsCard, "SettingsVibrationNote", "Haptic pulse on bursts and big chains", 23, BoomPalette.TextCaption, TextAnchor.MiddleLeft);
            vibNote.rectTransform.PlaceInCenter(new Vector2(-205f, rowY[1] - 21f), new Vector2(450f, 32f));
            _vibrationButton = MakeButton(_settingsCard, "VibrationToggle", "ON", 44, new Vector2(268f, rowY[1]), new Vector2(292f, 108f),
                PrimaryBlue, PrimaryInk, new Vector2(0f, -9f), PrimaryShadow);

            Text fxLabel = UiKit.NewText(_settingsCard, "SettingsEffectsLabel", "EFFECTS", 38, BoomPalette.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            fxLabel.rectTransform.PlaceInCenter(new Vector2(-205f, rowY[2] + 24f), new Vector2(440f, 46f));
            Text fxNote = UiKit.NewText(_settingsCard, "SettingsEffectsNote", "FULL for neon glow, LITE for calmer motion", 23, BoomPalette.TextCaption, TextAnchor.MiddleLeft);
            fxNote.rectTransform.PlaceInCenter(new Vector2(-205f, rowY[2] - 21f), new Vector2(460f, 32f));
            _effectsButton = MakeButton(_settingsCard, "EffectsToggle", "FULL", 40, new Vector2(268f, rowY[2]), new Vector2(292f, 108f),
                PrimaryBlue, PrimaryInk, new Vector2(0f, -9f), PrimaryShadow);

            _exportButton = MakeButton(_settingsCard, "ExportStats", "EXPORT STATS", 40, new Vector2(0f, -74f), new Vector2(820f, 124f),
                BoomPalette.Rgb(30, 26, 86, 255), BoomPalette.Rgb(220, 230, 255, 255));

            _resetButton = MakeButton(_settingsCard, "ResetProgress", "RESET PROGRESS", 40, new Vector2(0f, -208f), new Vector2(820f, 124f),
                BoomPalette.Rgb(100, 38, 58, 255), BoomPalette.Rgb(255, 208, 204, 255));
            Text resetNote = UiKit.NewText(_settingsCard, "SettingsResetNote", "Clears scores, stars, achievements, streaks and stats", 26, BoomPalette.TextCaption, TextAnchor.MiddleCenter);
            resetNote.rectTransform.PlaceInCenter(new Vector2(0f, -296f), new Vector2(860f, 36f));

            _settingsCloseButton = MakeButton(_settingsCard, "SettingsClose", "BACK", 46, new Vector2(0f, -394f), new Vector2(780f, 142f),
                PrimaryBlue, PrimaryInk, new Vector2(0f, -11f), PrimaryShadow, true);

            Text version = UiKit.NewText(_settingsCard, "SettingsVersion", "CHAINOKU   •   ALPHA 0.12", 26, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.70f), TextAnchor.MiddleCenter, FontStyle.Bold);
            version.rectTransform.PlaceInCenter(new Vector2(0f, -500f), new Vector2(840f, 34f));
        }

        // ------------------------------------------------------------------ profile page (stats, recent runs, achievements, themes)

        private static readonly string[] ProfileCaptions =
        {
            "BEST SCORE", "BEST LEVEL", "BEST CHAIN", "BOARDS CLEARED",
            "RUNS PLAYED", "DAILY STREAK", "BEST DAILY", "ACHIEVEMENTS"
        };

        private void BuildProfile()
        {
            _profileRoot = UiKit.Rect("ProfileRoot", _root).AnchorStretch();
            _profileGroup = _profileRoot.gameObject.AddComponent<CanvasGroup>();
            Image dim = UiKit.NewImage(_profileRoot, "ProfileDim", null, DimColor);
            dim.rectTransform.AnchorStretch();

            _profileCard = UiKit.Rect("ProfileCard", _profileRoot);
            _profileCard.PlaceInCenter(Vector2.zero, new Vector2(1100f, 1840f));
            BuildCardShell(_profileCard, "Profile", new Vector2(1100f, 1840f));

            Text title = UiKit.NewText(_profileCard, "ProfileTitle", "PROFILE", 66, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.PlaceInCenter(new Vector2(0f, 846f), new Vector2(800f, 92f));
            UiStyle.TextShadow(title, new Vector2(0f, -5f), 0.5f);
            UiStyle.Divider(_profileCard, "ProfileTitleDivider", new Vector2(0f, 790f), 330f, BoomPalette.WithAlpha(BoomPalette.Gold, 0.42f));

            // 2 rows x 4 lifetime stat cells with glossy plates.
            float[] xs = { -377f, -126f, 126f, 377f };
            for (int i = 0; i < ProfileCaptions.Length; i++)
            {
                int row = i / 4;
                int col = i % 4;
                float capY = row == 0 ? 744f : 652f;
                float cellY = row == 0 ? 690f : 598f;
                float x = xs[col];
                Text cap = UiKit.NewText(_profileCard, "ProfileStatCaption" + i, ProfileCaptions[i], 23, BoomPalette.TextCaption, TextAnchor.MiddleCenter, FontStyle.Bold);
                cap.rectTransform.PlaceInCenter(new Vector2(x, capY), new Vector2(236f, 30f));
                Image cell = UiKit.NewImage(_profileCard, "ProfileStatCell" + i, ProcSprites.RoundedRectGradient, BoomPalette.Rgb(26, 22, 72, 236), true);
                cell.rectTransform.PlaceInCenter(new Vector2(x, cellY), new Vector2(236f, 62f));
                UiStyle.GlossAndOutline(cell, new Vector2(236f, 62f), BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.28f), 0.06f);
                Text val = UiKit.NewText(cell.transform, "ProfileStatValue" + i, "0", 36, i == 0 ? BoomPalette.Gold : BoomPalette.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
                val.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(228f, 58f));
                _profileStats[i] = val;
            }

            // Last-10-runs mini bar chart.
            Text recentCap = UiKit.NewText(_profileCard, "ProfileRecentCaption", "RECENT RUNS", 24, BoomPalette.TextCaption, TextAnchor.MiddleCenter, FontStyle.Bold);
            recentCap.rectTransform.PlaceInCenter(new Vector2(0f, 532f), new Vector2(960f, 30f));
            Image plot = UiKit.NewImage(_profileCard, "ProfileRecentPlot", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(20, 16, 58, 224), true);
            plot.rectTransform.PlaceInCenter(new Vector2(0f, 458f), new Vector2(960f, 112f));
            UiStyle.GlossAndOutline(plot, new Vector2(960f, 112f), BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.20f), 0.04f);
            Image plotBase = UiKit.NewImage(_profileCard, "ProfileRecentBase", ProcSprites.RoundedRect, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.25f), true);
            plotBase.rectTransform.PlaceInCenter(new Vector2(0f, 404f), new Vector2(920f, 2.5f));
            for (int i = 0; i < 10; i++)
            {
                Image bar = UiKit.NewImage(_profileCard, "ProfileRecentBar" + i, ProcSprites.RoundedRectGradient, BoomPalette.Rgb(70, 76, 154, 150), true);
                bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(-432f + i * 96f, 408f), new Vector2(58f, 6f));
                _recentBars[i] = bar;
            }

            // Themes: 6 unlockable palettes as 3x2 large chips with palette swatches.
            Text themesCap = UiKit.NewText(_profileCard, "ProfileThemesCaption", "THEMES  •  TAP TO EQUIP", 24, BoomPalette.TextCaption, TextAnchor.MiddleCenter, FontStyle.Bold);
            themesCap.rectTransform.PlaceInCenter(new Vector2(0f, 370f), new Vector2(960f, 30f));
            float[] chipX = { -320f, 0f, 320f };
            for (int i = 0; i < BoomThemes.Count; i++)
            {
                float x = chipX[i % 3];
                float y = i < 3 ? 288f : 162f;
                Image chipShadow = UiKit.NewImage(_profileCard, "Theme" + i + "Shadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.42f), true);
                chipShadow.rectTransform.PlaceInCenter(new Vector2(x, y - 7f), new Vector2(346f, 152f));
                Image bg = UiKit.NewImage(_profileCard, "ThemeButton" + i, ProcSprites.RoundedRectGradient, BoomPalette.Rgb(26, 22, 72, 240), true);
                bg.rectTransform.PlaceInCenter(new Vector2(x, y), new Vector2(306f, 112f));
                UiStyle.GlossAndOutline(bg, new Vector2(306f, 112f), BoomPalette.WithAlpha(BoomPalette.TextMain, 0.16f), 0.07f);
                Color[] pal = { BoomThemes.All[i].Tile4, BoomThemes.All[i].Tile3, BoomThemes.All[i].Tile2, BoomThemes.All[i].Tile1 };
                for (int s = 0; s < 4; s++)
                {
                    Image sw = UiKit.NewImage(bg.transform, "ThemeSwatch" + i + "_" + s, ProcSprites.RoundedRect, pal[s], true);
                    sw.rectTransform.PlaceInCenter(new Vector2(-60f + s * 40f, 22f), new Vector2(46f, 14f));
                    _themeSwatches[i, s] = sw;
                }
                Text label = UiKit.NewText(bg.transform, "ThemeButtonText", BoomThemes.All[i].Name, 25, DarkInk, TextAnchor.MiddleCenter, FontStyle.Bold);
                label.rectTransform.PlaceInCenter(new Vector2(0f, -17f), new Vector2(290f, 36f));
                Image ring = UiKit.NewImage(bg.transform, "ThemeSelectedRing", ProcSprites.RoundedRectOutline, BoomPalette.Gold, true);
                ring.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(318f, 124f));
                ring.gameObject.SetActive(false);
                _themeRings[i] = ring;
                _themeButtons[i] = new BoomHud.HudButton { Rect = bg.rectTransform, Background = bg, Label = label };
            }
            _themeNote = UiKit.NewText(_profileCard, "ProfileThemeNote", "", 24, BoomPalette.TextCaption, TextAnchor.MiddleCenter);
            _themeNote.rectTransform.PlaceInCenter(new Vector2(0f, 72f), new Vector2(980f, 34f));

            // Achievements: 2 columns x 9 rows, each with a star badge, title and requirement.
            _profileAchHeader = UiKit.NewText(_profileCard, "ProfileAchHeader", "ACHIEVEMENTS", 28, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _profileAchHeader.rectTransform.PlaceInCenter(new Vector2(0f, 22f), new Vector2(960f, 40f));
            for (int i = 0; i < BoomAchievements.Count; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x = col == 0 ? -248f : 248f;
                float y = -40f - row * 74f;
                Image box = UiKit.NewImage(_profileCard, "ProfileAchBox" + i, ProcSprites.RoundedRectGradient, BoomPalette.Rgb(24, 20, 66, 228), true);
                box.rectTransform.PlaceInCenter(new Vector2(x, y - 2f), new Vector2(484f, 72f));
                UiStyle.GlossAndOutline(box, new Vector2(484f, 72f), BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.18f), 0.04f);
                Image icon = UiKit.NewImage(_profileCard, "ProfileAchIcon" + i, ProcSprites.Star, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.35f));
                icon.rectTransform.PlaceInCenter(new Vector2(x - 208f, y - 2f), new Vector2(32f, 32f));
                _achIcons[i] = icon;
                Text t = UiKit.NewText(_profileCard, "ProfileAch" + i, BoomAchievements.All[i].Title, 24, BoomPalette.TextCaption, TextAnchor.MiddleLeft, FontStyle.Bold);
                t.rectTransform.PlaceInCenter(new Vector2(x + 18f, y + 13f), new Vector2(414f, 30f));
                Text d = UiKit.NewText(_profileCard, "ProfileAchDesc" + i, BoomAchievements.All[i].Desc, 19, BoomPalette.TextCaption, TextAnchor.MiddleLeft);
                d.rectTransform.PlaceInCenter(new Vector2(x + 18f, y - 15f), new Vector2(414f, 28f));
                _profileAch[i] = t;
                _profileAchDesc[i] = d;
            }

            _profileCloseButton = MakeButton(_profileCard, "ProfileClose", "BACK", 46, new Vector2(0f, -768f), new Vector2(680f, 144f),
                PrimaryBlue, PrimaryInk, new Vector2(0f, -10f), PrimaryShadow, true);
            _profileRank = UiKit.NewText(_profileCard, "ProfileRank", "", 26, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _profileRank.rectTransform.PlaceInCenter(new Vector2(0f, -850f), new Vector2(1000f, 36f));
            Text foot = UiKit.NewText(_profileCard, "ProfileFoot", "Earn themes with Daily streaks and achievements", 22, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.80f), TextAnchor.MiddleCenter);
            foot.rectTransform.PlaceInCenter(new Vector2(0f, -886f), new Vector2(1000f, 28f));
        }

        // ------------------------------------------------------------------ puzzles page (12 star-rated boards)

        private void BuildPuzzles()
        {
            _puzzlesRoot = UiKit.Rect("PuzzlesRoot", _root).AnchorStretch();
            _puzzlesGroup = _puzzlesRoot.gameObject.AddComponent<CanvasGroup>();
            Image dim = UiKit.NewImage(_puzzlesRoot, "PuzzlesDim", null, DimColor);
            dim.rectTransform.AnchorStretch();

            _puzzlesCard = UiKit.Rect("PuzzlesCard", _puzzlesRoot);
            _puzzlesCard.PlaceInCenter(Vector2.zero, new Vector2(1100f, 1840f));
            BuildCardShell(_puzzlesCard, "Puzzles", new Vector2(1100f, 1840f));

            Text title = UiKit.NewText(_puzzlesCard, "PuzzlesTitle", "PUZZLES", 66, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.PlaceInCenter(new Vector2(0f, 846f), new Vector2(800f, 92f));
            UiStyle.TextShadow(title, new Vector2(0f, -5f), 0.5f);
            UiStyle.Divider(_puzzlesCard, "PuzzlesTitleDivider", new Vector2(0f, 790f), 330f, BoomPalette.WithAlpha(BoomPalette.Gold, 0.42f));
            Text sub = UiKit.NewText(_puzzlesCard, "PuzzlesSub", "CLEAR A PUZZLE TO UNLOCK THE NEXT  •  EARN UP TO 36 STARS", 24, BoomPalette.TextCaption, TextAnchor.MiddleCenter, FontStyle.Bold);
            sub.rectTransform.PlaceInCenter(new Vector2(0f, 738f), new Vector2(1020f, 36f));

            float[] xs = { -344f, 0f, 344f };
            float[] ys = { 566f, 288f, 10f, -268f };
            for (int i = 0; i < PuzzleMode.Count; i++)
            {
                float x = xs[i % 3];
                float y = ys[i / 3];
                Vector2 chipSize = new Vector2(320f, 246f);
                Image shadow = UiKit.NewImage(_puzzlesCard, "PuzzleChipShadow" + i, ProcSprites.Shadow, UiStyle.ShadowColor(0.42f), true);
                shadow.rectTransform.PlaceInCenter(new Vector2(x, y - 8f), new Vector2(366f, 292f));
                Image bg = UiKit.NewImage(_puzzlesCard, "PuzzleChip" + i, ProcSprites.RoundedRectGradient, BoomPalette.Rgb(28, 24, 78, 244), true);
                bg.rectTransform.PlaceInCenter(new Vector2(x, y), chipSize);
                UiStyle.GlossAndOutline(bg, chipSize, BoomPalette.WithAlpha(BoomPalette.TextMain, 0.16f), 0.06f);

                Text num = UiKit.NewText(bg.transform, "PuzzleNum" + i, (i + 1).ToString("00"), 56, BoomPalette.Rgb(232, 238, 255, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
                num.rectTransform.PlaceInCenter(new Vector2(0f, 58f), new Vector2(290f, 70f));
                for (int s = 0; s < 3; s++)
                {
                    Image star = UiKit.NewImage(bg.transform, "PuzzleChipStar" + i + "_" + s, ProcSprites.Star, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.28f));
                    star.rectTransform.PlaceInCenter(new Vector2((s - 1) * 66f, -4f), new Vector2(58f, 58f));
                    _puzzleChipStars[i, s] = star;
                }
                Text info = UiKit.NewText(bg.transform, "PuzzleChipInfo" + i, "LOCKED", 22, BoomPalette.TextCaption, TextAnchor.MiddleCenter, FontStyle.Bold);
                info.rectTransform.PlaceInCenter(new Vector2(0f, -82f), new Vector2(290f, 30f));
                _puzzleChipInfo[i] = info;

                Image ring = UiKit.NewImage(_puzzlesCard, "PuzzleChipRing" + i, ProcSprites.RoundedRectOutline, BoomPalette.Gold, true);
                ring.rectTransform.PlaceInCenter(new Vector2(x, y), new Vector2(330f, 256f));
                ring.gameObject.SetActive(false);
                _puzzleChipRings[i] = ring;
                _puzzleChips[i] = new BoomHud.HudButton { Rect = bg.rectTransform, Background = bg, Label = num };
            }

            // Total stars plate under the grid.
            Image plate = UiKit.NewImage(_puzzlesCard, "PuzzleSummaryPlate", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(20, 16, 58, 232), true);
            plate.rectTransform.PlaceInCenter(new Vector2(0f, -478f), new Vector2(960f, 108f));
            UiStyle.GlossAndOutline(plate, new Vector2(960f, 108f), BoomPalette.WithAlpha(BoomPalette.Gold, 0.32f), 0.05f);
            _puzzleSummary = UiKit.NewText(plate.transform, "PuzzleSummary", "TOTAL STARS  0 / 36", 30, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _puzzleSummary.rectTransform.PlaceInCenter(new Vector2(0f, 22f), new Vector2(900f, 40f));
            Image track = UiKit.NewImage(plate.transform, "PuzzleSummaryTrack", ProcSprites.RoundedRect, BoomPalette.Rgb(7, 6, 28, 232), true);
            track.rectTransform.PlaceInCenter(new Vector2(0f, -18f), new Vector2(860f, 12f));
            _puzzleSummaryFill = UiKit.NewImage(track.transform, "PuzzleSummaryFill", ProcSprites.RoundedRect, BoomPalette.Gold, true);
            _puzzleSummaryFill.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 12f));

            _puzzleNote = UiKit.NewText(_puzzlesCard, "PuzzleNote", "Tap an unlocked puzzle to play  •  each clear unlocks the next", 25, BoomPalette.Rgb(196, 212, 248, 255), TextAnchor.MiddleCenter, FontStyle.Bold);
            _puzzleNote.rectTransform.PlaceInCenter(new Vector2(0f, -588f), new Vector2(1000f, 38f));
            _puzzlesCloseButton = MakeButton(_puzzlesCard, "PuzzlesClose", "BACK", 46, new Vector2(0f, -716f), new Vector2(780f, 144f),
                PrimaryBlue, PrimaryInk, new Vector2(0f, -10f), PrimaryShadow, true);
            Text foot = UiKit.NewText(_puzzlesCard, "PuzzlesFoot", "3 STARS: CLEAR AT PAR  •  2 STARS: CLOSE  •  1 STAR: WITHIN BUDGET", 22, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.82f), TextAnchor.MiddleCenter, FontStyle.Bold);
            foot.rectTransform.PlaceInCenter(new Vector2(0f, -852f), new Vector2(1020f, 28f));
        }

        private static BoomHud.HudButton MakeButton(Transform parent, string name, string label, int fontSize, Vector2 position, Vector2 size,
            Color background, Color textColor, Vector2? shadowOffset = null, Color? shadowColor = null, bool labelShadow = false, Vector2? labelOffset = null)
        {
            Image shadow = UiKit.NewImage(parent, name + "ButtonShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.50f), true);
            shadow.rectTransform.PlaceInCenter(position + (shadowOffset ?? new Vector2(0f, -8f)), size + new Vector2(46f, 46f));
            Image bg = UiKit.NewImage(parent, name + "Button", ProcSprites.RoundedRectGradient, background, true);
            bg.rectTransform.PlaceInCenter(position, size);
            Color outline = BoomPalette.WithAlpha(Color.Lerp(background, Color.white, 0.72f), 0.30f);
            UiStyle.GlossAndOutline(bg, size, outline, 0.09f);
            Text text = UiKit.NewText(bg.transform, name + "ButtonText", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Vector2 lo = labelOffset ?? Vector2.zero;
            text.rectTransform.PlaceInCenter(lo, size);
            if (labelShadow) UiStyle.TextShadow(text, new Vector2(1.5f, -2.5f), 0.35f);
            return new BoomHud.HudButton { Rect = bg.rectTransform, Background = bg, Label = text };
        }

        /// <summary>A small decorative gem for the logo and the how-to card (never interactive).</summary>
        private static RectTransform MakeMiniGem(Transform parent, Vector2 pos, int number, float size, float angle,
            bool bomb, bool stone, bool ring, string id)
        {
            RectTransform root = UiKit.Rect(id, parent);
            root.PlaceInCenter(pos, new Vector2(size + 36f, size + 36f));
            root.localEulerAngles = new Vector3(0f, 0f, angle);

            Color col = stone ? BoomPalette.StoneFill : BoomPalette.ForValue(number);

            Image soft = UiKit.NewImage(root, id + "Soft", ProcSprites.Shadow, new Color(0.01f, 0.01f, 0.05f, 0.55f), true);
            soft.rectTransform.PlaceInCenter(new Vector2(0f, -size * 0.12f), new Vector2(size + 92f, size + 92f));

            Image glow = UiKit.NewImage(root, id + "Glow", ProcSprites.Glow,
                BoomPalette.WithAlpha(stone ? BoomPalette.Tile3Cool : col, stone ? 0.18f : 0.34f));
            glow.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(size * 1.95f, size * 1.95f));

            if (ring)
            {
                Image ringImg = UiKit.NewImage(root, id + "Ring", ProcSprites.RingOutline, BoomPalette.WithAlpha(BoomPalette.Gold, 0.95f));
                ringImg.rectTransform.PlaceInCenter(new Vector2(0f, 1f), new Vector2(size + 30f, size + 30f));
            }

            Image hex = UiKit.NewImage(root, id + "Hex", stone ? ProcSprites.Rock : ProcSprites.Gem(col), Color.white);
            hex.rectTransform.PlaceInCenter(new Vector2(0f, size * 0.012f), new Vector2(size, size));

            if (stone) return root;

            if (bomb)
            {
                Image rim = UiKit.NewImage(root, id + "Rim", ProcSprites.HexOutline, BoomPalette.WithAlpha(BoomPalette.BombGold, 0.97f));
                rim.rectTransform.PlaceInCenter(new Vector2(0f, size * 0.012f), new Vector2(size - 4f, size - 4f));
                Image badge = UiKit.NewImage(root, id + "Badge", ProcSprites.RoundedRectGradient, BoomPalette.BombGold, true);
                badge.rectTransform.PlaceInCenter(new Vector2(0f, -size * 0.25f), new Vector2(size * 0.64f, size * 0.36f));
                UiStyle.GlossAndOutline(badge, new Vector2(size * 0.64f, size * 0.36f), new Color(1f, 1f, 1f, 0.45f), 0.10f);
                Text badgeText = UiKit.NewText(root, id + "BadgeText", "×2", Mathf.RoundToInt(size * 0.24f), BoomPalette.NumberInk, TextAnchor.MiddleCenter, FontStyle.Bold);
                badgeText.rectTransform.PlaceInCenter(new Vector2(0f, -size * 0.25f), new Vector2(size * 0.64f, size * 0.36f));
            }

            int fontSize = Mathf.RoundToInt(size * (bomb ? 0.38f : 0.47f));
            Text num = UiKit.NewText(root, id + "Num", number.ToString(), fontSize, BoomPalette.NumberInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            num.rectTransform.PlaceInCenter(new Vector2(0f, bomb ? size * 0.07f : size * 0.008f), new Vector2(size, size * 0.85f));
            return root;
        }

        // ------------------------------------------------------------------ page flow

        public void Show(bool openHowTo = false)
        {
            gameObject.SetActive(true);
            Visible = true;
            _mainRoot.gameObject.SetActive(true);
            _howToRoot.gameObject.SetActive(false);
            _settingsRoot.gameObject.SetActive(false);
            _profileRoot.gameObject.SetActive(false);
            _puzzlesRoot.gameObject.SetActive(false);
            _mainGroup.alpha = 1f;
            Page = MenuPage.Main;
            ResetConfirm = false;
            _menuTime = 0f;
            if (openHowTo) ShowHowTo();
        }

        public void Hide()
        {
            if (_pageCo != null)
            {
                StopCoroutine(_pageCo);
                _pageCo = null;
            }
            Visible = false;
            gameObject.SetActive(false);
        }

        public void ShowMain()
        {
            if (!Visible) return;
            Page = MenuPage.Main;
            SetResetConfirm(false);
            _howToRoot.gameObject.SetActive(false);
            _settingsRoot.gameObject.SetActive(false);
            _profileRoot.gameObject.SetActive(false);
            _puzzlesRoot.gameObject.SetActive(false);
            _mainRoot.gameObject.SetActive(true);
            PlayPageIn(_mainGroup, null, 0.18f);
        }

        public void ShowHowTo()
        {
            if (!Visible) return;
            Page = MenuPage.HowTo;
            _settingsRoot.gameObject.SetActive(false);
            _profileRoot.gameObject.SetActive(false);
            _puzzlesRoot.gameObject.SetActive(false);
            _howToRoot.gameObject.SetActive(true);
            PlayPageIn(_howToGroup, _howToCard, 0.24f);
        }

        public void ShowSettings()
        {
            if (!Visible) return;
            Page = MenuPage.Settings;
            SetExportLabel(false);
            SetResetConfirm(false);
            _howToRoot.gameObject.SetActive(false);
            _profileRoot.gameObject.SetActive(false);
            _puzzlesRoot.gameObject.SetActive(false);
            _settingsRoot.gameObject.SetActive(true);
            PlayPageIn(_settingsGroup, _settingsCard, 0.24f);
        }

        public void ShowProfile()
        {
            if (!Visible) return;
            Page = MenuPage.Profile;
            SetResetConfirm(false);
            _howToRoot.gameObject.SetActive(false);
            _settingsRoot.gameObject.SetActive(false);
            _puzzlesRoot.gameObject.SetActive(false);
            _profileRoot.gameObject.SetActive(true);
            PlayPageIn(_profileGroup, _profileCard, 0.24f);
        }

        public void ShowPuzzles()
        {
            if (!Visible) return;
            Page = MenuPage.Puzzles;
            SetResetConfirm(false);
            _howToRoot.gameObject.SetActive(false);
            _settingsRoot.gameObject.SetActive(false);
            _profileRoot.gameObject.SetActive(false);
            _puzzlesRoot.gameObject.SetActive(true);
            PlayPageIn(_puzzlesGroup, _puzzlesCard, 0.24f);
        }

        private void PlayPageIn(CanvasGroup group, RectTransform card, float duration)
        {
            if (_pageCo != null) StopCoroutine(_pageCo);
            if (!isActiveAndEnabled)
            {
                group.alpha = 1f;
                if (card != null) card.localScale = Vector3.one;
                return;
            }
            _pageCo = StartCoroutine(PageInCo(group, card, duration));
        }

        private IEnumerator PageInCo(CanvasGroup group, RectTransform card, float duration)
        {
            group.alpha = 0f;
            if (card != null) card.localScale = Vector3.one * 0.9f;
            yield return UiKit.Tween(duration, k =>
            {
                if (group != null) group.alpha = k;
                if (card != null) card.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, k);
            }, UiKit.EaseOutCubic);
            if (group != null) group.alpha = 1f;
            if (card != null) card.localScale = Vector3.one;
            _pageCo = null;
        }

        // ------------------------------------------------------------------ updates from the app

        public void SetStats(int best, int bestLevel, int runs)
        {
            if (_bestScoreValue != null) _bestScoreValue.text = Mathf.Max(0, best).ToString();
            if (_bestLevelValue != null) _bestLevelValue.text = Mathf.Max(0, bestLevel).ToString();
            if (_runsValue != null) _runsValue.text = Mathf.Max(0, runs).ToString();
        }

        public void SetSound(bool on)
        {
            if (_soundButton == null) return;
            _soundButton.Label.text = on ? "ON" : "OFF";
            _soundButton.Background.color = on ? PrimaryBlue : BoomPalette.Rgb(52, 46, 98, 255);
            _soundButton.Label.color = on ? PrimaryInk : BoomPalette.Rgb(200, 214, 245, 255);
        }

        public void SetVibration(bool on)
        {
            if (_vibrationButton == null) return;
            _vibrationButton.Label.text = on ? "ON" : "OFF";
            _vibrationButton.Background.color = on ? PrimaryBlue : BoomPalette.Rgb(52, 46, 98, 255);
            _vibrationButton.Label.color = on ? PrimaryInk : BoomPalette.Rgb(200, 214, 245, 255);
        }

        /// <summary>LITE effects toggle: FULL = neon motion, LITE = calmer static look for weaker phones.</summary>
        public void SetEffects(bool reduceFx)
        {
            if (_effectsButton == null) return;
            _effectsButton.Label.text = reduceFx ? "LITE" : "FULL";
            _effectsButton.Label.fontSize = reduceFx ? 42 : 40;
            _effectsButton.Background.color = reduceFx ? BoomPalette.Rgb(52, 46, 98, 255) : PrimaryBlue;
            _effectsButton.Label.color = reduceFx ? BoomPalette.Gold : PrimaryInk;
        }

        /// <summary>Two lines of Daily Challenge status (status/streak + best).</summary>
        public void SetDaily(string line1, string line2)
        {
            if (_dailyInfo != null) _dailyInfo.text = line1 ?? string.Empty;
            if (_dailyInfo2 != null) _dailyInfo2.text = line2 ?? string.Empty;
        }

        /// <summary>Two lines of Weekly Gauntlet status (tries-left/countdown + best).</summary>
        public void SetWeekly(string line1, string line2)
        {
            if (_weeklyInfo != null) _weeklyInfo.text = line1 ?? string.Empty;
            if (_weeklyInfo2 != null) _weeklyInfo2.text = line2 ?? string.Empty;
        }

        /// <summary>Chain Rank pill: title ("CHAIN RANK • SPARK"), progress 0..1 and the next-target detail.</summary>
        public void SetRank(string title, float progress, string detail)
        {
            if (_rankTitle != null) _rankTitle.text = title ?? string.Empty;
            if (_rankDetail != null) _rankDetail.text = detail ?? string.Empty;
            if (_rankFill != null)
            {
                float p = Mathf.Clamp01(progress);
                _rankFill.rectTransform.sizeDelta = new Vector2(620f * p, 12f);
                _rankFill.enabled = p > 0.0005f;
            }
        }

        /// <summary>Two lines on the PUZZLES button (stars total + next puzzle hint).</summary>
        public void SetPuzzlesInfo(string line1, string line2)
        {
            if (_puzzleInfo != null) _puzzleInfo.text = line1 ?? string.Empty;
            if (_puzzleInfo2 != null) _puzzleInfo2.text = line2 ?? string.Empty;
        }

        /// <summary>Refreshes the PUZZLES page: chip states (locked / open / cleared / mastered), stars and summary.</summary>
        public void SetPuzzles(int[] stars, int totalStars)
        {
            int total = Mathf.Clamp(totalStars, 0, PuzzleMode.MaxStars);
            for (int i = 0; i < PuzzleMode.Count; i++)
            {
                int best = stars != null && i < stars.Length ? Mathf.Clamp(stars[i], 0, PuzzleMode.MaxStarsPerPuzzle) : 0;
                bool unlocked = PuzzleMode.IsUnlocked(i, stars);
                bool mastered = unlocked && best >= PuzzleMode.MaxStarsPerPuzzle;
                BoomHud.HudButton chip = _puzzleChips[i];
                if (chip != null)
                {
                    if (chip.Background != null)
                        chip.Background.color = !unlocked ? BoomPalette.Rgb(16, 13, 44, 238)
                            : (mastered ? BoomPalette.Rgb(46, 34, 96, 248) : BoomPalette.Rgb(30, 26, 84, 248));
                    if (chip.Label != null)
                        chip.Label.color = !unlocked ? BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.42f)
                            : (mastered ? BoomPalette.Gold : BoomPalette.Rgb(234, 240, 255, 255));
                }
                if (_puzzleChipInfo[i] != null)
                {
                    _puzzleChipInfo[i].text = !unlocked ? "LOCKED" : mastered ? "MASTERED" : (best > 0 ? "CLEARED" : "PLAY");
                    _puzzleChipInfo[i].color = !unlocked ? BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.55f)
                        : (mastered ? BoomPalette.Gold : (best > 0 ? BoomPalette.Rgb(190, 224, 255, 255) : BoomPalette.Rgb(222, 232, 255, 255)));
                }
                for (int s = 0; s < PuzzleMode.MaxStarsPerPuzzle; s++)
                {
                    Image star = _puzzleChipStars[i, s];
                    if (star == null) continue;
                    bool on = s < best;
                    star.color = on ? BoomPalette.Gold : BoomPalette.WithAlpha(BoomPalette.TextCaption, unlocked ? 0.28f : 0.14f);
                    star.rectTransform.localScale = Vector3.one * (on ? 1f : 0.82f);
                }
                if (_puzzleChipRings[i] != null) _puzzleChipRings[i].gameObject.SetActive(mastered);
            }
            if (_puzzleSummary != null) _puzzleSummary.text = "TOTAL STARS  " + total + " / " + PuzzleMode.MaxStars;
            if (_puzzleSummaryFill != null)
            {
                float frac = (float)total / PuzzleMode.MaxStars;
                _puzzleSummaryFill.rectTransform.sizeDelta = new Vector2(860f * frac, 12f);
                _puzzleSummaryFill.enabled = total > 0;
            }
        }

        public void SetPuzzleNote(string note)
        {
            if (_puzzleNote != null) _puzzleNote.text = note ?? string.Empty;
        }

        /// <summary>Refreshes the PROFILE page: 8 stat values, last-10 run scores, achievements, themes and the rank line.</summary>
        public void SetProfile(string[] statValues, int[] recentScores, ulong achMask, int selectedTheme, ulong unlockedThemesMask, string themeNote, string rankLine = null)
        {
            if (_profileRank != null && rankLine != null) _profileRank.text = rankLine;
            for (int i = 0; i < _profileStats.Length; i++)
            {
                if (_profileStats[i] == null) continue;
                _profileStats[i].text = statValues != null && i < statValues.Length && statValues[i] != null ? statValues[i] : "0";
            }

            int max = 1;
            if (recentScores != null)
            {
                for (int i = 0; i < recentScores.Length; i++) if (recentScores[i] > max) max = recentScores[i];
            }
            for (int i = 0; i < _recentBars.Length; i++)
            {
                Image bar = _recentBars[i];
                if (bar == null) continue;
                int score = recentScores != null && i < recentScores.Length ? Mathf.Max(0, recentScores[i]) : 0;
                float h = score <= 0 ? 6f : 10f + 74f * Mathf.Clamp01((float)score / max);
                bar.rectTransform.sizeDelta = new Vector2(54f, h);
                bar.color = score <= 0 ? BoomPalette.Rgb(66, 64, 124, 150) : BoomPalette.WithAlpha(BoomPalette.Gold, 0.95f);
            }

            int unlockedCount = 0;
            for (int i = 0; i < BoomAchievements.Count; i++)
            {
                bool unlocked = BoomAchievements.IsUnlocked(achMask, i);
                if (unlocked) unlockedCount++;
                if (_achIcons[i] != null)
                {
                    _achIcons[i].color = unlocked ? BoomPalette.Gold : BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.30f);
                    _achIcons[i].rectTransform.localScale = Vector3.one * (unlocked ? 1f : 0.82f);
                }
                if (_profileAch[i] != null)
                {
                    _profileAch[i].text = BoomAchievements.All[i].Title;
                    _profileAch[i].color = unlocked ? BoomPalette.Gold : BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.90f);
                }
                if (_profileAchDesc[i] != null)
                {
                    _profileAchDesc[i].color = unlocked ? BoomPalette.TextMain : BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.70f);
                }
            }
            if (_profileAchHeader != null)
            {
                _profileAchHeader.text = "ACHIEVEMENTS   " + unlockedCount + " / " + BoomAchievements.Count;
            }

            for (int i = 0; i < BoomThemes.Count; i++)
            {
                BoomHud.HudButton btn = _themeButtons[i];
                if (btn == null) continue;
                bool unlocked = BoomThemes.IsUnlocked(i, unlockedThemesMask);
                bool selected = i == selectedTheme;
                btn.Label.text = BoomThemes.All[i].Name;
                btn.Background.color = selected ? PrimaryBlue : (unlocked ? BoomPalette.Rgb(34, 28, 92, 255) : BoomPalette.Rgb(16, 13, 44, 240));
                btn.Label.color = selected ? PrimaryInk : (unlocked ? BoomPalette.Gold : BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.55f));
                for (int s = 0; s < 4; s++)
                {
                    Image sw = _themeSwatches[i, s];
                    if (sw != null) sw.color = BoomPalette.WithAlpha(sw.color, unlocked ? 1f : 0.34f);
                }
                if (_themeRings[i] != null) _themeRings[i].gameObject.SetActive(selected);
            }
            if (_themeNote != null) _themeNote.text = themeNote ?? string.Empty;
        }

        public void SetResetConfirm(bool confirm)
        {
            ResetConfirm = confirm;
            if (_resetButton == null) return;
            _resetButton.Label.text = confirm ? "TAP AGAIN TO CONFIRM" : "RESET PROGRESS";
            _resetButton.Label.fontSize = confirm ? 36 : 40;
            _resetButton.Label.color = confirm ? BoomPalette.Gold : BoomPalette.Rgb(255, 208, 204, 255);
            _resetButton.Background.color = confirm ? BoomPalette.Rgb(150, 44, 84, 255) : BoomPalette.Rgb(100, 38, 66, 255);
        }

        /// <summary>Feedback after "EXPORT STATS" was pressed (opens the folder with the stats file).</summary>
        public void SetExportLabel(bool opened)
        {
            if (_exportButton == null) return;
            _exportButton.Label.text = opened ? "OPENED STATS FOLDER" : "EXPORT STATS";
            _exportButton.Label.fontSize = opened ? 36 : 40;
            _exportButton.Label.color = opened ? BoomPalette.Gold : DarkInk;
        }

        // ------------------------------------------------------------------ frame loop (menu polish)

        private void Update()
        {
            if (!Visible) return;
            if (BoomSettings.ReduceEffects) return; // LITE mode: static menu, no orbit/twinkle animation
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _menuTime += dt;

            if (_logoGlow != null)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(_menuTime * 0.7f);
                _logoGlow.color = BoomPalette.WithAlpha(Color.Lerp(BoomPalette.NeonCyan, BoomPalette.NeonViolet, 0.45f), 0.16f + 0.10f * w);
                _logoGlow.rectTransform.localScale = Vector3.one * (0.97f + 0.05f * w);
            }
            if (_playGlow != null)
            {
                float wave = Mathf.Sin(_menuTime * 2.4f);
                float s = 1f + 0.05f * wave;
                _playGlow.rectTransform.localScale = new Vector3(s, s, 1f);
                _playGlow.color = BoomPalette.WithAlpha(Color.Lerp(BoomPalette.NeonCyan, BoomPalette.NeonViolet, 0.40f),
                    0.18f + 0.08f * Mathf.Sin(_menuTime * 2.4f + 1.2f));
            }
            if (_playIcon != null)
            {
                _playIcon.anchoredPosition = _playIconHome + new Vector2(5f * Mathf.Sin(_menuTime * 2.4f), 0f);
            }
            if (_crestRing != null) _crestRing.localEulerAngles = new Vector3(0f, 0f, _menuTime * 2.4f);
            if (_menuRing2 != null) _menuRing2.localEulerAngles = new Vector3(0f, 0f, 30f - _menuTime * 1.8f);
            if (_crestGlow != null)
            {
                _crestGlow.color = BoomPalette.WithAlpha(BoomPalette.Tile1Hot, 0.29f + 0.11f * Mathf.Sin(_menuTime * 2.1f));
            }
            if (_orbitDotA != null)
            {
                _orbitDotA.anchoredPosition = new Vector2(0f, 216f) + EllipsePoint(_menuTime * 0.50f + 0.4f, 386.5f, 128.8f, -18f);
                if (_orbitGlowA != null) _orbitGlowA.color = BoomPalette.WithAlpha(BoomPalette.NeonCyan, 0.44f + 0.18f * Mathf.Sin(_menuTime * 3.1f));
            }
            if (_orbitDotB != null)
            {
                _orbitDotB.anchoredPosition = new Vector2(0f, 216f) + EllipsePoint(-_menuTime * 0.38f + 1.5f, 334.7f, 103f, 26f);
                if (_orbitGlowB != null) _orbitGlowB.color = BoomPalette.WithAlpha(BoomPalette.NeonPink, 0.38f + 0.16f * Mathf.Sin(_menuTime * 2.7f + 0.8f));
            }

            for (int i = 0; i < _particles.Count; i++)
            {
                Particle p = _particles[i];
                if (p.Rect == null) continue;
                p.Pos.y += p.Speed * dt;
                p.Pos.x += Mathf.Sin(_menuTime * 0.35f + p.Phase) * p.Drift * dt;
                p.Rotation += p.RotSpeed * dt;
                if (p.Pos.y > 1120f)
                {
                    p.Pos.y = -1120f;
                    p.Pos.x = UnityEngine.Random.Range(-560f, 560f);
                }
                p.Rect.anchoredPosition = p.Pos;
                p.Rect.localEulerAngles = new Vector3(0f, 0f, p.Rotation);
                float twinkle = 0.72f + 0.28f * Mathf.Sin(_menuTime * 0.9f + p.Phase * 1.7f);
                if (p.Img != null) p.Img.color = BoomPalette.WithAlpha(p.Color, p.Alpha * twinkle);
            }
        }

        private static Vector2 EllipsePoint(float ang, float a, float b, float tiltDeg)
        {
            float x = a * Mathf.Cos(ang), y = b * Mathf.Sin(ang);
            float phi = tiltDeg * Mathf.Deg2Rad;
            float c = Mathf.Cos(phi), s = Mathf.Sin(phi);
            return new Vector2(x * c - y * s, x * s + y * c);
        }

        // ------------------------------------------------------------------ button feedback

        public void PulseButton(BoomHud.HudButton button)
        {
            if (button == null || button.Rect == null || !button.Rect.gameObject.activeInHierarchy) return;
            if (!isActiveAndEnabled) return;
            StartCoroutine(PulseButtonCo(button.Rect));
        }

        private static IEnumerator PulseButtonCo(RectTransform rect)
        {
            yield return UiKit.Tween(0.070f, k =>
            {
                if (rect != null) rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.93f, k);
            }, UiKit.EaseOutCubic);
            yield return UiKit.Tween(0.110f, k =>
            {
                if (rect != null) rect.localScale = Vector3.one * Mathf.LerpUnclamped(0.93f, 1f, k);
            }, UiKit.EaseOutBack);
            if (rect != null) rect.localScale = Vector3.one;
        }
    }
}
