using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BoomChain.View
{
    /// <summary>Shared colours for the galactic neon look: deep indigo space, electric gems and hot neon warnings.</summary>
    public static class BoomPalette
    {
        // These are re-assigned by BoomThemes.Apply when the player equips an unlocked theme
        // (Midnight = the original galactic values). The UI is rebuilt once, in the menu, after a change.
        // Index = remaining hits shown on the tile (1..4): hotter as the number drops.
        public static Color Tile4Cool = new Color(0.18f, 0.90f, 1.00f, 1f); // 4: electric cyan
        public static Color Tile3Cool = new Color(0.47f, 0.42f, 1.00f, 1f); // 3: neon violet
        public static Color Tile2Warm = new Color(1.00f, 0.64f, 0.16f, 1f); // 2: tangerine (clearly distinct from gold bombs)
        public static Color Tile1Hot = new Color(1.00f, 0.24f, 0.58f, 1f);  // 1: hot magenta, about to blow

        public static Color BombGold = new Color(1.00f, 0.85f, 0.32f, 1f);
        public static Color Gold = new Color(1.00f, 0.86f, 0.45f, 1f);
        public static Color BgBottom = new Color(0.035f, 0.022f, 0.100f, 1f);
        public static Color BgTop = new Color(0.150f, 0.075f, 0.330f, 1f);

        public static readonly Color StoneFill = new Color(0.190f, 0.180f, 0.330f, 1f);
        public static readonly Color StoneInset = new Color(0.055f, 0.045f, 0.120f, 1f);

        public static readonly Color NumberInk = new Color(0.035f, 0.045f, 0.130f, 1f);
        public static readonly Color Rose = new Color(1.00f, 0.30f, 0.62f, 1f);
        public static readonly Color NeonCyan = new Color(0.20f, 0.92f, 1.00f, 1f);
        public static readonly Color NeonViolet = new Color(0.56f, 0.42f, 1.00f, 1f);
        public static readonly Color NeonPink = new Color(1.00f, 0.30f, 0.64f, 1f);
        public static readonly Color DeepSpace = new Color(0.030f, 0.020f, 0.080f, 1f);
        public static readonly Color TextMain = new Color(0.94f, 0.96f, 1.00f, 1f);
        public static readonly Color TextCaption = new Color(0.64f, 0.71f, 0.96f, 1f);
        public static readonly Color TextWarn = new Color(1.00f, 0.56f, 0.72f, 1f);

        public static Color ForValue(int value)
        {
            if (value >= 4) return Tile4Cool;
            if (value == 3) return Tile3Cool;
            if (value == 2) return Tile2Warm;
            return Tile1Hot;
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color Rgb(int r, int g, int b, int a = 255)
        {
            return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
        }
    }

    /// <summary>Runtime visual options (toggled from Settings and persisted as reduced-effects / LITE mode).</summary>
    public static class BoomSettings
    {
        /// <summary>LITE mode: fewer stars, calmer glows, no screen shake or mega-chain rings, static menus.</summary>
        public static bool ReduceEffects;
    }

    /// <summary>Tiny helper layer over uGUI: build nodes in code, plus a coroutine tween.</summary>
    public static class UiKit
    {
        private static Font _mainFont;

        public static Font MainFont
        {
            get
            {
                if (_mainFont == null)
                {
                    // Prefer a clean modern system face (Segoe UI on Windows/desktop, Roboto on
                    // Android); the built-in LegacyRuntime font stays as the fallback.
                    try { _mainFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Roboto", "Helvetica Neue", "Noto Sans", "Arial" }, 32); }
                    catch { _mainFont = null; }
                    if (_mainFont == null)
                    {
                        try { _mainFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                        catch { _mainFont = null; }
                    }
                    if (_mainFont == null)
                    {
                        _mainFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 32);
                    }
                }
                return _mainFont;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        public static RectTransform AnchorStretch(this RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Anchor at a single point (anchor == pivot) with an offset and a fixed size.</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Centre inside the parent at a local offset, with a fixed size.</summary>
        public static RectTransform PlaceInCenter(this RectTransform rt, Vector2 localPosition, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = localPosition;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image NewImage(Transform parent, string name, Sprite sprite, Color color, bool sliced = false)
        {
            RectTransform rt = Rect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.preserveAspect = false;
            return img;
        }

        public static Text NewText(Transform parent, string name, string text, int fontSize, Color color,
            TextAnchor alignment, FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = Rect(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = MainFont;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = alignment;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        // ------------------------------------------------------------------ tweening

        /// <summary>Runs on unscaled time so animations never freeze if Time.timeScale is changed.</summary>
        public static IEnumerator Tween(float duration, Action<float> onUpdate, Func<float, float> ease = null, Action onComplete = null)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
                onUpdate(ease != null ? ease(k) : k);
                yield return null;
            }
            onUpdate(1f);
            if (onComplete != null) onComplete();
        }

        public static IEnumerator WaitSeconds(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        public static float Linear(float t) { return t; }

        public static float EaseOutCubic(float t)
        {
            float u = 1f - t;
            return 1f - u * u * u;
        }

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
