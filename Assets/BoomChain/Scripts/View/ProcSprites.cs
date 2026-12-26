using System.Collections.Generic;
using UnityEngine;

namespace BoomChain.View
{
    /// <summary>
    /// Every visual is generated at runtime: no textures or sprites are shipped. Shapes are
    /// rasterised as white alpha masks (tinted by the Image colour); the background gradient
    /// bakes its colours directly. Sprites are cached for the whole session.
    /// </summary>
    public static class ProcSprites
    {
        private static Sprite _disc, _glow, _hex, _hexOutline, _ringOutline, _ringGlow, _star, _roundedRect, _roundedRectGradient, _roundedRectOutline,
            _shadow, _sparkle, _vignette, _fadeDown, _fadeUp, _background, _triangle;

        public static Sprite Disc
        {
            get { if (_disc == null) _disc = MakeDisc(128); return _disc; }
        }

        public static Sprite Glow
        {
            get { if (_glow == null) _glow = MakeGlow(128); return _glow; }
        }

        /// <summary>
        /// Pointy-top hexagon gem, white with a baked vertical light gradient (brighter top), a
        /// soft top-left sheen and a subtle bevel (light top rim, shaded bottom rim). Tinted by the
        /// Image colour, so every gem colour gets the same polished look. Frame is 2x inner radius.
        /// </summary>
        public static Sprite Hex
        {
            get { if (_hex == null) _hex = MakeHex(256); return _hex; }
        }

        /// <summary>Hollow pointy-top hexagon frame (gold rim of bomb gems). Same box as Hex.</summary>
        public static Sprite HexOutline
        {
            get { if (_hexOutline == null) _hexOutline = MakeHexOutline(256); return _hexOutline; }
        }

        /// <summary>Thin circle outline (hint ring, crisp part of shockwaves).</summary>
        public static Sprite RingOutline
        {
            get { if (_ringOutline == null) _ringOutline = MakeRingOutline(256); return _ringOutline; }
        }

        /// <summary>Soft glowing neon ring (shockwaves, hint halo) with a feathered inner/outer falloff.</summary>
        public static Sprite RingGlow
        {
            get { if (_ringGlow == null) _ringGlow = MakeRingGlow(256); return _ringGlow; }
        }

        // Full-colour baked crystal sprites (one per gem colour + one asteroid rock).
        private static readonly Dictionary<int, Sprite> _gemCache = new Dictionary<int, Sprite>();
        private static Sprite _rock;

        /// <summary>
        /// Polished neon-crystal gem: faceted outer crown, bright inner table, rim light, deep cool
        /// shadow and baked specular highlights. Full-colour sprite — display it with Image.color = white.
        /// </summary>
        public static Sprite Gem(Color baseColor)
        {
            Color32 c = baseColor;
            int key = (c.r << 16) | (c.g << 8) | c.b;
            Sprite s;
            if (_gemCache.TryGetValue(key, out s) && s != null) return s;
            s = MakeGem(new Color(c.r / 255f, c.g / 255f, c.b / 255f, 1f), 256);
            _gemCache[key] = s;
            return s;
        }

        /// <summary>Dark asteroid rock tile (blocked stone cell), full-colour sprite.</summary>
        public static Sprite Rock
        {
            get { if (_rock == null) _rock = MakeRock(256); return _rock; }
        }

        public static Sprite Star
        {
            get
            {
                if (_star == null)
                {
                    Vector2[] verts = new Vector2[10];
                    for (int k = 0; k < 10; k++)
                    {
                        float angle = (90f + k * 36f) * Mathf.Deg2Rad;
                        float r = (k % 2 == 0) ? 60f : 26f;
                        verts[k] = new Vector2(64f + Mathf.Cos(angle) * r, 64f + Mathf.Sin(angle) * r);
                    }
                    _star = MakePolygon(128, verts);
                }
                return _star;
            }
        }

        /// <summary>64x64 rounded square, 9-sliced with 24px borders (corner radius 21).</summary>
        public static Sprite RoundedRect
        {
            get { if (_roundedRect == null) _roundedRect = MakeRoundedRect(64, 21f); return _roundedRect; }
        }

