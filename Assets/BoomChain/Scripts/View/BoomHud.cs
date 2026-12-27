using System;
using System.Collections;
using System.Collections.Generic;
using BoomChain.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomChain.View
{
    /// <summary>
    /// The in-game interface: top bar (taps chip, pause, level + score + streak, best chip, skip),
    /// rule lines, bottom buttons (hint, new run), zoom buttons, hint text, the overlay panel
    /// (out-of-taps rescue / game over / pause), the simulated rewarded-ad screen and the new-best
    /// confetti layer. Built from code; there is no EventSystem, the app hit-tests by hand.
    /// </summary>
    public sealed class BoomHud : MonoBehaviour
    {
        public enum OverlayKind { None, Rescue, GameOver, Pause, Puzzle }

        public sealed class HudButton
        {
            public RectTransform Rect;
            public Image Background;
            public Text Label;
            public bool Contains(Vector2 screenPoint)
            {
                return Rect != null && Rect.gameObject.activeInHierarchy &&
                       RectTransformUtility.RectangleContainsScreenPoint(Rect, screenPoint, null);
            }
        }

        private Text _levelText;
        private Text _scoreText;
        private Text _tapsValue;
        private Text _bestValue;
        private Text _hintLabel;
        private Text _specialRule;
        private Text _rule1;
        private Text _rule2;

        private HudButton _hintButton;
        private HudButton _pauseButton;
        private HudButton _zoomInButton;
        private HudButton _zoomOutButton;
        private HudButton _overlayButton;
        private HudButton _overlaySecondary;
        private HudButton _overlayTertiary;
        private HudButton _overlaySound;
        private HudButton _overlayShare;

        private Image _dim;
        private RectTransform _panel;
        private Text _panelTitle;
        private Text _panelLine1;
        private Text _panelLine2;
        private Text _panelScore;
        private Text _panelRank;
        private Image _panelRankBarTrack;
        private Image _panelRankBarFill;
        private RectTransform _panelStars;
        private Image _panelStarsGlow;
        private readonly Image[] _starIcons = new Image[3];
        private int _puzzleResultEarned = -1;
        private bool _puzzleResultSolved;
        private Coroutine _panelCo;
        private Coroutine _levelPunch;
        private Coroutine _scorePunch;
        private Coroutine _tapsPunch;
        private int _shownLevel = -1;
        private int _shownScore = -1;
        private int _shownTapsLeft = -1;

        // queued info / achievement toasts (slide in at the top, above the panels)
        private RectTransform _toastRoot;
        private CanvasGroup _toastGroup;
        private Text _toastTitle;
        private Text _toastText;
        private readonly Queue<string[]> _toastQueue = new Queue<string[]>();
        private Coroutine _toastCo;
        private bool _toastShowing;

        private RectTransform _adRoot;
        private Text _adText;
        private Coroutine _adCo;
        private bool _adActive;
        private RectTransform _celebrateLayer;

        private Image _tapsFill;
        private Image _levelGlow;
        private Text _levelShadow;
        private Image _panelShadow;
        private Image _panelTitleGlow;
        private Image _toastIcon;
        private Text _tutorialTitleShadow;
        private Text _tutorialSubShadow;
        private float _hudTime;

        private RectTransform _tutorialRoot;
        private Text _tutorialTitle;
        private Text _tutorialSub;
        private HudButton _tutorialSkipButton;
        private Coroutine _tutorialPopCo;
        private bool _tutorialVisible;

        // clip-friendly replay end card (watermark + best chain + "can you beat it?" badge)
        private RectTransform _replayEndRoot;
        private CanvasGroup _replayEndGroup;
        private Text _replayEndBrand;
        private Text _replayEndTitle;
        private Text _replayEndTitleShadow;
        private Text _replayEndSub;
        private Text _replayEndSubShadow;
        private Text _replayEndScore;
        private Text _replayEndScoreShadow;
        private Coroutine _replayEndCo;

        public HudButton HintButton { get { return _hintButton; } }
        public HudButton PauseButton { get { return _pauseButton; } }
        public HudButton ZoomInButton { get { return _zoomInButton; } }
        public HudButton ZoomOutButton { get { return _zoomOutButton; } }
        public HudButton OverlayButton { get { return _overlayButton; } }
        public HudButton OverlaySecondaryButton { get { return _overlaySecondary; } }
        public HudButton OverlayTertiaryButton { get { return _overlayTertiary; } }
        public HudButton OverlaySoundButton { get { return _overlaySound; } }
        public HudButton OverlayShareButton { get { return _overlayShare; } }
        public HudButton TutorialSkipButton { get { return _tutorialSkipButton; } }
        public bool TutorialCardVisible { get { return _tutorialVisible; } }
        public bool ReplayEndVisible { get { return _replayEndRoot != null && _replayEndRoot.gameObject.activeSelf; } }
        public bool OverlayActive { get; private set; }
        public OverlayKind Overlay { get; private set; }
        public bool AdActive { get { return _adActive; } }
        public int PuzzleResultEarnedStars { get { return _puzzleResultEarned; } }
        public bool PuzzleResultSolved { get { return _puzzleResultSolved; } }
        public Image PuzzleStar(int index) { return index >= 0 && index < 3 ? _starIcons[index] : null; }

        // ------------------------------------------------------------------ construction

        public void Build()
        {
            RectTransform root = (RectTransform)transform;

            // Soft scrims separate the HUD zones from the board without hard boxes.
            Image topScrim = UiKit.NewImage(root, "TopScrim", ProcSprites.FadeDown, new Color(0.016f, 0.010f, 0.060f, 0.84f));
            topScrim.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(1280f, 540f));
            Image bottomScrim = UiKit.NewImage(root, "BottomScrim", ProcSprites.FadeUp, new Color(0.016f, 0.010f, 0.060f, 0.80f));
            bottomScrim.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(1280f, 400f));

            // Level title with a breathing golden glow and a drop shadow that follows the text.
            _levelGlow = UiKit.NewImage(root, "LevelGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Gold, 0.16f));
            _levelGlow.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -66f), new Vector2(860f, 230f));
            _levelShadow = UiKit.NewText(root, "LevelShadow", "LEVEL 1", 64, new Color(0.01f, 0.02f, 0.05f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _levelShadow.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(2f, -23f), new Vector2(760f, 82f));
            _levelText = UiKit.NewText(root, "Level", "LEVEL 1", 64, BoomPalette.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            _levelText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(760f, 82f));

            // Score plate under the title (keeps the exact SCORE / STREAK wording used by the tests).
            Image scorePlate = UiKit.NewImage(root, "ScorePlate", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(10, 9, 40, 190), true);
            scorePlate.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(440f, 46f));
            UiStyle.GlossAndOutline(scorePlate, new Vector2(440f, 46f), BoomPalette.WithAlpha(BoomPalette.NeonCyan, 0.20f), 0.06f);
            _scoreText = UiKit.NewText(root, "Score", "SCORE 0", 33, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _scoreText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(1000f, 42f));

            // TAPS card (top-left): glassy card, amber gem accent, and a remaining-taps bar.
            Image tapsChip = UiKit.NewImage(root, "TapsChip", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(22, 18, 66, 238), true);
            tapsChip.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -30f), new Vector2(300f, 134f));
            UiStyle.GlossAndOutline(tapsChip, new Vector2(300f, 134f), BoomPalette.WithAlpha(Color.Lerp(BoomPalette.NeonCyan, BoomPalette.TextMain, 0.35f), 0.34f), 0.07f);
            Image tapsGem = UiKit.NewImage(tapsChip.transform, "TapsGem", ProcSprites.Hex, BoomPalette.WithAlpha(BoomPalette.Tile2Warm, 0.95f));
            tapsGem.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(42f, 42f));
            Text tapsCaption = UiKit.NewText(tapsChip.transform, "TapsCaption", "TAPS", 24, BoomPalette.TextCaption, TextAnchor.UpperLeft, FontStyle.Bold);
            tapsCaption.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(190f, 30f));
            _tapsValue = UiKit.NewText(tapsChip.transform, "TapsValue", "0 / 0", 46, BoomPalette.TextMain, TextAnchor.UpperLeft, FontStyle.Bold);
            _tapsValue.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(19f, -42f), new Vector2(246f, 58f));
            Image tapsTrack = UiKit.NewImage(tapsChip.transform, "TapsTrack", ProcSprites.RoundedRect, BoomPalette.Rgb(6, 5, 24, 225), true);
            tapsTrack.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -110f), new Vector2(260f, 12f));
            _tapsFill = UiKit.NewImage(tapsChip.transform, "TapsFill", ProcSprites.RoundedRect, BoomPalette.Gold, true);
            _tapsFill.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -110f), new Vector2(260f, 12f));

            // BEST card (top-right).
            Image bestChip = UiKit.NewImage(root, "BestChip", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(22, 18, 66, 238), true);
            bestChip.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -30f), new Vector2(266f, 134f));
            UiStyle.GlossAndOutline(bestChip, new Vector2(266f, 134f), BoomPalette.WithAlpha(BoomPalette.Gold, 0.38f), 0.07f);
            Image bestStar = UiKit.NewImage(bestChip.transform, "BestStar", ProcSprites.Star, BoomPalette.WithAlpha(BoomPalette.Gold, 0.95f));
            bestStar.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(17f, -15f), new Vector2(34f, 34f));
            Text bestCaption = UiKit.NewText(bestChip.transform, "BestCaption", "BEST", 24, BoomPalette.TextCaption, TextAnchor.UpperRight, FontStyle.Bold);
            bestCaption.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(180f, 30f));
            _bestValue = UiKit.NewText(bestChip.transform, "BestValue", "0", 46, BoomPalette.Gold, TextAnchor.UpperRight, FontStyle.Bold);
            _bestValue.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -42f), new Vector2(226f, 58f));

            // Rules / live info card: two lines on a glass plate between the top cards and the board.
            // During the tutorial run it explains the rules; afterwards BoomApp feeds it live rank,
            // pace or puzzle status via SetInfoLines.
            Image rulesCard = UiKit.NewImage(root, "RulesCard", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(10, 9, 40, 198), true);
            rulesCard.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(1000f, 88f));
            UiStyle.GlossAndOutline(rulesCard, new Vector2(1000f, 88f), BoomPalette.WithAlpha(BoomPalette.NeonViolet, 0.28f), 0.05f);
            _rule1 = UiKit.NewText(rulesCard.transform, "Rule1",
                "Tap a gem to hit it. At 0 it bursts and hits every neighbour by 1.", 28, BoomPalette.Rgb(214, 226, 255, 250), TextAnchor.MiddleCenter, FontStyle.Bold);
            _rule1.rectTransform.PlaceInCenter(new Vector2(0f, 20f), new Vector2(970f, 34f));
            _rule2 = UiKit.NewText(rulesCard.transform, "Rule2",
                "Clear each board before its taps run out  •  clean clears build your streak", 28, BoomPalette.Rgb(186, 202, 244, 244), TextAnchor.MiddleCenter, FontStyle.Bold);
            _rule2.rectTransform.PlaceInCenter(new Vector2(0f, -19f), new Vector2(970f, 34f));

            // Third line: bombs / stones on endless boards, or the star thresholds in Puzzles.
            _specialRule = UiKit.NewText(root, "SpecialRule", "", 30, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _specialRule.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -356f), new Vector2(1040f, 40f));

            // Bottom action buttons: big glossy pills with soft shadows. PAUSE sits bottom-right so
            // it is thumb-friendly; restarting lives safely inside the pause panel.
            _hintButton = MakeButton(root, "Hint", "HINT", 50, BoomPalette.Rgb(64, 92, 255, 255), BoomPalette.Rgb(246, 249, 255),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 46f), new Vector2(466f, 168f), true);
            _pauseButton = MakeButton(root, "Pause", "PAUSE", 48, BoomPalette.Rgb(30, 24, 82, 255), BoomPalette.Rgb(232, 238, 255),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 46f), new Vector2(466f, 168f), true);

            // Zoom buttons, stacked above PAUSE on the right edge.
            _zoomOutButton = MakeButton(root, "ZoomOut", "−", 64, BoomPalette.Rgb(24, 20, 68, 244), BoomPalette.TextMain,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-44f, 236f), new Vector2(116f, 116f), true);
            _zoomInButton = MakeButton(root, "ZoomIn", "+", 62, BoomPalette.Rgb(24, 20, 68, 244), BoomPalette.TextMain,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-44f, 364f), new Vector2(116f, 116f), true);

            // Hint label above the bottom buttons.
            _hintLabel = UiKit.NewText(root, "HintText", "", 30, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _hintLabel.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 242f), new Vector2(1000f, 44f));

            // ---- tutorial / tip / replay card (top of the screen, between the rules and the board)
            _tutorialRoot = UiKit.Rect("TutorialCard", root);
            _tutorialRoot.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -430f), new Vector2(920f, 124f));
            Image tutShadow = UiKit.NewImage(_tutorialRoot, "TutorialCardShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.55f), true);
            tutShadow.rectTransform.PlaceInCenter(new Vector2(0f, -9f), new Vector2(990f, 176f));
            Image tutBg = UiKit.NewImage(_tutorialRoot, "TutorialCardBg", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(18, 15, 56, 248), true);
            tutBg.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(920f, 124f));
            UiStyle.GlossAndOutline(tutBg, new Vector2(920f, 124f), BoomPalette.WithAlpha(BoomPalette.Gold, 0.48f), 0.07f);
            Image tutAccent = UiKit.NewImage(_tutorialRoot, "TutorialAccent", ProcSprites.RoundedRect, BoomPalette.Gold, true);
            tutAccent.rectTransform.PlaceInCenter(new Vector2(-440f, 0f), new Vector2(10f, 92f));
            Image tutIconGlow = UiKit.NewImage(_tutorialRoot, "TutorialIconGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Gold, 0.30f));
            tutIconGlow.rectTransform.PlaceInCenter(new Vector2(-394f, 0f), new Vector2(108f, 108f));
            Image tutIcon = UiKit.NewImage(_tutorialRoot, "TutorialGem", ProcSprites.Gem(BoomPalette.Tile2Warm), Color.white);
            tutIcon.rectTransform.PlaceInCenter(new Vector2(-394f, 0f), new Vector2(62f, 62f));
            _tutorialTitleShadow = UiKit.NewText(_tutorialRoot, "TutorialTitleShadow", "", 42, UiStyle.ShadowColor(0.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _tutorialTitleShadow.rectTransform.PlaceInCenter(new Vector2(-30f, 20f), new Vector2(660f, 54f));
            _tutorialTitle = UiKit.NewText(_tutorialRoot, "TutorialTitle", "", 42, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _tutorialTitle.rectTransform.PlaceInCenter(new Vector2(-30f, 24f), new Vector2(660f, 54f));
            _tutorialSubShadow = UiKit.NewText(_tutorialRoot, "TutorialSubShadow", "", 28, UiStyle.ShadowColor(0.45f), TextAnchor.MiddleCenter);
            _tutorialSubShadow.rectTransform.PlaceInCenter(new Vector2(-30f, -29f), new Vector2(660f, 40f));
            _tutorialSub = UiKit.NewText(_tutorialRoot, "TutorialSub", "", 28, BoomPalette.TextMain, TextAnchor.MiddleCenter);
            _tutorialSub.rectTransform.PlaceInCenter(new Vector2(-30f, -27f), new Vector2(660f, 40f));
            _tutorialSkipButton = MakeButton(_tutorialRoot, "TutorialSkip", "SKIP", 26, BoomPalette.Rgb(32, 26, 86, 242), BoomPalette.Rgb(204, 216, 250),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(382f, 0f), new Vector2(132f, 76f), true);
            _tutorialRoot.gameObject.SetActive(false);

            // ---- overlay: dim layer + centred glass panel with a soft shadow
            _dim = UiKit.NewImage(root, "Dim", null, new Color(0.008f, 0.006f, 0.035f, 0.85f));
            _dim.rectTransform.AnchorStretch();

            // Confetti sits above the dim wash but behind the panel, so it never covers the result text.
            _celebrateLayer = UiKit.Rect("Celebrate", root).AnchorStretch();

            _panelShadow = UiKit.NewImage(root, "PanelShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.68f), true);
            _panelShadow.rectTransform.PlaceInCenter(new Vector2(0f, 14f), new Vector2(1140f, 1120f));

            _panel = UiKit.Rect("Panel", root);
            _panel.PlaceInCenter(new Vector2(0f, 24f), new Vector2(980f, 960f));

            Image border = UiKit.NewImage(_panel, "Border", ProcSprites.RoundedRectOutline, BoomPalette.Rgb(132, 168, 255, 205), true);
            border.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(980f, 960f));
            Image fill = UiKit.NewImage(_panel, "Fill", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(20, 16, 58, 252), true);
            fill.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(976f, 956f));
            Image panelHaloTop = UiKit.NewImage(_panel, "PanelHaloTop", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile3Cool, 0.22f));
            panelHaloTop.rectTransform.PlaceInCenter(new Vector2(0f, 270f), new Vector2(840f, 360f));
            Image panelHaloBottom = UiKit.NewImage(_panel, "PanelHaloBottom", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile1Hot, 0.09f));
            panelHaloBottom.rectTransform.PlaceInCenter(new Vector2(0f, -330f), new Vector2(760f, 300f));
            Image sheen = UiKit.NewImage(_panel, "PanelSheen", ProcSprites.RoundedRect, new Color(1f, 1f, 1f, 0.025f), true);
            sheen.rectTransform.PlaceInCenter(new Vector2(0f, 330f), new Vector2(924f, 250f));
            Image topAccent = UiKit.NewImage(_panel, "PanelTopAccent", ProcSprites.RoundedRect, BoomPalette.WithAlpha(BoomPalette.Gold, 0.66f), true);
            topAccent.rectTransform.PlaceInCenter(new Vector2(0f, 478f), new Vector2(190f, 5f));

            _panelTitle = UiKit.NewText(_panel, "PanelTitle", "OUT OF TAPS", 64, BoomPalette.TextWarn, TextAnchor.MiddleCenter, FontStyle.Bold);
            _panelTitle.rectTransform.PlaceInCenter(new Vector2(0f, 370f), new Vector2(900f, 94f));
            _panelTitleGlow = UiKit.NewImage(_panel, "PanelTitleGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.TextWarn, 0.20f));
            _panelTitleGlow.rectTransform.PlaceInCenter(new Vector2(0f, 370f), new Vector2(660f, 200f));
            _panelTitleGlow.transform.SetSiblingIndex(_panelTitle.transform.GetSiblingIndex());

            _panelLine1 = UiKit.NewText(_panel, "PanelLine1", "", 52, BoomPalette.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            _panelLine1.rectTransform.PlaceInCenter(new Vector2(0f, 252f), new Vector2(880f, 78f));
            _panelLine2 = UiKit.NewText(_panel, "PanelLine2", "", 34, BoomPalette.TextCaption, TextAnchor.MiddleCenter);
            _panelLine2.rectTransform.PlaceInCenter(new Vector2(0f, 182f), new Vector2(880f, 54f));
            _panelScore = UiKit.NewText(_panel, "PanelScore", "", 40, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _panelScore.rectTransform.PlaceInCenter(new Vector2(0f, 108f), new Vector2(880f, 58f));

            // Rank line + progress bar (game over) and the three-star row (puzzle result).
            _panelRank = UiKit.NewText(_panel, "PanelRank", "", 30, BoomPalette.TextCaption, TextAnchor.MiddleCenter, FontStyle.Bold);
            _panelRank.rectTransform.PlaceInCenter(new Vector2(0f, -342f), new Vector2(900f, 44f));
            _panelRankBarTrack = UiKit.NewImage(_panel, "PanelRankTrack", ProcSprites.RoundedRect, BoomPalette.Rgb(8, 7, 30, 230), true);
            _panelRankBarTrack.rectTransform.PlaceInCenter(new Vector2(0f, -388f), new Vector2(700f, 14f));
            _panelRankBarFill = UiKit.NewImage(_panelRankBarTrack.transform, "PanelRankBarFill", ProcSprites.RoundedRect, BoomPalette.Gold, true);
            _panelRankBarFill.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(700f, 14f));
            _panelRank.gameObject.SetActive(false);
            _panelRankBarTrack.gameObject.SetActive(false);

            _panelStars = UiKit.Rect("PanelStars", _panel);
            _panelStars.PlaceInCenter(new Vector2(0f, 252f), new Vector2(780f, 190f));
            _panelStarsGlow = UiKit.NewImage(_panelStars, "PanelStarsGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Gold, 0.24f));
            _panelStarsGlow.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(720f, 300f));
            for (int i = 0; i < 3; i++)
            {
                Image star = UiKit.NewImage(_panelStars, "PuzzleStar" + i, ProcSprites.Star, BoomPalette.Gold);
                star.rectTransform.PlaceInCenter(new Vector2((i - 1) * 182f, 0f), new Vector2(150f, 150f));
                _starIcons[i] = star;
            }
            _panelStars.gameObject.SetActive(false);

            _overlayButton = MakeButton(_panel, "Primary", "WATCH AD", 46, BoomPalette.Rgb(78, 74, 255, 255), BoomPalette.Rgb(246, 249, 255),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -36f), new Vector2(800f, 170f), false, false);
            _overlaySecondary = MakeButton(_panel, "Secondary", "END RUN", 36, BoomPalette.Rgb(30, 26, 84, 255), BoomPalette.Rgb(212, 224, 252),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -212f), new Vector2(800f, 136f), false, false);
            _overlayTertiary = MakeButton(_panel, "Tertiary", "NEW RUN", 36, BoomPalette.Rgb(30, 26, 84, 255), BoomPalette.Rgb(212, 224, 252),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -212f), new Vector2(368f, 136f), false, false);
            _overlaySound = MakeButton(_panel, "SoundToggle", "SOUND: ON", 34, BoomPalette.Rgb(22, 20, 64, 255), BoomPalette.Rgb(212, 224, 252),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -342f), new Vector2(800f, 116f), false, false);
            _overlayShare = MakeButton(_panel, "Share", "SHARE", 34, BoomPalette.Rgb(34, 30, 96, 255), BoomPalette.Rgb(234, 240, 255),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -212f), new Vector2(368f, 136f), false, false);

            _dim.gameObject.SetActive(false);
            _panel.gameObject.SetActive(false);
            _panelShadow.gameObject.SetActive(false);
            OverlayActive = false;
            Overlay = OverlayKind.None;

            BuildAdOverlay(root);

            BuildToast(root);
            BuildReplayEndCard(root);
        }

        private void BuildToast(RectTransform root)
        {
            _toastRoot = UiKit.Rect("Toast", root);
            _toastRoot.PlaceInCenter(new Vector2(0f, 610f), new Vector2(900f, 124f));
            _toastGroup = _toastRoot.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.blocksRaycasts = false;
            _toastGroup.interactable = false;
            Image toastShadow = UiKit.NewImage(_toastRoot, "ToastShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.5f), true);
            toastShadow.rectTransform.PlaceInCenter(new Vector2(0f, -10f), new Vector2(986f, 164f));
            Image bg = UiKit.NewImage(_toastRoot, "ToastBg", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(18, 15, 54, 250), true);
            bg.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(900f, 124f));
            UiStyle.GlossAndOutline(bg, new Vector2(900f, 124f), BoomPalette.WithAlpha(BoomPalette.Gold, 0.76f), 0.06f);
            Image accent = UiKit.NewImage(_toastRoot, "ToastAccent", ProcSprites.RoundedRect, BoomPalette.Gold, true);
            accent.rectTransform.PlaceInCenter(new Vector2(-428f, 0f), new Vector2(10f, 88f));
            Image iconGlow = UiKit.NewImage(_toastRoot, "ToastIconGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Gold, 0.28f));
            iconGlow.rectTransform.PlaceInCenter(new Vector2(-392f, 0f), new Vector2(92f, 92f));
            _toastIcon = UiKit.NewImage(_toastRoot, "ToastStar", ProcSprites.Star, BoomPalette.Gold);
            _toastIcon.rectTransform.PlaceInCenter(new Vector2(-392f, 0f), new Vector2(36f, 36f));
            _toastTitle = UiKit.NewText(_toastRoot, "ToastTitle", "", 34, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _toastTitle.rectTransform.PlaceInCenter(new Vector2(20f, 22f), new Vector2(790f, 46f));
            _toastText = UiKit.NewText(_toastRoot, "ToastText", "", 28, BoomPalette.TextMain, TextAnchor.MiddleCenter);
            _toastText.rectTransform.PlaceInCenter(new Vector2(20f, -25f), new Vector2(790f, 40f));
            _toastRoot.gameObject.SetActive(false);
        }

        private void BuildReplayEndCard(RectTransform root)
        {
            _replayEndRoot = UiKit.Rect("ReplayEndCard", root).AnchorStretch();
            _replayEndGroup = _replayEndRoot.gameObject.AddComponent<CanvasGroup>();
            _replayEndGroup.blocksRaycasts = false;
            _replayEndGroup.interactable = false;

            Image wash = UiKit.NewImage(_replayEndRoot, "ReplayEndWash", ProcSprites.Glow, new Color(0.016f, 0.010f, 0.060f, 0.94f));
            wash.rectTransform.PlaceInCenter(new Vector2(0f, 20f), new Vector2(1600f, 1600f));
            Image aura = UiKit.NewImage(_replayEndRoot, "ReplayEndAura", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile3Cool, 0.26f));
            aura.rectTransform.PlaceInCenter(new Vector2(0f, 60f), new Vector2(1260f, 760f));

            _replayEndBrand = UiKit.NewText(_replayEndRoot, "ReplayEndBrand", "CHAINOKU  •  HIGHLIGHT", 28, BoomPalette.NeonCyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            _replayEndBrand.rectTransform.PlaceInCenter(new Vector2(0f, 316f), new Vector2(920f, 44f));
            UiStyle.TextShadow(_replayEndBrand, new Vector2(0f, -3f), 0.55f);

            _replayEndTitleShadow = UiKit.NewText(_replayEndRoot, "ReplayEndTitleShadow", "", 94, new Color(0.01f, 0.01f, 0.04f, 0.86f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _replayEndTitleShadow.rectTransform.PlaceInCenter(new Vector2(0f, 178f), new Vector2(1020f, 124f));
            _replayEndTitle = UiKit.NewText(_replayEndRoot, "ReplayEndTitle", "", 94, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _replayEndTitle.rectTransform.PlaceInCenter(new Vector2(0f, 186f), new Vector2(1020f, 124f));

            _replayEndSubShadow = UiKit.NewText(_replayEndRoot, "ReplayEndSubShadow", "", 36, new Color(0.01f, 0.01f, 0.04f, 0.78f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _replayEndSubShadow.rectTransform.PlaceInCenter(new Vector2(0f, 86f), new Vector2(980f, 54f));
            _replayEndSub = UiKit.NewText(_replayEndRoot, "ReplayEndSub", "", 36, BoomPalette.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            _replayEndSub.rectTransform.PlaceInCenter(new Vector2(0f, 90f), new Vector2(980f, 54f));

            _replayEndScoreShadow = UiKit.NewText(_replayEndRoot, "ReplayEndScoreShadow", "", 46, new Color(0.01f, 0.01f, 0.04f, 0.78f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _replayEndScoreShadow.rectTransform.PlaceInCenter(new Vector2(0f, 20f), new Vector2(900f, 62f));
            _replayEndScore = UiKit.NewText(_replayEndRoot, "ReplayEndScore", "", 46, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _replayEndScore.rectTransform.PlaceInCenter(new Vector2(0f, 24f), new Vector2(900f, 62f));

            Image badge = UiKit.NewImage(_replayEndRoot, "ReplayEndBadge", ProcSprites.RoundedRectGradient, BoomPalette.Gold, true);
            badge.rectTransform.PlaceInCenter(new Vector2(0f, -76f), new Vector2(520f, 88f));
            UiStyle.GlossAndOutline(badge, new Vector2(520f, 88f), BoomPalette.WithAlpha(Color.white, 0.55f), 0.12f);
            Text badgeText = UiKit.NewText(_replayEndRoot, "ReplayEndBadgeText", "CAN YOU BEAT IT?", 38, BoomPalette.NumberInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            badgeText.rectTransform.PlaceInCenter(new Vector2(0f, -76f), new Vector2(500f, 62f));

            Text hint = UiKit.NewText(_replayEndRoot, "ReplayEndHint", "TAP TO CONTINUE", 26, BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
            hint.rectTransform.PlaceInCenter(new Vector2(0f, -166f), new Vector2(720f, 40f));

            _replayEndRoot.gameObject.SetActive(false);
        }

        /// <summary>End card shown for a moment after the best-chain replay (clip-friendly title + watermark).</summary>
        public void ShowReplayEndCard(string title, string sub, string score)
        {
            if (_replayEndRoot == null) return;
            string t = title ?? string.Empty;
            string s = sub ?? string.Empty;
            string sc = score ?? string.Empty;
            if (_replayEndTitle != null) _replayEndTitle.text = t;
            if (_replayEndTitleShadow != null) _replayEndTitleShadow.text = t;
            if (_replayEndSub != null) _replayEndSub.text = s;
            if (_replayEndSubShadow != null) _replayEndSubShadow.text = s;
            if (_replayEndScore != null) _replayEndScore.text = sc;
            if (_replayEndScoreShadow != null) _replayEndScoreShadow.text = sc;
            _replayEndRoot.gameObject.SetActive(true);
            if (_replayEndCo != null) StopCoroutine(_replayEndCo);
            _replayEndCo = null;
            _replayEndGroup.alpha = 0f;
            _replayEndRoot.localScale = Vector3.one * 0.88f;
            if (isActiveAndEnabled)
            {
                _replayEndCo = StartCoroutine(ReplayEndIn());
            }
            else
            {
                _replayEndGroup.alpha = 1f;
                _replayEndRoot.localScale = Vector3.one;
            }
        }

        private IEnumerator ReplayEndIn()
        {
            yield return UiKit.Tween(0.24f, k =>
            {
                if (_replayEndGroup != null) _replayEndGroup.alpha = k;
                if (_replayEndRoot != null) _replayEndRoot.localScale = Vector3.one * Mathf.LerpUnclamped(0.88f, 1f, k);
            }, UiKit.EaseOutBack);
            if (_replayEndGroup != null) _replayEndGroup.alpha = 1f;
            if (_replayEndRoot != null) _replayEndRoot.localScale = Vector3.one;
            _replayEndCo = null;
        }

        public void HideReplayEndCard()
        {
            if (_replayEndCo != null)
            {
                StopCoroutine(_replayEndCo);
                _replayEndCo = null;
            }
            if (_replayEndRoot != null)
            {
                _replayEndRoot.gameObject.SetActive(false);
                _replayEndRoot.localScale = Vector3.one;
                if (_replayEndGroup != null) _replayEndGroup.alpha = 1f;
            }
        }

        private void BuildAdOverlay(RectTransform root)
        {
            _adRoot = UiKit.Rect("AdOverlay", root).AnchorStretch();
            Image dim = UiKit.NewImage(_adRoot, "AdDim", null, new Color(0.006f, 0.005f, 0.028f, 0.92f));
            dim.rectTransform.AnchorStretch();
            Image adShadow = UiKit.NewImage(_adRoot, "AdShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.6f), true);
            adShadow.rectTransform.PlaceInCenter(new Vector2(0f, -10f), new Vector2(960f, 490f));
            Image fill = UiKit.NewImage(_adRoot, "AdFill", ProcSprites.RoundedRectGradient, BoomPalette.Rgb(16, 13, 50, 255), true);
            fill.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(860f, 420f));
            UiStyle.GlossAndOutline(fill, new Vector2(860f, 420f), BoomPalette.Rgb(132, 168, 255, 205), 0.06f);
            Image glow = UiKit.NewImage(_adRoot, "AdGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Gold, 0.20f));
            glow.rectTransform.PlaceInCenter(new Vector2(0f, 96f), new Vector2(620f, 180f));
            Text title = UiKit.NewText(_adRoot, "AdTitle", "SIMULATED AD", 56, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.PlaceInCenter(new Vector2(0f, 96f), new Vector2(800f, 76f));
            _adText = UiKit.NewText(_adRoot, "AdText", "Reward in 2.0 s", 40, BoomPalette.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            _adText.rectTransform.PlaceInCenter(new Vector2(0f, 8f), new Vector2(800f, 56f));
            Text note = UiKit.NewText(_adRoot, "AdNote", "placeholder for the real AdMob rewarded ad", 28, BoomPalette.TextCaption, TextAnchor.MiddleCenter);
            note.rectTransform.PlaceInCenter(new Vector2(0f, -78f), new Vector2(800f, 44f));
            _adRoot.gameObject.SetActive(false);
        }

        private static HudButton MakeButton(Transform parent, string name, string label, int fontSize, Color background,
            Color textColor, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool labelShadow = false, bool castShadow = true)
        {
            // Soft drop shadow first (it must draw behind the body), then the gradient body with
            // gloss band + crisp rim. The label sits on top of the gloss. Buttons that are moved
            // or resized at runtime (overlay panels) skip the static sibling shadow.
            if (castShadow)
            {
                Vector2 centerOffset = new Vector2((0.5f - pivot.x) * size.x, (0.5f - pivot.y) * size.y);
                Image shadow = UiKit.NewImage(parent, name + "ButtonShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.52f), true);
                shadow.rectTransform.Place(anchor, new Vector2(0.5f, 0.5f), position + centerOffset + new Vector2(0f, -7f), size + new Vector2(38f, 38f));
            }

            Image bg = UiKit.NewImage(parent, name + "Button", ProcSprites.RoundedRectGradient, background, true);
            bg.rectTransform.Place(anchor, pivot, position, size);
            Color outline = BoomPalette.WithAlpha(Color.Lerp(background, Color.white, 0.72f), 0.32f);
            UiStyle.GlossAndOutline(bg, size, outline, 0.09f);

            Text text = UiKit.NewText(bg.transform, name + "ButtonText", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.PlaceInCenter(Vector2.zero, size);
            if (labelShadow) UiStyle.TextShadow(text, new Vector2(1.5f, -2.5f), 0.35f);
            return new HudButton { Rect = bg.rectTransform, Background = bg, Label = text };
        }

        private void Update()
        {
            if (BoomSettings.ReduceEffects) return;
            _hudTime += Time.unscaledDeltaTime;
            if (_levelGlow != null && _levelGlow.gameObject.activeInHierarchy)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(_hudTime * 1.6f);
                _levelGlow.color = BoomPalette.WithAlpha(BoomPalette.Gold, 0.10f + 0.08f * w);
                _levelGlow.rectTransform.localScale = Vector3.one * (0.96f + 0.06f * w);
            }
            if (_toastIcon != null && _toastRoot != null && _toastRoot.gameObject.activeInHierarchy)
            {
                _toastIcon.rectTransform.localEulerAngles = new Vector3(0f, 0f, _hudTime * 42f);
            }
        }

        // ------------------------------------------------------------------ updates from the app

        public void SetLevel(int round, bool daily = false, bool puzzle = false, int weeklyTotal = 0)
        {
            bool weekly = weeklyTotal > 0;
            _levelText.text = puzzle ? "PUZZLE " + round : daily ? "DAILY " + round : weekly ? "WEEKLY " + round + " / " + weeklyTotal : "LEVEL " + round;
            if (_levelShadow != null)
            {
                _levelShadow.text = _levelText.text;
                _levelShadow.color = daily || puzzle || weekly ? BoomPalette.WithAlpha(BoomPalette.Gold, 0.50f) : new Color(0.01f, 0.02f, 0.05f, 0.55f);
            }
            if (_levelGlow != null) _levelGlow.color = BoomPalette.WithAlpha(daily || puzzle || weekly ? BoomPalette.Gold : BoomPalette.Tile3Cool, 0.16f);
            int key = round + (daily ? 100000 : 0) + (puzzle ? 200000 : 0) + (weekly ? 400000 + weeklyTotal * 1000 : 0);
            if (key != _shownLevel)
            {
                bool animate = _shownLevel >= 0;
                _shownLevel = key;
                if (animate)
                {
                    if (_levelPunch != null) StopCoroutine(_levelPunch);
                    _levelPunch = StartCoroutine(PunchText(_levelText.rectTransform, 1.22f, 0.24f, () => _levelPunch = null));
                }
            }
        }

        /// <summary>Top score line. While a streak is running the next clear bonus is multiplied by (streak + 1).</summary>
        public void SetScore(int total, int streak)
        {
            total = Mathf.Max(0, total);
            _scoreText.text = streak > 0
                ? "SCORE " + total + "   •   STREAK ×" + BoomSession.StreakMultiplier(streak)
                : "SCORE " + total;
            if (total > _shownScore && _shownScore >= 0)
            {
                if (_scorePunch != null) StopCoroutine(_scorePunch);
                _scorePunch = StartCoroutine(PunchText(_scoreText.rectTransform, 1.16f, 0.20f, () => _scorePunch = null));
            }
            _shownScore = total;
        }

        public void SetBest(int best)
        {
            _bestValue.text = Mathf.Max(0, best).ToString();
        }

        public void SetTaps(int used, int limit)
        {
            int left = Mathf.Max(0, limit - used);
            _tapsValue.text = used + " / " + limit;
            _tapsValue.color = left <= 0 ? BoomPalette.TextWarn : (left <= 2 ? BoomPalette.Gold : BoomPalette.TextMain);
            if (_tapsFill != null)
            {
                float frac = limit > 0 ? Mathf.Clamp01((float)left / limit) : 0f;
                _tapsFill.rectTransform.sizeDelta = new Vector2(260f * frac, 12f);
                _tapsFill.enabled = frac > 0.01f;
                _tapsFill.color = left <= 0 ? BoomPalette.Rose : (left <= 2 ? BoomPalette.Gold : Color.Lerp(BoomPalette.Tile4Cool, BoomPalette.Tile3Cool, 0.5f));
            }
            // One tap left: thump the counter so the player notices the budget is about to run out.
            if (left == 1 && _shownTapsLeft > 1)
            {
                if (_tapsPunch != null) StopCoroutine(_tapsPunch);
                _tapsPunch = StartCoroutine(PunchText(_tapsValue.rectTransform, 1.30f, 0.28f, () => _tapsPunch = null));
            }
            _shownTapsLeft = left;
        }

        public void SetHintText(string text)
        {
            _hintLabel.text = text ?? string.Empty;
        }

        /// <summary>
        /// Bottom-left HINT button state: "HINT ×free", "HINT • AD" when the free hints are spent,
        /// or a dimmed "NO HINTS" in Daily / Weekly. It never changes the GameObject active state,
        /// so test helpers that hide HUD buttons are not overridden by a board reload.
        /// </summary>
        public void SetHintState(bool allowed, int freeHints)
        {
            if (_hintButton == null || _hintButton.Label == null || _hintButton.Background == null) return;
            if (!allowed)
            {
                _hintButton.Label.text = "NO HINTS";
                _hintButton.Label.fontSize = 38;
                _hintButton.Label.color = BoomPalette.Rgb(150, 158, 190, 255);
                _hintButton.Background.color = BoomPalette.Rgb(40, 36, 78, 255);
            }
            else if (freeHints > 0)
            {
                _hintButton.Label.text = "HINT \u00D7" + freeHints;
                _hintButton.Label.fontSize = 44;
                _hintButton.Label.color = BoomPalette.Rgb(246, 249, 255, 255);
                _hintButton.Background.color = BoomPalette.Rgb(64, 92, 255, 255);
            }
            else
            {
                _hintButton.Label.text = "HINT \u2022 AD";
                _hintButton.Label.fontSize = 38;
                _hintButton.Label.color = BoomPalette.Rgb(246, 249, 255, 255);
                _hintButton.Background.color = BoomPalette.Rgb(54, 72, 190, 255);
            }
        }

        /// <summary>Two lines of the top info card (rules during onboarding, live rank/pace/puzzle status later).</summary>
        public void SetInfoLines(string line1, string line2, bool highlightSecond = false)
        {
            if (_rule1 != null) _rule1.text = line1 ?? string.Empty;
            if (_rule2 != null)
            {
                _rule2.text = line2 ?? string.Empty;
                _rule2.color = highlightSecond ? BoomPalette.Gold : BoomPalette.Rgb(186, 202, 244, 244);
            }
        }

        /// <summary>Extra rule line shown only on levels with bombs or stones.</summary>
        public void SetSpecialRule(string text)
        {
            _specialRule.text = text ?? string.Empty;
        }

        /// <summary>Keeps the SOUND toggle on the pause panel in sync with the setting.</summary>
        public void SetSoundLabel(bool on)
        {
            if (_overlaySound != null) _overlaySound.Label.text = "SOUND: " + (on ? "ON" : "OFF");
        }

        // ------------------------------------------------------------------ guided tutorial card

        public void ShowTutorialCard(string title, string subtitle, bool showSkip)
        {
            _tutorialTitle.text = title ?? string.Empty;
            _tutorialSub.text = subtitle ?? string.Empty;
            if (_tutorialTitleShadow != null) _tutorialTitleShadow.text = _tutorialTitle.text;
            if (_tutorialSubShadow != null) _tutorialSubShadow.text = _tutorialSub.text;
            _tutorialSkipButton.Rect.gameObject.SetActive(showSkip);
            _tutorialRoot.gameObject.SetActive(true);
            _tutorialVisible = true;
            if (_tutorialPopCo != null) StopCoroutine(_tutorialPopCo);
            _tutorialPopCo = null;
            _tutorialRoot.localScale = Vector3.one * 0.9f;
            if (isActiveAndEnabled)
            {
                _tutorialPopCo = StartCoroutine(UiKit.Tween(0.20f, k =>
                {
                    if (_tutorialRoot != null) _tutorialRoot.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, k);
                }, UiKit.EaseOutBack));
            }
            else
            {
                _tutorialRoot.localScale = Vector3.one;
            }
        }

        public void HideTutorialCard()
        {
            if (_tutorialPopCo != null)
            {
                StopCoroutine(_tutorialPopCo);
                _tutorialPopCo = null;
            }
            _tutorialVisible = false;
            if (_tutorialRoot != null)
            {
                _tutorialRoot.gameObject.SetActive(false);
                _tutorialRoot.localScale = Vector3.one;
            }
        }

        /// <summary>Moves/resizes an overlay button and keeps its child gloss band and rim in sync.</summary>
        private static void PlaceOverlayButton(HudButton b, Vector2 pos, Vector2 size)
        {
            if (b == null || b.Rect == null) return;
            b.Rect.PlaceInCenter(pos, size);
            Transform rim = b.Rect.Find(b.Rect.name + "Rim");
            if (rim != null) ((RectTransform)rim).PlaceInCenter(Vector2.zero, size);
            Transform gloss = b.Rect.Find(b.Rect.name + "Gloss");
            if (gloss != null)
            {
                float gh = Mathf.Max(8f, size.y * 0.40f);
                ((RectTransform)gloss).PlaceInCenter(new Vector2(0f, size.y * 0.5f - 7f - gh * 0.5f), new Vector2(Mathf.Max(8f, size.x - 16f), gh));
            }
        }
        private static IEnumerator PunchText(RectTransform rt, float from, float duration, Action onDone = null)
        {
            if (rt != null) rt.localScale = Vector3.one * from;
            yield return UiKit.Tween(duration, k =>
            {
                if (rt != null) rt.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, k);
            }, UiKit.EaseOutCubic);
            if (rt != null) rt.localScale = Vector3.one;
            if (onDone != null) onDone();
        }

        // ------------------------------------------------------------------ overlays

        /// <summary>Hides the puzzle star row / rank strip (every non-relevant overlay calls this first).</summary>
        private void HidePanelExtras()
        {
            if (_panelStars != null) _panelStars.gameObject.SetActive(false);
            if (_panelRank != null) _panelRank.gameObject.SetActive(false);
            if (_panelRankBarTrack != null) _panelRankBarTrack.gameObject.SetActive(false);
            _puzzleResultEarned = -1;
            _puzzleResultSolved = false;
        }

        public void ShowRescue(int tapsUsed, int limit, int remainingGems, int scoreIfFinish, int rescueTaps, string rescueTag)
        {
            StopOverlayAnim();
            OverlayActive = true;
            Overlay = OverlayKind.Rescue;
            HidePanelExtras();

            _panelTitle.text = "OUT OF TAPS";
            _panelTitle.color = BoomPalette.TextWarn;
            if (_panelTitleGlow != null)
            {
                _panelTitleGlow.color = BoomPalette.WithAlpha(BoomPalette.TextWarn, 0.20f);
                _panelTitleGlow.rectTransform.anchoredPosition = new Vector2(0f, 370f);
            }
            _panelTitle.fontSize = 64;
            _panelTitle.rectTransform.PlaceInCenter(new Vector2(0f, 370f), new Vector2(900f, 94f));

            _panelLine1.text = "Taps " + tapsUsed + " / " + limit;
            _panelLine1.color = BoomPalette.TextMain;
            _panelLine1.fontSize = 52;
            _panelLine1.rectTransform.PlaceInCenter(new Vector2(0f, 252f), new Vector2(880f, 78f));

            _panelLine2.text = (remainingGems == 1 ? "1 gem" : remainingGems + " gems") + " still standing   •   " + rescueTag;
            _panelLine2.color = BoomPalette.TextCaption;
            _panelLine2.fontSize = 34;
            _panelLine2.rectTransform.PlaceInCenter(new Vector2(0f, 178f), new Vector2(900f, 54f));

            _panelScore.text = "Score if you finish: " + scoreIfFinish;
            _panelScore.color = BoomPalette.Gold;
            _panelScore.fontSize = 40;
            _panelScore.rectTransform.PlaceInCenter(new Vector2(0f, 106f), new Vector2(900f, 58f));

            _overlayButton.Label.text = "WATCH AD   +" + rescueTaps + " TAPS";
            _overlayButton.Label.fontSize = 46;
            _overlayButton.Rect.gameObject.SetActive(true);
            PlaceOverlayButton(_overlayButton, new Vector2(0f, -36f), new Vector2(800f, 170f));
            _overlaySecondary.Label.text = "END RUN";
            _overlaySecondary.Label.fontSize = 36;
            _overlaySecondary.Rect.gameObject.SetActive(true);
            PlaceOverlayButton(_overlaySecondary, new Vector2(0f, -212f), new Vector2(800f, 136f));
            _overlayTertiary.Rect.gameObject.SetActive(false);
            _overlaySound.Rect.gameObject.SetActive(false);
            _overlayShare.Rect.gameObject.SetActive(false);

            ShowPanel();
        }

        public void ShowGameOver(int finalScore, int bestScore, bool newBest, int reachedRound, int boardsCleared, int bestChain, string title = null, int replayChain = 0, string primaryLabel = null, string rankLine = null, float rankProgress = -1f)
        {
            StopOverlayAnim();
            OverlayActive = true;
            Overlay = OverlayKind.GameOver;
            HidePanelExtras();

            _panelTitle.text = string.IsNullOrEmpty(title) ? "GAME OVER" : title;
            _panelTitle.color = BoomPalette.TextWarn;
            if (_panelTitleGlow != null)
            {
                _panelTitleGlow.color = BoomPalette.WithAlpha(BoomPalette.TextWarn, 0.22f);
                _panelTitleGlow.rectTransform.anchoredPosition = new Vector2(0f, 370f);
            }
            _panelTitle.fontSize = 64;
            _panelTitle.rectTransform.PlaceInCenter(new Vector2(0f, 370f), new Vector2(900f, 94f));

            _panelLine1.text = Mathf.Max(0, finalScore).ToString();
            _panelLine1.color = BoomPalette.TextMain;
            _panelLine1.fontSize = 104;
            _panelLine1.rectTransform.PlaceInCenter(new Vector2(0f, 246f), new Vector2(880f, 122f));

            _panelLine2.text = newBest ? "NEW BEST!   " + bestScore : "BEST   " + bestScore;
            _panelLine2.color = newBest ? BoomPalette.Gold : BoomPalette.TextCaption;
            _panelLine2.fontSize = 40;
            _panelLine2.rectTransform.PlaceInCenter(new Vector2(0f, 160f), new Vector2(880f, 56f));

            _panelScore.text = "Reached level " + reachedRound + "   •   " + boardsCleared + (boardsCleared == 1 ? " board" : " boards") + " cleared";
            _panelScore.color = BoomPalette.TextCaption;
            _panelScore.fontSize = 32;
            _panelScore.rectTransform.PlaceInCenter(new Vector2(0f, 98f), new Vector2(920f, 48f));

            if (!string.IsNullOrEmpty(rankLine) && _panelRank != null)
            {
                _panelRank.text = rankLine;
                _panelRank.color = newBest ? BoomPalette.Gold : BoomPalette.Rgb(200, 214, 248, 255);
                _panelRank.gameObject.SetActive(true);
                if (rankProgress >= 0f && _panelRankBarTrack != null && _panelRankBarFill != null)
                {
                    float p = Mathf.Clamp01(rankProgress);
                    _panelRankBarFill.rectTransform.sizeDelta = new Vector2(700f * p, 14f);
                    _panelRankBarFill.enabled = p > 0.0005f;
                    _panelRankBarFill.color = newBest ? BoomPalette.Gold : Color.Lerp(BoomPalette.Tile4Cool, BoomPalette.Gold, 0.55f);
                    _panelRankBarTrack.gameObject.SetActive(true);
                }
            }

            bool customPrimary = !string.IsNullOrEmpty(primaryLabel);
            _overlayButton.Label.text = customPrimary ? primaryLabel : "PLAY AGAIN";
            _overlayButton.Label.fontSize = customPrimary ? 42 : 50;
            _overlayButton.Rect.gameObject.SetActive(true);
            PlaceOverlayButton(_overlayButton, new Vector2(0f, -36f), new Vector2(800f, 170f));

            _overlaySound.Rect.gameObject.SetActive(false);
            _overlayShare.Rect.gameObject.SetActive(true);
            _overlaySecondary.Rect.gameObject.SetActive(true);
            if (replayChain >= 2)
            {
                _overlayTertiary.Label.text = "REPLAY ×" + replayChain;
                _overlayTertiary.Label.fontSize = 30;
                _overlayTertiary.Rect.gameObject.SetActive(true);
                PlaceOverlayButton(_overlayTertiary, new Vector2(-266f, -212f), new Vector2(250f, 136f));
                _overlayShare.Label.text = "SHARE";
                _overlayShare.Label.fontSize = 32;
                PlaceOverlayButton(_overlayShare, new Vector2(0f, -212f), new Vector2(250f, 136f));
                _overlaySecondary.Label.text = "MAIN MENU";
                _overlaySecondary.Label.fontSize = 28;
                PlaceOverlayButton(_overlaySecondary, new Vector2(266f, -212f), new Vector2(250f, 136f));
            }
            else
            {
                _overlayTertiary.Rect.gameObject.SetActive(false);
                _overlayShare.Label.text = "SHARE";
                _overlayShare.Label.fontSize = 34;
                PlaceOverlayButton(_overlayShare, new Vector2(-196f, -212f), new Vector2(368f, 136f));
                _overlaySecondary.Label.text = "MAIN MENU";
                _overlaySecondary.Label.fontSize = 32;
                PlaceOverlayButton(_overlaySecondary, new Vector2(196f, -212f), new Vector2(368f, 136f));
            }

            ShowPanel();
        }

        private static readonly Color RankStripColor = new Color(1f, 0.84f, 0.38f, 1f);

        /// <summary>
        /// Puzzle result panel: three large stars (filled for earned), tap par / thresholds, the
        /// best stars kept and the action buttons. `nextExists` keeps the next-puzzle shortcut;
        /// the last puzzle returns to the list instead.
        /// </summary>
        public void ShowPuzzleResult(int puzzleIndex, bool solved, int earnedStars, int bestStars, bool newBestStars,
            int tapsUsed, int parTaps, int twoStarTaps, int budget, int totalStars, int maxStars, bool nextExists)
        {
            StopOverlayAnim();
            OverlayActive = true;
            Overlay = OverlayKind.Puzzle;
            HidePanelExtras();

            int number = Mathf.Max(1, puzzleIndex + 1);
            int earned = solved ? Mathf.Clamp(earnedStars, 0, 3) : 0;
            _puzzleResultEarned = earned;
            _puzzleResultSolved = solved;

            _panelTitle.text = solved ? "PUZZLE " + number + " CLEARED" : "OUT OF TAPS";
            _panelTitle.color = solved ? BoomPalette.Gold : BoomPalette.TextWarn;
            if (_panelTitleGlow != null)
            {
                _panelTitleGlow.color = BoomPalette.WithAlpha(solved ? BoomPalette.Gold : BoomPalette.TextWarn, 0.20f);
                _panelTitleGlow.rectTransform.anchoredPosition = new Vector2(0f, 370f);
            }
            _panelTitle.fontSize = solved ? 60 : 64;
            _panelTitle.rectTransform.PlaceInCenter(new Vector2(0f, 370f), new Vector2(900f, 94f));

            // Three big stars above the numbers.
            if (_panelStars != null)
            {
                _panelStars.gameObject.SetActive(true);
                if (_panelStarsGlow != null) _panelStarsGlow.color = BoomPalette.WithAlpha(BoomPalette.Gold, earned > 0 ? 0.26f : 0.08f);
                for (int i = 0; i < 3; i++)
                {
                    Image star = _starIcons[i];
                    if (star == null) continue;
                    bool on = i < earned;
                    star.color = on ? BoomPalette.Gold : BoomPalette.WithAlpha(BoomPalette.TextCaption, 0.26f);
                    star.rectTransform.localScale = Vector3.one * (on ? 1f : 0.82f);
                }
            }

            _panelLine1.text = solved
                ? "CLEARED IN " + Mathf.Max(1, tapsUsed) + (tapsUsed == 1 ? " TAP" : " TAPS")
                : Mathf.Max(0, tapsUsed) + " / " + Mathf.Max(1, budget) + " TAPS USED";
            _panelLine1.color = BoomPalette.TextMain;
            _panelLine1.fontSize = 42;
            _panelLine1.rectTransform.PlaceInCenter(new Vector2(0f, 140f), new Vector2(880f, 58f));

            _panelLine2.text = "PAR " + Mathf.Max(1, parTaps) + "  \u2022  2 STARS UP TO " + Mathf.Max(1, twoStarTaps) + "  \u2022  BUDGET " + Mathf.Max(1, budget);
            _panelLine2.color = BoomPalette.TextCaption;
            _panelLine2.fontSize = 28;
            _panelLine2.rectTransform.PlaceInCenter(new Vector2(0f, 90f), new Vector2(920f, 44f));

            if (solved)
            {
                _panelScore.text = newBestStars
                    ? "NEW BEST STARS  \u2022  " + bestStars + " / 3"
                    : "BEST " + bestStars + " / 3 STARS  \u2022  TOTAL " + totalStars + " / " + maxStars;
                _panelScore.color = newBestStars ? BoomPalette.Gold : BoomPalette.TextCaption;
            }
            else
            {
                _panelScore.text = "BEST " + bestStars + " / 3 STARS  \u2022  TRY AGAIN!";
                _panelScore.color = BoomPalette.TextCaption;
            }
            _panelScore.fontSize = 32;
            _panelScore.rectTransform.PlaceInCenter(new Vector2(0f, 44f), new Vector2(920f, 44f));

            _overlayButton.Label.text = solved ? (nextExists ? "NEXT PUZZLE" : "BACK TO PUZZLES") : "RETRY PUZZLE";
            _overlayButton.Label.fontSize = 46;
            _overlayButton.Rect.gameObject.SetActive(true);
            PlaceOverlayButton(_overlayButton, new Vector2(0f, -68f), new Vector2(800f, 156f));

            _overlayTertiary.Rect.gameObject.SetActive(false);
            _overlaySound.Rect.gameObject.SetActive(false);
            _overlaySecondary.Rect.gameObject.SetActive(true);
            if (solved)
            {
                _overlayShare.Label.text = "SHARE";
                _overlayShare.Label.fontSize = 32;
                _overlayShare.Rect.gameObject.SetActive(true);
                PlaceOverlayButton(_overlayShare, new Vector2(-196f, -222f), new Vector2(368f, 132f));
                _overlaySecondary.Label.text = nextExists ? "PUZZLES" : "MAIN MENU";
                _overlaySecondary.Label.fontSize = 32;
                PlaceOverlayButton(_overlaySecondary, new Vector2(196f, -222f), new Vector2(368f, 132f));
            }
            else
            {
                _overlayShare.Rect.gameObject.SetActive(false);
                _overlaySecondary.Label.text = "PUZZLES";
                _overlaySecondary.Label.fontSize = 36;
                PlaceOverlayButton(_overlaySecondary, new Vector2(0f, -222f), new Vector2(800f, 132f));
            }

            if (_panelRank != null)
            {
                _panelRank.text = "TOTAL STARS  " + Mathf.Max(0, totalStars) + " / " + Mathf.Max(1, maxStars);
                _panelRank.color = RankStripColor;
                _panelRank.fontSize = 30;
                _panelRank.rectTransform.PlaceInCenter(new Vector2(0f, -344f), new Vector2(900f, 44f));
                _panelRank.gameObject.SetActive(true);
            }

            ShowPanel();
        }

        public void ShowPause(int level, int score, int streak, int best, int rescuesLeft, bool soundOn, bool daily = false, string scoreLabel = null, string levelLabel = null, string tertiaryLabel = null)
        {
            StopOverlayAnim();
            OverlayActive = true;
            Overlay = OverlayKind.Pause;
            HidePanelExtras();

            _panelTitle.text = "PAUSED";
            _panelTitle.color = BoomPalette.Gold;
            if (_panelTitleGlow != null)
            {
                _panelTitleGlow.color = BoomPalette.WithAlpha(BoomPalette.Gold, 0.20f);
                _panelTitleGlow.rectTransform.anchoredPosition = new Vector2(0f, 370f);
            }
            _panelTitle.fontSize = 64;
            _panelTitle.rectTransform.PlaceInCenter(new Vector2(0f, 370f), new Vector2(900f, 94f));

            _panelLine1.text = (string.IsNullOrEmpty(levelLabel) ? "Level " + level : levelLabel) + "   \u2022   Score " + Mathf.Max(0, score);
            _panelLine1.color = BoomPalette.TextMain;
            _panelLine1.fontSize = 46;
            _panelLine1.rectTransform.PlaceInCenter(new Vector2(0f, 252f), new Vector2(900f, 66f));

            _panelLine2.text = "BEST " + Mathf.Max(0, best) + (streak > 0 ? "   \u2022   STREAK \u00D7" + BoomSession.StreakMultiplier(streak) : "");
            _panelLine2.color = BoomPalette.TextCaption;
            _panelLine2.fontSize = 34;
            _panelLine2.rectTransform.PlaceInCenter(new Vector2(0f, 184f), new Vector2(900f, 52f));

            _panelScore.text = !string.IsNullOrEmpty(scoreLabel) ? scoreLabel
                : (daily ? "Daily Challenge  \u2022  leaving ends this try" : "Rescues left: " + rescuesLeft + " of 3");
            _panelScore.color = BoomPalette.Gold;
            _panelScore.fontSize = 38;
            _panelScore.rectTransform.PlaceInCenter(new Vector2(0f, 116f), new Vector2(900f, 54f));

            _overlayButton.Label.text = "RESUME";
            _overlayButton.Label.fontSize = 48;
            _overlayButton.Rect.gameObject.SetActive(true);
            PlaceOverlayButton(_overlayButton, new Vector2(0f, -36f), new Vector2(800f, 170f));

            _overlayTertiary.Label.text = string.IsNullOrEmpty(tertiaryLabel) ? "NEW RUN" : tertiaryLabel;
            _overlayTertiary.Label.fontSize = 36;
            _overlayTertiary.Rect.gameObject.SetActive(true);
            PlaceOverlayButton(_overlayTertiary, new Vector2(-192f, -212f), new Vector2(368f, 136f));

            _overlaySecondary.Label.text = "MAIN MENU";
            _overlaySecondary.Label.fontSize = 36;
            _overlaySecondary.Rect.gameObject.SetActive(true);
            PlaceOverlayButton(_overlaySecondary, new Vector2(192f, -212f), new Vector2(368f, 136f));

            _overlaySound.Label.text = "SOUND: " + (soundOn ? "ON" : "OFF");
            _overlaySound.Label.fontSize = 34;
            _overlaySound.Rect.gameObject.SetActive(true);
            PlaceOverlayButton(_overlaySound, new Vector2(0f, -342f), new Vector2(800f, 116f));
            _overlayShare.Rect.gameObject.SetActive(false);

            ShowPanel();
        }

        // ------------------------------------------------------------------ toasts (achievements, share feedback)

        /// <summary>Queues a small notification card that slides in below the rules.</summary>
        public void ShowToast(string title, string text)
        {
            if (_toastRoot == null) return;
            _toastQueue.Enqueue(new[] { title ?? string.Empty, text ?? string.Empty });
            if (!_toastShowing && isActiveAndEnabled) _toastCo = StartCoroutine(ToastCo());
        }

        public void ShowAchievementToast(string title, string desc)
        {
            ShowToast("ACHIEVEMENT  •  " + title, desc);
        }

        /// <summary>Drops queued toasts (new run, back to menu).</summary>
        public void ClearToasts()
        {
            _toastQueue.Clear();
            if (_toastCo != null)
            {
                StopCoroutine(_toastCo);
                _toastCo = null;
            }
            _toastShowing = false;
            if (_toastRoot != null) _toastRoot.gameObject.SetActive(false);
        }

        public int ToastQueueLength
        {
            get { return _toastQueue.Count + (_toastShowing ? 1 : 0); }
        }

        private IEnumerator ToastCo()
        {
            _toastShowing = true;
            Vector2 home = new Vector2(0f, 610f);
            while (_toastQueue.Count > 0)
            {
                string[] item = _toastQueue.Dequeue();
                _toastTitle.text = item[0];
                _toastText.text = item[1];
                _toastRoot.gameObject.SetActive(true);
                yield return UiKit.Tween(0.18f, k =>
                {
                    if (_toastGroup == null) return;
                    _toastGroup.alpha = k;
                    _toastRoot.anchoredPosition = home + new Vector2(0f, 26f * (1f - k));
                }, UiKit.EaseOutCubic);
                yield return UiKit.WaitSeconds(1.75f);
                yield return UiKit.Tween(0.22f, k =>
                {
                    if (_toastGroup == null) return;
                    _toastGroup.alpha = 1f - k;
                    _toastRoot.anchoredPosition = home + new Vector2(0f, 18f * k);
                }, UiKit.EaseOutCubic);
                _toastRoot.gameObject.SetActive(false);
                if (_toastQueue.Count > 0) yield return UiKit.WaitSeconds(0.08f);
            }
            _toastShowing = false;
            _toastCo = null;
        }

        public void HideOverlay()
        {
            StopOverlayAnim();
            OverlayActive = false;
            Overlay = OverlayKind.None;
            if (_dim != null) _dim.gameObject.SetActive(false);
            if (_panelShadow != null) _panelShadow.gameObject.SetActive(false);
            if (_panel != null)
            {
                _panel.gameObject.SetActive(false);
                _panel.localScale = Vector3.one;
            }
        }

        private void ShowPanel()
        {
            _dim.gameObject.SetActive(true);
            if (_panelShadow != null) _panelShadow.gameObject.SetActive(true);
            _panel.gameObject.SetActive(true);
            _panel.localScale = Vector3.one * 0.86f;
            _panelCo = StartCoroutine(UiKit.Tween(0.22f, k =>
            {
                if (_panel != null) _panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1f, k);
                if (_panelShadow != null) _panelShadow.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.90f, 1f, k);
            }, UiKit.EaseOutBack));
        }

        private void StopOverlayAnim()
        {
            if (_panelCo != null)
            {
                StopCoroutine(_panelCo);
                _panelCo = null;
            }
        }

        // ------------------------------------------------------------------ new-best confetti

        /// <summary>Showers the screen with coloured confetti (game over with a new best).</summary>
        public void PlayCelebration()
        {
            if (_celebrateLayer == null) return;
            for (int i = 0; i < 44; i++) StartCoroutine(ConfettiPiece(i));
        }

        /// <summary>Removes any confetti still falling (new run, back to menu).</summary>
        public void ClearCelebration()
        {
            if (_celebrateLayer == null) return;
            for (int i = _celebrateLayer.childCount - 1; i >= 0; i--)
            {
                Destroy(_celebrateLayer.GetChild(i).gameObject);
            }
        }

        private IEnumerator ConfettiPiece(int index)
        {
            Color[] cols = { BoomPalette.Gold, BoomPalette.Tile3Cool, BoomPalette.Tile1Hot, BoomPalette.Tile4Cool, BoomPalette.Tile2Warm };
            Color col = cols[index % cols.Length];
            float halfW = _celebrateLayer != null ? _celebrateLayer.rect.width * 0.5f : 540f;
            float halfH = _celebrateLayer != null ? _celebrateLayer.rect.height * 0.5f : 960f;
            if (halfW < 100f) halfW = 540f;
            if (halfH < 100f) halfH = 960f;

            float startX = UnityEngine.Random.Range(-halfW + 50f, halfW - 50f);
            float startY = halfH + UnityEngine.Random.Range(20f, 200f);
            float size = UnityEngine.Random.Range(16f, 32f);
            float width = size * UnityEngine.Random.Range(0.75f, 1.5f);
            float baseRot = UnityEngine.Random.Range(0f, 360f);
            float delay = UnityEngine.Random.Range(0f, 0.40f);
            float duration = UnityEngine.Random.Range(1.25f, 2.15f);
            float drift = UnityEngine.Random.Range(-110f, 110f);
            float rotSpeed = UnityEngine.Random.Range(-480f, 480f);
            float sway = UnityEngine.Random.Range(18f, 64f);
            float phase = UnityEngine.Random.Range(0f, 6.28f);

            Image piece = UiKit.NewImage(_celebrateLayer, "Confetti", ProcSprites.RoundedRect, col, true);
            piece.rectTransform.PlaceInCenter(new Vector2(startX, startY), new Vector2(width, size));
            piece.rectTransform.localEulerAngles = new Vector3(0f, 0f, baseRot);

            yield return UiKit.WaitSeconds(delay);
            float t = 0f;
            while (t < duration)
            {
                if (piece == null) yield break;
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float fall = k * k * 0.55f + k * 0.45f;
                float y = Mathf.LerpUnclamped(startY, -halfH - 60f, fall);
                float x = startX + drift * k + Mathf.Sin(phase + k * 8f) * sway;
                piece.rectTransform.anchoredPosition = new Vector2(x, y);
                piece.rectTransform.localEulerAngles = new Vector3(0f, 0f, baseRot + rotSpeed * t);
                piece.color = BoomPalette.WithAlpha(col, k > 0.86f ? Mathf.Clamp01((1f - k) / 0.14f) : 1f);
                yield return null;
            }
            if (piece != null) Destroy(piece.gameObject);
        }

        // ------------------------------------------------------------------ simulated rewarded ad

        /// <summary>Shows a fake rewarded-ad screen for `seconds`, then invokes onDone.</summary>
        public void PlaySimulatedAd(float seconds, Action onDone)
        {
            if (_adActive) return;
            _adActive = true;
            _adRoot.gameObject.SetActive(true);
            _adText.text = "Reward in " + seconds.ToString("0.0") + " s";
            if (_adCo != null) StopCoroutine(_adCo);
            _adCo = StartCoroutine(AdCo(seconds, onDone));
        }

        /// <summary>Aborts a running simulated ad without invoking its callback.</summary>
        public void CancelAd()
        {
            if (_adCo != null)
            {
                StopCoroutine(_adCo);
                _adCo = null;
            }
            _adActive = false;
            if (_adRoot != null) _adRoot.gameObject.SetActive(false);
        }

        private IEnumerator AdCo(float seconds, Action onDone)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                _adText.text = "Reward in " + Mathf.Max(0f, seconds - elapsed).ToString("0.0") + " s";
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            _adRoot.gameObject.SetActive(false);
            _adActive = false;
            _adCo = null;
            if (onDone != null) onDone();
        }

        // ------------------------------------------------------------------ button feedback

        /// <summary>Little squash animation when a button is tapped.</summary>
        public void PulseButton(HudButton button)
        {
            if (button == null || button.Rect == null || !button.Rect.gameObject.activeInHierarchy) return;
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
