using System.Collections;
using BoomChain.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomChain.View
{
    /// <summary>
    /// Visual mirror of one board: hexagonal cells (gems, bombs or stones) laid out on the
    /// HexShape of the level (any silhouette), shockwaves, sparks, falling shards when the last
    /// hexagons crumble, hit flashes, chain banner, clear banner, score popups, hint ring,
    /// tutorial marker (pulsing ring + bouncing arrow) and drop-in / punch / shake.
    /// It never decides rules; the app feeds it the TapOutcome returned by BoomSession.Tap.
    ///
    /// Layout space: tile geometry lives inside a "Content" layer in base units (grid spacing 100,
    /// tile sprite 192, ...). At build time the shape's bounding box is measured: the content is
    /// centred on it and uniformly scaled by K so every silhouette fits the 980 x 1040 play area
    /// (19 cells stay at full size, bigger shapes shrink smoothly but never below K ~ 0.6).
    /// Effects live in an unscaled "Fx" layer and use board-local coordinates = base * K.
    /// </summary>
    public sealed class BoomBoardView : MonoBehaviour
    {
        public const float BaseSpacing = 100f;
        public const float BaseTileRadius = 96f; // half of the square sprite box; hex circumradius ~88
        public const float BaseHitRadius = 104f;
        public const float FitWidth = 980f;
        public const float FitHeight = 1040f;

        private sealed class Tile
        {
            public int Cell;
            public RectTransform Root;
            public Image Glow;
            public Image Shadow;
            public Image BaseHex;
            public Image Rim;
            public Image Gloss;
            public Image Spark;
            public Image Flash;
            public Text Number;
            public Image HintRing;
            public int Value;
            public bool IsBomb;
            public bool IsStone;
            public Coroutine FlashCo;
            public Coroutine PunchCo;
        }

        private BoomLevel _level;
        private float _k = 1f; // content scale (fits the silhouette into FitWidth x FitHeight)

        private RectTransform _root;
        private RectTransform _content;
        private RectTransform _fx;
        private Tile[] _tiles;
        private Vector2[] _baseCenters; // in content (base) units, centred on the shape's bounding box
        private Coroutine _hintCo;
        private int _hintCell = -1;
        private Coroutine _punchCo;
        private Coroutine _shakeCo;
        private Coroutine _dropCo;

        // tutorial marker (ring + bouncing arrow above the gem the player should tap)
        private RectTransform _tutMarker;
        private RectTransform _tutInner;
        private Image _tutRing;
        private Image _tutArrow;
        private Coroutine _tutCo;
        private float _tutNudgeT = -1f;
        private int _tutCell = -1;

        // ------------------------------------------------------------------ scale helpers

        /// <summary>Scale factor for visual effects so they look right on every board size.</summary>
        private float Fx { get { return Mathf.Max(_k, 0.62f); } }

        /// <summary>Scale factor for floating texts (compromise between tile size and readability).</summary>
        private float EffScale { get { return Mathf.Clamp(Mathf.Sqrt(_k), 0.72f, 1f); } }

        private Vector2 FxPos(int cell) { return _baseCenters[cell] * _k; }

        // ------------------------------------------------------------------ construction

        public void Build(BoomLevel level)
        {
            _level = level;
            _tutMarker = null;
            _tutInner = null;
            _tutRing = null;
            _tutArrow = null;
            _tutCo = null;
            _tutCell = -1;
            _tutNudgeT = -1f;

            _root = (RectTransform)transform;
            _root.PlaceInCenter(Vector2.zero, new Vector2(1000f, 1000f));

            Image backdrop = UiKit.NewImage(_root, "BoardGlow", ProcSprites.Glow,
                BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile3Cool, BoomPalette.Tile1Hot, 0.30f), 0.16f));
            backdrop.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(1320f, 1320f));

            HexShape shape = level.Shape;
            int n = level.CellCount;
            _tiles = new Tile[n];
            _baseCenters = new Vector2[n];

            // Base-unit centres from axial coordinates, then fit the whole silhouette into the play area.
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                float q = shape.Q(i);
                float r = shape.R(i);
                Vector2 center = new Vector2(1.7320508f * BaseSpacing * (q + r * 0.5f), 1.5f * BaseSpacing * r);
                _baseCenters[i] = center;
                if (center.x < minX) minX = center.x;
                if (center.x > maxX) maxX = center.x;
                if (center.y < minY) minY = center.y;
                if (center.y > maxY) maxY = center.y;
            }
            Vector2 origin = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            float width = (maxX - minX) + 2f * BaseTileRadius + 28f;   // tiles + shadow + margin
            float height = (maxY - minY) + 2f * BaseTileRadius + 24f;
            _k = Mathf.Clamp(Mathf.Min(1f, Mathf.Min(FitWidth / width, FitHeight / height)), 0.5f, 1f);

            _content = UiKit.Rect("Content", _root).AnchorStretch();
            _content.localScale = new Vector3(_k, _k, 1f);

            for (int i = 0; i < n; i++)
            {
                _baseCenters[i] -= origin;
                Vector2 center = _baseCenters[i];

                bool stone = level.Thresholds[i] <= 0;
                bool bomb = !stone && level.Power[i] >= 2;

                RectTransform root = UiKit.Rect("Tile" + i, _content);
                root.PlaceInCenter(center, new Vector2(1f, 1f));

                Tile tile = new Tile { Cell = i, Root = root, IsBomb = bomb, IsStone = stone };
                BuildTileVisuals(tile, stone, bomb, level.Thresholds[i]);
                _tiles[i] = tile;
            }

            _fx = UiKit.Rect("Fx", _root).AnchorStretch();

            // Drop the board in from above, while the cells pop in from the centre outwards.
            if (_dropCo != null) StopCoroutine(_dropCo);
            _dropCo = StartCoroutine(DropInCo());
            for (int i = 0; i < n; i++)
            {
                if (_tiles[i] != null && _tiles[i].Root != null) StartCoroutine(TileIntro(_tiles[i], _baseCenters[i].magnitude));
            }
        }

        private void BuildTileVisuals(Tile tile, bool stone, bool bomb, int threshold)
        {
            RectTransform root = tile.Root;
            float tr = BaseTileRadius;

            tile.Glow = UiKit.NewImage(root, "Glow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Tile3Cool, 0.24f));
            tile.Glow.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(tr * 3.05f, tr * 3.05f));

            // Soft ambient shadow under the gem (blurred, 9-sliced) plus the hexagon body with its
            // baked neon-crystal gradient/sheen (ProcSprites.Hex) for a weighty polished look.
            tile.Shadow = UiKit.NewImage(root, "Shadow", ProcSprites.Shadow, new Color(0.006f, 0.008f, 0.040f, 0.42f), true);
            tile.Shadow.rectTransform.PlaceInCenter(new Vector2(0f, -8f), new Vector2(tr * 2f + 46f, tr * 2f + 46f));

            if (stone)
            {
                // A blocked cell: dark asteroid hex with a sunken crate core, no number, never pulses.
                tile.BaseHex = UiKit.NewImage(root, "StoneHex", ProcSprites.Hex, BoomPalette.StoneFill);
                tile.BaseHex.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(tr * 2f, tr * 2f));

                tile.Gloss = UiKit.NewImage(root, "StoneGloss", ProcSprites.Glow, new Color(1f, 1f, 1f, 0.08f));
                tile.Gloss.rectTransform.PlaceInCenter(new Vector2(-tr * 0.30f, tr * 0.36f), new Vector2(tr * 0.90f, tr * 0.90f));

                Image inset = UiKit.NewImage(root, "StoneHole", ProcSprites.Hex, BoomPalette.StoneInset);
                inset.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(tr * 1.02f, tr * 1.02f));
                Image stoneRim = UiKit.NewImage(root, "StoneRim", ProcSprites.HexOutline, BoomPalette.WithAlpha(BoomPalette.Tile3Cool, 0.24f));
                stoneRim.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(tr * 2f - 10f, tr * 2f - 10f));
                Image craterA = UiKit.NewImage(root, "StoneCraterA", ProcSprites.Disc, BoomPalette.WithAlpha(BoomPalette.StoneInset, 0.55f));
                craterA.rectTransform.PlaceInCenter(new Vector2(-tr * 0.34f, tr * 0.28f), new Vector2(tr * 0.16f, tr * 0.16f));
                Image craterB = UiKit.NewImage(root, "StoneCraterB", ProcSprites.Disc, BoomPalette.WithAlpha(BoomPalette.StoneInset, 0.45f));
                craterB.rectTransform.PlaceInCenter(new Vector2(tr * 0.32f, -tr * 0.24f), new Vector2(tr * 0.11f, tr * 0.11f));

                tile.Glow.color = BoomPalette.WithAlpha(BoomPalette.StoneFill, 0f);
                tile.Value = 0;
                return;
            }

            tile.BaseHex = UiKit.NewImage(root, "BaseHex", ProcSprites.Hex, BoomPalette.Tile3Cool);
            tile.BaseHex.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(tr * 2f, tr * 2f));
            tile.Rim = UiKit.NewImage(root, "Rim", ProcSprites.HexOutline, BoomPalette.WithAlpha(Color.Lerp(BoomPalette.Tile3Cool, Color.white, 0.78f), 0.55f));
            tile.Rim.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(tr * 2f - 4f, tr * 2f - 4f));

            tile.Gloss = UiKit.NewImage(root, "Gloss", ProcSprites.Glow, new Color(1f, 1f, 1f, 0.34f));
            tile.Gloss.rectTransform.PlaceInCenter(new Vector2(-tr * 0.30f, tr * 0.38f), new Vector2(tr * 0.94f, tr * 0.94f));
            tile.Spark = UiKit.NewImage(root, "Spark", ProcSprites.Sparkle, new Color(1f, 1f, 1f, 0.48f));
            tile.Spark.rectTransform.PlaceInCenter(new Vector2(-tr * 0.32f, tr * 0.36f), new Vector2(tr * 0.20f, tr * 0.20f));
            tile.Spark.rectTransform.localEulerAngles = new Vector3(0f, 0f, 18f);

            tile.Flash = UiKit.NewImage(root, "Flash", ProcSprites.Hex, new Color(1f, 1f, 1f, 0f));
            tile.Flash.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(tr * 2f, tr * 2f));

            if (bomb)
            {
                // Bomb gem: golden rim + a small "x2" badge so double damage is readable at a glance.
                Image rim = UiKit.NewImage(root, "BombRim", ProcSprites.HexOutline, BoomPalette.WithAlpha(BoomPalette.BombGold, 0.96f));
                rim.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(tr * 2f - 8f, tr * 2f - 8f));

                float badgeY = -tr * 0.50f;
                Image badge = UiKit.NewImage(root, "BombBadge", ProcSprites.RoundedRect, BoomPalette.WithAlpha(BoomPalette.BombGold, 0.97f), true);
                badge.rectTransform.PlaceInCenter(new Vector2(0f, badgeY), new Vector2(68f, 38f));
                Text badgeText = UiKit.NewText(root, "BombBadgeText", "×2", 26, BoomPalette.NumberInk, TextAnchor.MiddleCenter, FontStyle.Bold);
                badgeText.rectTransform.PlaceInCenter(new Vector2(0f, badgeY), new Vector2(68f, 38f));
            }

            tile.Number = UiKit.NewText(root, "Number", threshold.ToString(), 98, BoomPalette.NumberInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            tile.Number.rectTransform.PlaceInCenter(new Vector2(0f, bomb ? 14f : 1f), new Vector2(200f, 170f));

            tile.HintRing = UiKit.NewImage(root, "HintRing", ProcSprites.RingGlow, BoomPalette.WithAlpha(BoomPalette.Gold, 0f));
            tile.HintRing.rectTransform.PlaceInCenter(new Vector2(0f, 2f), new Vector2(tr * 2f + 96f, tr * 2f + 96f));

            ApplyValue(tile, threshold);
        }

        // ------------------------------------------------------------------ intro animations

        private IEnumerator DropInCo()
        {
            const float startY = 900f;
            _root.anchoredPosition = new Vector2(0f, startY);
            yield return UiKit.Tween(0.42f, k =>
            {
                if (_root != null) _root.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(startY, 0f, k));
            }, UiKit.EaseOutCubic);
            if (_root == null) yield break;
            _root.anchoredPosition = new Vector2(0f, -12f);
            yield return UiKit.Tween(0.13f, k =>
            {
                if (_root != null) _root.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-12f, 0f, k));
            }, UiKit.EaseOutCubic);
            if (_root != null) _root.anchoredPosition = Vector2.zero;
            _dropCo = null;
        }

        private IEnumerator TileIntro(Tile tile, float distance)
        {
            RectTransform rt = tile.Root;
            rt.localScale = Vector3.zero;
            float delay = 0.08f + 0.22f * Mathf.Clamp01(distance / 900f);
            yield return UiKit.WaitSeconds(delay);
            if (rt == null) yield break;
            yield return UiKit.Tween(0.24f, k =>
            {
                if (rt != null) rt.localScale = Vector3.one * UiKit.EaseOutBack(k);
            }, UiKit.Linear);
            if (rt != null) rt.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ geometry for input

        public int CellCount { get { return _tiles == null ? 0 : _tiles.Length; } }

        /// <summary>Centre of a cell in this board's local coordinates (base centre scaled by K).</summary>
        public Vector2 CellCenter(int cell) { return _baseCenters[cell] * _k; }

        /// <summary>Nearest cell to a point given in this board's local coordinates, or -1.</summary>
        public int CellAtBoardPosition(Vector2 boardLocal)
        {
            if (_baseCenters == null) return -1;
            Vector2 p = boardLocal / _k; // back to base units
            int best = -1;
            float bestDistance = BaseHitRadius * BaseHitRadius;
            for (int i = 0; i < _baseCenters.Length; i++)
            {
                float d = (p - _baseCenters[i]).sqrMagnitude;
                if (d <= bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }

        // ------------------------------------------------------------------ replay helper

        /// <summary>
        /// Makes the board show a state that was reached without animations (used by the best-chain
        /// replay): cells already burst are hidden, standing cells show their remaining hits.
        /// Call right after Build and before the final tap is played through PlayCascade.
        /// </summary>
        public void SyncSilent(BoomSession session)
        {
            if (session == null || _tiles == null) return;
            int n = Mathf.Min(_tiles.Length, session.CellCount);
            for (int i = 0; i < n; i++)
            {
                Tile tile = _tiles[i];
                if (tile == null) continue;
                int rem = session.RemainingAt(i);
                if (rem <= 0)
                {
                    tile.Value = 0;
                    if (tile.Root != null) tile.Root.gameObject.SetActive(false);
                }
                else
                {
                    ApplyValue(tile, rem);
                }
            }
        }

        // ------------------------------------------------------------------ tile state

        private void ApplyValue(Tile tile, int value)
        {
            tile.Value = value;
            Color col = BoomPalette.ForValue(value);
            tile.BaseHex.color = col;
            if (tile.Rim != null)
            {
                tile.Rim.color = tile.IsBomb
                    ? BoomPalette.WithAlpha(Color.Lerp(BoomPalette.BombGold, Color.white, 0.55f), 0.66f)
                    : BoomPalette.WithAlpha(Color.Lerp(col, Color.white, 0.82f), 0.56f);
            }
            if (tile.Number != null)
            {
                tile.Number.text = value.ToString();
                tile.Number.color = BoomPalette.NumberInk;
            }
            tile.Glow.color = BoomPalette.WithAlpha(col, value == 1 ? 0.48f : 0.28f);
        }

        private void Update()
        {
            if (_tiles == null) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _tiles.Length; i++)
            {
                Tile tile = _tiles[i];
                if (tile.Value <= 0) continue;
                float phase = i * 0.7f;
                if (tile.IsBomb)
                {
                    // Bombs shimmer gold instead of showing the heat pulse.
                    tile.Glow.color = BoomPalette.WithAlpha(BoomPalette.BombGold, 0.34f + 0.14f * Mathf.Sin(t * 3.0f + phase));
                    continue;
                }
                Color col = BoomPalette.ForValue(tile.Value);
                float alpha;
                if (tile.Value == 1) alpha = 0.38f + 0.20f * Mathf.Sin(t * 5.2f + phase);
                else if (tile.Value == 2) alpha = 0.28f + 0.09f * Mathf.Sin(t * 2.4f + phase);
                else alpha = 0.22f + 0.06f * Mathf.Sin(t * 2.0f + phase);
                tile.Glow.color = BoomPalette.WithAlpha(col, alpha);
            }
        }

        // ------------------------------------------------------------------ quick hit (no burst)

        /// <summary>Immediate feedback for a tap that lowered the number without bursting the gem.</summary>
        public void PlayQuickHit(int cell, int newValue)
        {
            Tile tile = _tiles[cell];
            ApplyValue(tile, newValue);
            Flash(tile);
            PunchNumber(tile, 1.30f, 0.16f);
            SpawnSparks(FxPos(cell), BoomPalette.WithAlpha(BoomPalette.ForValue(newValue), 0.9f), 2, 46f * Fx);
        }

        private void Flash(Tile tile)
        {
            if (tile.Flash == null) return;
            if (tile.FlashCo != null) StopCoroutine(tile.FlashCo);
            tile.FlashCo = StartCoroutine(FlashAnim(tile));
        }

        private IEnumerator FlashAnim(Tile tile)
        {
            yield return UiKit.Tween(0.20f, k =>
            {
                if (tile.Flash != null) tile.Flash.color = new Color(1f, 1f, 1f, 0.85f * (1f - k));
            }, UiKit.EaseOutCubic);
            if (tile.Flash != null) tile.Flash.color = new Color(1f, 1f, 1f, 0f);
            tile.FlashCo = null;
        }

        private void PunchNumber(Tile tile, float fromScale, float duration)
        {
            if (tile.Number == null) return;
            if (tile.PunchCo != null) StopCoroutine(tile.PunchCo);
            tile.PunchCo = StartCoroutine(PunchNumberAnim(tile, fromScale, duration));
        }

        private IEnumerator PunchNumberAnim(Tile tile, float fromScale, float duration)
        {
            tile.Number.rectTransform.localScale = Vector3.one * fromScale;
            yield return UiKit.Tween(duration, k =>
            {
                if (tile.Number != null) tile.Number.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1f, k);
            }, UiKit.EaseOutCubic);
            if (tile.Number != null) tile.Number.rectTransform.localScale = Vector3.one;
            tile.PunchCo = null;
        }

        // ------------------------------------------------------------------ cascades

        /// <summary>
        /// Replays a bursting tap wave by wave: hits tick numbers down and flash first, then the
        /// gems that reached 0 pop with a shockwave and sparks. `onWaveBurst(wave, burstsInWave,
        /// bombInWave)` is called at every wave that has at least one burst. When this tap clears
        /// the board, the hexagons of the last wave crumble into falling shards.
        /// </summary>
        public IEnumerator PlayCascade(TapOutcome outcome, System.Action<int, int, bool> onWaveBurst)
        {
            if (outcome == null || outcome.Bursts == null) yield break;

            if (outcome.ChainCount >= 4) StartShake(outcome.ChainCount >= 12 ? 15f : 10f, outcome.ChainCount >= 12 ? 0.36f : 0.30f);
            if (outcome.ChainCount >= 12)
            {
                // Tiny hit-stop + cyan-white flash + two giant neon rings so a MEGA CHAIN lands with weight.
                FlashScreen(new Color(0.66f, 0.90f, 1.00f, 0.34f));
                StartCoroutine(MegaRing());
                yield return UiKit.WaitSeconds(0.06f);
            }
            int denseWave = outcome.Solved ? outcome.MaxWave : -1;

            for (int wave = 0; wave <= outcome.MaxWave; wave++)
            {
                // Hits that arrived with this wave (caused by bursts of the previous wave). A bomb
                // emits two hits per neighbour, so the same tile can be hit twice in one wave.
                for (int i = 0; i < outcome.NeighborHits.Length; i++)
                {
                    HitInfo hit = outcome.NeighborHits[i];
                    if (hit.Wave != wave) continue;
                    Tile tile = _tiles[hit.Cell];
                    if (hit.NewValue > 0) ApplyValue(tile, hit.NewValue);
                    Flash(tile);
                    PunchNumber(tile, 1.24f, 0.16f);
                }

                int burstsInWave = 0;
                bool bombInWave = false;
                for (int i = 0; i < outcome.Bursts.Length; i++)
                {
                    BurstInfo burst = outcome.Bursts[i];
                    if (burst.Wave != wave) continue;
                    burstsInWave++;
                    if (_level.Power[burst.Cell] >= 2) bombInWave = true;
                    BurstTile(_tiles[burst.Cell], wave, wave == denseWave);
                }

                if (burstsInWave > 0)
                {
                    if (bombInWave)
                    {
                        // A bomb landing gets its own heavy shake and a short warm gold flash.
                        StartShake(18f, 0.36f);
                        FlashScreen(new Color(1f, 0.80f, 0.34f, 0.24f));
                    }
                    if (onWaveBurst != null) onWaveBurst(wave, burstsInWave, bombInWave);
                    PlayPunch(0.009f * Mathf.Min(burstsInWave, 3) * (bombInWave ? 1.6f : 1f), 0.18f);
                }

                if (wave < outcome.MaxWave) yield return UiKit.WaitSeconds(0.075f);
            }

            // Let the last pops finish (longer when the final hexagons crumble).
            yield return UiKit.WaitSeconds(outcome.Solved ? 0.30f : 0.26f);
        }

        private void BurstTile(Tile tile, int wave, bool dense)
        {
            bool bomb = tile.IsBomb;
            Color col = BoomPalette.ForValue(Mathf.Max(1, tile.Value));
            tile.Value = 0;
            if (tile.PunchCo != null)
            {
                StopCoroutine(tile.PunchCo);
                tile.PunchCo = null;
            }
            if (tile.Number != null) tile.Number.rectTransform.localScale = Vector3.one;

            Flash(tile);
            StartCoroutine(BurstPopAnim(tile, col));

            Vector2 center = FxPos(tile.Cell);
            float extra = dense ? 0.22f : 0f;
            if (bomb)
            {
                // A bomb bursts in gold with a bigger ring and a second, delayed ripple.
                StartCoroutine(Shockwave(center, BoomPalette.BombGold, wave, 0.45f + extra));
                StartCoroutine(DelayedShockwave(center, Color.Lerp(col, Color.white, 0.40f), wave, 0.075f, 0.05f + extra));
                SpawnSparks(center, Color.Lerp(BoomPalette.BombGold, Color.white, 0.25f), 14, 190f * Fx);
            }
            else
            {
                StartCoroutine(Shockwave(center, col, wave, extra));
                SpawnSparks(center, Color.Lerp(col, Color.white, 0.35f), 9, 150f * Fx);
            }

            if (dense)
            {
                // The last hexagons of the board crumble into flying shards and star dust.
                SpawnShards(center, col, 6);
                SpawnSparks(center, Color.Lerp(col, Color.white, 0.45f), 10, 210f * Fx);
            }
        }

        private IEnumerator BurstPopAnim(Tile tile, Color col)
        {
            yield return UiKit.Tween(0.18f, k =>
            {
                if (tile.Root == null) return;
                float s = 1f + 0.24f * k;
                tile.BaseHex.rectTransform.localScale = new Vector3(s, s, 1f);
                if (tile.Rim != null) tile.Rim.rectTransform.localScale = new Vector3(s, s, 1f);
                tile.Gloss.rectTransform.localScale = new Vector3(s, s, 1f);
                if (tile.Spark != null)
                {
                    tile.Spark.rectTransform.localScale = new Vector3(s, s, 1f);
                    tile.Spark.color = new Color(1f, 1f, 1f, 0.48f * (1f - k));
                }
                if (tile.Number != null) tile.Number.rectTransform.localScale = new Vector3(s, s, 1f);
                float a = 1f - k;
                tile.BaseHex.color = BoomPalette.WithAlpha(col, a);
                if (tile.Rim != null)
                {
                    Color rimCol = tile.IsBomb ? Color.Lerp(BoomPalette.BombGold, Color.white, 0.45f) : Color.Lerp(col, Color.white, 0.78f);
                    tile.Rim.color = BoomPalette.WithAlpha(rimCol, 0.55f * a);
                }
                if (tile.Number != null) tile.Number.color = BoomPalette.WithAlpha(BoomPalette.NumberInk, a);
                tile.Gloss.color = new Color(1f, 1f, 1f, 0.26f * a);
                tile.Glow.color = BoomPalette.WithAlpha(col, 0.42f * a);
            }, UiKit.EaseOutCubic, () =>
            {
                if (tile.Root != null) tile.Root.gameObject.SetActive(false);
            });
        }

        private IEnumerator Shockwave(Vector2 position, Color color, int wave, float boost)
        {
            Color ringColor = Color.Lerp(color, Color.white, 0.40f);
            float fx = Fx;
            float baseSize = 250f * fx;
            RectTransform root = UiKit.Rect("Shockwave", _fx);
            root.PlaceInCenter(position, new Vector2(baseSize, baseSize));
            Image halo = UiKit.NewImage(root, "ShockwaveHalo", ProcSprites.RingGlow, BoomPalette.WithAlpha(color, 0.58f));
            halo.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(baseSize * 1.10f, baseSize * 1.10f));
            Image ring = UiKit.NewImage(root, "ShockwaveRing", ProcSprites.RingOutline, BoomPalette.WithAlpha(ringColor, 0.95f));
            ring.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(baseSize, baseSize));
            float maxScale = 2.15f + 0.15f * Mathf.Min(wave, 4) + boost;

            yield return UiKit.Tween(0.38f, k =>
            {
                if (root == null) return;
                float s = Mathf.Lerp(0.55f, maxScale, UiKit.EaseOutCubic(k));
                root.localScale = new Vector3(s, s, 1f);
                float fade = 1f - k;
                if (halo != null) halo.color = BoomPalette.WithAlpha(color, 0.58f * fade * fade);
                if (ring != null) ring.color = BoomPalette.WithAlpha(ringColor, 0.95f * fade);
            }, UiKit.Linear);
            if (root != null) Destroy(root.gameObject);
        }

        /// <summary>Two giant cyan/magenta rings from the board centre for MEGA CHAIN (12+).</summary>
        private IEnumerator MegaRing()
        {
            float fx = Fx;
            for (int r = 0; r < 2; r++)
            {
                Color col = r == 0 ? Color.Lerp(BoomPalette.NeonCyan, Color.white, 0.20f) : Color.Lerp(BoomPalette.NeonPink, Color.white, 0.15f);
                RectTransform root = UiKit.Rect("MegaRing", _fx);
                root.PlaceInCenter(Vector2.zero, new Vector2(620f * fx, 620f * fx));
                Image halo = UiKit.NewImage(root, "MegaRingHalo", ProcSprites.RingGlow, BoomPalette.WithAlpha(col, 0.72f));
                halo.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(620f * fx, 620f * fx));
                Image line = UiKit.NewImage(root, "MegaRingLine", ProcSprites.RingOutline, BoomPalette.WithAlpha(Color.Lerp(col, Color.white, 0.40f), 0.85f));
                line.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(620f * fx, 620f * fx));
                StartCoroutine(MegaRingAnim(root, halo, line, col, r * 0.085f));
            }
            yield break;
        }

        private IEnumerator MegaRingAnim(RectTransform root, Image halo, Image line, Color col, float delay)
        {
            if (delay > 0f) yield return UiKit.WaitSeconds(delay);
            if (root == null) yield break;
            root.localScale = Vector3.one * 0.35f;
            yield return UiKit.Tween(0.58f, k =>
            {
                if (root == null) return;
                float s = Mathf.LerpUnclamped(0.35f, 3.30f, UiKit.EaseOutCubic(k));
                root.localScale = new Vector3(s, s, 1f);
                float fade = 1f - k;
                if (halo != null) halo.color = BoomPalette.WithAlpha(col, 0.68f * fade * fade);
                if (line != null) line.color = BoomPalette.WithAlpha(Color.Lerp(col, Color.white, 0.40f), 0.85f * fade);
            }, UiKit.Linear);
            if (root != null) Destroy(root.gameObject);
        }

        private IEnumerator DelayedShockwave(Vector2 position, Color color, int wave, float delay, float boost)
        {
            yield return UiKit.WaitSeconds(delay);
            yield return Shockwave(position, color, wave, boost);
        }

        private void SpawnSparks(Vector2 origin, Color color, int count, float maxDistance)
        {
            for (int i = 0; i < count; i++) StartCoroutine(Spark(origin, color, maxDistance, i));
        }

        private IEnumerator Spark(Vector2 origin, Color color, float maxDistance, int index)
        {
            float angle = Random.Range(0f, 360f);
            float rad = angle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            float distance = Random.Range(0.32f, 1f) * maxDistance;
            float duration = Random.Range(0.28f, 0.52f);
            bool star = index % 3 == 0;
            float size = (star ? Random.Range(20f, 38f) : Random.Range(13f, 27f)) * Fx;

            Image spark = UiKit.NewImage(_fx, star ? "StardustSparkle" : "StardustGlow", star ? ProcSprites.Sparkle : ProcSprites.Glow, color);
            spark.rectTransform.PlaceInCenter(origin, new Vector2(size, size));
            float rot = Random.Range(0f, 360f);
            float spin = Random.Range(-240f, 240f);

            yield return UiKit.Tween(duration, k =>
            {
                if (spark == null) return;
                spark.rectTransform.anchoredPosition = origin + dir * (distance * UiKit.EaseOutCubic(k));
                if (star) spark.rectTransform.localEulerAngles = new Vector3(0f, 0f, rot + spin * k);
                spark.color = BoomPalette.WithAlpha(color, 0.95f * (1f - k * k));
                float s = Mathf.Lerp(1f, 0.22f, k);
                spark.rectTransform.localScale = new Vector3(s, s, 1f);
            }, UiKit.Linear);
            if (spark != null) Destroy(spark.gameObject);
        }

        /// <summary>Small hexagon shards that fly out, spin, fall with gravity and fade.</summary>
        private void SpawnShards(Vector2 origin, Color color, int count)
        {
            for (int i = 0; i < count; i++) StartCoroutine(Shard(origin, color));
        }

        private IEnumerator Shard(Vector2 origin, Color color)
        {
            float fx = Fx;
            float size = Random.Range(18f, 34f) * fx;
            Color col = Color.Lerp(color, Color.white, Random.Range(0.15f, 0.45f));
            Image shard = UiKit.NewImage(_fx, "Shard", ProcSprites.Hex, BoomPalette.WithAlpha(col, 1f));
            shard.rectTransform.PlaceInCenter(origin, new Vector2(size, size));
            float rot = Random.Range(0f, 360f);
            shard.rectTransform.localEulerAngles = new Vector3(0f, 0f, rot);

            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Random.Range(170f, 380f) * fx);
            float gravity = 700f * fx;
            float angVel = Random.Range(-620f, 620f);
            float duration = Random.Range(0.55f, 0.78f);

            float elapsed = 0f;
            Vector2 pos = origin;
            while (elapsed < duration)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                if (shard == null) yield break;
                pos += vel * dt;
                vel.y -= gravity * dt;
                rot += angVel * dt;
                float k = Mathf.Clamp01(elapsed / duration);
                shard.rectTransform.anchoredPosition = pos;
                shard.rectTransform.localEulerAngles = new Vector3(0f, 0f, rot);
                float alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                shard.color = BoomPalette.WithAlpha(col, alpha);
                float s = Mathf.Lerp(1f, 0.55f, k);
                shard.rectTransform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (shard != null) Destroy(shard.gameObject);
        }

        // ------------------------------------------------------------------ banners, popups, punch, shake

        private void FlashScreen(Color color)
        {
            if (_fx == null) return;
            Image flash = UiKit.NewImage(_fx, "ScreenFlash", null, color);
            flash.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(1400f, 1400f));
            StartCoroutine(UiKit.Tween(0.24f, k =>
            {
                if (flash == null) return;
                flash.color = BoomPalette.WithAlpha(color, color.a * (1f - k));
            }, UiKit.EaseOutCubic, () =>
            {
                if (flash != null) Destroy(flash.gameObject);
            }));
        }

        /// <summary>Floating "CHAIN xN" banner for a single tap that burst three or more gems (bigger for 12+).</summary>
        public void ShowChainBanner(int count)
        {
            bool huge = count >= 12;
            int size = Mathf.RoundToInt((huge ? 94f : 70f) * EffScale);
            Vector2 pos = new Vector2(0f, (huge ? 300f : 326f) * Fx + 120f);
            string label = (huge ? "MEGA CHAIN ×" : "CHAIN ×") + count;
            Image glow = UiKit.NewImage(_fx, "ChainBannerGlow", ProcSprites.Glow,
                BoomPalette.WithAlpha(huge ? BoomPalette.Gold : BoomPalette.Tile2Warm, huge ? 0.34f : 0.22f));
            glow.rectTransform.PlaceInCenter(pos, new Vector2(huge ? 880f : 620f, huge ? 300f : 200f));
            Text shadow = UiKit.NewText(_fx, "ChainBannerShadow", label, size, new Color(0.02f, 0.03f, 0.08f, 0.60f), TextAnchor.MiddleCenter, FontStyle.Bold);
            shadow.rectTransform.PlaceInCenter(pos + new Vector2(0f, -5f), new Vector2(960f, 116f));
            Text text = UiKit.NewText(_fx, "ChainBanner", label, size, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.PlaceInCenter(pos, new Vector2(960f, 116f));
            StartCoroutine(ChainBannerAnim(text, shadow, glow, huge));
        }

        private IEnumerator ChainBannerAnim(Text text, Text shadow, Image glow, bool huge)
        {
            Vector2 home = new Vector2(0f, (huge ? 300f : 326f) * Fx + 120f);
            float peak = huge ? 1.22f : 1.14f;
            Color glowCol = huge ? BoomPalette.Gold : BoomPalette.Tile2Warm;
            float glowAlpha = huge ? 0.34f : 0.22f;
            System.Action<float, float, float> apply = (scale, alpha, dy) =>
            {
                Vector2 off = new Vector2(0f, dy);
                if (text != null)
                {
                    text.rectTransform.localScale = Vector3.one * scale;
                    text.rectTransform.anchoredPosition = home + off;
                    text.color = BoomPalette.WithAlpha(BoomPalette.Gold, alpha);
                }
                if (shadow != null)
                {
                    shadow.rectTransform.localScale = Vector3.one * scale;
                    shadow.rectTransform.anchoredPosition = home + off + new Vector2(0f, -5f);
                    shadow.color = new Color(0.02f, 0.03f, 0.08f, 0.60f * alpha);
                }
                if (glow != null)
                {
                    float gs = Mathf.Lerp(0.72f, 1.10f, Mathf.Clamp01(scale * 0.9f));
                    glow.rectTransform.localScale = Vector3.one * gs;
                    glow.rectTransform.anchoredPosition = home + off;
                    glow.color = BoomPalette.WithAlpha(glowCol, glowAlpha * alpha);
                }
            };
            apply(0.4f, 1f, 0f);
            yield return UiKit.Tween(0.22f, k => apply(Mathf.LerpUnclamped(0.4f, peak, k), 1f, 0f), UiKit.EaseOutBack);
            yield return UiKit.WaitSeconds(huge ? 0.55f : 0.40f);
            yield return UiKit.Tween(0.32f, k => apply(Mathf.LerpUnclamped(peak, 1f, k), 1f - k, 44f * k), UiKit.EaseOutCubic);
            if (text != null) Destroy(text.gameObject);
            if (shadow != null) Destroy(shadow.gameObject);
            if (glow != null) Destroy(glow.gameObject);
        }

        /// <summary>Big "LEVEL CLEAR" banner; the points roll up, then streak and big-chain notes are shown.</summary>
        public void ShowClearBanner(int points, int multiplier, int chainCount = 0)
        {
            int mainSize = Mathf.RoundToInt(74f * EffScale);
            int subSize = Mathf.RoundToInt(58f * EffScale);
            Image glow = UiKit.NewImage(_fx, "ClearBannerGlow", ProcSprites.Glow, BoomPalette.WithAlpha(BoomPalette.Gold, 0.30f));
            glow.rectTransform.PlaceInCenter(new Vector2(0f, 40f), new Vector2(900f, 310f));
            Text mainShadow = UiKit.NewText(_fx, "ClearBannerShadow", "LEVEL CLEAR", mainSize, new Color(0.02f, 0.03f, 0.08f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            mainShadow.rectTransform.PlaceInCenter(new Vector2(0f, 41f), new Vector2(920f, 100f));
            Text main = UiKit.NewText(_fx, "ClearBanner", "LEVEL CLEAR", mainSize, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            main.rectTransform.PlaceInCenter(new Vector2(0f, 46f), new Vector2(920f, 100f));

            string suffix = (multiplier > 1 ? "   ×" + multiplier + " STREAK" : "") + (chainCount >= 12 ? "   •   " + chainCount + "-CHAIN!" : "");
            Text subShadow = UiKit.NewText(_fx, "ClearBannerSubShadow", "+0" + suffix, subSize, new Color(0.02f, 0.03f, 0.08f, 0f), TextAnchor.MiddleCenter, FontStyle.Bold);
            subShadow.rectTransform.PlaceInCenter(new Vector2(0f, -48f), new Vector2(1020f, 88f));
            Text sub = UiKit.NewText(_fx, "ClearBannerSub", "+0" + suffix, subSize, BoomPalette.WithAlpha(BoomPalette.TextMain, 0f), TextAnchor.MiddleCenter, FontStyle.Bold);
            sub.rectTransform.PlaceInCenter(new Vector2(0f, -44f), new Vector2(1020f, 88f));

            StartCoroutine(ClearBannerAnim(main, mainShadow, sub, subShadow, glow, points, suffix));
        }

        private IEnumerator ClearBannerAnim(Text main, Text mainShadow, Text sub, Text subShadow, Image glow, int points, string suffix)
        {
            main.rectTransform.localScale = Vector3.one * 0.4f;
            mainShadow.rectTransform.localScale = Vector3.one * 0.4f;
            sub.rectTransform.localScale = Vector3.one * 0.5f;
            subShadow.rectTransform.localScale = Vector3.one * 0.5f;
            yield return UiKit.Tween(0.18f, k =>
            {
                float s = Mathf.LerpUnclamped(0.4f, 1.12f, k);
                if (main != null) main.rectTransform.localScale = Vector3.one * s;
                if (mainShadow != null) mainShadow.rectTransform.localScale = Vector3.one * s;
                if (glow != null) glow.color = BoomPalette.WithAlpha(BoomPalette.Gold, 0.30f * Mathf.Clamp01(k * 1.4f));
            }, UiKit.EaseOutBack);
            // Roll the score up while the sub line fades in (shadow copy rolls along with it).
            yield return UiKit.Tween(0.26f, k =>
            {
                int shown = Mathf.RoundToInt(Mathf.LerpUnclamped(0f, points, k));
                float a = Mathf.Clamp01(k * 3f);
                float s = Mathf.LerpUnclamped(0.5f, 1f, Mathf.Clamp01(k * 2.2f));
                if (sub != null)
                {
                    sub.text = "+" + shown + suffix;
                    sub.color = BoomPalette.WithAlpha(BoomPalette.TextMain, a);
                    sub.rectTransform.localScale = Vector3.one * s;
                }
                if (subShadow != null)
                {
                    subShadow.text = "+" + shown + suffix;
                    subShadow.color = new Color(0.02f, 0.03f, 0.08f, 0.60f * a);
                    subShadow.rectTransform.localScale = Vector3.one * s;
                }
            }, UiKit.EaseOutCubic);
            if (sub != null) sub.text = "+" + points + suffix;
            if (subShadow != null) subShadow.text = "+" + points + suffix;
            yield return UiKit.WaitSeconds(0.20f);
            yield return UiKit.Tween(0.20f, k =>
            {
                float a = 1f - k;
                if (main != null)
                {
                    main.color = BoomPalette.WithAlpha(BoomPalette.Gold, a);
                    main.rectTransform.anchoredPosition = new Vector2(0f, 46f + 26f * k);
                    main.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(1.12f, 1f, k);
                }
                if (mainShadow != null)
                {
                    mainShadow.color = new Color(0.02f, 0.03f, 0.08f, 0.60f * a);
                    mainShadow.rectTransform.anchoredPosition = new Vector2(0f, 41f + 26f * k);
                    mainShadow.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(1.12f, 1f, k);
                }
                if (sub != null)
                {
                    sub.color = BoomPalette.WithAlpha(BoomPalette.TextMain, a);
                    sub.rectTransform.anchoredPosition = new Vector2(0f, -44f + 26f * k);
                }
                if (subShadow != null)
                {
                    subShadow.color = new Color(0.02f, 0.03f, 0.08f, 0.60f * a);
                    subShadow.rectTransform.anchoredPosition = new Vector2(0f, -48f + 26f * k);
                }
                if (glow != null)
                {
                    glow.color = BoomPalette.WithAlpha(BoomPalette.Gold, 0.30f * a);
                    glow.rectTransform.anchoredPosition = new Vector2(0f, 40f + 26f * k);
                }
            }, UiKit.EaseOutCubic);
            if (main != null) Destroy(main.gameObject);
            if (mainShadow != null) Destroy(mainShadow.gameObject);
            if (sub != null) Destroy(sub.gameObject);
            if (subShadow != null) Destroy(subShadow.gameObject);
            if (glow != null) Destroy(glow.gameObject);
        }

        /// <summary>Floating "+N" above a gem for the points a tap just earned.</summary>
        public void ShowPointsPopup(int cell, int points, bool emphasis)
        {
            if (_fx == null || points <= 0 || cell < 0 || cell >= _baseCenters.Length) return;
            Vector2 start = FxPos(cell) + new Vector2(0f, 66f * Fx);
            int size = Mathf.RoundToInt((emphasis ? 64f : 48f) * EffScale);
            Text shadow = UiKit.NewText(_fx, "PointsPopupShadow", "+" + points, size, new Color(0.02f, 0.03f, 0.08f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold);
            shadow.rectTransform.PlaceInCenter(start + new Vector2(0f, -3f), new Vector2(460f, 84f));
            Text text = UiKit.NewText(_fx, "PointsPopup", "+" + points, size, BoomPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.PlaceInCenter(start, new Vector2(460f, 84f));
            StartCoroutine(PointsPopupAnim(text, shadow, start));
        }

        private IEnumerator PointsPopupAnim(Text text, Text shadow, Vector2 start)
        {
            System.Action<float, float, float> apply = (scale, alpha, dy) =>
            {
                Vector2 off = new Vector2(0f, dy);
                if (text != null)
                {
                    text.rectTransform.localScale = Vector3.one * scale;
                    text.rectTransform.anchoredPosition = start + off;
                    text.color = BoomPalette.WithAlpha(BoomPalette.Gold, alpha);
                }
                if (shadow != null)
                {
                    shadow.rectTransform.localScale = Vector3.one * scale;
                    shadow.rectTransform.anchoredPosition = start + off + new Vector2(0f, -3f);
                    shadow.color = new Color(0.02f, 0.03f, 0.08f, 0.55f * alpha);
                }
            };
            apply(0.45f, 1f, 0f);
            yield return UiKit.Tween(0.18f, k => apply(Mathf.LerpUnclamped(0.45f, 1.12f, k), 1f, 0f), UiKit.EaseOutBack);
            yield return UiKit.Tween(0.62f, k => apply(Mathf.LerpUnclamped(1.12f, 0.95f, k), 1f - k * k, 76f * k), UiKit.EaseOutCubic);
            if (text != null) Destroy(text.gameObject);
            if (shadow != null) Destroy(shadow.gameObject);
        }

        private void PlayPunch(float amount, float duration)
        {
            if (_root == null) return;
            if (_punchCo != null) StopCoroutine(_punchCo);
            _root.localScale = Vector3.one;
            _punchCo = StartCoroutine(PunchAnim(amount, duration));
        }

        private IEnumerator PunchAnim(float amount, float duration)
        {
            yield return UiKit.Tween(duration, k =>
            {
                if (_root != null) _root.localScale = Vector3.one * (1f + amount * Mathf.Sin(k * Mathf.PI));
            }, UiKit.Linear);
            if (_root != null) _root.localScale = Vector3.one;
            _punchCo = null;
        }

        private void StartShake(float amplitude, float duration)
        {
            if (_root == null) return;
            if (_dropCo != null)
            {
                StopCoroutine(_dropCo);
                _dropCo = null;
            }
            if (_shakeCo != null) StopCoroutine(_shakeCo);
            _root.anchoredPosition = Vector2.zero;
            _shakeCo = StartCoroutine(ShakeAnim(amplitude, duration));
        }

        private IEnumerator ShakeAnim(float amplitude, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(elapsed / duration);
                if (_root != null) _root.anchoredPosition = Random.insideUnitCircle * (amplitude * k);
                yield return null;
            }
            if (_root != null) _root.anchoredPosition = Vector2.zero;
            _shakeCo = null;
        }

        // ------------------------------------------------------------------ hint

        /// <summary>Pulses a golden ring around the gem the solver/planner recommends.</summary>
        public void ShowHint(int cell)
        {
            ClearHint();
            if (_tiles == null || cell < 0 || cell >= _tiles.Length) return;
            _hintCell = cell;
            _hintCo = StartCoroutine(HintPulse(_tiles[cell]));
        }

        public void ClearHint()
        {
            if (_hintCo != null) StopCoroutine(_hintCo);
            _hintCo = null;
            if (_hintCell >= 0 && _tiles != null && _hintCell < _tiles.Length)
            {
                Tile tile = _tiles[_hintCell];
                if (tile.HintRing != null)
                {
                    tile.HintRing.color = BoomPalette.WithAlpha(BoomPalette.Gold, 0f);
                    tile.HintRing.rectTransform.localScale = Vector3.one;
                }
            }
            _hintCell = -1;
        }

        private IEnumerator HintPulse(Tile tile)
        {
            if (tile.HintRing == null) yield break;
            // Keeps pulsing (three pulses per cycle) until the hint is cleared: the gem bursts,
            // another gem is tapped, or the board changes. ClearHint stops this coroutine.
            while (tile.HintRing != null)
            {
                yield return UiKit.Tween(1.55f, k =>
                {
                    if (tile.HintRing == null) return;
                    float pulse = 0.5f + 0.5f * Mathf.Sin(k * Mathf.PI * 6f);
                    float fade = k < 0.85f ? 1f : 1f - (k - 0.85f) / 0.15f;
                    tile.HintRing.color = BoomPalette.WithAlpha(BoomPalette.Gold, (0.24f + 0.72f * pulse) * fade);
                    float s = 0.95f + 0.07f * pulse;
                    tile.HintRing.rectTransform.localScale = new Vector3(s, s, 1f);
                }, UiKit.Linear);
                if (tile.HintRing == null) yield break;
                yield return UiKit.WaitSeconds(0.22f);
            }
        }

        // ------------------------------------------------------------------ tutorial marker

        /// <summary>Pulsing golden ring around a gem plus a bouncing arrow above it (guided tutorial).</summary>
        public void ShowTutorialMarker(int cell)
        {
            HideTutorialMarker();
            if (_tiles == null || cell < 0 || cell >= _tiles.Length || _fx == null) return;

            _tutCell = cell;
            _tutNudgeT = -1f;
            _tutMarker = UiKit.Rect("TutorialMarker", _fx);
            _tutMarker.PlaceInCenter(FxPos(cell), new Vector2(10f, 10f));
            _tutInner = UiKit.Rect("TutorialInner", _tutMarker);
            _tutInner.PlaceInCenter(Vector2.zero, new Vector2(10f, 10f));

            float fx = Mathf.Max(_k, 0.72f);
            float ringSize = (BaseTileRadius * 2f + 94f) * _k;
            _tutRing = UiKit.NewImage(_tutInner, "TutorialRing", ProcSprites.RingGlow, BoomPalette.WithAlpha(BoomPalette.Gold, 0.9f));
            _tutRing.rectTransform.PlaceInCenter(Vector2.zero, new Vector2(ringSize, ringSize));

            float arrowW = 92f * fx;
            float arrowH = 102f * fx;
            float arrowY = ringSize * 0.5f + arrowH * 0.33f + 14f * fx;
            Image arrowShadow = UiKit.NewImage(_tutInner, "TutorialArrowShadow", ProcSprites.Triangle, new Color(0.02f, 0.03f, 0.08f, 0.72f));
            arrowShadow.rectTransform.PlaceInCenter(new Vector2(0f, arrowY - 5f * fx), new Vector2(arrowW + 10f * fx, arrowH + 10f * fx));
            arrowShadow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            _tutArrow = UiKit.NewImage(_tutInner, "TutorialArrow", ProcSprites.Triangle, BoomPalette.Gold);
            _tutArrow.rectTransform.PlaceInCenter(new Vector2(0f, arrowY), new Vector2(arrowW, arrowH));
            _tutArrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f); // triangle points right -> rotate to point down

            if (isActiveAndEnabled) _tutCo = StartCoroutine(TutorialMarkerCo());
        }

        public void HideTutorialMarker()
        {
            if (_tutCo != null) StopCoroutine(_tutCo);
            _tutCo = null;
            if (_tutMarker != null)
            {
                _tutMarker.gameObject.SetActive(false);
                Destroy(_tutMarker.gameObject);
            }
            _tutMarker = null;
            _tutInner = null;
            _tutRing = null;
            _tutArrow = null;
            _tutCell = -1;
            _tutNudgeT = -1f;
        }

        /// <summary>Little left-right wiggle of the tutorial marker: "tap the gem under the arrow!".</summary>
        public void NudgeTutorialMarker()
        {
            if (_tutMarker == null) return;
            _tutNudgeT = 0f;
        }

        private IEnumerator TutorialMarkerCo()
        {
            float t = 0f;
            float ringSize = _tutRing != null ? _tutRing.rectTransform.sizeDelta.x : 200f;
            float amp = 13f * Mathf.Max(_k, 0.72f);
            float fx = Mathf.Max(_k, 0.72f);
            while (_tutMarker != null)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5.2f);
                if (_tutRing != null)
                {
                    _tutRing.color = BoomPalette.WithAlpha(BoomPalette.Gold, 0.42f + 0.52f * pulse);
                    float s = 1f + 0.06f * pulse;
                    _tutRing.rectTransform.localScale = new Vector3(s, s, 1f);
                }
                float nx = 0f;
                if (_tutNudgeT >= 0f)
                {
                    _tutNudgeT += dt;
                    if (_tutNudgeT > 0.28f) _tutNudgeT = -1f;
                    else nx = Mathf.Sin(_tutNudgeT * 48f) * 16f * (1f - _tutNudgeT / 0.28f) * fx;
                }
                if (_tutInner != null)
                {
                    _tutInner.anchoredPosition = new Vector2(nx, Mathf.Sin(t * 5.2f) * amp);
                }
                yield return null;
            }
        }
    }
}