        /// <summary>Same rounded square with a baked top-to-bottom sheen (white top -> ~0.82 grey bottom) for buttons, cards and chips.</summary>
        public static Sprite RoundedRectGradient
        {
            get { if (_roundedRectGradient == null) _roundedRectGradient = MakeRoundedRectShaded(64, 21f); return _roundedRectGradient; }
        }

        /// <summary>Hollow rounded rectangle stroke (2.2 px at 64px) for glass rims; same 9-slice borders as RoundedRect.</summary>
        public static Sprite RoundedRectOutline
        {
            get { if (_roundedRectOutline == null) _roundedRectOutline = MakeRoundedRectOutline(64, 21f, 2.2f); return _roundedRectOutline; }
        }

        /// <summary>Soft blurred drop shadow (96x96, 9-sliced with 36px borders). Tint dark and stretch behind cards/buttons.</summary>
        public static Sprite Shadow
        {
            get { if (_shadow == null) _shadow = MakeShadow(96); return _shadow; }
        }

        /// <summary>Four-point sparkle star for ornaments and small icons.</summary>
        public static Sprite Sparkle
        {
            get { if (_sparkle == null) _sparkle = MakeSparkle(128); return _sparkle; }
        }

        /// <summary>Radial edge-darkening vignette (alpha rises towards the corners); stretch over the screen and tint dark.</summary>
        public static Sprite Vignette
        {
            get { if (_vignette == null) _vignette = MakeVignette(96); return _vignette; }
        }

        /// <summary>Right-pointing play triangle (filled, soft edges).</summary>
        public static Sprite Triangle
        {
            get
            {
                if (_triangle == null)
                {
                    Vector2[] verts =
                    {
                        new Vector2(26f, 16f),
                        new Vector2(26f, 112f),
                        new Vector2(110f, 64f)
                    };
                    _triangle = MakePolygon(128, verts);
                }
                return _triangle;
            }
        }

        /// <summary>Vertical fade, opaque at the top and transparent at the bottom (HUD top scrims).</summary>
        public static Sprite FadeDown
        {
            get { if (_fadeDown == null) _fadeDown = MakeFade(8, 64, true); return _fadeDown; }
        }

        /// <summary>Vertical fade, transparent at the top and opaque at the bottom (HUD bottom scrims).</summary>
        public static Sprite FadeUp
        {
            get { if (_fadeUp == null) _fadeUp = MakeFade(8, 64, false); return _fadeUp; }
        }

        public static Sprite Background
        {
            get { if (_background == null) _background = MakeBackground(64, 256); return _background; }
        }

        // ------------------------------------------------------------------ generators

        private static Texture2D NewTexture(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.hideFlags = HideFlags.HideAndDontSave;
            return t;
        }

