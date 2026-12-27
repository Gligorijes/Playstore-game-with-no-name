using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomChain.View
{
    /// <summary>
    /// Modal "are you sure?" dialog drawn above the menu and the HUD. Used before a destructive
    /// action would delete a saved run (NEW RUN / Daily / Weekly from the menu, NEW RUN in pause).
    /// Purely presentational: BoomApp routes all pointer input and decides what the buttons do.
    /// </summary>
    public sealed class BoomConfirm : MonoBehaviour
    {
        private static readonly Color DimColor = new Color(0.008f, 0.006f, 0.035f, 0.88f);
        private static readonly Color CardFill = BoomPalette.Rgb(22, 18, 66, 253);
        private static readonly Color CardBorder = BoomPalette.Rgb(150, 172, 255, 214);
        private static readonly Color DangerFill = BoomPalette.Rgb(146, 42, 88, 255);
        private static readonly Color DangerInk = BoomPalette.Rgb(255, 244, 248, 255);
        private static readonly Color QuietFill = BoomPalette.Rgb(30, 25, 82, 255);
        private static readonly Color QuietInk = BoomPalette.Rgb(218, 228, 255, 255);

        private RectTransform _content;
        private RectTransform _card;
        private Text _title;
        private Text _summary;
        private Text _message;
        private BoomHud.HudButton _confirmButton;
        private BoomHud.HudButton _cancelButton;
        private Coroutine _popCo;

        public bool Visible { get; private set; }
        public BoomHud.HudButton ConfirmButton { get { return _confirmButton; } }
        public BoomHud.HudButton CancelButton { get { return _cancelButton; } }
        public string TitleText { get { return _title != null ? _title.text : string.Empty; } }
        public string SummaryText { get { return _summary != null ? _summary.text : string.Empty; } }
        public string MessageText { get { return _message != null ? _message.text : string.Empty; } }

        public void Build()
        {
            RectTransform root = (RectTransform)transform;
            root.AnchorStretch();

            _content = UiKit.Rect("ConfirmContent", root).AnchorStretch();
            Image dim = UiKit.NewImage(_content, "ConfirmDim", null, DimColor);
            dim.rectTransform.AnchorStretch();

            Vector2 cardSize = new Vector2(960f, 690f);
            Image halo = UiKit.NewImage(_content, "ConfirmHalo", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile1Hot, 0.20f));
            halo.rectTransform.PlaceInCenter(new Vector2(0f, 30f), new Vector2(1280f, 860f));
            Image shadow = UiKit.NewImage(_content, "ConfirmShadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.66f), true);
            shadow.rectTransform.PlaceInCenter(new Vector2(0f, -12f), cardSize + new Vector2(140f, 140f));

            Image card = UiKit.NewImage(_content, "ConfirmPanel", ProcSprites.RoundedRectGradient, CardFill, true);
            card.rectTransform.PlaceInCenter(Vector2.zero, cardSize);
            UiStyle.GlossAndOutline(card, cardSize, CardBorder, 0.06f);
            _card = card.rectTransform;

            _title = UiKit.NewText(_card, "ConfirmTitle", "DISCARD SAVED RUN?", 54, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _title.rectTransform.PlaceInCenter(new Vector2(0f, 246f), new Vector2(880f, 78f));
            UiStyle.TextShadow(_title, new Vector2(0f, -4f), 0.5f);
            UiStyle.Divider(_card, "ConfirmDivider", new Vector2(0f, 190f), 310f, BoomPalette.WithAlpha(BoomPalette.Gold, 0.42f));

            _summary = UiKit.NewText(_card, "ConfirmSummary", "", 44, BoomPalette.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            _summary.rectTransform.PlaceInCenter(new Vector2(0f, 112f), new Vector2(860f, 64f));

            _message = UiKit.NewText(_card, "ConfirmMessage", "", 31, BoomPalette.TextCaption, TextAnchor.MiddleCenter);
            _message.horizontalOverflow = HorizontalWrapMode.Wrap;
            _message.verticalOverflow = VerticalWrapMode.Overflow;
            _message.lineSpacing = 1.04f;
            _message.rectTransform.PlaceInCenter(new Vector2(0f, 26f), new Vector2(840f, 96f));

            _confirmButton = MakeButton(_card, "ConfirmPrimary", "DISCARD & START", 44, new Vector2(0f, -104f), new Vector2(800f, 156f),
                DangerFill, DangerInk);
            _cancelButton = MakeButton(_card, "ConfirmCancel", "KEEP RUN", 36, new Vector2(0f, -252f), new Vector2(800f, 118f),
                QuietFill, QuietInk);

            _content.gameObject.SetActive(false);
            Visible = false;
        }

        /// <summary>Shows the modal with the given copy. `summary` is the saved-run header shown big.</summary>
        public void Show(string title, string summary, string message, string confirmLabel, string cancelLabel)
        {
            if (_content == null) return;
            _title.text = title ?? string.Empty;
            _summary.text = summary ?? string.Empty;
            _message.text = message ?? string.Empty;
            _confirmButton.Label.text = confirmLabel ?? string.Empty;
            _cancelButton.Label.text = cancelLabel ?? string.Empty;
            _confirmButton.Label.fontSize = 44;
            _cancelButton.Label.fontSize = 36;
            _content.gameObject.SetActive(true);
            Visible = true;
            if (_popCo != null) StopCoroutine(_popCo);
            _popCo = null;
            _card.localScale = Vector3.one * 0.88f;
            if (isActiveAndEnabled) _popCo = StartCoroutine(PopCo());
            else _card.localScale = Vector3.one;
        }

        public void Hide()
        {
            if (_popCo != null)
            {
                StopCoroutine(_popCo);
                _popCo = null;
            }
            Visible = false;
            if (_content != null) _content.gameObject.SetActive(false);
            if (_card != null) _card.localScale = Vector3.one;
        }

        private IEnumerator PopCo()
        {
            yield return UiKit.Tween(0.20f, k =>
            {
                if (_card != null) _card.localScale = Vector3.one * Mathf.LerpUnclamped(0.88f, 1f, k);
            }, UiKit.EaseOutBack);
            if (_card != null) _card.localScale = Vector3.one;
            _popCo = null;
        }

        private static BoomHud.HudButton MakeButton(Transform parent, string name, string label, int fontSize, Vector2 position, Vector2 size,
            Color background, Color textColor)
        {
            Image shadow = UiKit.NewImage(parent, name + "Shadow", ProcSprites.Shadow, UiStyle.ShadowColor(0.50f), true);
            shadow.rectTransform.PlaceInCenter(position + new Vector2(0f, -8f), size + new Vector2(42f, 42f));
            Image bg = UiKit.NewImage(parent, name + "Button", ProcSprites.RoundedRectGradient, background, true);
            bg.rectTransform.PlaceInCenter(position, size);
            Color outline = BoomPalette.WithAlpha(Color.Lerp(background, Color.white, 0.72f), 0.32f);
            UiStyle.GlossAndOutline(bg, size, outline, 0.09f);
            Text text = UiKit.NewText(bg.transform, name + "ButtonText", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.PlaceInCenter(Vector2.zero, size);
            return new BoomHud.HudButton { Rect = bg.rectTransform, Background = bg, Label = text };
        }
    }
}
