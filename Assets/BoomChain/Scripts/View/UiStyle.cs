using UnityEngine;
using UnityEngine.UI;

namespace BoomChain.View
{
    /// <summary>
    /// Shared visual skin helpers for the procedural UI: glossy gradient buttons, glass cards,
    /// crisp rims, soft drop shadows, glows and drop-shadowed display text. Everything is built
    /// from the cached ProcSprites, so the whole look stays asset-free.
    /// </summary>
    public static class UiStyle
    {
        public static readonly Color ShadowInk = new Color(0.0f, 0.01f, 0.05f, 1f);

        public static Color ShadowColor(float alpha)
        {
            return new Color(0.0f, 0.01f, 0.05f, alpha);
        }

        /// <summary>Soft blurred drop shadow placed at `center` with `size` (9-sliced).</summary>
        public static Image Shadow(Transform parent, string name, Vector2 center, Vector2 size, float alpha = 0.55f)
        {
            Image sh = UiKit.NewImage(parent, name, ProcSprites.Shadow, ShadowColor(alpha), true);
            sh.rectTransform.PlaceInCenter(center, size);
            return sh;
        }

        /// <summary>Radial glow placed at `center` with `size`.</summary>
        public static Image Glow(Transform parent, string name, Vector2 center, Vector2 size, Color color)
        {
            Image g = UiKit.NewImage(parent, name, ProcSprites.Glow, color);
            g.rectTransform.PlaceInCenter(center, size);
            return g;
        }

        /// <summary>
        /// Adds a glossy top band and a crisp inner stroke to an already placed rounded background.
        /// Both are children, so the background colour can still be re-tinted dynamically.
        /// </summary>
        public static void GlossAndOutline(Image bg, Vector2 size, Color outline, float glossAlpha = 0.10f)
        {
            if (bg == null) return;
            Image gloss = UiKit.NewImage(bg.transform, bg.name + "Gloss", ProcSprites.RoundedRect, new Color(1f, 1f, 1f, glossAlpha), true);
            float gh = Mathf.Max(8f, size.y * 0.40f);
            gloss.rectTransform.PlaceInCenter(new Vector2(0f, size.y * 0.5f - 7f - gh * 0.5f), new Vector2(Mathf.Max(8f, size.x - 16f), gh));
            Image rim = UiKit.NewImage(bg.transform, bg.name + "Rim", ProcSprites.RoundedRectOutline, outline, true);
            rim.rectTransform.PlaceInCenter(Vector2.zero, size);
        }

        /// <summary>
        /// Skin for a centred button: optional pre-created shadow image, gradient body, gloss, rim
        /// and a return of the body Image. Callers add icon/label children afterwards.
        /// </summary>
        public static Image ButtonBody(Transform parent, Image shadow, string name, Vector2 center, Vector2 size, Color baseColor, Color outline)
        {
            if (shadow != null)
            {
                shadow.sprite = ProcSprites.Shadow;
                shadow.type = Image.Type.Sliced;
                shadow.color = ShadowColor(0.55f);
                shadow.rectTransform.PlaceInCenter(center + new Vector2(0f, -8f), size + new Vector2(36f, 36f));
            }
            Image bg = UiKit.NewImage(parent, name, ProcSprites.RoundedRectGradient, baseColor, true);
            bg.rectTransform.PlaceInCenter(center, size);
            GlossAndOutline(bg, size, outline);
            return bg;
        }

        /// <summary>Glass card: shadow + gradient fill + top gloss + rim. Returns the fill image (parent your content to its transform).</summary>
        public static Image Card(Transform parent, string name, Vector2 center, Vector2 size, Color baseColor, Color outline, float shadowAlpha = 0.55f, float glossAlpha = 0.05f)
        {
            Shadow(parent, name + "Shadow", center + new Vector2(0f, -10f), size + new Vector2(52f, 52f), shadowAlpha);
            Image fill = UiKit.NewImage(parent, name, ProcSprites.RoundedRectGradient, baseColor, true);
            fill.rectTransform.PlaceInCenter(center, size);
            GlossAndOutline(fill, size, outline, glossAlpha);
            return fill;
        }

        /// <summary>
        /// Dark drop-shadow copy of a static display text, inserted just behind it. Dynamic texts
        /// (score counters etc.) should not use this unless both copies are updated together.
        /// </summary>
        public static Text TextShadow(Text text, Vector2 offset, float alpha = 0.45f)
        {
            if (text == null) return null;
            Text sh = UiKit.NewText(text.transform.parent, text.name + "Drop", text.text, text.fontSize, ShadowColor(alpha), text.alignment, text.fontStyle);
            RectTransform s = sh.rectTransform, t = text.rectTransform;
            s.anchorMin = t.anchorMin;
            s.anchorMax = t.anchorMax;
            s.pivot = t.pivot;
            s.anchoredPosition = t.anchoredPosition + offset;
            s.sizeDelta = t.sizeDelta;
            s.localEulerAngles = t.localEulerAngles;
            sh.horizontalOverflow = text.horizontalOverflow;
            sh.verticalOverflow = text.verticalOverflow;
            sh.transform.SetSiblingIndex(text.transform.GetSiblingIndex());
            return sh;
        }

        /// <summary>Thin ornamental divider: line + centre diamond + line, centred at `center`.</summary>
        public static RectTransform Divider(Transform parent, string name, Vector2 center, float halfWidth, Color color)
        {
            RectTransform root = UiKit.Rect(name, parent);
            root.PlaceInCenter(center, new Vector2(halfWidth * 2f, 18f));
            Image left = UiKit.NewImage(root, name + "L", ProcSprites.RoundedRect, color, true);
            left.rectTransform.PlaceInCenter(new Vector2(-halfWidth * 0.5f - 14f, 0f), new Vector2(halfWidth - 28f, 2.5f));
            Image right = UiKit.NewImage(root, name + "R", ProcSprites.RoundedRect, color, true);
            right.rectTransform.PlaceInCenter(new Vector2(halfWidth * 0.5f + 14f, 0f), new Vector2(halfWidth - 28f, 2.5f));
            Image gem = UiKit.NewImage(root, name + "Gem", ProcSprites.RoundedRect, color, true);
            gem.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(12f, 12f));
            gem.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            return root;
        }
    }
}