        private static Sprite ToSprite(Texture2D tex, Vector4 border)
        {
            Sprite s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        private static Color32 White(float alpha)
        {
            byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
            return new Color32(255, 255, 255, a);
        }

        private static Sprite MakeDisc(int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float c = n * 0.5f;
            float r = n * 0.5f - 1.5f;
            for (int y = 0; y < n; y++)
            {
                float dy = y + 0.5f - c;
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - c;
                    float sd = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    px[y * n + x] = White(Mathf.Clamp01(0.5f - sd));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        private static Sprite MakeGlow(int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float c = n * 0.5f;
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
            {
                float dy = y + 0.5f - c;
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - c;
                    float t = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / r);
                    px[y * n + x] = White(Mathf.Pow(t, 2.2f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        private static Color32 Shade(float lum, float alpha)
        {
            byte l = (byte)Mathf.RoundToInt(Mathf.Clamp01(lum) * 255f);
            byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
            return new Color32(l, l, l, a);
        }

        private static Sprite MakeHex(int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float c = n * 0.5f;
            float r = n * 0.5f - 6f;            // circumradius of the pointy-top hexagon in pixels
            float halfWidth = 0.8660254f * r;   // distance between the two vertical sides / 2
            float slant = 1.7320508f * r;       // sqrt(3) * r

            for (int y = 0; y < n; y++)
            {
                float fy = y + 0.5f - c;
                float py = Mathf.Abs(fy);
                float v = (float)y / (n - 1);
                for (int x = 0; x < n; x++)
                {
                    float fx = x + 0.5f - c;
                    float pxAbs = Mathf.Abs(fx);
                    float sdVertical = pxAbs - halfWidth;
                    float sdSlant = (pxAbs + 1.7320508f * py - slant) * 0.5f;
                    float sd = Mathf.Max(sdVertical, sdSlant);
                    float alpha = Mathf.Clamp01(0.5f - sd);

                    // Baked neon-crystal shading: bright top, deeper bottom, soft top-left sheen,
                    // a subtle top facet and a glowing bevelled rim (tinted by the gem colour).
                    float lum = Mathf.Lerp(0.52f, 1.00f, Mathf.SmoothStep(0f, 1f, v));
                    float nx = fx / halfWidth, ny = fy / r;
                    float sheen = Mathf.Clamp01(1f - Mathf.Sqrt((nx + 0.28f) * (nx + 0.28f) * 0.9f + (ny - 0.34f) * (ny - 0.34f) * 1.25f) / 0.62f);
                    lum += 0.20f * sheen * sheen;
                    float facet = Mathf.Clamp01(1f - Mathf.Abs(ny - 0.42f) * 2.2f) * Mathf.Clamp01(1f - Mathf.Abs(nx + 0.02f) * 1.6f);
                    lum += 0.07f * facet;
                    lum *= 1f - 0.12f * Mathf.Clamp01((Mathf.Abs(nx) - 0.55f) / 0.45f);
                    float inside = Mathf.Max(0f, -sd);
                    float rim = Mathf.Clamp01(1f - inside / 10f);
                    lum += (fy > 0f ? 0.13f : -0.20f) * rim;
                    float innerEdge = Mathf.Clamp01(1f - Mathf.Abs(inside - 16f) / 9f);
                    lum += 0.07f * innerEdge * (fy > -0.2f ? 1f : 0.35f);
                    px[y * n + x] = Shade(lum, alpha);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        private static Sprite MakeRoundedRectShaded(int n, float radius)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float half = n * 0.5f;
            float inner = half - radius;
            for (int y = 0; y < n; y++)
            {
                float v = (float)y / (n - 1);
                float lum = Mathf.Lerp(0.80f, 1f, Mathf.SmoothStep(0f, 1f, v));
                for (int x = 0; x < n; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - inner;
                    float qy = Mathf.Abs(y + 0.5f - half) - inner;
                    float outsideX = Mathf.Max(qx, 0f);
                    float outsideY = Mathf.Max(qy, 0f);
                    float sd = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    px[y * n + x] = Shade(lum, Mathf.Clamp01(0.5f - sd));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(24f, 24f, 24f, 24f));
        }

        private static Sprite MakeRoundedRectOutline(int n, float radius, float thickness)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float half = n * 0.5f;
            float inner = half - radius;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - inner;
                    float qy = Mathf.Abs(y + 0.5f - half) - inner;
                    float outsideX = Mathf.Max(qx, 0f);
                    float outsideY = Mathf.Max(qy, 0f);
                    float sd = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float band = Mathf.Max(sd, -(sd + thickness)); // inside the stroke band [-(t), 0]
                    px[y * n + x] = White(Mathf.Clamp01(0.5f - band));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(24f, 24f, 24f, 24f));
        }

        private static Sprite MakeShadow(int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float half = n * 0.5f;
            float inset = 22f;
            float radius = 16f;
            float inner = half - inset - radius;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - inner;
                    float qy = Mathf.Abs(y + 0.5f - half) - inner;
                    float outsideX = Mathf.Max(qx, 0f);
                    float outsideY = Mathf.Max(qy, 0f);
                    float sd = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float a = Mathf.Clamp01((2f - sd) / 20f);
                    a = a * a * (3f - 2f * a);
                    px[y * n + x] = White(a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(36f, 36f, 36f, 36f));
        }

        private static Sprite MakeSparkle(int n)
        {
            Vector2[] verts = new Vector2[8];
            float c = n * 0.5f;
            float longR = n * 0.5f - 5f, shortR = n * 0.085f;
            for (int k = 0; k < 8; k++)
            {
                float angle = k * 45f * Mathf.Deg2Rad;
                float rr = (k % 2 == 0) ? longR : shortR;
                verts[k] = new Vector2(c + Mathf.Cos(angle) * rr, c + Mathf.Sin(angle) * rr);
            }
            return MakePolygon(n, verts);
        }

        private static Sprite MakeVignette(int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                float ny = (y + 0.5f) / n * 2f - 1f;
                for (int x = 0; x < n; x++)
                {
                    float nx = (x + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx * 0.9f + ny * ny * 0.9f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 0.50f) / 0.78f));
                    px[y * n + x] = White(a * 0.92f);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        private static Sprite MakeHexOutline(int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float c = n * 0.5f;
            float r = n * 0.5f - 10f;           // outer circumradius of the frame
            float thickness = 11f;              // frame thickness in pixels
            float halfWidth = 0.8660254f * r;
            float slant = 1.7320508f * r;

            for (int y = 0; y < n; y++)
            {
                float py = Mathf.Abs(y + 0.5f - c);
                for (int x = 0; x < n; x++)
                {
                    float pxAbs = Mathf.Abs(x + 0.5f - c);
                    float sdVertical = pxAbs - halfWidth;
                    float sdSlant = (pxAbs + 1.7320508f * py - slant) * 0.5f;
                    float d = Mathf.Max(sdVertical, sdSlant);      // 0 on the outer hexagon, negative inside
                    float sd = Mathf.Max(d, -(d + thickness));     // band between d = 0 and d = -thickness
                    px[y * n + x] = White(Mathf.Clamp01(0.5f - sd));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        private static Sprite MakeRingOutline(int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float c = n * 0.5f;
            float mid = 110f;
            float half = 9f;
            for (int y = 0; y < n; y++)
            {
                float dy = y + 0.5f - c;
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float sd = Mathf.Abs(d - mid) - half;
                    px[y * n + x] = White(Mathf.Clamp01(0.5f - sd));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        private static Sprite MakeRingGlow(int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float c = n * 0.5f;
            const float radius = 102f;
            const float halfWidth = 22f;
            for (int y = 0; y < n; y++)
            {
                float dy = y + 0.5f - c;
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - c;
                    float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - radius);
                    float t = Mathf.Clamp01(1f - d / halfWidth);
                    px[y * n + x] = White(t * t * (3f - 2f * t));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        private static float HexSd(float fx, float fy, float radius)
        {
            float px = Mathf.Abs(fx), py = Mathf.Abs(fy);
            float sdVertical = px - 0.8660254f * radius;
            float sdSlant = (px + 1.7320508f * py - 1.7320508f * radius) * 0.5f;
            return Mathf.Max(sdVertical, sdSlant);
        }

        private static Color GemTone(Color baseColor, float lum, bool rock)
        {
            Color shadow = rock ? new Color(0.045f, 0.040f, 0.110f, 1f) : new Color(0.070f, 0.045f, 0.190f, 1f);
            Color dark = Color.Lerp(baseColor, shadow, rock ? 0.62f : 0.46f);
            Color light = Color.Lerp(baseColor, Color.white, rock ? 0.34f : 0.72f);
            Color o;
            if (lum <= 1f) o = Color.Lerp(dark, baseColor, Mathf.Clamp01((lum - (rock ? 0.35f : 0.52f)) / (1f - (rock ? 0.35f : 0.52f))));
            else o = Color.Lerp(baseColor, light, Mathf.Clamp01((lum - 1f) / 0.22f));
            o.a = 1f;
            return o;
        }

        /// <summary>
        /// Procedural jewel tile: 6 faceted crown panels around a bright inner table, bevels,
        /// top-left rim light, deep indigo bottom shading and crisp specular highlights.
        /// </summary>
        private static Sprite MakeGem(Color baseColor, int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float c = n * 0.5f;
            const float outerR = 118f;
            const float innerR = 68f;
            float[] facetTone = { 1.10f, 1.18f, 0.98f, 0.79f, 0.69f, 1.03f }; // top-right, top-left, left, bottom-left, bottom-right, right
            for (int y = 0; y < n; y++)
            {
                float fy = y + 0.5f - c;
                for (int x = 0; x < n; x++)
                {
                    float fx = x + 0.5f - c;
                    float sdOut = HexSd(fx, fy, outerR);
                    float cov = Mathf.Clamp01(0.5f - sdOut);
                    if (cov <= 0.002f) { px[y * n + x] = new Color32(0, 0, 0, 0); continue; }

                    float nx = fx / outerR, ny = fy / outerR;
                    float sdIn = HexSd(fx, fy, innerR);
                    float lum;
                    if (sdIn < 0f)
                    {
                        // Inner table: bright polished face, soft top-to-bottom gradient, rim bevel and inner glow.
                        float v = Mathf.Clamp01((ny + 1f) * 0.5f);
                        lum = Mathf.Lerp(0.74f, 1.10f, Mathf.SmoothStep(0f, 1f, v));
                        lum += 0.055f * (-nx);
                        float radial = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny) / 0.60f);
                        lum += 0.09f * radial * radial;
                        float inside = -sdIn;
                        float edge = Mathf.Clamp01(1f - inside / 8f);
                        lum += (ny > 0f ? 0.15f : -0.17f) * edge;
                        float seam = Mathf.Clamp01(1f - Mathf.Abs(inside - 3.2f) / 2.2f);
                        lum += (ny > -0.25f || nx < -0.2f ? 0.12f : -0.10f) * seam * Mathf.Clamp01(0.5f + 0.8f * ny);
                    }
                    else
                    {
                        // Crown: six distinct crystal facets catching light from the upper-left.
                        float theta = Mathf.Atan2(fy, fx);
                        float a = Mathf.Repeat(theta - Mathf.PI / 6f, Mathf.PI * 2f);
                        int idx = Mathf.Min(5, (int)(a / (Mathf.PI / 3f)));
                        lum = facetTone[idx];
                        float radialT = Mathf.Clamp01(sdIn / (outerR - innerR));
                        lum += 0.055f * (1f - radialT) * (ny > -0.2f ? 1f : 0.4f);
                        float rim = Mathf.Clamp01(1f - (-sdOut) / 8f);
                        lum += (ny > 0.05f ? 0.22f : -0.28f) * rim;
                        float seam = Mathf.Clamp01(1f - sdIn / 5f);
                        lum += (ny > 0f ? 0.07f : -0.09f) * seam;
                    }

                    Color col = GemTone(baseColor, lum, false);
                    // Dark glass edge just inside the outline.
                    float stroke = Mathf.Clamp01(1f - (-sdOut) / 3.2f);
                    Color edgeCol = Color.Lerp(baseColor, new Color(0.035f, 0.025f, 0.12f, 1f), 0.78f);
                    col = Color.Lerp(col, edgeCol, stroke * 0.50f);

                    // Baked specular highlights: a soft sheen blob (top-left) and a tiny glint (top-right).
                    float hdx = nx + 0.24f, hdy = ny - 0.31f;
                    float ca = 0.9004f, sa = -0.4350f; // cos/sin(-25 deg)
                    float hx = hdx * ca - hdy * sa, hy = hdx * sa + hdy * ca;
                    float hd = Mathf.Sqrt((hx / 0.31f) * (hx / 0.31f) + (hy / 0.115f) * (hy / 0.115f));
                    float sheen = Mathf.Clamp01(1f - hd);
                    sheen = sheen * sheen * (3f - 2f * sheen);
                    col = Color.Lerp(col, new Color(1f, 1f, 1f, 1f), sheen * 0.62f);
                    float gdx = nx - 0.25f, gdy = ny - 0.18f;
                    float glint = Mathf.Clamp01(1f - Mathf.Sqrt(gdx * gdx + gdy * gdy) / 0.065f);
                    col = Color.Lerp(col, Color.white, glint * glint * 0.52f);
                    col.a = cov;
                    px[y * n + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        /// <summary>Dark faceted asteroid with craters and a cool violet rim light (stone cells).</summary>
        private static Sprite MakeRock(int n)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float c = n * 0.5f;
            const float outerR = 118f;
            Color baseCol = new Color(0.43f, 0.41f, 0.62f, 1f);
            Color rimLight = new Color(0.72f, 0.64f, 1.00f, 1f);
            float[] facetTone = { 0.86f, 0.92f, 0.78f, 0.56f, 0.50f, 0.80f };
            for (int y = 0; y < n; y++)
            {
                float fy = y + 0.5f - c;
                for (int x = 0; x < n; x++)
                {
                    float fx = x + 0.5f - c;
                    float sdOut = HexSd(fx, fy, outerR);
                    float cov = Mathf.Clamp01(0.5f - sdOut);
                    if (cov <= 0.002f) { px[y * n + x] = new Color32(0, 0, 0, 0); continue; }
                    float nx = fx / outerR, ny = fy / outerR;
                    float theta = Mathf.Atan2(fy, fx);
                    float a = Mathf.Repeat(theta - Mathf.PI / 6f, Mathf.PI * 2f);
                    int idx = Mathf.Min(5, (int)(a / (Mathf.PI / 3f)));
                    float lum = facetTone[idx] + 0.05f * (-nx) + 0.04f * ny;
                    // Subtle inner facet ridge.
                    float sdIn = HexSd(fx, fy, 54f);
                    lum += (sdIn < 0f ? 0.05f : -0.02f);

                    // Craters (ellipses with a dark bowl and a lit lower-right rim).
                    lum = RockCrater(lum, nx, ny, -0.28f, 0.24f, 0.19f, 0.15f);
                    lum = RockCrater(lum, nx, ny, 0.24f, -0.16f, 0.16f, 0.12f);
                    lum = RockCrater(lum, nx, ny, 0.02f, 0.34f, 0.085f, 0.065f);

                    float rim = Mathf.Clamp01(1f - (-sdOut) / 9f);
                    lum += (ny > 0f ? 0.16f : -0.20f) * rim;
                    Color col = GemTone(baseCol, lum * 0.94f, true);
                    if (ny > 0.1f && rim > 0.02f) col = Color.Lerp(col, rimLight, rim * Mathf.Clamp01(ny) * 0.36f);
                    float stroke = Mathf.Clamp01(1f - (-sdOut) / 3.2f);
                    col = Color.Lerp(col, new Color(0.025f, 0.020f, 0.085f, 1f), stroke * 0.65f);
                    col.a = cov;
                    px[y * n + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        private static float RockCrater(float lum, float nx, float ny, float cx, float cy, float rx, float ry)
        {
            float dx = (nx - cx) / rx, dy = (ny - cy) / ry;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d < 1.35f)
            {
                // Dark bowl.
                if (d < 1f)
                {
                    float bowl = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - d));
                    lum -= 0.24f * bowl;
                    // inner shadow on the upper-left wall, faint highlight on the lower-right wall
                    lum += (dx * 0.6f + dy * 0.6f) * 0.065f * bowl;
                }
                // Bright lower-right rim crescent.
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 1.06f) / 0.22f);
                float facing = Mathf.Clamp01(dx * 0.55f + dy * 0.55f + 0.35f);
                lum += 0.16f * ring * facing;
            }
            return lum;
        }

        private static Sprite MakePolygon(int n, Vector2[] verts)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float minDist = float.MaxValue;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        float d = DistanceToSegment(p, verts[i], verts[(i + 1) % verts.Length]);
                        if (d < minDist) minDist = d;
                    }
                    bool inside = PointInPolygon(p, verts);
                    float sd = inside ? -minDist : minDist;
                    px[y * n + x] = White(Mathf.Clamp01(0.5f - sd));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        private static Sprite MakeRoundedRect(int n, float radius)
        {
            Texture2D tex = NewTexture(n, n);
            Color32[] px = new Color32[n * n];
            float half = n * 0.5f;
            float inner = half - radius;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - inner;
                    float qy = Mathf.Abs(y + 0.5f - half) - inner;
                    float outsideX = Mathf.Max(qx, 0f);
                    float outsideY = Mathf.Max(qy, 0f);
                    float sd = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    px[y * n + x] = White(Mathf.Clamp01(0.5f - sd));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(24f, 24f, 24f, 24f));
        }

        private static Sprite MakeBackground(int w, int h)
        {
            Texture2D tex = NewTexture(w, h);
            Color32[] px = new Color32[w * h];
            Color bottom = BoomPalette.BgBottom;
            Color top = BoomPalette.BgTop;
            bottom.a = 1f;
            top.a = 1f;
            // Layered galactic backdrop: deep indigo gradient + a soft diagonal Milky Way band
            // + overlapping magenta, cyan and violet nebula blooms (all theme-tinted).
            Color nebPink = Color.Lerp(BoomPalette.Tile1Hot, Color.white, 0.10f);
            Color nebViolet = BoomPalette.Tile3Cool;
            Color nebCyan = BoomPalette.Tile4Cool;
            Color milky = Color.Lerp(Color.white, BoomPalette.Tile3Cool, 0.32f);
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / (h - 1);
                Color baseCol = Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, t));
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    Color c = baseCol;

                    float bandCenter = 0.46f + nx * 0.26f;
                    float band = Mathf.Exp(-((t - bandCenter) * (t - bandCenter)) / (2f * 0.085f * 0.085f));
                    c = Color.Lerp(c, milky, band * 0.16f);

                    float dx1 = (nx - 0.36f) / 0.95f, dy1 = (t - 0.74f) / 0.36f;
                    float a1 = Mathf.Clamp01(1f - Mathf.Sqrt(dx1 * dx1 + dy1 * dy1));
                    c = Color.Lerp(c, nebPink, a1 * a1 * 0.50f);

                    float dx2 = (nx + 0.58f) / 0.80f, dy2 = (t - 0.42f) / 0.30f;
                    float a2 = Mathf.Clamp01(1f - Mathf.Sqrt(dx2 * dx2 + dy2 * dy2));
                    c = Color.Lerp(c, Color.Lerp(nebCyan, nebViolet, 0.30f), a2 * a2 * 0.30f);

                    float dx3 = (nx - 0.18f) / 0.95f, dy3 = (t - 0.05f) / 0.28f;
                    float a3 = Mathf.Clamp01(1f - Mathf.Sqrt(dx3 * dx3 + dy3 * dy3));
                    c = Color.Lerp(c, nebViolet, a3 * a3 * 0.30f);

                    float dx4 = nx / 0.95f, dy4 = (t - 0.97f) / 0.22f;
                    float a4 = Mathf.Clamp01(1f - Mathf.Sqrt(dx4 * dx4 + dy4 * dy4));
                    c = Color.Lerp(c, Color.Lerp(top, nebCyan, 0.35f), a4 * a4 * 0.36f);

                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        /// <summary>Drops the cached gradient so the next access rebuilds it from the current theme colours.</summary>
        public static void InvalidateBackground()
        {
            _background = null;
        }

        private static Sprite MakeFade(int w, int h, bool topOpaque)
        {
            Texture2D tex = NewTexture(w, h);
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / (h - 1);           // y = 0 is the bottom of the texture
                float k = topOpaque ? t : 1f - t;
                float a = Mathf.Pow(Mathf.Clamp01(k), 1.35f);
                Color32 c = White(a);
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return ToSprite(tex, new Vector4(0f, 0f, 0f, 0f));
        }

        // ------------------------------------------------------------------ helpers

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = Vector2.Dot(ab, ab);
            float t = len2 <= 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return (p - (a + ab * t)).magnitude;
        }

        private static bool PointInPolygon(Vector2 p, Vector2[] verts)
        {
            bool inside = false;
            int n = verts.Length;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = verts[i];
                Vector2 b = verts[j];
                if (((a.y > p.y) != (b.y > p.y)) &&
                    (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }
    }
}
