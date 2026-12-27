using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using BoomChain.Logic;
using BoomChain.View;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BoomChain.Tests
{
    /// <summary>
    /// End-to-end tests of the endless app: bootstrap, taps through real screen coordinates,
    /// hint playthroughs, score/streak banking, rescues through the simulated ad, game over and
    /// play again, zoom &amp; pan, and layout sanity. Any unexpected error log fails these tests.
    /// </summary>
    public class BoomPlayModeTests
    {
        private const ulong Seed = 12345UL;
        private BoomApp _app;

        // ------------------------------------------------------------------ helpers

        private IEnumerator EnsureApp()
        {
            yield return null; // let the bootstrap run
            _app = Object.FindFirstObjectByType<BoomApp>();
            Assert.IsNotNull(_app, "BoomApp was not created by the bootstrap.");
        }

        private IEnumerator Setup(int round, ulong seed = Seed)
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.NewRun(seed, round);
            yield return null;
            yield return null;
            Assert.IsNotNull(_app.Board);
            Assert.IsNotNull(_app.Session);
            Assert.IsNotNull(_app.Hud);
        }

        /// <summary>
        /// The PlayMode runner uses a tiny 640x480 landscape screen where the board does not fit
        /// between the HUD areas. Tests that only need to tap tiles hide those buttons first;
        /// Setup() makes them visible again. Real portrait screens never have this overlap.
        /// </summary>
        private static void SetHudButtons(BoomApp app, bool active)
        {
            app.Hud.HintButton.Rect.gameObject.SetActive(active);
            app.Hud.PauseButton.Rect.gameObject.SetActive(active);
            app.Hud.ZoomInButton.Rect.gameObject.SetActive(active);
            app.Hud.ZoomOutButton.Rect.gameObject.SetActive(active);
        }

        private static bool IsOnHudButton(BoomApp app, int cell)
        {
            Vector2 p = CellToScreen(app, cell);
            return app.Hud.HintButton.Contains(p) || app.Hud.PauseButton.Contains(p) ||
                   app.Hud.ZoomInButton.Contains(p) || app.Hud.ZoomOutButton.Contains(p);
        }

        private static void CheckFits(Text t, float maxWidth, string what)
        {
            Assert.IsNotNull(t, "missing text: " + what);
            Assert.LessOrEqual(t.preferredWidth, maxWidth, what + " overflows: '" + t.text + "' width " + t.preferredWidth + " > " + maxWidth);
        }

        private static bool IsOnOverlayButton(BoomApp app, Vector2 screenPoint)
        {
            BoomHud hud = app.Hud;
            return hud.OverlayButton.Contains(screenPoint) || hud.OverlaySecondaryButton.Contains(screenPoint) ||
                   hud.OverlayTertiaryButton.Contains(screenPoint) || hud.OverlaySoundButton.Contains(screenPoint);
        }

        private static Vector2 CellToScreen(BoomApp app, int cell)
        {
            RectTransform boardRect = (RectTransform)app.Board.transform;
            Vector2 local = app.Board.CellCenter(cell);
            Vector3 world = boardRect.TransformPoint(new Vector3(local.x, local.y, 0f));
            return RectTransformUtility.WorldToScreenPoint(null, world);
        }

        private static Vector2 BoardLocalToScreen(BoomApp app, Vector2 boardLocal)
        {
            RectTransform boardRect = (RectTransform)app.Board.transform;
            Vector3 world = boardRect.TransformPoint(new Vector3(boardLocal.x, boardLocal.y, 0f));
            return RectTransformUtility.WorldToScreenPoint(null, world);
        }

        private static Vector2 ButtonCenterToScreen(BoomHud.HudButton button)
        {
            Vector3 world = button.Rect.TransformPoint(button.Rect.rect.center);
            return RectTransformUtility.WorldToScreenPoint(null, world);
        }

        private static IEnumerator PressCell(BoomApp app, int cell)
        {
            app.PressAt(CellToScreen(app, cell));
            yield return null;
        }

        private static IEnumerator WaitTapSettled(BoomApp app, float timeoutSeconds = 8f)
        {
            float t = 0f;
            while (app.IsBusy && t < timeoutSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.Less(t, timeoutSeconds, "timed out waiting for the cascade / transition to finish");
        }

        private static IEnumerator WaitForRound(BoomApp app, int round, float timeoutSeconds = 6f)
        {
            float t = 0f;
            while (app.RoundNumber != round && t < timeoutSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(round, app.RoundNumber, "the next round did not load in time");
            yield return null;
        }

        private static IEnumerator WaitOverlay(BoomApp app, float timeoutSeconds = 4f)
        {
            float t = 0f;
            while (!app.OverlayVisible && t < timeoutSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(app.OverlayVisible, "overlay did not appear");
            yield return new WaitForSecondsRealtime(0.28f); // let the panel pop settle
        }

        private static IEnumerator WaitAdAndRescue(BoomApp app, float timeoutSeconds = 4f)
        {
            float t = 0f;
            yield return null;
            while ((app.AdPlaying || app.OverlayVisible) && t < timeoutSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.Less(t, timeoutSeconds, "the simulated ad did not finish");
            yield return null;
        }

        /// <summary>Presses NEW RUN on the pause panel and confirms the "DISCARD SAVED RUN?" dialog.</summary>
        private static IEnumerator PressPauseNewRunConfirmed(BoomApp app)
        {
            app.PressAt(ButtonCenterToScreen(app.Hud.OverlayTertiaryButton));
            yield return null;
            Assert.IsTrue(app.ConfirmVisible, "NEW RUN must ask before discarding the saved run");
            app.PressAt(ButtonCenterToScreen(app.Confirm.ConfirmButton));
            yield return null;
        }

        private static Text FindText(BoomApp app, string name)
        {
            foreach (Text t in app.GetComponentsInChildren<Text>(true))
            {
                if (t.name == name) return t;
            }
            return null;
        }

        private static int FirstCellWithThreshold(BoomLevel cfg, int threshold)
        {
            for (int c = 0; c < cfg.CellCount; c++)
            {
                if (cfg.Thresholds[c] == threshold) return c;
            }
            return -1;
        }

        /// <summary>Finds a seed whose round-1 board has a plain-hittable 2+ gem and a 1 gem whose burst does not clear the board.</summary>
        private static ulong FindRichRound1Seed(out int plainCell, out int burstCell)
        {
            for (ulong s = 1; s < 300; s++)
            {
                BoomLevel cfg = LevelGenerator.Generate(s, 1);
                int two = FirstCellWithThreshold(cfg, 2);
                int one = FirstCellWithThreshold(cfg, 1);
                if (two < 0 || one < 0) continue;

                BoomSession sim = new BoomSession(cfg);
                sim.Tap(one);
                if (sim.IsSolved) continue;

                sim = new BoomSession(cfg);
                if (sim.Tap(two).TappedBurst) continue;

                sim = new BoomSession(cfg);
                sim.Tap(two);
                sim.Tap(one);
                if (sim.IsSolved) continue;

                plainCell = two;
                burstCell = one;
                return s;
            }
            plainCell = burstCell = -1;
            return 0;
        }

        /// <summary>
        /// Follows the hints on the CURRENT board: hint gem by gem, tapping the hinted cell until
        /// it bursts. Returns as soon as the board is solved (the app keeps animating and moves on).
        /// </summary>
        private static IEnumerator FollowHintsUntilSolved(BoomApp app, float timeoutSeconds = 25f)
        {
            BoomSession session = app.Session;
            float t = 0f;
            int guard = 0;
            while (!session.IsOver && app.Session == session && guard++ < 120 && t < timeoutSeconds)
            {
                int cell = session.GetHint(out int opt);
                Assert.GreaterOrEqual(cell, 0);
                while (!session.IsOver && session.RemainingAt(cell) > 0)
                {
                    app.PressAt(CellToScreen(app, cell));
                    yield return null;
                }
                if (session.IsSolved) break;
                while (app.Session == session && app.IsBusy && !session.IsSolved)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            Assert.Less(t, timeoutSeconds, "hint playthrough timed out");
        }

        /// <summary>Independent replay of a burst order on a BoomSession built from the same level.</summary>
        private static int ReplayPlan(BoomSession sim, out int pointsGained, out int clearBonus)
        {
            int bestChain;
            return ReplayPlanWithChain(sim, out pointsGained, out clearBonus, out bestChain);
        }

        private static int ReplayPlanWithChain(BoomSession sim, out int pointsGained, out int clearBonus, out int bestChain)
        {
            int[] order;
            int planTaps;
            Assert.IsTrue(sim.TryGetPlan(out order, out planTaps));
            pointsGained = 0;
            clearBonus = 0;
            bestChain = 0;
            int taps = 0;
            foreach (int cell in order)
            {
                while (!sim.IsOver && sim.RemainingAt(cell) > 0)
                {
                    TapOutcome o = sim.Tap(cell);
                    Assert.IsNotNull(o);
                    taps++;
                    pointsGained += o.PointsGained;
                    clearBonus = o.ClearBonus;
                    if (o.ChainCount > bestChain) bestChain = o.ChainCount;
                    if (o.TappedBurst) break;
                }
                if (sim.IsSolved) break;
            }
            Assert.IsTrue(sim.IsSolved, "the replay plan must clear the board");
            Assert.AreEqual(planTaps, taps);
            return taps;
        }

        /// <summary>
        /// Returns `taps` taps that never burst anything: always hit the gem with the most hits left.
        /// Used to waste a board's whole budget on purpose (pending stays 0, the board fails).
        /// </summary>
        private static List<int> WasteSequence(BoomLevel cfg, int taps)
        {
            BoomSession sim = new BoomSession(cfg);
            List<int> seq = new List<int>();
            for (int t = 0; t < taps; t++)
            {
                int pick = -1, best = 1;
                for (int c = 0; c < cfg.CellCount; c++)
                {
                    int rem = sim.RemainingAt(c);
                    if (rem > best) { best = rem; pick = c; }
                }
                if (pick < 0) break;
                TapOutcome o = sim.Tap(pick);
                Assert.IsFalse(o.TappedBurst, "waste sequence must never burst");
                Assert.AreEqual(0, o.PointsGained);
                seq.Add(pick);
            }
            return seq;
        }

        /// <summary>Wastes taps on the LIVE session the same way (for rescued budgets) until it fails or `taps` are spent.</summary>
        private static IEnumerator WasteLive(BoomApp app, int taps)
        {
            for (int t = 0; t < taps; t++)
            {
                if (app.Session.IsOver) yield break;
                int pick = -1, best = 1;
                for (int c = 0; c < app.Session.CellCount; c++)
                {
                    int rem = app.Session.RemainingAt(c);
                    if (rem > best) { best = rem; pick = c; }
                }
                Assert.GreaterOrEqual(pick, 0, "a gem with 2+ hits left must exist while wasting taps");
                yield return PressCell(app, pick);
                if (app.IsBusy) yield return WaitTapSettled(app);
            }
        }

        // ------------------------------------------------------------------ tests

        [UnityTest]
        public IEnumerator Boot_EndlessRun_BuildsHudBoardAndState()
        {
            yield return Setup(1);

            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(0, _app.Best);
            Assert.AreEqual(0, _app.Streak);
            Assert.AreEqual(0, _app.RescuesUsed);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsFalse(_app.IsBusy);
            Assert.AreEqual(1f, _app.Zoom, 0.001f);

            Canvas canvas = _app.GetComponentInChildren<Canvas>(true);
            Assert.IsNotNull(canvas, "Canvas missing");
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
            Assert.GreaterOrEqual(_app.GetComponentsInChildren<Text>(true).Length, 22, "HUD texts missing");
            Assert.GreaterOrEqual(_app.GetComponentsInChildren<Image>(true).Length, 60, "procedural sprites were not built");

            BoomLevel cfg = _app.Session.Level;
            Assert.AreEqual(19, cfg.CellCount);
            Assert.AreEqual(19, _app.Board.CellCount);
            Assert.Greater(cfg.TapBudget, 0);
            Assert.GreaterOrEqual(cfg.TapBudget, cfg.PlannedTaps + 2);
            Assert.AreEqual(cfg.TapBudget, _app.Session.TapBudget);

            Assert.AreEqual("LEVEL 1", FindText(_app, "Level").text);
            Assert.AreEqual("SCORE 0", FindText(_app, "Score").text);
            Assert.AreEqual("0", FindText(_app, "BestValue").text);
            Assert.AreEqual("0 / " + cfg.TapBudget, FindText(_app, "TapsValue").text);
            Assert.AreEqual(string.Empty, FindText(_app, "HintText").text);
            Assert.AreEqual(string.Empty, FindText(_app, "SpecialRule").text, "the first board is plain (no bombs or stones)");
        }

        [UnityTest]
        public IEnumerator TapOnGem_LowersNumber_OrBursts_ThroughScreenCoordinates()
        {
            int plainCell, burstCell;
            ulong seed = FindRichRound1Seed(out plainCell, out burstCell);
            Assert.AreNotEqual(0UL, seed, "no suitable seed found");

            // 1) Plain hit: the number drops by one and nothing else moves.
            yield return Setup(1, seed);
            BoomLevel cfg = _app.Session.Level;
            SetHudButtons(_app, false);
            int[] before = _app.Session.Remaining;
            yield return PressCell(_app, plainCell);
            Assert.AreEqual(1, _app.Session.TapsUsed);
            Assert.AreEqual(before[plainCell] - 1, _app.Session.RemainingAt(plainCell));
            for (int c = 0; c < cfg.CellCount; c++)
            {
                if (c != plainCell) Assert.AreEqual(before[c], _app.Session.RemainingAt(c), "a plain hit must not touch other gems");
            }
            Assert.IsFalse(_app.IsBusy, "a plain hit does not lock the board");
            Assert.AreEqual("SCORE 0", FindText(_app, "Score").text, "a plain hit earns no points");
            Assert.AreEqual("1 / " + cfg.TapBudget, FindText(_app, "TapsValue").text);

            // 2) Burst: a 1 gem bursts as soon as it is tapped and starts a cascade.
            yield return Setup(1, seed);
            SetHudButtons(_app, false);
            yield return PressCell(_app, burstCell);
            Assert.AreEqual(1, _app.Session.TapsUsed);
            Assert.AreEqual(0, _app.Session.RemainingAt(burstCell));
            Assert.IsTrue(_app.IsBusy, "a bursting tap locks the board while the cascade plays");
            yield return WaitTapSettled(_app);
            Assert.Greater(_app.Session.AliveCount, 0, "the test seed guarantees this one tap does not clear the board");
        }

        [UnityTest]
        public IEnumerator TapsOnStonesOutsideCellsOrWhileBusy_AreIgnored()
        {
            yield return Setup(5, Seed); // round 5: 26-30 cells in a random shape, 2 stones, 3 bombs
            BoomLevel cfg = _app.Session.Level;
            LevelGenerator.Tier tier = LevelGenerator.GetTier(5);
            Assert.GreaterOrEqual(cfg.CellCount, tier.MinCells);
            Assert.LessOrEqual(cfg.CellCount, tier.MaxCells);
            Assert.AreEqual(cfg.CellCount, _app.Board.CellCount, "the view builds one tile per cell of the silhouette");
            Assert.AreEqual(2, cfg.StoneCount, "round 5 has 2 stones");
            int stone = FirstCellWithThreshold(cfg, 0);
            Assert.GreaterOrEqual(stone, 0, "round 5 has stones");
            SetHudButtons(_app, false);

            // A stone ignores taps.
            yield return PressCell(_app, stone);
            Assert.AreEqual(0, _app.Session.TapsUsed, "a stone must ignore taps");
            Assert.IsFalse(_app.IsBusy);

            // Outside any cell.
            _app.PressAt(BoardLocalToScreen(_app, new Vector2(495f, 495f)));
            _app.PressAt(BoardLocalToScreen(_app, new Vector2(-495f, 495f)));
            yield return null;
            Assert.AreEqual(0, _app.Session.TapsUsed, "taps outside the gems must be ignored");

            // Burst a gem that needs two or more direct hits and whose burst does not clear the board.
            int burstCell = -1, hitsNeeded = 0;
            for (int c = 0; c < cfg.CellCount && burstCell < 0; c++)
            {
                if (cfg.Thresholds[c] < 2) continue;
                BoomSession probe = new BoomSession(cfg);
                for (int h = 0; h < cfg.Thresholds[c]; h++) probe.Tap(c);
                if (!probe.IsSolved) { burstCell = c; hitsNeeded = cfg.Thresholds[c]; break; }
            }
            Assert.GreaterOrEqual(burstCell, 0, "round 5 has a 2+ gem whose burst does not clear the whole board");
            for (int h = 0; h < hitsNeeded - 1; h++)
            {
                yield return PressCell(_app, burstCell);
                Assert.AreEqual(h + 1, _app.Session.TapsUsed);
                Assert.IsFalse(_app.IsBusy, "a plain hit does not lock the board");
            }
            yield return PressCell(_app, burstCell); // final hit -> bursts, cascade locks the board
            Assert.AreEqual(hitsNeeded, _app.Session.TapsUsed);
            Assert.IsTrue(_app.IsBusy);
            int other = -1;
            for (int c = 0; c < cfg.CellCount; c++) if (c != burstCell && _app.Session.RemainingAt(c) > 0) { other = c; break; }
            Assert.GreaterOrEqual(other, 0);
            _app.PressAt(CellToScreen(_app, other));
            yield return null;
            Assert.AreEqual(hitsNeeded, _app.Session.TapsUsed, "taps during a cascade must be ignored");
            yield return WaitTapSettled(_app);
        }

        [UnityTest]
        public IEnumerator HintButton_ShowsAdvice_CostsNoTap_AndFollowingTheRingStaysOptimal()
        {
            int plainCell, burstCell;
            ulong seed = FindRichRound1Seed(out plainCell, out burstCell);
            yield return Setup(1, seed);
            Assert.IsTrue(_app.HintsAllowed, "endless runs allow hints");
            Assert.AreEqual(3, _app.HintsLeft, "three free hints per run");
            Assert.AreEqual("HINT ×3", _app.Hud.HintButton.Label.text);

            _app.PressAt(ButtonCenterToScreen(_app.Hud.HintButton));
            yield return null;
            Assert.AreEqual(0, _app.Session.TapsUsed, "hint must not consume a tap");
            Assert.AreEqual(2, _app.HintsLeft, "a free hint is spent");
            Assert.AreEqual("HINT ×2", _app.Hud.HintButton.Label.text);
            Text hintText = FindText(_app, "HintText");
            int hinted = _app.Session.GetHint(out int optimal);
            Assert.IsTrue(hintText.text.StartsWith("HINT"), "hint text: " + hintText.text);
            Assert.IsTrue(hintText.text.Contains("optimal: " + optimal + " taps"), "hint text: " + hintText.text);

            // Two more free hints, then the button switches to the rewarded-ad mode.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.HintButton));
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Hud.HintButton));
            yield return null;
            Assert.AreEqual(0, _app.HintsLeft);
            Assert.AreEqual("HINT • AD", _app.Hud.HintButton.Label.text);
            Assert.AreEqual(0, _app.Session.TapsUsed, "three free hints still cost no tap");
            _app.Telemetry.ClearMemory();
            _app.PressAt(ButtonCenterToScreen(_app.Hud.HintButton));
            yield return null;
            Assert.IsTrue(_app.AdPlaying, "a fourth hint starts the simulated rewarded ad");
            yield return new WaitForSecondsRealtime(0.45f);
            Assert.IsFalse(_app.AdPlaying, "the simulated hint ad finished");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"hint_ad\"")), "hint_ad logged");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"hint\"") && e.Contains("\"ad\":true")), "ad hint logged");
            Assert.IsTrue(hintText.text.StartsWith("HINT"), "the rewarded hint is shown after the ad: " + hintText.text);
            Assert.AreEqual(0, _app.Session.TapsUsed, "the rewarded hint also costs no tap");
            Assert.AreEqual(0, _app.HintsLeft, "ad hints never refill the free counter");

            // Tapping the hinted gem is a legal tap: the hint text is hidden by the next tap.
            SetHudButtons(_app, false);
            int usedBefore = _app.Session.TapsUsed;
            int before = _app.Session.RemainingAt(hinted);
            yield return PressCell(_app, hinted);
            Assert.AreEqual(usedBefore + 1, _app.Session.TapsUsed);
            int after = _app.Session.RemainingAt(hinted);
            Assert.AreEqual(before - 1, after);
            Assert.AreEqual(string.Empty, hintText.text, "the hint text is hidden by the next tap");
            yield return WaitTapSettled(_app);
            if (_app.Session.IsSolved || after <= 0) yield break;

            // Plain hit: the next hint may switch to another equally optimal gem, but the optimum
            // itself drops by exactly the one tap that was paid.
            _app.Session.GetHint(out int opt2);
            Assert.AreEqual(optimal - 1, opt2, "a plain hit on the hinted gem lowers the optimum by one");

            // Keep tapping the glowing gem until it bursts (the ring stays on it): that is still
            // an optimal continuation, so paid taps + new optimum add up to the original optimum.
            BoomSession live = _app.Session;
            while (!live.IsSolved && live.RemainingAt(hinted) > 0)
            {
                yield return PressCell(_app, hinted);
                while (_app.Session == live && _app.IsBusy) yield return null;
            }
            if (!live.IsSolved && _app.Session == live)
            {
                live.GetHint(out int opt3);
                Assert.AreEqual(optimal, (live.TapsUsed - usedBefore) + opt3,
                    "bursting the glowing gem must keep the total on the optimal path");
            }
        }

        [UnityTest]
        public IEnumerator HintPlaythrough_ClearsRound1_BanksScore_GrowsStreak_AndDropsTheNextBoard()
        {
            yield return Setup(1, Seed);
            BoomLevel cfg1 = LevelGenerator.Generate(Seed, 1);
            BoomSession sim1 = new BoomSession(cfg1);
            int expectedPoints1, expectedClearBonus1;
            ReplayPlan(sim1, out expectedPoints1, out expectedClearBonus1);
            Assert.Greater(expectedPoints1, 0);
            Assert.Greater(expectedClearBonus1, 0);

            // First board: streak is zero, so the whole PointsGained is banked.
            int expectedScore1 = expectedPoints1;

            BoomSession live = _app.Session;
            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            Assert.IsTrue(live.IsSolved, "hint playthrough must clear round 1");
            Assert.AreEqual(expectedScore1, _app.Score, "the live score includes the pending board points");
            Assert.AreEqual("SCORE " + expectedScore1, FindText(_app, "Score").text, "the HUD shows the live score while the board clears");

            yield return WaitForRound(_app, 2);
            Assert.AreEqual(expectedScore1, _app.CommittedScore, "cleared board points are banked");
            Assert.AreEqual(0, _app.PendingScore);
            Assert.AreEqual(1, _app.Streak, "a clean clear grows the streak");
            Assert.AreEqual(expectedScore1, _app.Best);
            Assert.IsFalse(_app.IsBusy, "the new board is ready for taps");
            Assert.IsFalse(_app.OverlayVisible, "no panel interrupts the endless flow on a clear");
            Assert.AreEqual(0, _app.Session.TapsUsed);
            Assert.IsNotNull(_app.Board);
            Assert.AreEqual(19, _app.Board.CellCount, "round 2 still uses the 19-cell board");

            Assert.AreEqual("LEVEL 2", FindText(_app, "Level").text);
            Assert.AreEqual("SCORE " + expectedScore1 + "   •   STREAK ×2", FindText(_app, "Score").text, "streak 1 shows the next clear bonus multiplier ×2");
            Assert.AreEqual("0 / " + _app.Session.Level.TapBudget, FindText(_app, "TapsValue").text);
            Assert.AreEqual(expectedScore1.ToString(), FindText(_app, "BestValue").text, "the live best follows the score");
        }

        [UnityTest]
        public IEnumerator StreakMultipliesTheClearBonus_AndARescueBreaksTheStreak()
        {
            yield return Setup(1, Seed);
            BoomLevel cfg1 = LevelGenerator.Generate(Seed, 1);
            BoomLevel cfg2 = LevelGenerator.Generate(Seed, 2);
            BoomSession sim1 = new BoomSession(cfg1);
            int pts1, bonus1;
            ReplayPlan(sim1, out pts1, out bonus1);
            int scoreAfter1 = pts1;

            // Round 1 clean clear -> streak 1.
            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            yield return WaitForRound(_app, 2);
            Assert.AreEqual(1, _app.Streak);
            Assert.AreEqual(scoreAfter1, _app.CommittedScore);

            // Round 2 (seed 12345): waste the whole tap budget on gems that need 2+ hits each
            // (never bursting anything) so the board runs out of taps.
            Assert.AreEqual(19, cfg2.CellCount, "round 2 is still a 19-cell board");
            List<int> waste = WasteSequence(cfg2, cfg2.TapBudget);
            Assert.AreEqual(cfg2.TapBudget, waste.Count, "the board must allow wasting the whole budget");

            BoomSession sim2 = new BoomSession(cfg2);
            foreach (int c in waste)
            {
                TapOutcome o = sim2.Tap(c);
                Assert.IsFalse(o.TappedBurst);
                Assert.AreEqual(0, o.PointsGained);
            }
            Assert.IsTrue(sim2.IsFailed);

            foreach (int c in waste) yield return PressCell(_app, c);
            Assert.IsTrue(_app.Session.IsFailed, "wasting the whole budget must fail the board");
            Assert.AreEqual(0, _app.PendingScore, "plain hits earned nothing");
            Assert.AreEqual(scoreAfter1, _app.CommittedScore);
            yield return WaitOverlay(_app);

            // Rescue panel.
            Assert.AreEqual(BoomHud.OverlayKind.Rescue, _app.OverlayKind);
            Assert.AreEqual("OUT OF TAPS", FindText(_app, "PanelTitle").text);
            Assert.IsTrue(FindText(_app, "PanelLine2").text.Contains("Rescue 1 / 2"), "line2: " + FindText(_app, "PanelLine2").text);
            Assert.AreEqual("WATCH AD   +" + cfg2.RescueTaps + " TAPS", _app.Hud.OverlayButton.Label.text);
            Assert.AreEqual("END RUN", _app.Hud.OverlaySecondaryButton.Label.text);
            Assert.IsTrue(FindText(_app, "PanelScore").text.Contains(scoreAfter1.ToString()));

            // Watch the simulated ad: input is ignored while it plays, then the rescue is granted.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            Assert.IsTrue(_app.AdPlaying, "the simulated ad must be on screen");
            Assert.AreEqual("SIMULATED AD", FindText(_app, "AdTitle").text);
            int tapsBefore = _app.Session.TapsUsed;
            _app.PressAt(CellToScreen(_app, waste[0]));
            yield return null;
            Assert.AreEqual(tapsBefore, _app.Session.TapsUsed, "taps during the ad are ignored");
            yield return WaitAdAndRescue(_app);

            Assert.IsFalse(_app.OverlayVisible);
            Assert.AreEqual(1, _app.RescuesUsed);
            Assert.IsFalse(_app.Session.IsFailed);
            Assert.AreEqual(cfg2.TapBudget + cfg2.RescueTaps, _app.Session.TapBudget);
            Assert.Greater(_app.Session.TapsLeft, 0);
            Assert.AreEqual(0, _app.Streak, "using a rescue breaks the streak");
            Assert.AreEqual("SCORE " + scoreAfter1, FindText(_app, "Score").text);
            Assert.AreEqual(cfg2.TapBudget + " / " + _app.Session.TapBudget, FindText(_app, "TapsValue").text);

            // Finish the rescued board with the hint planner: the clear bonus is paid without a
            // streak multiplier and the rescued board does not grow the streak.
            Assert.IsTrue(sim2.GrantExtraTaps(cfg2.RescueTaps));
            int rescuedPoints, rescuedBonus;
            ReplayPlan(sim2, out rescuedPoints, out rescuedBonus);
            Assert.Greater(rescuedBonus, 0);

            BoomSession live2 = _app.Session;
            yield return FollowHintsUntilSolved(_app);
            Assert.IsTrue(live2.IsSolved, "the rescued board must be clearable");
            yield return WaitForRound(_app, 3);
            Assert.AreEqual(scoreAfter1 + rescuedPoints, _app.CommittedScore, "rescued clear: burst points + unmultiplied clear bonus");
            Assert.AreEqual(0, _app.Streak, "a board cleared after a rescue leaves the streak at zero");
            Assert.AreEqual("SCORE " + (scoreAfter1 + rescuedPoints), FindText(_app, "Score").text, "no streak multiplier is shown while the streak is zero");
            Assert.AreEqual((scoreAfter1 + rescuedPoints).ToString(), FindText(_app, "BestValue").text);
        }

        [UnityTest]
        public IEnumerator BonusRescue_IsOfferedAfterTwoRescues_ThenGameOverOffersPlayAgain()
        {
            yield return Setup(1, Seed);
            BoomLevel cfg = _app.Session.Level;
            Assert.AreEqual(19, cfg.CellCount);
            List<int> waste = WasteSequence(cfg, cfg.TapBudget);
            Assert.AreEqual(cfg.TapBudget, waste.Count, "the board must allow wasting the whole budget");

            // Pretend the two standard rescues of this run are already used.
            _app.SetRescuesUsedForTests(2, false);
            SetHudButtons(_app, false);
            foreach (int c in waste) yield return PressCell(_app, c);
            yield return WaitOverlay(_app);

            Assert.AreEqual(BoomHud.OverlayKind.Rescue, _app.OverlayKind);
            Assert.IsTrue(FindText(_app, "PanelLine2").text.Contains("Bonus rescue"), "line2: " + FindText(_app, "PanelLine2").text);
            Assert.AreEqual("WATCH AD   +" + cfg.RescueTaps + " TAPS", _app.Hud.OverlayButton.Label.text);

            // Take the bonus rescue through the simulated ad.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return WaitAdAndRescue(_app);
            Assert.IsTrue(_app.BonusRescueUsed);
            Assert.AreEqual(2, _app.RescuesUsed);
            Assert.IsFalse(_app.Session.IsFailed);
            Assert.AreEqual(cfg.TapBudget + cfg.RescueTaps, _app.Session.TapBudget);

            // Waste every remaining tap without bursting anything (always hit a gem with 2+ left).
            SetHudButtons(_app, false);
            int guard = 0;
            while (!_app.Session.IsFailed && guard++ < 40)
            {
                int pick = -1;
                for (int c = 0; c < cfg.CellCount; c++) if (_app.Session.RemainingAt(c) >= 2) { pick = c; break; }
                Assert.GreaterOrEqual(pick, 0, "a gem with 2+ hits left must exist while wasting taps");
                yield return PressCell(_app, pick);
                if (_app.IsBusy) yield return WaitTapSettled(_app);
            }
            Assert.IsTrue(_app.Session.IsFailed, "the rescued board must fail again once every tap is gone");

            // No rescues left: the game-over panel appears directly (no ad offer).
            yield return WaitOverlay(_app);
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind);
            Assert.AreEqual("GAME OVER", FindText(_app, "PanelTitle").text);
            Assert.AreEqual("PLAY AGAIN", _app.Hud.OverlayButton.Label.text);
            Assert.AreEqual("MAIN MENU", _app.Hud.OverlaySecondaryButton.Label.text, "game over also offers the main menu");
            Assert.IsTrue(_app.Hud.OverlaySecondaryButton.Rect.gameObject.activeInHierarchy);
            Assert.IsFalse(_app.Hud.OverlayTertiaryButton.Rect.gameObject.activeInHierarchy);
            Assert.AreEqual("0", FindText(_app, "PanelLine1").text);
            Assert.IsTrue(FindText(_app, "PanelScore").text.Contains("Reached level 1"));
            Assert.IsTrue(FindText(_app, "PanelLine2").text.Contains("BEST"));
            Assert.AreEqual(1, _app.GamesPlayed, "a finished run counts as a game");

            ulong oldSeed = _app.RunSeed;
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton)); // PLAY AGAIN
            yield return null;
            yield return null;
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(0, _app.Streak);
            Assert.AreEqual(0, _app.RescuesUsed);
            Assert.IsFalse(_app.BonusRescueUsed);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsFalse(_app.Session.IsOver);
            Assert.AreEqual(0, _app.Session.TapsUsed);
            Assert.IsNotNull(_app.Board);
            Assert.AreNotEqual(oldSeed, _app.RunSeed, "a new run gets a fresh random seed");
        }

        [UnityTest]
        public IEnumerator EndRunButton_OpensGameOver_AndPlayAgainKeepsBestScore()
        {
            // Build some best score first: clear round 1 on seed 12345, then give up on round 2.
            yield return Setup(1, Seed);
            BoomLevel cfg1 = LevelGenerator.Generate(Seed, 1);
            BoomSession sim1 = new BoomSession(cfg1);
            int pts1, bonus1;
            ReplayPlan(sim1, out pts1, out bonus1);
            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            yield return WaitForRound(_app, 2);
            Assert.AreEqual(pts1, _app.CommittedScore);
            Assert.AreEqual(pts1, _app.Best);

            BoomLevel cfg2 = LevelGenerator.Generate(Seed, 2);
            List<int> waste = WasteSequence(cfg2, cfg2.TapBudget);
            Assert.AreEqual(cfg2.TapBudget, waste.Count, "the board must allow wasting the whole budget");
            foreach (int c in waste) yield return PressCell(_app, c);
            yield return WaitOverlay(_app);
            Assert.AreEqual(BoomHud.OverlayKind.Rescue, _app.OverlayKind);

            // Decline the rescue -> run ends; the unfinished board pays nothing, best stays.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind);
            Assert.AreEqual(pts1, _app.CommittedScore);
            Assert.AreEqual(0, _app.PendingScore);
            Assert.AreEqual(pts1, _app.Best);
            Assert.AreEqual(pts1.ToString(), FindText(_app, "PanelLine1").text, "final score on the game over panel");
            Assert.IsTrue(FindText(_app, "PanelScore").text.Contains("Reached level 2"));
            Assert.IsTrue(FindText(_app, "PanelScore").text.Contains("1 board cleared"), "panel score: " + FindText(_app, "PanelScore").text);
            Assert.AreEqual("MAIN MENU", _app.Hud.OverlaySecondaryButton.Label.text);
            Assert.AreEqual(1, _app.GamesPlayed);
            Assert.AreEqual(2, _app.BestLevel);

            // Play again: fresh run, but the best score survives and is shown in the HUD.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            yield return null;
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(pts1, _app.Best, "best score survives a new run");
            Assert.AreEqual(pts1.ToString(), FindText(_app, "BestValue").text);
            Assert.IsFalse(_app.OverlayVisible);
        }

        [UnityTest]
        public IEnumerator PauseButton_ReplacesQuickRestart_AndThereIsNoSkipOrRestartExploit()
        {
            yield return Setup(1, Seed);
            ulong seedBefore = _app.RunSeed;
            Assert.IsNull(FindText(_app, "SkipButtonText"), "the old free-skip button must not exist in the HUD");
            Assert.IsNull(FindText(_app, "RestartButtonText"), "there is no instant restart button in the HUD any more");
            Assert.IsNotNull(_app.Hud.PauseButton);
            Assert.IsTrue(_app.Hud.PauseButton.Rect.gameObject.activeInHierarchy);
            Assert.AreEqual("PAUSE", _app.Hud.PauseButton.Label.text);

            SetHudButtons(_app, false);
            int cell = FirstCellWithThreshold(_app.Session.Level, 2);
            yield return PressCell(_app, cell);
            yield return WaitTapSettled(_app);
            Assert.AreEqual(1, _app.Session.TapsUsed);

            // The big bottom action PAUSE opens the pause panel; NEW RUN lives inside it.
            SetHudButtons(_app, true);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            Assert.AreEqual("NEW RUN", _app.Hud.OverlayTertiaryButton.Label.text);
            yield return PressPauseNewRunConfirmed(_app);
            yield return null;
            Assert.AreEqual(1, _app.RoundNumber, "NEW RUN restarts at round 1");
            Assert.AreEqual(0, _app.Session.TapsUsed);
            Assert.AreEqual(0, _app.Score);
            Assert.IsFalse(_app.Session.IsOver);
            Assert.IsNotNull(_app.Board);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.AreNotEqual(seedBefore, _app.RunSeed, "a fresh run gets a new random seed");
        }

        [UnityTest]
        public IEnumerator NewRunDuringCascade_IsSafe_AndLeavesCleanState()
        {
            int plainCell, burstCell;
            ulong seed = FindRichRound1Seed(out plainCell, out burstCell);
            yield return Setup(1, seed);
            BoomLevel cfg = _app.Session.Level;
            int target = -1;
            for (int c = 0; c < cfg.CellCount; c++)
            {
                if (cfg.Thresholds[c] == 1 && !IsOnHudButton(_app, c)) { target = c; break; }
            }
            Assert.GreaterOrEqual(target, 0, "no reachable 1-gem found");

            yield return PressCell(_app, target); // cascade is running now
            Assert.IsTrue(_app.IsBusy);
            _app.StartRunFromUi(); // same path as PAUSE -> NEW RUN, fired mid-cascade
            yield return null;
            yield return new WaitForSecondsRealtime(0.9f);

            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Session.TapsUsed);
            Assert.AreEqual(0, _app.Score);
            Assert.IsFalse(_app.IsBusy);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsNotNull(_app.Board);
            Assert.IsFalse(_app.Session.IsOver);
            Assert.AreEqual(cfg.CellCount, _app.Session.AliveCount);
        }

        [UnityTest]
        public IEnumerator ZoomAndPan_Work_AndTapsStayAccurateWhenZoomed()
        {
            yield return Setup(1, Seed);
            Assert.AreEqual(1f, _app.Zoom, 0.001f);
            Assert.AreEqual(Vector2.zero, _app.Pan);

            // Zoom in twice with the button (1.4^2 = 1.96), then once out (1.4).
            _app.PressAt(ButtonCenterToScreen(_app.Hud.ZoomInButton));
            yield return new WaitForSecondsRealtime(0.22f);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.ZoomInButton));
            yield return new WaitForSecondsRealtime(0.22f);
            Assert.Greater(_app.Zoom, 1.8f, "two zoom-in taps must zoom to about 1.96x");
            _app.PressAt(ButtonCenterToScreen(_app.Hud.ZoomOutButton));
            yield return new WaitForSecondsRealtime(0.22f);
            Assert.AreEqual(1.4f, _app.Zoom, 0.05f);

            // Dragging must pan the board, not tap anything.
            SetHudButtons(_app, false);
            Vector2 from = BoardLocalToScreen(_app, Vector2.zero);
            _app.DragFromTo(from, from + new Vector2(-160f, -90f));
            yield return null;
            Assert.AreEqual(0, _app.Session.TapsUsed, "a drag is a pan, never a tap");
            Assert.Greater(_app.Pan.sqrMagnitude, 1f, "dragging while zoomed must pan the board");

            // Tapping a gem while zoomed and panned still hits the right gem.
            BoomLevel cfg = _app.Session.Level;
            int cell = -1;
            for (int c = 0; c < cfg.CellCount; c++)
            {
                if (cfg.Thresholds[c] < 2) continue;
                BoomSession probe = new BoomSession(cfg);
                probe.Tap(c);
                if (!probe.IsSolved) { cell = c; break; }
            }
            Assert.GreaterOrEqual(cell, 0);
            int before = _app.Session.RemainingAt(cell);
            yield return PressCell(_app, cell);
            Assert.AreEqual(1, _app.Session.TapsUsed, "a tap on a zoomed, panned board must hit the gem under the finger");
            Assert.AreEqual(before - 1, _app.Session.RemainingAt(cell));
            yield return WaitTapSettled(_app);

            // Zooming all the way out returns to the fit view with no pan.
            SetHudButtons(_app, true);
            for (int i = 0; i < 4; i++)
            {
                _app.PressAt(ButtonCenterToScreen(_app.Hud.ZoomOutButton));
                yield return new WaitForSecondsRealtime(0.20f);
            }
            Assert.AreEqual(1f, _app.Zoom, 0.01f);
            Assert.AreEqual(Vector2.zero, _app.Pan, "zooming out to 1x snaps the pan back to the centre");

            // Dragging at 1x must not move the board (and must not tap either).
            SetHudButtons(_app, false);
            Vector2 again = BoardLocalToScreen(_app, Vector2.zero);
            _app.DragFromTo(again, again + new Vector2(120f, 60f));
            yield return null;
            Assert.AreEqual(Vector2.zero, _app.Pan, "at 1x the board is fitted and cannot be dragged around");
            Assert.AreEqual(1, _app.Session.TapsUsed);
        }

        [UnityTest]
        public IEnumerator AllRounds_BuildWithRandomShapes_AndAcceptATap()
        {
            yield return Setup(1, Seed);
            SetHudButtons(_app, false);
            int lastSize = 0;
            for (int round = 1; round <= 20; round++)
            {
                _app.LoadRound(round);
                yield return null;
                Assert.AreEqual(round, _app.RoundNumber);
                BoomLevel cfg = _app.Session.Level;
                LevelGenerator.Tier tier = LevelGenerator.GetTier(round);
                Assert.GreaterOrEqual(cfg.CellCount, tier.MinCells, "size range, round " + round);
                Assert.LessOrEqual(cfg.CellCount, tier.MaxCells, "size range, round " + round);
                Assert.IsTrue(cfg.Shape.IsConnected, "connected shape, round " + round);
                Assert.AreEqual(cfg.CellCount, _app.Board.CellCount, "the view builds every cell of the silhouette, round " + round);
                Assert.AreEqual(cfg.CellCount, cfg.Thresholds.Length);
                Assert.Greater(cfg.TapBudget, 0);
                Assert.LessOrEqual(cfg.CellCount, LevelGenerator.MaxBoardCells);
                if (round <= 2)
                {
                    Assert.AreEqual(19, cfg.CellCount, "first two boards are 19 cells");
                    Assert.AreEqual(0, cfg.BombCount);
                    Assert.AreEqual(0, cfg.StoneCount);
                }
                if (round == 3) Assert.GreaterOrEqual(cfg.CellCount, 22, "round 3 boards are already bigger than round 1");
                lastSize = cfg.CellCount;

                string special = FindText(_app, "SpecialRule").text;
                if (round <= 2) Assert.AreEqual(string.Empty, special, "round " + round + " has no specials");
                else Assert.IsTrue(special.Contains("bomb"), "round " + round + " shows the bomb line: " + special);
                if (round >= 5) Assert.IsTrue(special.Contains("stone"), "round " + round + " shows the stone line");
                if (round <= 2) Assert.IsFalse(special.Contains("stone"), "no stones before round 5");

                int cell = 0;
                while (_app.Session.RemainingAt(cell) <= 0) cell++;
                yield return PressCell(_app, cell);
                Assert.AreEqual(1, _app.Session.TapsUsed, "round " + round);
                yield return WaitTapSettled(_app);
            }
            Assert.GreaterOrEqual(lastSize, 36, "late boards are big (36+ cells)");
        }

        // ------------------------------------------------------------------ alpha: menus, pause, profile

        [UnityTest]
        public IEnumerator Menu_Navigation_HowTo_Settings_Sound_Reset_AndPlay()
        {
            yield return EnsureApp();
            _app.ResetBestForTests();
            _app.ShowMainMenu();
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.IsTrue(_app.Menu.Visible);
            Assert.IsTrue(_app.Menu.gameObject.activeSelf);
            Assert.IsFalse(_app.Hud.gameObject.activeSelf, "the HUD is hidden behind the main menu");
            Assert.IsFalse(_app.OverlayVisible);
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);
            Assert.IsTrue(_app.Menu.PlayButton.Rect.gameObject.activeInHierarchy);
            Assert.AreEqual("CHAIN", FindText(_app, "TitleBoom").text);
            Assert.AreEqual("OKU", FindText(_app, "TitleChain").text);
            Assert.AreEqual("0", FindText(_app, "MenuBestScoreValue").text);
            Assert.AreEqual("0", FindText(_app, "MenuBestLevelValue").text);
            Assert.AreEqual("0", FindText(_app, "MenuRunsValue").text);

            // HOW TO PLAY card.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.HowToButton));
            yield return new WaitForSecondsRealtime(0.28f); // let the card pop in
            Assert.AreEqual(BoomMenu.MenuPage.HowTo, _app.Menu.Page);
            Assert.IsTrue(_app.Menu.HowToCloseButton.Rect.gameObject.activeInHierarchy);
            Assert.AreEqual("HOW TO PLAY", FindText(_app, "HowToTitle").text);
            Assert.IsTrue(FindText(_app, "HowToHead3").text.Contains("×2"), "bomb row explains the ×2");
            Assert.IsTrue(FindText(_app, "HowToSub5").text.Contains("STREAK"));
            // Taps on coordinates of the main-page buttons do nothing while the card is open.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PlayButton));
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen, "PLAY behind the how-to card must not start a game");
            Assert.AreEqual(BoomMenu.MenuPage.HowTo, _app.Menu.Page);
            // GOT IT closes the card.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.HowToCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);
            Assert.IsFalse(_app.Menu.HowToCloseButton.Rect.gameObject.activeInHierarchy);

            // SETTINGS: sound toggle and the two-step reset progress.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.SettingsButton));
            yield return new WaitForSecondsRealtime(0.28f);
            Assert.AreEqual(BoomMenu.MenuPage.Settings, _app.Menu.Page);
            Assert.IsTrue(_app.SoundOn);
            Assert.IsFalse(_app.AudioMuted);
            Assert.AreEqual("ON", _app.Menu.SoundButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.SoundButton));
            yield return null;
            Assert.IsFalse(_app.SoundOn, "tapping the sound toggle switches it off");
            Assert.IsTrue(_app.AudioMuted, "audio helper is muted with the setting");
            Assert.AreEqual("OFF", _app.Menu.SoundButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.SoundButton));
            yield return null;
            Assert.IsTrue(_app.SoundOn);
            Assert.IsFalse(_app.AudioMuted);
            Assert.AreEqual("ON", _app.Menu.SoundButton.Label.text);

            // EFFECTS: FULL -> LITE rebuilds the canvas (calmer effects), stays in SETTINGS and toggles back.
            Assert.AreEqual("FULL", _app.Menu.EffectsButton.Label.text);
            _app.Telemetry.ClearMemory();
            _app.PressAt(ButtonCenterToScreen(_app.Menu.EffectsButton));
            yield return new WaitForSecondsRealtime(0.30f);
            Assert.IsTrue(_app.ReduceEffectsOn, "LITE effects enabled");
            Assert.IsTrue(BoomSettings.ReduceEffects, "LITE mode is live");
            Assert.AreEqual("LITE", _app.Menu.EffectsButton.Label.text);
            Assert.AreEqual(BoomMenu.MenuPage.Settings, _app.Menu.Page);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"effects\"") && e.Contains("\"lite\":true")), "effects toggle logged");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.EffectsButton));
            yield return new WaitForSecondsRealtime(0.30f);
            Assert.IsFalse(_app.ReduceEffectsOn, "FULL effects restored");
            Assert.IsFalse(BoomSettings.ReduceEffects);
            Assert.AreEqual("FULL", _app.Menu.EffectsButton.Label.text);
            Assert.AreEqual(BoomMenu.MenuPage.Settings, _app.Menu.Page);

            Assert.AreEqual("RESET PROGRESS", _app.Menu.ResetButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ResetButton));
            yield return null;
            Assert.IsTrue(_app.Menu.ResetConfirm, "first press only asks for confirmation");
            Assert.AreEqual("TAP AGAIN TO CONFIRM", _app.Menu.ResetButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ResetButton));
            yield return null;
            Assert.IsFalse(_app.Menu.ResetConfirm);
            Assert.AreEqual("RESET PROGRESS", _app.Menu.ResetButton.Label.text);

            // EXPORT STATS gives label feedback and logs the action (the folder is only opened outside batch mode).
            Assert.AreEqual("EXPORT STATS", _app.Menu.ExportButton.Label.text);
            _app.Telemetry.ClearMemory();
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ExportButton));
            yield return null;
            Assert.AreEqual("OPENED STATS FOLDER", _app.Menu.ExportButton.Label.text);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"stats_open\"")), "stats_open event is logged");

            _app.PressAt(ButtonCenterToScreen(_app.Menu.SettingsCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.SettingsButton));
            yield return null;
            Assert.AreEqual("EXPORT STATS", _app.Menu.ExportButton.Label.text, "the export label resets when settings reopen");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.SettingsCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);

            // Escape closes a page too, and does nothing on the main page.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.HowToButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.HowTo, _app.Menu.Page);
            _app.PressEscapeForTests();
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);
            _app.PressEscapeForTests();
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);

            // PLAY starts a fresh run on the game screen.
            ulong seedBefore = _app.RunSeed;
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PlayButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsFalse(_app.Menu.Visible);
            Assert.IsFalse(_app.Menu.gameObject.activeSelf);
            Assert.IsTrue(_app.Hud.gameObject.activeSelf, "the HUD comes back with the run");
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(0, _app.Streak);
            Assert.IsNotNull(_app.Board);
            Assert.IsFalse(_app.Session.IsOver);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.AreNotEqual(seedBefore, _app.RunSeed, "PLAY starts a new random run");
        }

        [UnityTest]
        public IEnumerator Pause_Overlay_BlocksTaps_Resume_Sound_NewRun_And_MainMenu()
        {
            yield return Setup(1, Seed);
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            int cell = FirstCellWithThreshold(_app.Session.Level, 2);
            Assert.GreaterOrEqual(cell, 0);

            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            Assert.IsTrue(_app.Paused);
            Assert.AreEqual("PAUSED", FindText(_app, "PanelTitle").text);
            Assert.AreEqual("RESUME", _app.Hud.OverlayButton.Label.text);
            Assert.AreEqual("NEW RUN", _app.Hud.OverlayTertiaryButton.Label.text);
            Assert.AreEqual("MAIN MENU", _app.Hud.OverlaySecondaryButton.Label.text);
            Assert.AreEqual("SOUND: ON", _app.Hud.OverlaySoundButton.Label.text);
            Assert.AreEqual("Level 1   •   Score 0", FindText(_app, "PanelLine1").text);
            Assert.AreEqual("BEST 0", FindText(_app, "PanelLine2").text);
            Assert.AreEqual("Rescues left: 3 of 3", FindText(_app, "PanelScore").text);
            Assert.IsTrue(_app.Hud.OverlayTertiaryButton.Rect.gameObject.activeInHierarchy);
            Assert.IsTrue(_app.Hud.OverlaySoundButton.Rect.gameObject.activeInHierarchy);

            // Board taps are ignored while paused. In the tiny 640x480 test canvas the pause panel
            // covers most of the board, so press a gem that is not under one of the overlay buttons.
            SetHudButtons(_app, false);
            for (int c = 0; c < _app.Session.CellCount; c++)
            {
                if (_app.Session.RemainingAt(c) <= 0) continue;
                Vector2 spot = CellToScreen(_app, c);
                if (IsOnOverlayButton(_app, spot)) continue;
                _app.PressAt(spot);
                yield return null;
                Assert.AreEqual(0, _app.Session.TapsUsed, "taps on the board are ignored while paused");
                break;
            }
            Assert.IsTrue(_app.Paused, "the pause panel stays open");

            // The sound toggle on the pause panel works too.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySoundButton));
            yield return null;
            Assert.IsFalse(_app.SoundOn);
            Assert.IsTrue(_app.AudioMuted);
            Assert.AreEqual("SOUND: OFF", _app.Hud.OverlaySoundButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySoundButton));
            yield return null;
            Assert.IsTrue(_app.SoundOn);
            Assert.AreEqual("SOUND: ON", _app.Hud.OverlaySoundButton.Label.text);

            // RESUME returns to the board and taps work again.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsFalse(_app.Paused);
            _app.PressAt(CellToScreen(_app, cell));
            yield return null;
            Assert.AreEqual(1, _app.Session.TapsUsed, "taps work again after RESUME");

            // Pause again (re-enable the button, which the tile-tap helper hid) and press NEW RUN.
            _app.Hud.PauseButton.Rect.gameObject.SetActive(true);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.IsTrue(_app.Paused);
            int rescues = _app.RescuesUsed;
            yield return PressPauseNewRunConfirmed(_app);
            yield return null;
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsFalse(_app.Paused);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Session.TapsUsed, "NEW RUN from the pause panel restarts the run");
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(rescues, _app.RescuesUsed);

            // Pause -> MAIN MENU leaves the run.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton));
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.IsTrue(_app.Menu.Visible);
            Assert.IsFalse(_app.Hud.gameObject.activeSelf);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsNull(_app.Board, "leaving to the main menu destroys the board");

            // Escape pauses and resumes a run.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PlayButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            _app.PressEscapeForTests();
            yield return null;
            Assert.IsTrue(_app.Paused);
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            _app.PressEscapeForTests();
            yield return null;
            Assert.IsFalse(_app.Paused);
            Assert.IsFalse(_app.OverlayVisible);
        }

        [UnityTest]
        public IEnumerator GameOver_MainMenu_ShowsProfileStats_AndResetProgressClearsThem()
        {
            yield return Setup(1, Seed);
            BoomLevel cfg1 = LevelGenerator.Generate(Seed, 1);
            BoomSession sim1 = new BoomSession(cfg1);
            int pts1, bonus1, chain1;
            ReplayPlanWithChain(sim1, out pts1, out bonus1, out chain1);

            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            yield return WaitForRound(_app, 2);
            Assert.AreEqual(pts1, _app.CommittedScore);
            Assert.AreEqual(2, _app.BestLevel, "reaching level 2 updates the best level");
            Assert.AreEqual(1, _app.BoardsCleared);
            Assert.AreEqual(chain1, _app.BestChain, "best chain of the run matches the replay");
            Assert.Greater(chain1, 0);
            Assert.AreEqual(3, _app.RescuesLeft);

            // Fail round 2 on purpose, decline the rescue -> game over panel.
            BoomLevel cfg2 = LevelGenerator.Generate(Seed, 2);
            List<int> waste = WasteSequence(cfg2, cfg2.TapBudget);
            Assert.AreEqual(cfg2.TapBudget, waste.Count, "the board must allow wasting the whole budget");
            foreach (int c in waste) yield return PressCell(_app, c);
            yield return WaitOverlay(_app);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton)); // END RUN
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind);
            Assert.AreEqual("MAIN MENU", _app.Hud.OverlaySecondaryButton.Label.text);
            Assert.IsTrue(_app.Hud.OverlaySecondaryButton.Rect.gameObject.activeInHierarchy);
            Assert.IsTrue(FindText(_app, "PanelScore").text.Contains("Reached level 2"));
            Assert.IsTrue(FindText(_app, "PanelScore").text.Contains("1 board cleared"), "panel score: " + FindText(_app, "PanelScore").text);
            Assert.IsTrue(FindText(_app, "PanelLine2").text.Contains("NEW BEST!"));
            Assert.AreEqual(1, _app.GamesPlayed, "a finished run counts as a game");
            Assert.AreEqual(pts1, _app.Best);
            Assert.AreEqual(2, _app.BestLevel);

            // MAIN MENU on the game-over panel: profile stats are shown on the title screen.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton));
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.IsTrue(_app.Menu.Visible);
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);
            Assert.AreEqual(pts1.ToString(), FindText(_app, "MenuBestScoreValue").text);
            Assert.AreEqual("2", FindText(_app, "MenuBestLevelValue").text);
            Assert.AreEqual("1", FindText(_app, "MenuRunsValue").text);

            // Settings -> reset progress (two presses) clears the profile.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.SettingsButton));
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ResetButton));
            yield return null;
            Assert.AreEqual(pts1.ToString(), FindText(_app, "MenuBestScoreValue").text, "one press must not reset anything yet");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ResetButton));
            yield return null;
            Assert.AreEqual("0", FindText(_app, "MenuBestScoreValue").text);
            Assert.AreEqual("0", FindText(_app, "MenuBestLevelValue").text);
            Assert.AreEqual("0", FindText(_app, "MenuRunsValue").text);
            Assert.AreEqual(0, _app.Best);
            Assert.AreEqual(0, _app.BestLevel);
            Assert.AreEqual(0, _app.GamesPlayed);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.SettingsCloseButton));
            yield return null;

            // A new run from the menu starts clean, with the cleared best in the HUD.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PlayButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.AreEqual(0, _app.Best);
            Assert.AreEqual("0", FindText(_app, "BestValue").text);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(0, _app.RescuesUsed);
            Assert.AreEqual(3, _app.RescuesLeft);
            Assert.AreEqual("LEVEL 1", FindText(_app, "Level").text);
            Assert.IsFalse(_app.OverlayVisible);
        }

        // ------------------------------------------------------------------ guided tutorial + playtest log

        [UnityTest]
        public IEnumerator Tutorial_FirstPlay_GuidesThreeSteps_ThenContinuesNormalRun()
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.SetTutorialDoneForTests(false);
            _app.Telemetry.ClearMemory();
            _app.ShowMainMenu();
            yield return null;

            _app.PressAt(ButtonCenterToScreen(_app.Menu.PlayButton)); // first PLAY of a fresh profile -> tutorial run
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.TutorialActive, "first PLAY starts the guided tutorial");
            Assert.AreEqual(0, _app.TutorialStep);
            int target = LevelGenerator.TutorialTargetCell;
            Assert.AreEqual(target, _app.TutorialTarget);
            Assert.AreSame(HexShape.ForRadius(2), _app.Level.Shape, "the tutorial board is the classic 19-cell hexagon");
            Assert.AreEqual(19, _app.Level.CellCount);
            Assert.IsTrue(_app.Hud.TutorialCardVisible);
            Assert.AreEqual("TAP THE GEM", FindText(_app, "TutorialTitle").text);
            Assert.AreEqual("Every tap lowers its number by 1", FindText(_app, "TutorialSub").text);
            Assert.IsTrue(_app.Hud.TutorialSkipButton.Rect.gameObject.activeInHierarchy);
            Assert.AreEqual(2, _app.Session.RemainingAt(target));

            // The regular HUD helpers (hint, zoom) are ignored during the tutorial.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.HintButton));
            _app.PressAt(ButtonCenterToScreen(_app.Hud.ZoomInButton));
            yield return null;
            Assert.AreEqual(1, _app.RoundNumber, "the round does not advance during the tutorial");
            Assert.AreEqual(0, _app.Session.TapsUsed);
            Assert.AreEqual(1f, _app.Zoom, 0.001f);
            Assert.AreEqual(string.Empty, FindText(_app, "HintText").text);

            // Taps on other gems are ignored (the arrow just wiggles): nothing is consumed.
            SetHudButtons(_app, false);
            int other = target == 0 ? 1 : 0;
            yield return PressCell(_app, other);
            Assert.AreEqual(0, _app.Session.TapsUsed, "only the highlighted gem reacts during the tutorial");
            Assert.AreEqual(0, _app.TutorialStep);
            Assert.AreEqual(2, _app.Session.RemainingAt(target));

            // Step 1: the first tap lowers the 2-gem to 1 and the card asks for a second tap.
            yield return PressCell(_app, target);
            Assert.AreEqual(1, _app.Session.TapsUsed);
            Assert.AreEqual(1, _app.Session.RemainingAt(target));
            Assert.AreEqual(1, _app.TutorialStep);
            Assert.IsTrue(_app.TutorialActive);
            Assert.AreEqual("TAP IT AGAIN", FindText(_app, "TutorialTitle").text);
            Assert.AreEqual("At 0 it bursts and hits every neighbour by 1", FindText(_app, "TutorialSub").text);

            // Another gem is still ignored while the arrow points at the highlighted one.
            yield return PressCell(_app, other);
            Assert.AreEqual(1, _app.Session.TapsUsed);

            // Step 2: the second tap bursts the gem into a 19-gem chain that clears the board.
            yield return PressCell(_app, target);
            Assert.AreEqual(2, _app.Session.TapsUsed);
            Assert.AreEqual(2, _app.TutorialStep);
            Assert.IsTrue(_app.IsBusy, "the chain reaction is playing");
            Assert.AreEqual("CHAIN REACTION!", FindText(_app, "TutorialTitle").text);
            Assert.IsFalse(_app.Hud.TutorialSkipButton.Rect.gameObject.activeInHierarchy, "no skip while the chain plays");
            int score1 = _app.Score;
            Assert.Greater(score1, 0);

            // When the next board drops, the tutorial is done and the SAME run continues.
            yield return WaitForRound(_app, 2);
            Assert.IsFalse(_app.TutorialActive);
            Assert.IsTrue(_app.TutorialDone);
            Assert.IsFalse(_app.Hud.TutorialCardVisible);
            Assert.AreEqual(0, _app.Session.TapsUsed);
            Assert.AreEqual(score1, _app.CommittedScore, "tutorial board points were banked");
            Assert.AreEqual(1, _app.Streak, "clearing the tutorial board starts the streak");
            Assert.AreEqual(19, _app.BestChain, "the tutorial chain bursts 19 gems in one tap");
            Assert.AreEqual("LEVEL 2", FindText(_app, "Level").text);

            string[] log = _app.Telemetry.Events;
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"tutorial_start\"")), "tutorial_start logged");
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"tutorial_step\"") && e.Contains("\"step\":2")), "tutorial_step 2 logged");
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"tutorial_done\"")), "tutorial_done logged");
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"run_start\"") && e.Contains("\"tutorial\":true")), "tutorial run_start logged");
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"board_clear\"") && e.Contains("\"round\":1")), "board_clear logged");
            StringAssert.StartsWith("Tap a gem to hit it", FindText(_app, "Rule1").text, "the first run keeps the rules card");

            // The next NEW RUN (PAUSE -> NEW RUN) is a normal run: the tutorial never comes back and
            // the top card switches from the static rules to the live rank / pace info.
            SetHudButtons(_app, true);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            // The tutorial run is never saved, so there is nothing to discard: NEW RUN starts at once.
            Assert.IsFalse(_app.SavedRunAvailable);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayTertiaryButton)); // NEW RUN
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible, "a tutorial run has no saved run, so no discard confirmation is needed");
            yield return null;
            Assert.IsFalse(_app.TutorialActive, "tutorial is not repeated");
            Assert.IsFalse(_app.Hud.TutorialCardVisible);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.IsTrue(_app.TutorialDone);
            StringAssert.StartsWith("NEXT RANK", FindText(_app, "Rule1").text, "returning runs show the live rank target");
        }

        [UnityTest]
        public IEnumerator Tutorial_SkipButton_StartsNormalRun_AndLaterRunsSkipTheTutorial()
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.SetTutorialDoneForTests(false);
            _app.Telemetry.ClearMemory();
            _app.ShowMainMenu();
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PlayButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.TutorialActive);
            Assert.AreEqual(1, _app.RoundNumber);

            _app.PressAt(ButtonCenterToScreen(_app.Hud.TutorialSkipButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsFalse(_app.TutorialActive, "skipping leaves the tutorial");
            Assert.IsTrue(_app.TutorialDone);
            Assert.IsFalse(_app.Hud.TutorialCardVisible);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Session.TapsUsed);
            Assert.AreEqual(0, _app.Score);
            Assert.IsNotNull(_app.Board);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"tutorial_skip\"")), "tutorial_skip logged");

            // A new run from PAUSE now starts a normal game (after the discard confirm).
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            yield return PressPauseNewRunConfirmed(_app);
            yield return null;
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsFalse(_app.TutorialActive, "the tutorial is not repeated after it was skipped");
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(0, _app.Session.TapsUsed);
        }

        [UnityTest]
        public IEnumerator Telemetry_RecordsRescueFlow_RunEnd_AndSerializesFields()
        {
            // Kv builds a JSON fragment with escaped strings, invariant numbers and booleans.
            Assert.AreEqual("\"a\":\"x\\\"y\",\"n\":5,\"f\":1.5,\"b\":true", BoomTelemetry.Kv("a", "x\"y", "n", 5, "f", 1.5f, "b", true));

            yield return Setup(1, Seed);
            SetHudButtons(_app, false);
            _app.Telemetry.ClearMemory();
            _app.NewRun(Seed, 1); // fresh run_start + board_start for this log window
            yield return null;
            BoomLevel cfg = _app.Session.Level;

            // Fail the board on purpose -> rescue offered, ad watched, rescue granted.
            List<int> waste = WasteSequence(cfg, cfg.TapBudget);
            foreach (int c in waste) yield return PressCell(_app, c);
            yield return WaitOverlay(_app);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return WaitAdAndRescue(_app);
            Assert.AreEqual(1, _app.RescuesUsed);

            // Waste the rescue taps too -> second rescue offered, decline it -> game over.
            yield return WasteLive(_app, cfg.RescueTaps);
            Assert.IsTrue(_app.Session.IsFailed, "the rescue taps are not enough when they are wasted");
            yield return WaitOverlay(_app);
            Assert.AreEqual(BoomHud.OverlayKind.Rescue, _app.OverlayKind);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton)); // END RUN
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind);

            string[] log = _app.Telemetry.Events;
            Assert.Greater(log.Length, 8, "the log window should hold the whole flow");
            foreach (string line in log)
            {
                Assert.IsTrue(line.StartsWith("{") && line.EndsWith("}"), "every event is a JSON object: " + line);
                Assert.IsTrue(line.Contains("\"t\":\"") && line.Contains("\"e\":\""), "every event has a timestamp and a name: " + line);
            }
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"run_start\"")), "run_start");
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"board_start\"") && e.Contains("\"cells\":" + cfg.CellCount)), "board_start with cell count");
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"board_fail\"") && e.Contains("\"pending_lost\":0")), "board_fail");
            Assert.AreEqual(2, log.Count(e => e.Contains("\"e\":\"rescue_offer\"")), "two rescue offers (1/2 and 2/2)");
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"rescue_ad\"")), "rescue_ad");
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"rescue_grant\"") && e.Contains("\"taps_granted\":" + cfg.RescueTaps)), "rescue_grant");
            Assert.IsTrue(log.Any(e => e.Contains("\"e\":\"rescue_decline\"")), "rescue_decline");
            string runEnd = log.FirstOrDefault(e => e.Contains("\"e\":\"run_end\""));
            Assert.IsNotNull(runEnd, "run_end logged");
            Assert.IsTrue(runEnd.Contains("\"cause\":\"end_run\""), "run_end cause: " + runEnd);
            Assert.IsTrue(runEnd.Contains("\"score\":0"), "run_end score: " + runEnd);
            Assert.IsTrue(runEnd.Contains("\"round\":1"), "run_end round: " + runEnd);
            Assert.IsTrue(runEnd.Contains("\"tutorial_run\":false"), "run_end tutorial flag: " + runEnd);
            Assert.IsTrue(runEnd.Contains("\"rescues_offered\":2"), "run_end rescue offers: " + runEnd);
        }

        [UnityTest]
        public IEnumerator PinchZoom_TwoFingerPan_And_FocusLossAutoPause_Work()
        {
            yield return Setup(1, Seed);
            SetHudButtons(_app, false);
            Assert.AreEqual(1f, _app.Zoom, 0.001f);

            // Two fingers spreading apart (distance x2) zoom in; no tap is produced.
            _app.PinchForTests(new Vector2(200f, 200f), new Vector2(400f, 200f), new Vector2(100f, 200f), new Vector2(500f, 200f));
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.Greater(_app.Zoom, 1.8f, "pinching out zooms in");
            Assert.LessOrEqual(_app.Zoom, BoomApp.MaxZoom + 0.001f);
            Assert.AreEqual(0, _app.Session.TapsUsed, "a pinch never taps");

            // Two-finger drag (midpoint moves right and down, distance grows a bit): pan + more zoom.
            Vector2 mid = new Vector2(300f, 250f);
            Vector2 mid2 = new Vector2(420f, 280f);
            _app.PinchForTests(mid + new Vector2(-80f, 0f), mid + new Vector2(80f, 0f),
                mid2 + new Vector2(-100f, 0f), mid2 + new Vector2(100f, 0f));
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.Greater(_app.Zoom, 2.0f);
            Assert.Greater(_app.Pan.x, 10f, "a two-finger drag pans the zoomed board");
            Assert.Greater(_app.Pan.y, 1f, "vertical two-finger drag pans too");

            // Zooming below 1x clamps to the fit view and snaps the pan back to the centre.
            _app.PinchForTests(new Vector2(-150f, 200f), new Vector2(150f, 200f), new Vector2(-40f, 200f), new Vector2(40f, 200f));
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.AreEqual(1f, _app.Zoom, 0.01f);
            Assert.AreEqual(Vector2.zero, _app.Pan, "zooming out to 1x resets the pan");
            Assert.AreEqual(0, _app.Session.TapsUsed);

            // Losing focus during a live run auto-pauses it (and does not resume on its own).
            _app.NotifyFocusLostForTests();
            yield return null;
            Assert.IsTrue(_app.Paused, "losing focus pauses the run");
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            Assert.AreEqual("PAUSED", FindText(_app, "PanelTitle").text);
            Assert.AreEqual(0, _app.Session.TapsUsed);

            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton)); // RESUME
            yield return null;
            Assert.IsFalse(_app.Paused);
            Assert.IsFalse(_app.OverlayVisible);

            // Focus loss while a dialog is already open must not stack another pause or reset it.
            _app.NotifyFocusLostForTests();
            yield return null;
            Assert.IsTrue(_app.Paused);
            _app.NotifyFocusLostForTests();
            yield return null;
            Assert.IsTrue(_app.Paused);
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);

            // Losing focus in the menu or while an ad plays does nothing.
            _app.ShowMainMenu();
            yield return null;
            _app.NotifyFocusLostForTests();
            yield return null;
            Assert.IsFalse(_app.OverlayVisible, "focus loss in the menu does not open a dialog");
        }

        [UnityTest]
        public IEnumerator Layout_TextsFitSlots_AndUseARealFont()
        {
            yield return Setup(5, Seed);
            foreach (Text t in _app.GetComponentsInChildren<Text>(true))
            {
                Assert.IsNotNull(t.font, "text has no font: " + t.name);
            }

            Text rule1 = FindText(_app, "Rule1");
            Text rule2 = FindText(_app, "Rule2");
            Text score = FindText(_app, "Score");
            Text special = FindText(_app, "SpecialRule");
            Assert.IsNotNull(rule1); Assert.IsNotNull(rule2); Assert.IsNotNull(score); Assert.IsNotNull(special);
            // Returning-run info card (Setup(5) is a normal run, so it shows rank + pace, not the rules).
            StringAssert.Contains("NEXT RANK", rule1.text);
            StringAssert.Contains("SPARK AT 400", rule1.text);
            StringAssert.Contains("BEST RUN PACE", rule2.text);
            Assert.LessOrEqual(rule1.preferredWidth, 960f, "info line 1 overflows: " + rule1.text);
            Assert.LessOrEqual(rule2.preferredWidth, 960f, "info line 2 overflows: " + rule2.text);
            _app.Hud.SetInfoLines("NEXT RANK  \u2022  GRANDMASTER AT 16,000  (12,345 TO GO)",
                "VS BEST RUN  \u2022  \u2212123,456 BEHIND", false);
            Assert.LessOrEqual(rule1.preferredWidth, 960f, "worst-case info line 1 overflows: " + rule1.text);
            Assert.LessOrEqual(rule2.preferredWidth, 960f, "worst-case info line 2 overflows: " + rule2.text);
            _app.Hud.SetInfoLines("BEST RUN PACE  \u2022  SET IT WITH YOUR FIRST CLEAR",
                "VS BEST RUN  \u2022  +1,234,560 AHEAD", true);
            Assert.LessOrEqual(rule1.preferredWidth, 960f, "starter pace line overflows: " + rule1.text);
            Assert.LessOrEqual(rule2.preferredWidth, 960f, "ahead pace line overflows: " + rule2.text);
            Assert.AreEqual(BoomPalette.Gold, rule2.color, "an ahead pace line is highlighted gold");
            // Classic rules (used during the tutorial run) must fit too.
            _app.Hud.SetInfoLines("Tap a gem to hit it. At 0 it bursts and hits every neighbour by 1.",
                "Clear each board before its taps run out  \u2022  clean clears build your streak", false);
            Assert.LessOrEqual(rule1.preferredWidth, 960f, "classic rule line 1 overflows: " + rule1.text);
            Assert.LessOrEqual(rule2.preferredWidth, 960f, "classic rule line 2 overflows: " + rule2.text);
            Assert.IsTrue(special.text.Length > 0);
            Assert.LessOrEqual(special.preferredWidth, 1040f, "special rule line overflows: " + special.preferredWidth);
            CheckFits(_app.Hud.PauseButton.Label, 380f, "PAUSE label");
            _app.Hud.SetHintState(true, 3);
            CheckFits(_app.Hud.HintButton.Label, 380f, "HINT ×3 label");
            _app.Hud.SetHintState(true, 0);
            CheckFits(_app.Hud.HintButton.Label, 380f, "HINT • AD label");
            _app.Hud.SetHintState(false, 0);
            CheckFits(_app.Hud.HintButton.Label, 380f, "NO HINTS label");
            _app.Hud.SetHintState(true, _app.HintsLeft);

            // Longest score line: big score plus streak (the multiplier display is capped at ×5).
            _app.Hud.SetScore(1234560, 9);
            Assert.LessOrEqual(score.preferredWidth, 1010f, "score + streak line overflows: " + score.text);
            StringAssert.EndsWith("STREAK ×5", score.text, "streak multiplier display is capped at ×5");
            _app.Hud.SetScore(1234560, 3);
            StringAssert.EndsWith("STREAK ×4", score.text);
            _app.Hud.SetScore(1234560, 0);
            Assert.AreEqual("SCORE 1234560", score.text);

            // Hint line on a big board.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.HintButton));
            yield return null;
            Text hint = FindText(_app, "HintText");
            Assert.IsTrue(hint.text.StartsWith("HINT"));
            Assert.LessOrEqual(hint.preferredWidth, 1010f, "hint text overflows: " + hint.text);

            // Overlay lines: rescue and game over (driven directly through the HUD for layout only).
            _app.Hud.ShowRescue(34, 42, 12, 1234560, 8, "Rescue 1 / 2");
            yield return null;
            Assert.LessOrEqual(FindText(_app, "PanelLine1").preferredWidth, 800f);
            Assert.LessOrEqual(FindText(_app, "PanelLine2").preferredWidth, 800f);
            Assert.LessOrEqual(FindText(_app, "PanelScore").preferredWidth, 800f);
            Assert.LessOrEqual(_app.Hud.OverlayButton.Label.preferredWidth, 600f, "rescue primary label overflows");
            Assert.LessOrEqual(_app.Hud.OverlaySecondaryButton.Label.preferredWidth, 600f);

            _app.Hud.ShowGameOver(1234560, 1234560, true, 24, 23, 46, null, 0, null, ChainRank.Line(1234560), ChainRank.Progress(1234560));
            yield return null;
            CheckFits(FindText(_app, "PanelLine1"), 800f, "big final score");
            CheckFits(FindText(_app, "PanelLine2"), 800f, "best line");
            CheckFits(FindText(_app, "PanelScore"), 800f, "game over stats line");
            CheckFits(FindText(_app, "PanelRank"), 880f, "game over rank line");
            CheckFits(_app.Hud.OverlayButton.Label, 600f, "PLAY AGAIN label");
            CheckFits(_app.Hud.OverlaySecondaryButton.Label, 600f, "game over MAIN MENU label");
            _app.Hud.ShowGameOver(1234560, 1234560, true, 24, 23, 46, null, 0, null, ChainRank.Line(65000), ChainRank.Progress(65000));
            yield return null;
            CheckFits(FindText(_app, "PanelRank"), 880f, "top rank line");
            _app.Hud.ShowGameOver(1234560, 1234560, true, 24, 23, 46);
            yield return null;

            // Game over with REPLAY + SHARE + MAIN MENU, and the Daily variants.
            _app.Hud.ShowGameOver(1234560, 1234560, true, 24, 23, 46, null, 46);
            yield return null;
            CheckFits(_app.Hud.OverlayTertiaryButton.Label, 180f, "REPLAY xN label");
            CheckFits(_app.Hud.OverlayShareButton.Label, 180f, "SHARE small label");
            CheckFits(_app.Hud.OverlaySecondaryButton.Label, 180f, "MAIN MENU small label");
            _app.Hud.ShowGameOver(1234560, 1234560, true, 24, 23, 46, "DAILY DONE", 0, "NEXT TRY  •  2 LEFT");
            yield return null;
            CheckFits(FindText(_app, "PanelTitle"), 800f, "DAILY DONE title");
            CheckFits(_app.Hud.OverlayButton.Label, 600f, "NEXT TRY label");
            _app.Hud.ShowGameOver(1234560, 1234560, true, 24, 23, 46, "DAILY DONE", 0, "PLAY ENDLESS");
            yield return null;
            CheckFits(_app.Hud.OverlayButton.Label, 600f, "PLAY ENDLESS label");

            // Puzzle result panel: solved (with share / next puzzle / last puzzle) and failed.
            _app.Hud.ShowPuzzleResult(11, true, 3, 3, true, 58, 58, 72, 86, 36, 36, false);
            yield return null;
            Assert.IsTrue(_app.Hud.PuzzleResultSolved);
            Assert.AreEqual(3, _app.Hud.PuzzleResultEarnedStars);
            CheckFits(FindText(_app, "PanelTitle"), 800f, "puzzle cleared title");
            CheckFits(FindText(_app, "PanelLine1"), 800f, "puzzle taps line");
            CheckFits(FindText(_app, "PanelLine2"), 840f, "puzzle thresholds line");
            CheckFits(FindText(_app, "PanelScore"), 840f, "puzzle best line");
            CheckFits(FindText(_app, "PanelRank"), 880f, "puzzle total stars line");
            CheckFits(_app.Hud.OverlayButton.Label, 600f, "BACK TO PUZZLES label");
            CheckFits(_app.Hud.OverlayShareButton.Label, 180f, "puzzle SHARE label");
            CheckFits(_app.Hud.OverlaySecondaryButton.Label, 320f, "puzzle MAIN MENU label");
            Assert.AreEqual("BACK TO PUZZLES", _app.Hud.OverlayButton.Label.text);
            Assert.AreEqual("MAIN MENU", _app.Hud.OverlaySecondaryButton.Label.text);
            _app.Hud.ShowPuzzleResult(11, true, 2, 3, false, 123, 58, 72, 86, 35, 36, true);
            yield return null;
            CheckFits(FindText(_app, "PanelLine1"), 800f, "puzzle taps line (long)");
            CheckFits(_app.Hud.OverlayButton.Label, 600f, "NEXT PUZZLE label");
            Assert.AreEqual("NEXT PUZZLE", _app.Hud.OverlayButton.Label.text);
            Assert.AreEqual("PUZZLES", _app.Hud.OverlaySecondaryButton.Label.text);
            _app.Hud.ShowPuzzleResult(5, false, 0, 2, false, 86, 58, 72, 86, 20, 36, false);
            yield return null;
            Assert.IsFalse(_app.Hud.PuzzleResultSolved);
            Assert.AreEqual(0, _app.Hud.PuzzleResultEarnedStars);
            Assert.AreEqual("OUT OF TAPS", FindText(_app, "PanelTitle").text);
            CheckFits(FindText(_app, "PanelLine1"), 800f, "puzzle fail taps line");
            CheckFits(FindText(_app, "PanelLine2"), 840f, "puzzle fail thresholds line");
            CheckFits(FindText(_app, "PanelScore"), 840f, "puzzle fail best line");
            CheckFits(_app.Hud.OverlayButton.Label, 600f, "RETRY PUZZLE label");
            CheckFits(_app.Hud.OverlaySecondaryButton.Label, 600f, "puzzle fail PUZZLES label");
            Assert.AreEqual("RETRY PUZZLE", _app.Hud.OverlayButton.Label.text);
            Assert.AreEqual("PUZZLES", _app.Hud.OverlaySecondaryButton.Label.text);
            _app.Hud.HideOverlay();
            yield return null;

            // Pause panel with the longest plausible numbers.
            _app.Hud.ShowPause(24, 1234560, 9, 1234560, 3, true);
            yield return null;
            CheckFits(FindText(_app, "PanelTitle"), 800f, "pause title");
            CheckFits(FindText(_app, "PanelLine1"), 800f, "pause line 1");
            CheckFits(FindText(_app, "PanelLine2"), 800f, "pause line 2");
            CheckFits(FindText(_app, "PanelScore"), 800f, "pause rescues line");
            CheckFits(_app.Hud.OverlayButton.Label, 600f, "RESUME label");
            CheckFits(_app.Hud.OverlaySecondaryButton.Label, 288f, "pause MAIN MENU half button");
            CheckFits(_app.Hud.OverlayTertiaryButton.Label, 288f, "pause NEW RUN half button");
            CheckFits(_app.Hud.OverlaySoundButton.Label, 600f, "pause SOUND label");
            _app.Hud.HideOverlay();
            yield return null;

            // Guided tutorial card (worst-case strings) + onboarding tip / replay card / toasts.
            _app.Hud.ShowTutorialCard("CHAIN REACTION!", "At 0 it bursts and hits every neighbour by 1", true);
            yield return null;
            CheckFits(FindText(_app, "TutorialTitle"), 640f, "tutorial title");
            CheckFits(FindText(_app, "TutorialSub"), 640f, "tutorial subtitle");
            CheckFits(_app.Hud.TutorialSkipButton.Label, 108f, "tutorial SKIP label");
            _app.Hud.ShowTutorialCard("GOLD ×2 BOMBS", "They hit every neighbour TWICE when they burst", false);
            yield return null;
            CheckFits(FindText(_app, "TutorialTitle"), 640f, "bomb tip title");
            CheckFits(FindText(_app, "TutorialSub"), 640f, "bomb tip subtitle");
            _app.Hud.ShowTutorialCard("GREY STONES", "Grey stones never burst and block the chain", false);
            yield return null;
            CheckFits(FindText(_app, "TutorialSub"), 640f, "stone tip subtitle");
            _app.Hud.ShowTutorialCard("REPLAY  •  BEST CHAIN ×46", "Round 99  —  tap to skip", false);
            yield return null;
            CheckFits(FindText(_app, "TutorialTitle"), 640f, "replay card title");
            CheckFits(FindText(_app, "TutorialSub"), 640f, "replay card subtitle");
            _app.Hud.HideTutorialCard();
            _app.Hud.ShowReplayEndCard("BEST CHAIN ×46", "ROUND 99  •  46 GEMS IN ONE TAP", "SCORE 1,234,560");
            yield return null;
            Assert.IsTrue(_app.Hud.ReplayEndVisible, "replay end card is visible");
            CheckFits(FindText(_app, "ReplayEndBrand"), 880f, "replay end brand");
            CheckFits(FindText(_app, "ReplayEndTitle"), 1000f, "replay end title");
            CheckFits(FindText(_app, "ReplayEndSub"), 940f, "replay end subtitle");
            CheckFits(FindText(_app, "ReplayEndScore"), 860f, "replay end score");
            CheckFits(FindText(_app, "ReplayEndHint"), 680f, "replay end hint");
            _app.Hud.HideReplayEndCard();
            yield return null;
            Assert.IsFalse(_app.Hud.ReplayEndVisible, "replay end card hides again");
            _app.Hud.ShowAchievementToast("MEGA CHAIN ×20", "Burst 20 gems with one tap");
            yield return null;
            CheckFits(FindText(_app, "ToastTitle"), 740f, "toast title");
            CheckFits(FindText(_app, "ToastText"), 740f, "toast text");
            _app.Hud.ClearToasts();
            CheckFits(_app.Menu.ExportButton.Label, 600f, "EXPORT STATS label");
            _app.Menu.SetExportLabel(true);
            CheckFits(_app.Menu.ExportButton.Label, 600f, "OPENED STATS FOLDER label");
            _app.Menu.SetExportLabel(false);
            CheckFits(FindText(_app, "SettingsVersion"), 760f, "settings version");

            // A real board number is a digit 1..4.
            Text number = FindText(_app, "Number");
            Assert.IsNotNull(number);
            Assert.IsTrue(number.text == "1" || number.text == "2" || number.text == "3" || number.text == "4");

            // ---- menu + cards layout (texts exist in the hierarchy even while the menu is hidden)
            CheckFits(FindText(_app, "TitleBoom"), 376f, "title CHAIN");
            CheckFits(FindText(_app, "TitleChain"), 316f, "title OKU");
            CheckFits(FindText(_app, "Tagline"), 1000f, "tagline");
            CheckFits(FindText(_app, "PlayButtonText"), 560f, "PLAY label");
            CheckFits(_app.Menu.HowToButton.Label, 430f, "HOW TO PLAY label");
            CheckFits(_app.Menu.SettingsButton.Label, 430f, "SETTINGS label");
            CheckFits(FindText(_app, "MenuBestScoreValue"), 270f, "menu best score value");
            CheckFits(FindText(_app, "MenuFooter"), 900f, "menu footer");
            CheckFits(FindText(_app, "MenuTipLine"), 900f, "menu tip line");
            _app.Menu.SetRank(ChainRank.MenuTitle(1234560), ChainRank.Progress(1234560), ChainRank.MenuDetail(1234560));
            CheckFits(FindText(_app, "MenuRankName"), 640f, "menu rank name");
            CheckFits(FindText(_app, "MenuRankNext"), 640f, "menu rank detail");
            _app.Menu.SetRank(ChainRank.MenuTitle(65000), 1f, ChainRank.MenuDetail(65000));
            CheckFits(FindText(_app, "MenuRankNext"), 640f, "menu rank detail (top)");
            _app.Menu.SetRank(ChainRank.MenuTitle(0), 0f, ChainRank.MenuDetail(0));
            // Resume row: CONTINUE (with subtitle) + NEW RUN instead of the single PLAY button.
            _app.Menu.SetResume(true, "WEEKLY 5/5  •  SCORE 12,345,678");
            CheckFits(_app.Menu.ContinueButton.Label, 500f, "CONTINUE label");
            CheckFits(FindText(_app, "ContinueSubText"), 520f, "CONTINUE subtitle (weekly worst case)");
            CheckFits(_app.Menu.NewRunButton.Label, 280f, "NEW RUN label");
            _app.Menu.SetResume(true, "LEVEL 999  •  SCORE 12,345,678");
            CheckFits(FindText(_app, "ContinueSubText"), 520f, "CONTINUE subtitle (endless worst case)");
            _app.Menu.SetResume(false, null);
            Assert.IsTrue(_app.Menu.PlayButton.Rect.gameObject.activeSelf, "PLAY is visible without a saved run");
            Assert.IsFalse(_app.Menu.ResumeVisible, "the CONTINUE + NEW RUN row is hidden without a saved run");
            CheckFits(_app.Menu.DailyButton.Label, 252f, "DAILY label");
            CheckFits(_app.Menu.WeeklyButton.Label, 252f, "WEEKLY label");
            CheckFits(_app.Menu.PuzzlesButton.Label, 252f, "PUZZLES label");
            _app.Menu.SetDaily("DONE  \u2022  NEXT 23:59:59", "BEST 12,345,678");
            CheckFits(FindText(_app, "DailyInfoText"), 270f, "worst-case daily info line 1 (done)");
            CheckFits(FindText(_app, "DailyInfoText2"), 270f, "worst-case daily info line 2 (done)");
            _app.Menu.SetDaily("3 TRIES  \u2022  STREAK 14", "BEST 12,345,678");
            CheckFits(FindText(_app, "DailyInfoText"), 270f, "worst-case daily info line 1 (tries)");
            CheckFits(FindText(_app, "DailyInfoText2"), 270f, "worst-case daily info line 2 (tries)");
            _app.Menu.SetDaily("1 TRY  \u2022  STREAK 14", "NO SCORE YET");
            CheckFits(FindText(_app, "DailyInfoText"), 270f, "worst-case daily info line 1 (last try)");
            _app.Menu.SetWeekly("DONE  \u2022  NEXT 23:59:59", "BEST 12,345,678");
            CheckFits(FindText(_app, "WeeklyInfoText"), 270f, "worst-case weekly info line 1 (done)");
            CheckFits(FindText(_app, "WeeklyInfoText2"), 270f, "worst-case weekly info line 2 (done)");
            _app.Menu.SetWeekly("DONE  \u2022  NEXT 6d 23h", "BEST 12,345,678");
            CheckFits(FindText(_app, "WeeklyInfoText"), 270f, "worst-case weekly info line 1 (long countdown)");
            _app.Menu.SetWeekly("3 TRIES LEFT", "BEST 12,345,678");
            CheckFits(FindText(_app, "WeeklyInfoText"), 270f, "weekly info line 1 (tries)");
            _app.Menu.SetPuzzlesInfo("36 / 36 STARS", "NEXT: PUZZLE 12");
            CheckFits(FindText(_app, "PuzzleInfoText"), 270f, "puzzle info line 1");
            CheckFits(FindText(_app, "PuzzleInfoText2"), 270f, "puzzle info line 2");
            // Discard-saved-run dialog: title, worst-case summary and both buttons fit.
            _app.Confirm.Show("DISCARD SAVED RUN?", "WEEKLY 5/5  \u2022  SCORE 12,345,678", "Starting WEEKLY GAUNTLET deletes this saved run.", "DISCARD & START", "KEEP RUN");
            yield return null;
            Assert.IsTrue(_app.Confirm.Visible);
            CheckFits(FindText(_app, "ConfirmTitle"), 860f, "confirm title");
            CheckFits(FindText(_app, "ConfirmSummary"), 840f, "confirm summary (worst case)");
            CheckFits(FindText(_app, "ConfirmMessage"), 820f, "confirm message");
            Assert.LessOrEqual(FindText(_app, "ConfirmMessage").preferredHeight, 98f, "confirm message wraps into at most two lines");
            CheckFits(_app.Confirm.ConfirmButton.Label, 720f, "DISCARD & START label");
            CheckFits(_app.Confirm.CancelButton.Label, 720f, "KEEP RUN label");
            _app.Confirm.Show("DISCARD SAVED RUN?", "LEVEL 999  \u2022  SCORE 12,345,678", "Starting DAILY CHALLENGE deletes this saved run.", "DISCARD & START", "KEEP RUN");
            yield return null;
            CheckFits(FindText(_app, "ConfirmSummary"), 840f, "confirm summary (endless worst case)");
            CheckFits(FindText(_app, "ConfirmMessage"), 820f, "confirm message (daily)");
            _app.Confirm.Hide();
            Assert.IsFalse(_app.Confirm.Visible);
            CheckFits(_app.Menu.ProfileButton.Label, 610f, "PROFILE label");
            CheckFits(FindText(_app, "HowToTitle"), 900f, "how-to title");
            for (int i = 1; i <= 5; i++)
            {
                Text head = FindText(_app, "HowToHead" + i);
                CheckFits(head, 760f, "how-to headline " + i);
                Text sub = FindText(_app, "HowToSub" + i);
                Assert.IsNotNull(sub, "how-to paragraph " + i);
                Assert.LessOrEqual(sub.preferredHeight, 92f, "how-to paragraph " + i + " wraps into too many lines: " + sub.preferredHeight);
            }
            CheckFits(_app.Menu.HowToCloseButton.Label, 460f, "GOT IT label");
            CheckFits(FindText(_app, "SettingsTitle"), 800f, "settings title");
            CheckFits(FindText(_app, "SettingsSoundLabel"), 450f, "sound label");
            CheckFits(FindText(_app, "SettingsSoundNote"), 450f, "sound note");
            CheckFits(FindText(_app, "SettingsVibrationLabel"), 450f, "vibration label");
            CheckFits(FindText(_app, "SettingsVibrationNote"), 450f, "vibration note");
            CheckFits(FindText(_app, "SettingsEffectsLabel"), 450f, "effects label");
            CheckFits(FindText(_app, "SettingsEffectsNote"), 450f, "effects note");
            CheckFits(_app.Menu.EffectsButton.Label, 240f, "effects FULL/LITE label");
            CheckFits(_app.Menu.VibrationButton.Label, 240f, "vibration ON/OFF label");
            CheckFits(FindText(_app, "SettingsResetNote"), 760f, "reset note");
            CheckFits(_app.Menu.SettingsCloseButton.Label, 600f, "BACK label");
            _app.Menu.SetResetConfirm(true);
            CheckFits(_app.Menu.ResetButton.Label, 620f, "TAP AGAIN TO CONFIRM label");
            _app.Menu.SetResetConfirm(false);
            CheckFits(_app.Menu.ResetButton.Label, 620f, "RESET PROGRESS label");
            CheckFits(FindText(_app, "SettingsVersion"), 760f, "settings version");

            // ---- PROFILE page: extended stats, last-10 bars, 18 achievements, 6 theme chips
            _app.ShowMainMenu();
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ProfileButton));
            yield return new WaitForSecondsRealtime(0.28f);
            Assert.AreEqual(BoomMenu.MenuPage.Profile, _app.Menu.Page);
            _app.Menu.SetProfile(
                new[] { "12,345,678", "999", "999", "99999", "99999", "14", "12,345,678", "18/18" },
                new[] { 1234560, 999999, 1, 500, 42, 7, 3, 0, 0, 0 }, ulong.MaxValue, 0, ulong.MaxValue,
                "LOCKED  •  Reach a 14-day Daily streak", ChainRank.Line(1234560));
            yield return null;
            CheckFits(FindText(_app, "ProfileTitle"), 800f, "profile title");
            for (int i = 0; i < 8; i++) CheckFits(FindText(_app, "ProfileStatValue" + i), 206f, "profile stat value " + i);
            CheckFits(FindText(_app, "ProfileAchHeader"), 900f, "profile achievements header");
            CheckFits(FindText(_app, "ProfileThemeNote"), 930f, "profile theme note");
            CheckFits(FindText(_app, "ProfileRank"), 960f, "profile rank line");
            CheckFits(FindText(_app, "ProfileRecentCaption"), 900f, "profile recent caption");
            CheckFits(FindText(_app, "ProfileFoot"), 960f, "profile footer");
            CheckFits(_app.Menu.ProfileCloseButton.Label, 400f, "profile BACK label");
            for (int i = 0; i < BoomAchievements.Count; i++)
            {
                CheckFits(FindText(_app, "ProfileAch" + i), 424f, "achievement title " + i);
                CheckFits(FindText(_app, "ProfileAchDesc" + i), 424f, "achievement description " + i);
            }
            _app.Menu.SetProfile(
                new[] { "12,345,678", "999", "999", "99999", "99999", "14", "12,345,678", "18/18" },
                new int[0], 0UL, 0, 1UL, "MIDNIGHT equipped  •  tap an unlocked theme to switch", ChainRank.Line(65000));
            yield return null;
            CheckFits(FindText(_app, "ProfileRank"), 960f, "profile rank line (top)");
            for (int i = 0; i < BoomThemes.Count; i++) CheckFits(_app.Menu.ThemeButton(i).Label, 142f, "theme chip " + BoomThemes.All[i].Name);
            CheckFits(FindText(_app, "ProfileThemeNote"), 930f, "profile theme note (equipped)");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ProfileCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);

            // ---- PUZZLES page: 12 star chips, total stars, note, BACK
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesButton));
            yield return new WaitForSecondsRealtime(0.28f);
            Assert.AreEqual(BoomMenu.MenuPage.Puzzles, _app.Menu.Page);
            _app.Menu.SetPuzzleNote("LOCKED  •  Clear Puzzle 11 to unlock Puzzle 12");
            CheckFits(FindText(_app, "PuzzlesTitle"), 800f, "puzzles title");
            CheckFits(FindText(_app, "PuzzlesSub"), 1000f, "puzzles subtitle");
            CheckFits(FindText(_app, "PuzzleNote"), 960f, "puzzles note");
            CheckFits(FindText(_app, "PuzzlesFoot"), 1000f, "puzzles foot");
            CheckFits(_app.Menu.PuzzlesCloseButton.Label, 400f, "puzzles BACK label");
            int[] allStars = new int[PuzzleMode.Count];
            for (int i = 0; i < allStars.Length; i++) allStars[i] = 3;
            _app.Menu.SetPuzzles(allStars, 36);
            yield return null;
            CheckFits(FindText(_app, "PuzzleSummary"), 900f, "puzzles summary");
            for (int i = 0; i < PuzzleMode.Count; i++)
            {
                CheckFits(_app.Menu.PuzzleButton(i).Label, 270f, "puzzle chip number " + i);
                CheckFits(FindText(_app, "PuzzleChipInfo" + i), 270f, "puzzle chip info " + i);
            }
            _app.Menu.SetPuzzles(new int[PuzzleMode.Count], 0);
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);
        }

        // ------------------------------------------------------------------ alpha 0.7: daily, onboarding, replay, share

        /// <summary>Wastes the whole board budget on purpose, then waits for the game-over panel.</summary>
        private static IEnumerator FailBoardAndWaitGameOver(BoomApp app, bool declineRescue = false)
        {
            SetHudButtons(app, false);
            BoomLevel cfg = app.Level;
            List<int> waste = WasteSequence(cfg, cfg.TapBudget);
            Assert.AreEqual(cfg.TapBudget, waste.Count, "the board must allow wasting the whole budget");
            foreach (int c in waste) yield return PressCell(app, c);
            yield return WaitOverlay(app);
            if (declineRescue && app.OverlayKind == BoomHud.OverlayKind.Rescue)
            {
                app.PressAt(ButtonCenterToScreen(app.Hud.OverlaySecondaryButton)); // END RUN
                yield return new WaitForSecondsRealtime(0.3f);
            }
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, app.OverlayKind,
                app.DailyMode ? "a Daily out-of-taps board goes straight to game over" : "declining the rescue ends the run");
            yield return new WaitForSecondsRealtime(0.05f);
        }

        [UnityTest]
        public IEnumerator Daily_Challenge_ThreeTries_Streak_Share_Themes_AndVibration()
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.SetTodayForTests(20261225);
            _app.Telemetry.ClearMemory();
            _app.ShowMainMenu();
            yield return null;

            Assert.IsTrue(_app.MusicActive, "procedural ambient music runs while sound is on");
            Assert.AreEqual("DAILY", _app.Menu.DailyButton.Label.text);
            StringAssert.Contains("3 TRIES LEFT", _app.Menu.DailyInfoText);
            Assert.IsTrue(_app.Menu.DailyButton.Rect.gameObject.activeInHierarchy);

            // Tap DAILY: date-seeded run, no tutorial, 3 tries.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.DailyButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.DailyMode);
            Assert.IsFalse(_app.TutorialActive, "Daily never runs the guided tutorial");
            Assert.AreEqual(DailyChallenge.SeedFor(20261225), _app.RunSeed, "Daily uses the date seed");
            Assert.AreEqual("DAILY 1", FindText(_app, "Level").text);
            Assert.AreEqual(1, _app.DailyUsed, "the Daily try is spent at the start of the attempt");
            Assert.IsFalse(_app.HintsAllowed, "Daily is hint-free");
            Assert.AreEqual("NO HINTS", _app.Hud.HintButton.Label.text, "the HINT button is dimmed to NO HINTS in Daily");

            // Pause panel: daily wording (no rescues); sound toggle mutes and resumes the music too.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            StringAssert.Contains("leaving ends this try", FindText(_app, "PanelScore").text);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySoundButton));
            yield return null;
            Assert.IsFalse(_app.SoundOn);
            Assert.IsFalse(_app.MusicActive, "music stops when sound is muted");
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySoundButton));
            yield return null;
            Assert.IsTrue(_app.SoundOn);
            Assert.IsTrue(_app.MusicActive, "music resumes when sound is back on");
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton)); // RESUME
            yield return null;
            Assert.IsFalse(_app.OverlayVisible);

            // Attempt 1 fails: no rescue ad, straight to the Daily panel; the streak starts at 1.
            yield return FailBoardAndWaitGameOver(_app);
            Assert.AreEqual("DAILY DONE", FindText(_app, "PanelTitle").text);
            Assert.AreEqual(1, _app.DailyUsed);
            Assert.AreEqual(2, _app.DailyAttemptsLeft);
            Assert.AreEqual(1, _app.DailyStreakAlive);
            Assert.AreEqual("NEXT TRY  •  2 LEFT", _app.Hud.OverlayButton.Label.text);
            Assert.IsTrue(_app.Hud.OverlayShareButton.Rect.gameObject.activeInHierarchy);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"daily_end\"") && e.Contains("\"used\":1")), "daily_end logged");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"achievement\"") && e.Contains("daily_1")), "finishing a Daily unlocks DAILY PLAYER");
            Assert.AreEqual(1UL << 15, _app.Achievements & (1UL << 15));

            // SHARE builds the daily message and logs it.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayShareButton));
            yield return null;
            Assert.IsNotNull(_app.LastShareText);
            StringAssert.Contains("Chainoku Daily", _app.LastShareText);
            StringAssert.Contains("Dec 25", _app.LastShareText);
            StringAssert.Contains("Tries used: 1/3", _app.LastShareText);
            StringAssert.Contains("Daily streak 1", _app.LastShareText);
            StringAssert.Contains(ShareLinks.PlayStore, _app.LastShareText, "daily share carries the Play Store link");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"share\"") && e.Contains("\"daily\":true")), "share logged");
            Assert.IsTrue(_app.Hud.ToastQueueLength >= 1, "share shows toast feedback");

            // NEXT TRY -> attempt 2 -> fail -> NEXT TRY -> attempt 3 -> fail.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.DailyMode, "NEXT TRY stays in the Daily Challenge");
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(2, _app.DailyUsed, "attempt 2 is counted at its start (no kill-to-refund exploit)");
            yield return FailBoardAndWaitGameOver(_app);
            Assert.AreEqual(2, _app.DailyUsed);
            Assert.AreEqual("NEXT TRY  •  1 LEFT", _app.Hud.OverlayButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.DailyMode);
            Assert.AreEqual(3, _app.DailyUsed, "attempt 3 is counted at its start");
            yield return FailBoardAndWaitGameOver(_app);
            Assert.AreEqual(0, _app.DailyAttemptsLeft);
            Assert.AreEqual(3, _app.DailyUsed);
            Assert.AreEqual(1, _app.DailyStreakAlive, "three tries on one day count as one streak day");
            Assert.AreEqual("PLAY ENDLESS", _app.Hud.OverlayButton.Label.text, "after the third try the primary button leaves Daily");

            // PLAY ENDLESS starts a normal run.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsFalse(_app.DailyMode);
            Assert.IsFalse(_app.TutorialActive);
            Assert.AreEqual("LEVEL 1", FindText(_app, "Level").text);

            // Back to the menu: the Daily button shows DONE + countdown and refuses to start.
            _app.ShowMainMenu();
            yield return null;
            StringAssert.Contains("DONE", _app.Menu.DailyInfoText);
            StringAssert.Contains("NEXT", _app.Menu.DailyInfoText);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.DailyButton));
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen, "no Daily tries left -> the button does not start a run");
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);

            // Next day: attempts reset, the alive streak keeps yesterday's 1.
            _app.SetTodayForTests(20261226);
            yield return null;
            StringAssert.Contains("3 TRIES", _app.Menu.DailyInfoText);
            StringAssert.Contains("STREAK 1", _app.Menu.DailyInfoText);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.DailyButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.DailyMode);
            Assert.AreEqual(DailyChallenge.SeedFor(20261226), _app.RunSeed, "a new day has a new daily seed");
            yield return FailBoardAndWaitGameOver(_app);
            Assert.AreEqual(2, _app.DailyStreakAlive, "playing two days in a row makes a 2-day streak");
            Assert.AreEqual(2, _app.DailyBestStreakLifetime);

            // Back to the menu, open PROFILE: stats, achievement and the unlocked SUNSET theme.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton)); // MAIN MENU
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ProfileButton));
            yield return new WaitForSecondsRealtime(0.28f);
            Assert.AreEqual(BoomMenu.MenuPage.Profile, _app.Menu.Page);
            StringAssert.Contains("1 / 18", FindText(_app, "ProfileAchHeader").text);
            Assert.AreEqual("4", FindText(_app, "ProfileStatValue4").text, "4 finished runs are shown in PROFILE");
            Assert.AreEqual("2", FindText(_app, "ProfileStatValue5").text, "daily streak stat");
            Assert.AreEqual("1/18", FindText(_app, "ProfileStatValue7").text, "achievements stat");
            Assert.IsTrue(BoomThemes.IsUnlocked(1, _app.UnlockedThemes), "a 2-day streak unlocks SUNSET");
            Assert.IsFalse(BoomThemes.IsUnlocked(2, _app.UnlockedThemes), "the 3-day streak theme is still locked");
            Assert.AreEqual(0, _app.ThemeId);

            // Locked theme: tapping explains the requirement and changes nothing.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ThemeButton(2)));
            yield return null;
            Assert.AreEqual(0, _app.ThemeId, "a locked theme cannot be equipped");
            StringAssert.Contains("LOCKED", _app.Menu.ThemeNoteText);
            StringAssert.Contains("3-day", _app.Menu.ThemeNoteText);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"theme_locked\"")));

            // Unlocked theme: SUNSET is applied, the canvas is rebuilt and PROFILE reopens with the new palette.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ThemeButton(1)));
            yield return null;
            yield return null;
            Assert.AreEqual(1, _app.ThemeId);
            Assert.AreEqual(BoomThemes.All[1].Tile1, BoomPalette.Tile1Hot, "the SUNSET palette is live");
            Assert.AreEqual(BoomThemes.All[1].Gold, BoomPalette.Gold);
            Assert.IsTrue(_app.Menu.Visible);
            Assert.AreEqual(BoomMenu.MenuPage.Profile, _app.Menu.Page, "PROFILE reopens after the rebuild");
            StringAssert.Contains("SUNSET equipped", FindText(_app, "ProfileThemeNote").text);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"theme\"") && e.Contains("SUNSET")));
            Assert.IsNotNull(FindText(_app, "ProfileTitle"), "the rebuilt canvas has the profile page");

            // Switch back to MIDNIGHT (always unlocked).
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ThemeButton(0)));
            yield return null;
            yield return null;
            Assert.AreEqual(0, _app.ThemeId);
            Assert.AreEqual(BoomThemes.All[0].Tile1, BoomPalette.Tile1Hot, "MIDNIGHT palette restored");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ProfileCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);

            // SETTINGS -> VIBRATION toggle.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.SettingsButton));
            yield return new WaitForSecondsRealtime(0.28f);
            Assert.IsTrue(_app.VibrationOn);
            Assert.AreEqual("ON", _app.Menu.VibrationButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.VibrationButton));
            yield return null;
            Assert.IsFalse(_app.VibrationOn, "tapping VIBRATION switches it off");
            Assert.AreEqual("OFF", _app.Menu.VibrationButton.Label.text);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"vibration\"") && e.Contains("\"on\":false")), "vibration toggle logged");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.VibrationButton));
            yield return null;
            Assert.IsTrue(_app.VibrationOn);
            Assert.AreEqual("ON", _app.Menu.VibrationButton.Label.text);
        }

        [UnityTest]
        public IEnumerator Onboarding_WarmupAfterTutorial_Share_AndBestChainReplay()
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.SetTipsUnseenForTests();
            _app.SetTutorialDoneForTests(false);
            _app.Telemetry.ClearMemory();
            _app.ShowMainMenu();
            yield return null;

            // First PLAY: guided tutorial -> 19-gem chain clears the board.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PlayButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.TutorialActive);
            SetHudButtons(_app, false);
            int target = LevelGenerator.TutorialTargetCell;
            yield return PressCell(_app, target);
            yield return PressCell(_app, target);
            yield return WaitForRound(_app, 2);

            // Board 2 of the first run is the clean hand-made warmup hexagon, not a random silhouette.
            BoomLevel warmup = LevelGenerator.GenerateWarmup();
            BoomLevel lvl2 = _app.Level;
            Assert.AreEqual(19, lvl2.CellCount);
            Assert.AreEqual(0, lvl2.BombCount);
            Assert.AreEqual(0, lvl2.StoneCount);
            Assert.IsTrue(lvl2.Shape.Equals(HexShape.ForRadius(2)), "the warmup board is the classic hexagon");
            CollectionAssert.AreEqual(warmup.Thresholds, lvl2.Thresholds, "the warmup board matches LevelGenerator.GenerateWarmup()");
            Assert.AreEqual(warmup.TapBudget, lvl2.TapBudget);
            Assert.AreEqual(4, lvl2.PlannedTaps);
            Assert.AreEqual(7, lvl2.TapBudget);
            Assert.IsTrue(_app.TutorialDone);
            Assert.AreEqual(1, _app.Streak);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"board_start\"") && e.Contains("\"warmup\":true")), "warmup board_start logged");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"tip\"") && e.Contains("\"kind\":\"streak\"")), "the one-time streak tip fires after the tutorial clear");
            Assert.IsTrue(_app.Hud.ToastQueueLength >= 1, "the streak toast is queued/shown on the warmup board");

            // Fail the warmup board on purpose, decline the rescue -> GAME OVER with a REPLAY option for the 19-chain.
            yield return FailBoardAndWaitGameOver(_app, true);
            Assert.AreEqual(1, _app.LastGameOver.BoardsCleared);
            Assert.AreEqual(19, _app.LastGameOver.BestChain);
            Assert.AreEqual(19, _app.LastGameOver.ReplayChain);
            Assert.IsTrue(_app.Hud.OverlayTertiaryButton.Rect.gameObject.activeInHierarchy);
            Assert.AreEqual("REPLAY ×19", _app.Hud.OverlayTertiaryButton.Label.text);
            Assert.AreEqual("PLAY AGAIN", _app.Hud.OverlayButton.Label.text);

            // Achievements from the tutorial chain are already unlocked (and only those).
            Assert.IsTrue((_app.Achievements & (1UL << 0)) != 0, "FIRST CLEAR");
            Assert.IsTrue((_app.Achievements & (1UL << 1)) != 0, "CHAIN ×5");
            Assert.IsTrue((_app.Achievements & (1UL << 2)) != 0, "CHAIN ×10");
            Assert.IsTrue((_app.Achievements & (1UL << 3)) != 0, "CHAIN ×15");
            Assert.IsTrue((_app.Achievements & (1UL << 4)) == 0, "19 gems is not MEGA CHAIN ×20");

            // SHARE posts the run summary (dialogs are skipped in batch; the text is captured).
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayShareButton));
            yield return null;
            Assert.IsNotNull(_app.LastShareText);
            StringAssert.Contains("Chainoku", _app.LastShareText);
            StringAssert.Contains("Best chain ×19", _app.LastShareText);
            StringAssert.Contains("1 board cleared", _app.LastShareText);
            StringAssert.Contains("Level 2", _app.LastShareText);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"share\"") && e.Contains("\"daily\":false")), "run share logged");
            Assert.IsTrue(_app.Hud.ToastQueueLength >= 1, "share gives toast feedback");
            _app.Hud.ClearToasts();

            // REPLAY ×19: rebuilds board 1, fast-forwards the first tap, then replays the 19-gem chain.
            int score = _app.Score, games = _app.GamesPlayed, boards = _app.BoardsCleared, best = _app.Best;
            ulong ach = _app.Achievements;
            Assert.Greater(score, 0);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayTertiaryButton));
            yield return null;
            Assert.IsTrue(_app.Replaying, "replay started");
            Assert.IsFalse(_app.OverlayVisible, "the game-over panel is hidden during the replay");
            Assert.IsTrue(_app.Hud.TutorialCardVisible);
            StringAssert.Contains("REPLAY", FindText(_app, "TutorialTitle").text);
            StringAssert.Contains("×19", FindText(_app, "TutorialTitle").text);
            Assert.AreEqual("1 / " + _app.Session.TapBudget, FindText(_app, "TapsValue").text, "the first tap was fast-forwarded");
            Assert.AreEqual(1, _app.Session.TapsUsed);
            Assert.AreEqual(1, _app.Session.RemainingAt(target), "the marked gem shows 1 before the replay tap");
            Assert.AreEqual(19, _app.Session.Level.CellCount);
            float wait = 0f;
            while (_app.Replaying && wait < 10f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsFalse(_app.Replaying, "the replay finished on its own");
            Assert.IsTrue(_app.OverlayVisible, "the game-over panel came back");
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind);
            Assert.AreEqual(2, _app.Session.TapsUsed, "replay = fast-forwarded tap + the replayed chain tap");
            Assert.IsTrue(_app.Session.IsSolved, "the replayed chain cleared the tutorial board again");
            Assert.AreEqual(score, _app.Score, "replay never changes the score");
            Assert.AreEqual(games, _app.GamesPlayed, "replay never counts as a game");
            Assert.AreEqual(boards, _app.BoardsCleared, "replay never changes run stats");
            Assert.AreEqual(best, _app.Best);
            Assert.AreEqual(ach, _app.Achievements, "replay never unlocks achievements again");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"replay\"") && e.Contains("\"chain\":19")), "replay logged");
            Assert.AreEqual("REPLAY ×19", _app.Hud.OverlayTertiaryButton.Label.text, "the panel still offers the replay");

            // A second replay can be skipped with a tap: straight back to the panel, no stat change.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayTertiaryButton));
            yield return null;
            Assert.IsTrue(_app.Replaying);
            _app.PressAt(new Vector2(10f, 10f));
            yield return null;
            Assert.IsFalse(_app.Replaying, "any tap skips the replay");
            Assert.IsTrue(_app.OverlayVisible);
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind);
            Assert.AreEqual(games, _app.GamesPlayed);

            // MAIN MENU: the first run's result is in the profile strip.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton));
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.AreEqual(score.ToString(), FindText(_app, "MenuBestScoreValue").text);
            Assert.AreEqual("2", FindText(_app, "MenuBestLevelValue").text);
            Assert.AreEqual("1", FindText(_app, "MenuRunsValue").text);
        }

        [UnityTest]
        public IEnumerator Onboarding_OneTimeTips_ForBombs_Stones_AndStreak()
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.SetTipsUnseenForTests();
            _app.Telemetry.ClearMemory();

            // Rounds 3-4 always have gold ×2 bombs: the first bomb board shows the bomb tip.
            BoomLevel r3 = LevelGenerator.Generate(Seed, 3);
            Assert.Greater(r3.BombCount, 0, "tier 3-4 has bombs");
            Assert.AreEqual(0, r3.StoneCount);
            _app.NewRun(Seed, 3);
            yield return null;
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsTrue(_app.Hud.TutorialCardVisible, "the first bomb board shows the bomb tip");
            Assert.AreEqual("GOLD ×2 BOMBS", FindText(_app, "TutorialTitle").text);
            StringAssert.Contains("TWICE", FindText(_app, "TutorialSub").text);
            Assert.IsFalse(_app.TutorialActive, "tips never block normal taps");
            Assert.IsFalse(_app.Hud.TutorialSkipButton.Rect.gameObject.activeInHierarchy, "the tip card has no SKIP button");
            Assert.AreEqual(1, _app.Telemetry.Events.Count(e => e.Contains("\"e\":\"tip\"") && e.Contains("\"kind\":\"bomb\"")), "bomb tip logged once");
            Assert.IsFalse(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"tip\"") && e.Contains("\"kind\":\"stone\"")));

            // Second bomb board: the tip is not repeated and the card is gone.
            _app.Telemetry.ClearMemory();
            _app.NewRun(Seed, 4);
            yield return null;
            Assert.IsFalse(_app.Hud.TutorialCardVisible, "the bomb tip is one-time");
            Assert.IsFalse(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"tip\"")), "no tip the second time");

            // Rounds 5-6 always have stones: the first stone board shows the stone tip.
            _app.NewRun(Seed, 5);
            yield return null;
            Assert.IsTrue(_app.Hud.TutorialCardVisible, "the first stone board shows the stone tip");
            Assert.AreEqual("GREY STONES", FindText(_app, "TutorialTitle").text);
            StringAssert.Contains("block the chain", FindText(_app, "TutorialSub").text);
            Assert.AreEqual(1, _app.Telemetry.Events.Count(e => e.Contains("\"e\":\"tip\"") && e.Contains("\"kind\":\"stone\"")), "stone tip logged");
            _app.Telemetry.ClearMemory();
            _app.NewRun(Seed, 6);
            yield return null;
            Assert.IsFalse(_app.Hud.TutorialCardVisible, "the stone tip is one-time too");
            Assert.IsFalse(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"tip\"")), "no tip the second time");

            // One-time streak tip after the first cleared board of a normal run.
            _app.ResetBestForTests();
            _app.SetTipsUnseenForTests();
            _app.NewRun(Seed, 1);
            yield return null;
            _app.Telemetry.ClearMemory();
            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            yield return WaitForRound(_app, 2);
            Assert.AreEqual(1, _app.Streak);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"tip\"") && e.Contains("\"kind\":\"streak\"")), "the first clear explains the streak bonus");
            Assert.IsTrue(_app.Hud.ToastQueueLength >= 1, "the streak tip is a toast");
            Assert.IsFalse(_app.Hud.TutorialCardVisible, "the streak tip never uses the big tutorial card");

            // Clearing another board does not repeat it.
            _app.Telemetry.ClearMemory();
            yield return FollowHintsUntilSolved(_app);
            yield return WaitForRound(_app, 3);
            Assert.AreEqual(2, _app.Streak);
            Assert.IsFalse(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"tip\"") && e.Contains("\"kind\":\"streak\"")), "the streak tip fires only once");
        }

        // ------------------------------------------------------------------ alpha 0.10: Chain Rank + Puzzle mode

        [UnityTest]
        public IEnumerator ChainRank_ShowsOnMenu_Profile_GameOver_AndRanksUpLive()
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.Telemetry.ClearMemory();
            _app.ShowMainMenu();
            yield return null;

            // Fresh profile: ROOKIE with 400 points to SPARK.
            Assert.AreEqual("CHAIN RANK  •  ROOKIE", _app.Menu.RankTitleText);
            Assert.AreEqual("0 / 400  •  NEXT: SPARK", _app.Menu.RankDetailText);
            Assert.AreEqual(0, _app.RankIndex);

            // Top rank wording via the seam.
            _app.SetBestForTests(65000);
            Assert.AreEqual("CHAIN RANK  •  CHAIN LEGEND", _app.Menu.RankTitleText);
            StringAssert.Contains("TOP RANK REACHED", _app.Menu.RankDetailText);
            StringAssert.Contains("BEST 65,000", _app.Menu.RankDetailText);

            // Near the SPARK threshold: clearing round 1 with hints crosses it live.
            _app.SetBestForTests(390);
            Assert.AreEqual("CHAIN RANK  •  ROOKIE", _app.Menu.RankTitleText);
            _app.Telemetry.ClearMemory();
            _app.NewRun(Seed, 1);
            yield return null;
            yield return null;
            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            yield return WaitForRound(_app, 2);
            Assert.Greater(_app.Best, 400, "round 1 clear pushes the best over the SPARK threshold");
            Assert.AreEqual(1, _app.RankIndex, "the first threshold reached is SPARK");
            Assert.AreEqual("SPARK", ChainRank.NameFor(_app.Best));
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"rank_up\"") && e.Contains("\"rank\":\"SPARK\"") && e.Contains("\"index\":1")),
                "rank_up logged with the new rank");

            bool sawToast = false;
            for (int i = 0; i < 90 && !sawToast; i++)
            {
                Text title = FindText(_app, "ToastTitle");
                Text body = FindText(_app, "ToastText");
                if (title != null && title.text.Contains("RANK UP") && title.text.Contains("SPARK"))
                {
                    sawToast = true;
                    StringAssert.Contains("Next: CHAINER at 1,200", body.text);
                }
                else yield return null;
            }
            Assert.IsTrue(sawToast, "RANK UP toast appears on the clearing tap");

            // Game over: the rank strip shows the current rank and the next target.
            yield return FailBoardAndWaitGameOver(_app, true);
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind);
            string rankLine = FindText(_app, "PanelRank").text;
            Assert.AreEqual(ChainRank.Line(_app.Best), rankLine);
            StringAssert.Contains("CHAIN RANK", rankLine);
            StringAssert.Contains("SPARK", rankLine);
            StringAssert.Contains("NEXT: CHAINER AT 1,200", rankLine);
            Assert.AreEqual("PLAY AGAIN", _app.Hud.OverlayButton.Label.text);

            // Back on the menu and PROFILE the rank follows the saved best.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton)); // MAIN MENU
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.AreEqual("CHAIN RANK  •  SPARK", _app.Menu.RankTitleText);
            StringAssert.Contains("NEXT: CHAINER", _app.Menu.RankDetailText);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ProfileButton));
            yield return new WaitForSecondsRealtime(0.28f);
            Assert.AreEqual(BoomMenu.MenuPage.Profile, _app.Menu.Page);
            Assert.AreEqual(ChainRank.Line(_app.Best), _app.Menu.ProfileRankText);
            StringAssert.Contains("SPARK", _app.Menu.ProfileRankText);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ProfileCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);
        }

        [UnityTest]
        public IEnumerator Puzzles_Page_Play_Clear_Unlock_Share_Fail_Retry_And_Reset()
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.Telemetry.ClearMemory();
            _app.ShowMainMenu();
            yield return null;

            // Main menu PUZZLES card.
            Assert.AreEqual(0, _app.PuzzleTotalStars);
            Assert.AreEqual("0 / 36 STARS", _app.Menu.PuzzleInfoText);
            Assert.AreEqual("NEXT: PUZZLE 1", _app.Menu.PuzzleInfoText2);
            Assert.IsTrue(_app.Menu.PuzzlesButton.Rect.gameObject.activeInHierarchy);

            // Open the PUZZLES page: puzzle 1 is playable, the rest locked.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesButton));
            yield return new WaitForSecondsRealtime(0.28f);
            Assert.AreEqual(BoomMenu.MenuPage.Puzzles, _app.Menu.Page);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"puzzles_open\"")), "puzzles_open logged");
            Assert.AreEqual("TOTAL STARS  0 / 36", _app.Menu.PuzzleSummaryText);
            Assert.IsNotNull(_app.Menu.PuzzleButton(0));
            Assert.AreEqual("PLAY", FindText(_app, "PuzzleChipInfo0").text);
            Assert.AreEqual("LOCKED", FindText(_app, "PuzzleChipInfo1").text);
            Assert.AreEqual("LOCKED", FindText(_app, "PuzzleChipInfo11").text);

            // Locked chip: explains the requirement, stays on the page, logs it.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzleButton(1)));
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen, "a locked puzzle never starts a run");
            Assert.AreEqual(BoomMenu.MenuPage.Puzzles, _app.Menu.Page);
            StringAssert.Contains("LOCKED", _app.Menu.PuzzleNoteText);
            StringAssert.Contains("Clear Puzzle 1", _app.Menu.PuzzleNoteText);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"puzzle_locked\"") && e.Contains("\"index\":1")));

            // BACK returns to the main menu; reopen and play puzzle 1.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesButton));
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzleButton(0)));
            yield return null;
            yield return null;

            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.PuzzleModeOn);
            Assert.IsFalse(_app.DailyMode);
            Assert.IsFalse(_app.TutorialActive);
            Assert.AreEqual(0, _app.PuzzleIndex);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual("PUZZLE 1", FindText(_app, "Level").text);
            StringAssert.Contains("3 STARS IN", FindText(_app, "SpecialRule").text);
            StringAssert.Contains("2 STARS IN", FindText(_app, "SpecialRule").text);
            BoomLevel p0 = PuzzleMode.Generate(0);
            Assert.AreEqual("PUZZLE 1 / 12  \u2022  BEST 0 / 3 STARS", FindText(_app, "Rule1").text, "puzzle info line 1");
            Assert.AreEqual("TOTAL STARS 0 / 36  \u2022  PAR " + p0.PlannedTaps + " TAPS", FindText(_app, "Rule2").text, "puzzle info line 2");
            Assert.AreEqual(p0.CellCount, _app.Level.CellCount);
            Assert.AreEqual(p0.TapBudget, _app.Level.TapBudget);
            Assert.AreEqual(p0.PlannedTaps, _app.Level.PlannedTaps);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"puzzle_open\"") && e.Contains("\"index\":0")), "puzzle_open logged");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"puzzle_start\"") && e.Contains("\"index\":0") && e.Contains("\"planned\":" + p0.PlannedTaps)), "puzzle_start has the par");

            // Pause panel uses the puzzle wording and offers RETRY.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            Assert.AreEqual("Puzzle 1   •   Score 0", FindText(_app, "PanelLine1").text);
            StringAssert.Contains("Puzzle 1", FindText(_app, "PanelScore").text);
            StringAssert.Contains("leaving abandons the try", FindText(_app, "PanelScore").text);
            Assert.AreEqual("RETRY", _app.Hud.OverlayTertiaryButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton)); // RESUME
            yield return null;
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsTrue(_app.Paused == false);

            // Solve puzzle 1 with hints: par -> 3 stars.
            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            yield return WaitOverlay(_app, 8f);
            Assert.AreEqual(BoomHud.OverlayKind.Puzzle, _app.OverlayKind);
            Assert.IsTrue(_app.Hud.PuzzleResultSolved);
            Assert.AreEqual(3, _app.Hud.PuzzleResultEarnedStars);
            Assert.AreEqual(3, _app.PuzzleStarsFor(0));
            Assert.AreEqual(3, _app.PuzzleTotalStars);
            Assert.AreEqual(p0.PlannedTaps, _app.Session.TapsUsed);
            Assert.AreEqual("PUZZLE 1 CLEARED", FindText(_app, "PanelTitle").text);
            Assert.AreEqual("CLEARED IN " + p0.PlannedTaps + " TAPS", FindText(_app, "PanelLine1").text);
            StringAssert.Contains("PAR " + p0.PlannedTaps, FindText(_app, "PanelLine2").text);
            StringAssert.Contains("NEW BEST STARS", FindText(_app, "PanelScore").text);
            Assert.AreEqual("TOTAL STARS  3 / 36", FindText(_app, "PanelRank").text);
            Assert.AreEqual(0, _app.Best, "puzzles never touch the lifetime best score / rank");
            Assert.AreEqual(0, _app.BestLevel, "puzzles never touch the best level");
            Assert.AreEqual(0, _app.GamesPlayed, "puzzle runs do not count as endless runs");
            Assert.AreEqual("NEXT PUZZLE", _app.Hud.OverlayButton.Label.text);
            Assert.AreEqual("PUZZLES", _app.Hud.OverlaySecondaryButton.Label.text);
            Assert.IsTrue(_app.Hud.OverlayShareButton.Rect.gameObject.activeInHierarchy);
            Assert.AreEqual(3, CountFilledStars(HudStars(_app)), "three filled stars in the result panel");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"puzzle_solved\"") && e.Contains("\"stars\":3") && e.Contains("\"taps\":" + p0.PlannedTaps)), "puzzle_solved logged");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"puzzle_end\"") && e.Contains("\"solved\":true") && e.Contains("\"stars\":3") && e.Contains("\"total_stars\":3")), "puzzle_end logged");
            Assert.IsFalse(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"run_end\"")), "puzzles never log an endless run_end");
            Assert.IsFalse(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"board_clear\"")), "puzzle clears do not pollute endless board_clear stats");

            // SHARE sends the puzzle text.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayShareButton));
            yield return null;
            Assert.IsNotNull(_app.LastShareText);
            StringAssert.Contains("Chainoku Puzzle 1/12", _app.LastShareText);
            StringAssert.Contains("3 taps used (par " + p0.PlannedTaps + ")", _app.LastShareText);
            StringAssert.Contains("3/36 stars", _app.LastShareText);
            StringAssert.Contains("Can you beat it?", _app.LastShareText);
            StringAssert.Contains(ShareLinks.PlayStore, _app.LastShareText, "puzzle share carries the Play Store link");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"share\"") && e.Contains("\"puzzle\":true") && e.Contains("\"stars\":3")), "puzzle share logged");

            // NEXT PUZZLE starts puzzle 2.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.PuzzleModeOn);
            Assert.AreEqual(1, _app.PuzzleIndex);
            Assert.AreEqual(2, _app.RoundNumber);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.AreEqual("PUZZLE 2", FindText(_app, "Level").text);
            BoomLevel p1 = PuzzleMode.Generate(1);
            Assert.AreEqual(p1.CellCount, _app.Level.CellCount);
            Assert.AreEqual(p1.TapBudget, _app.Level.TapBudget);

            // Fail puzzle 2 on purpose (waste every tap) -> OUT OF TAPS panel, no rescue, 0 stars.
            SetHudButtons(_app, false);
            List<int> waste = WasteSequence(_app.Level, _app.Level.TapBudget);
            Assert.AreEqual(_app.Level.TapBudget, waste.Count);
            foreach (int c in waste) yield return PressCell(_app, c);
            yield return WaitOverlay(_app, 6f);
            Assert.AreEqual(BoomHud.OverlayKind.Puzzle, _app.OverlayKind);
            Assert.IsFalse(_app.Hud.PuzzleResultSolved);
            Assert.AreEqual(0, _app.Hud.PuzzleResultEarnedStars);
            Assert.AreEqual("OUT OF TAPS", FindText(_app, "PanelTitle").text);
            Assert.AreEqual("RETRY PUZZLE", _app.Hud.OverlayButton.Label.text);
            Assert.AreEqual("PUZZLES", _app.Hud.OverlaySecondaryButton.Label.text);
            Assert.IsFalse(_app.Hud.OverlayShareButton.Rect.gameObject.activeInHierarchy, "no share for a failed puzzle");
            Assert.AreEqual(0, _app.PuzzleStarsFor(1));
            Assert.AreEqual(3, _app.PuzzleTotalStars, "a failed puzzle never removes stars");
            Assert.AreEqual(0, _app.Hud.PuzzleResultEarnedStars);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"puzzle_fail\"") && e.Contains("\"index\":1")), "puzzle_fail logged");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"puzzle_end\"") && e.Contains("\"solved\":false") && e.Contains("\"number\":2")), "failed puzzle_end logged");

            // RETRY PUZZLE restarts the same board fresh.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.PuzzleModeOn);
            Assert.AreEqual(1, _app.PuzzleIndex);
            Assert.AreEqual(2, _app.RoundNumber);
            Assert.AreEqual(0, _app.Session.TapsUsed);
            Assert.IsFalse(_app.OverlayVisible);

            // Solve puzzle 2 -> 3 more stars, 2 now mastered and puzzle 3 unlocked.
            yield return FollowHintsUntilSolved(_app);
            yield return WaitOverlay(_app, 8f);
            Assert.IsTrue(_app.Hud.PuzzleResultSolved);
            Assert.AreEqual(3, _app.Hud.PuzzleResultEarnedStars);
            Assert.AreEqual(3, _app.PuzzleStarsFor(1));
            Assert.AreEqual(6, _app.PuzzleTotalStars);
            Assert.AreEqual(p1.PlannedTaps, _app.Session.TapsUsed);
            Assert.AreEqual("NEXT PUZZLE", _app.Hud.OverlayButton.Label.text);
            Assert.AreEqual("PUZZLES", _app.Hud.OverlaySecondaryButton.Label.text);

            // PUZZLES on the result panel opens the puzzle page with updated chips and totals.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton));
            yield return new WaitForSecondsRealtime(0.28f);
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.AreEqual(BoomMenu.MenuPage.Puzzles, _app.Menu.Page);
            Assert.AreEqual("TOTAL STARS  6 / 36", _app.Menu.PuzzleSummaryText);
            Assert.AreEqual("MASTERED", FindText(_app, "PuzzleChipInfo0").text);
            Assert.AreEqual("MASTERED", FindText(_app, "PuzzleChipInfo1").text);
            Assert.AreEqual("PLAY", FindText(_app, "PuzzleChipInfo2").text);
            Assert.AreEqual("LOCKED", FindText(_app, "PuzzleChipInfo3").text);
            Assert.AreEqual("6 / 36 STARS", _app.Menu.PuzzleInfoText);
            Assert.AreEqual("NEXT: PUZZLE 3", _app.Menu.PuzzleInfoText2);
            Assert.AreEqual(BoomPalette.Gold, _app.Menu.PuzzleChipStar(0, 2).color);
            Assert.AreEqual(BoomPalette.Gold, _app.Menu.PuzzleChipStar(1, 0).color);

            // BACK -> main menu, then RESET PROGRESS clears stars and rank too.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.SettingsButton));
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ResetButton));
            yield return null;
            Assert.AreEqual(6, _app.PuzzleTotalStars, "the first RESET press only asks for confirmation");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ResetButton));
            yield return null;
            Assert.AreEqual(0, _app.PuzzleTotalStars, "RESET PROGRESS clears puzzle stars");
            Assert.AreEqual("0 / 36 STARS", _app.Menu.PuzzleInfoText);
            Assert.AreEqual("CHAIN RANK  •  ROOKIE", _app.Menu.RankTitleText);
        }

        // ------------------------------------------------------------------ alpha 0.11: Weekly Gauntlet + best-run pace

        [UnityTest]
        public IEnumerator Weekly_Gauntlet_FiveBoards_ThreeTries_Share_And_WeekRollover()
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.SetTodayForTests(20261225); // Friday of the week starting Monday 2026-12-21
            _app.Telemetry.ClearMemory();
            _app.ShowMainMenu();
            yield return null;

            int weekKey = WeeklyChallenge.WeekKey(new System.DateTime(2026, 12, 25));
            Assert.AreEqual(20261221, weekKey);
            ulong seed = WeeklyChallenge.SeedFor(weekKey);

            // Main menu WEEKLY card.
            Assert.AreEqual("WEEKLY", _app.Menu.WeeklyButton.Label.text);
            Assert.AreEqual("3 TRIES LEFT", _app.Menu.WeeklyInfoText1);
            Assert.AreEqual("NO SCORE YET", _app.Menu.WeeklyInfoText2);
            Assert.IsTrue(_app.Menu.WeeklyButton.Rect.gameObject.activeInHierarchy);

            // Tap WEEKLY: week-seeded run, no tutorial, no Daily, 5-board HUD label.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.WeeklyButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.WeeklyMode);
            Assert.IsFalse(_app.DailyMode);
            Assert.IsFalse(_app.PuzzleModeOn);
            Assert.IsFalse(_app.TutorialActive, "Weekly never runs the guided tutorial");
            Assert.AreEqual(seed, _app.RunSeed, "Weekly uses the week seed");
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual("WEEKLY 1 / 5", FindText(_app, "Level").text);
            Assert.AreEqual(1, _app.WeeklyUsed, "the weekly try is spent at the start of the attempt");
            Assert.IsFalse(_app.HintsAllowed, "Weekly is hint-free");
            Assert.AreEqual("NO HINTS", _app.Hud.HintButton.Label.text, "the HINT button is dimmed to NO HINTS in Weekly");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"weekly_open\"") && e.Contains("\"week\":20261221")), "weekly_open logged");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"run_start\"") && e.Contains("\"weekly\":true") && e.Contains("\"week\":20261221")), "weekly run_start logged");
            StringAssert.StartsWith("NEXT RANK", FindText(_app, "Rule1").text);
            StringAssert.Contains("BEST RUN PACE", FindText(_app, "Rule2").text);
            StringAssert.Contains("SET IT WITH YOUR FIRST CLEAR", FindText(_app, "Rule2").text);

            // Pause wording: Weekly n / 5, leaving ends this try.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            Assert.AreEqual("Weekly 1 / 5   •   Score 0", FindText(_app, "PanelLine1").text);
            StringAssert.Contains("Weekly Gauntlet", FindText(_app, "PanelScore").text);
            StringAssert.Contains("leaving ends this try", FindText(_app, "PanelScore").text);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton)); // RESUME
            yield return null;
            Assert.IsFalse(_app.OverlayVisible);

            // Clear boards 1-4 with hints -> the run moves on to WEEKLY 2 / 5 ... 5 / 5.
            SetHudButtons(_app, false);
            for (int round = 1; round <= 4; round++)
            {
                yield return FollowHintsUntilSolved(_app);
                yield return WaitForRound(_app, round + 1);
                Assert.AreEqual("WEEKLY " + (round + 1) + " / 5", FindText(_app, "Level").text);
                Assert.AreEqual(round, _app.BoardsCleared);
            }
            // Clear board 5 -> gauntlet complete, game-over panel instead of a 6th board.
            yield return FollowHintsUntilSolved(_app);
            yield return WaitOverlay(_app, 8f);
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind);
            Assert.IsTrue(_app.WeeklyCompleted);
            Assert.AreEqual("GAUNTLET CLEARED", FindText(_app, "PanelTitle").text);
            int gauntletScore = _app.Score;
            Assert.Greater(gauntletScore, 0);
            Assert.AreEqual(5, _app.BoardsCleared);
            Assert.AreEqual(1, _app.WeeklyUsed);
            Assert.AreEqual(2, _app.WeeklyAttemptsLeft);
            Assert.AreEqual(gauntletScore, _app.WeeklyBest, "the weekly best follows the finished gauntlet");
            Assert.AreEqual(gauntletScore, _app.Best, "the gauntlet score counts toward the lifetime best / rank");
            Assert.AreEqual(5, _app.BestLevel);
            Assert.AreEqual(5, _app.BestPace.Length, "best-run pace stores one split per cleared board");
            Assert.AreEqual(gauntletScore, _app.BestPace[4]);
            Assert.AreEqual("NEXT TRY  •  2 LEFT", _app.Hud.OverlayButton.Label.text);
            Assert.IsTrue(_app.Hud.OverlayShareButton.Rect.gameObject.activeInHierarchy);
            Assert.AreEqual(ChainRank.Line(gauntletScore), FindText(_app, "PanelRank").text);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"weekly_end\"") && e.Contains("\"completed\":true") && e.Contains("\"used\":1")), "weekly_end completed logged");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"run_end\"") && e.Contains("\"weekly\":true") && e.Contains("\"cause\":\"gauntlet_cleared\"")), "run_end gauntlet_cleared logged");

            // SHARE: weekly text with week label, 5/5 boards and tries used.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayShareButton));
            yield return null;
            Assert.IsNotNull(_app.LastShareText);
            StringAssert.Contains("Chainoku Weekly Gauntlet", _app.LastShareText);
            StringAssert.Contains("Week of Dec 21", _app.LastShareText);
            StringAssert.Contains("5/5 boards cleared", _app.LastShareText);
            StringAssert.Contains("Tries used: 1/3", _app.LastShareText);
            StringAssert.Contains("Can you beat this week's Gauntlet? #Chainoku", _app.LastShareText);
            StringAssert.Contains(ShareLinks.PlayStore, _app.LastShareText, "weekly share carries the Play Store link");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"share\"") && e.Contains("\"weekly\":true") && e.Contains("\"week\":20261221")), "weekly share logged");

            // NEXT TRY -> attempt 2 starts fresh from board 1 in the same week.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.WeeklyMode);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(0, _app.Session.TapsUsed);
            Assert.AreEqual(seed, _app.RunSeed);
            Assert.AreEqual(2, _app.WeeklyUsed, "attempt 2 is counted at its start (killing the app cannot refund it)");
            Assert.IsFalse(_app.OverlayVisible);

            // Attempt 2 fails on board 1 -> WEEKLY DONE, no rescue overlay, one try left.
            List<int> waste = WasteSequence(_app.Level, _app.Level.TapBudget);
            Assert.AreEqual(_app.Level.TapBudget, waste.Count);
            foreach (int c in waste) yield return PressCell(_app, c);
            yield return WaitOverlay(_app, 6f);
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind, "Weekly out-of-taps goes straight to game over (no rescue)");
            Assert.AreEqual("WEEKLY DONE", FindText(_app, "PanelTitle").text);
            Assert.AreEqual(2, _app.WeeklyUsed);
            Assert.AreEqual(1, _app.WeeklyAttemptsLeft);
            Assert.AreEqual(gauntletScore, _app.WeeklyBest, "a failed try never lowers the weekly best");
            Assert.AreEqual("NEXT TRY  •  1 LEFT", _app.Hud.OverlayButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayShareButton));
            yield return null;
            StringAssert.Contains("0/5 boards cleared", _app.LastShareText);
            StringAssert.Contains("Tries used: 2/3", _app.LastShareText);

            // Attempt 3 fails too -> no tries left, primary becomes PLAY ENDLESS.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.WeeklyMode);
            Assert.AreEqual(3, _app.WeeklyUsed, "attempt 3 is counted at its start");
            waste = WasteSequence(_app.Level, _app.Level.TapBudget);
            foreach (int c in waste) yield return PressCell(_app, c);
            yield return WaitOverlay(_app, 6f);
            Assert.AreEqual("WEEKLY DONE", FindText(_app, "PanelTitle").text);
            Assert.AreEqual(3, _app.WeeklyUsed);
            Assert.AreEqual(0, _app.WeeklyAttemptsLeft);
            Assert.AreEqual(gauntletScore, _app.WeeklyBest);
            Assert.AreEqual("PLAY ENDLESS", _app.Hud.OverlayButton.Label.text);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"weekly_end\"") && e.Contains("\"used\":3") && e.Contains("\"completed\":false")), "failed weekly_end logged");
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton)); // MAIN MENU
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);

            // Done card shows the countdown + best; the card refuses to start another run this week.
            StringAssert.Contains("DONE", _app.Menu.WeeklyInfoText1);
            StringAssert.Contains("NEXT", _app.Menu.WeeklyInfoText1);
            StringAssert.Contains("BEST", _app.Menu.WeeklyInfoText2);
            StringAssert.Contains(_app.WeeklyBest.ToString("N0"), _app.Menu.WeeklyInfoText2);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.WeeklyButton));
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen, "no weekly tries left -> the card does not start a run");

            // Another day in the SAME week keeps tries used, best and tries the card as done.
            _app.SetTodayForTests(20261226);
            yield return null;
            Assert.AreEqual(3, _app.WeeklyUsed);
            Assert.AreEqual(gauntletScore, _app.WeeklyBest);
            StringAssert.Contains("DONE", _app.Menu.WeeklyInfoText1);

            // Next week (Monday 2026-12-28): tries and best reset, a new seed starts the new gauntlet.
            _app.SetTodayForTests(20270101);
            yield return null;
            Assert.AreEqual(WeeklyChallenge.WeekKey(new System.DateTime(2027, 1, 1)), _app.WeeklyWeekKey);
            Assert.AreEqual(0, _app.WeeklyUsed);
            Assert.AreEqual(0, _app.WeeklyBest);
            Assert.AreEqual(3, _app.WeeklyAttemptsLeft);
            Assert.AreEqual("3 TRIES LEFT", _app.Menu.WeeklyInfoText1);
            Assert.AreEqual("NO SCORE YET", _app.Menu.WeeklyInfoText2);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.WeeklyButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.WeeklyMode);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual("WEEKLY 1 / 5", FindText(_app, "Level").text);
            Assert.AreEqual(WeeklyChallenge.SeedFor(WeeklyChallenge.WeekKey(new System.DateTime(2027, 1, 1))), _app.RunSeed, "a new week has a new seed");
            Assert.AreNotEqual(seed, _app.RunSeed);
        }

        [UnityTest]
        public IEnumerator BestRunPace_StoresSplits_AndDrivesHudInfoStrip()
        {
            yield return EnsureApp();
            _app.ResetBestForTests();
            _app.Telemetry.ClearMemory();
            _app.NewRun(Seed, 1);
            yield return null;
            yield return null;
            Assert.IsFalse(_app.TutorialActive);
            Assert.IsFalse(_app.FirstRunTutorialFlow, "a returning run uses the live info card, not the tutorial rules");
            Text line1 = FindText(_app, "Rule1");
            Text line2 = FindText(_app, "Rule2");
            Assert.AreEqual("NEXT RANK  •  SPARK AT 400  (400 TO GO)", line1.text);
            Assert.AreEqual("BEST RUN PACE  •  SET IT WITH YOUR FIRST CLEAR", line2.text);
            Assert.AreEqual(0, _app.BestPace.Length);

            // First cleared board sets the pace split (banked score) and the best.
            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            yield return WaitForRound(_app, 2);
            int banked = _app.CommittedScore;
            Assert.Greater(banked, 0);
            Assert.AreEqual(banked, _app.Best);
            CollectionAssert.AreEqual(new[] { banked }, _app.BestPace, "the first clear saves the first pace split");
            CollectionAssert.AreEqual(new[] { banked }, _app.CurrentRunPace);
            StringAssert.Contains("NEXT RANK", line1.text);
            StringAssert.Contains("CHAINER AT 1,200", line1.text);
            StringAssert.Contains(ChainRank.PointsToNext(_app.Best).ToString("N0") + " TO GO", line1.text);
            Assert.AreEqual("VS BEST RUN  •  DEAD EVEN", line2.text, "the current best run matches its own pace");
            Assert.AreNotEqual(BoomPalette.Gold, line2.color);

            // A new run starts 0 boards in: it shows the best to beat, then compares after each clear.
            _app.NewRun(Seed, 1);
            yield return null;
            yield return null;
            Assert.AreEqual(0, _app.CurrentRunPace.Length, "a new run starts with an empty pace list");
            Assert.AreEqual("VS BEST RUN  •  " + _app.Best.ToString("N0") + " TO BEAT", line2.text);

            // Keep the stored best high so the next clear is NOT a new best: the pace stays untouched.
            _app.SetBestForTests(5000);
            _app.SetBestPaceForTests(700, 1500, 2500);
            Assert.AreEqual("VS BEST RUN  •  5,000 TO BEAT", line2.text, "no board cleared yet in this run");
            yield return FollowHintsUntilSolved(_app);
            yield return WaitForRound(_app, 2);
            Assert.AreEqual(banked, _app.CommittedScore, "hint play on the same seed scores the same");
            Assert.AreEqual(5000, _app.Best);
            CollectionAssert.AreEqual(new[] { 700, 1500, 2500 }, _app.BestPace, "a non-best run never overwrites the stored pace");
            CollectionAssert.AreEqual(new[] { banked }, _app.CurrentRunPace);
            Assert.AreEqual("VS BEST RUN  •  +" + (banked - 700).ToString("N0") + " AHEAD", line2.text);
            Assert.AreEqual(BoomPalette.Gold, line2.color, "an ahead pace line is highlighted gold");

            // Behind / dead even wording and colour.
            _app.SetBestPaceForTests(900, 2000, 3000);
            Assert.AreEqual("VS BEST RUN  •  \u2212" + (900 - banked).ToString("N0") + " BEHIND", line2.text);
            Assert.AreNotEqual(BoomPalette.Gold, line2.color);
            _app.SetBestPaceForTests(banked, 2000, 3000);
            Assert.AreEqual("VS BEST RUN  •  DEAD EVEN", line2.text);

            // Reset clears the stored pace as well.
            _app.ResetBestForTests();
            Assert.AreEqual(0, _app.BestPace.Length, "RESET PROGRESS / test reset clears the pace splits");
            Assert.AreEqual(0, _app.CurrentRunPace.Length);
        }

        // ------------------------------------------------------------------ alpha 0.12: hints, saved run, difficulty curve

        [UnityTest]
        public IEnumerator Puzzle_HintCapsStarsAtOne_AndHintsAreBudgeted()
        {
            yield return EnsureApp();
            SetHudButtons(_app, true);
            _app.ResetBestForTests();
            _app.ShowMainMenu();
            yield return null;

            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesButton));
            yield return new WaitForSecondsRealtime(0.28f);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzleButton(0)));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.HintsAllowed, "Puzzles allow hints (but they cap the reward)");
            Assert.AreEqual("HINT ×3", _app.Hud.HintButton.Label.text);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.HintButton));
            yield return null;
            Assert.AreEqual(2, _app.HintsLeft);
            Assert.AreEqual("HINT ×2", _app.Hud.HintButton.Label.text);

            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            yield return WaitOverlay(_app, 8f);
            Assert.AreEqual(BoomHud.OverlayKind.Puzzle, _app.OverlayKind);
            Assert.IsTrue(_app.Hud.PuzzleResultSolved);
            Assert.AreEqual(1, _app.Hud.PuzzleResultEarnedStars, "a hinted clear earns at most one star");
            Assert.AreEqual(1, _app.PuzzleStarsFor(0));
            Assert.AreEqual(1, CountFilledStars(HudStars(_app)));
            Assert.AreEqual("TOTAL STARS  1 / 36", FindText(_app, "PanelRank").text);
            StringAssert.Contains("NEW BEST STARS", FindText(_app, "PanelScore").text);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"puzzle_solved\"") && e.Contains("\"stars\":1") && e.Contains("\"hint\":true")),
                "hinted puzzle_solved logged with 1 star");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"hint\"") && e.Contains("\"puzzle\":true")), "puzzle hint logged");
        }

        [UnityTest]
        public IEnumerator SavedRun_ContinueAfterAppKill_RestoresEndlessAndDaily_NewRunDiscardsIt()
        {
            yield return EnsureApp();
            _app.ResetBestForTests();
            _app.SetTodayForTests(20261225);
            _app.ShowMainMenu();
            yield return null;

            // ---- Endless: tap a 1-gem that bursts but does not clear the board, then simulate an app kill.
            BoomLevel cfg = LevelGenerator.Generate(Seed, 1);
            int burstCell = FindBurstNotClearing(cfg);
            Assert.GreaterOrEqual(burstCell, 0, "seed 12345 round 1 has a 1-gem that bursts without clearing");
            BoomSession reference = new BoomSession(cfg);
            TapOutcome first = reference.Tap(burstCell);
            int expectedPending = first.PointsGained;
            Assert.Greater(expectedPending, 0);

            _app.NewRun(Seed, 1);
            yield return null;
            yield return null;
            Assert.IsTrue(_app.SavedRunAvailable, "starting a run saves a resumable snapshot");
            SetHudButtons(_app, false);
            yield return PressCell(_app, burstCell);
            yield return WaitTapSettled(_app);
            Assert.AreEqual(1, _app.Session.TapsUsed);
            Assert.AreEqual(expectedPending, _app.PendingScore);
            Assert.AreEqual(0, _app.CommittedScore);
            Assert.IsTrue(_app.SavedRunAvailable);

            _app.SimulateAppRestartForTests();
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.IsTrue(_app.Menu.Visible);
            Assert.IsTrue(_app.SavedRunAvailable, "the saved run survives the simulated kill");
            Assert.IsTrue(_app.Menu.ContinueButton.Rect.gameObject.activeInHierarchy, "CONTINUE is offered on the menu");
            Assert.IsTrue(_app.Menu.NewRunButton.Rect.gameObject.activeInHierarchy, "NEW RUN is offered next to it");
            Assert.IsFalse(_app.Menu.PlayButton.Rect.gameObject.activeSelf, "the plain PLAY button is replaced while a run is waiting");
            StringAssert.Contains("LEVEL 1", _app.Menu.ContinueSubText);
            StringAssert.Contains("SCORE 0", _app.Menu.ContinueSubText);

            _app.PressAt(ButtonCenterToScreen(_app.Menu.ContinueButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsFalse(_app.DailyMode);
            Assert.IsFalse(_app.WeeklyMode);
            Assert.IsFalse(_app.PuzzleModeOn);
            Assert.AreEqual(Seed, _app.RunSeed);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(1, _app.Session.TapsUsed, "the saved tap is replayed");
            Assert.AreEqual(0, _app.Session.RemainingAt(burstCell), "the burst gem is gone after the restore");
            Assert.AreEqual(expectedPending, _app.PendingScore, "pending points of the restored board are rebuilt");
            Assert.AreEqual(0, _app.CommittedScore);
            Assert.AreEqual(reference.AliveCount, _app.Session.AliveCount);
            CollectionAssert.AreEqual(reference.Remaining, _app.Session.Remaining, "the board state matches the reference simulation");
            Assert.AreEqual("1 / " + _app.Session.TapBudget, FindText(_app, "TapsValue").text);
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"run_continue\"") && e.Contains("\"mode\":\"E\"")), "run_continue logged");

            // Continue playing: the board clears and the run moves on to round 2 (saved again).
            yield return FollowHintsUntilSolved(_app);
            yield return WaitForRound(_app, 2);
            Assert.Greater(_app.CommittedScore, 0);
            Assert.AreEqual(2, _app.RoundNumber);
            Assert.IsTrue(_app.SavedRunAvailable);

            // Simulated kill again: CONTINUE now shows round 2 with the banked score; NEW RUN asks, then discards it.
            _app.SimulateAppRestartForTests();
            yield return null;
            StringAssert.Contains("LEVEL 2", _app.Menu.ContinueSubText);
            StringAssert.Contains(_app.CommittedScore.ToString("N0"), _app.Menu.ContinueSubText);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.NewRunButton));
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible, "NEW RUN asks before discarding the saved run");
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.IsTrue(_app.SavedRunAvailable, "nothing is discarded before the confirmation");
            Assert.AreEqual("DISCARD SAVED RUN?", _app.Confirm.TitleText);
            StringAssert.Contains("LEVEL 2", _app.Confirm.SummaryText);
            _app.PressAt(ButtonCenterToScreen(_app.Confirm.ConfirmButton));
            yield return null;
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible);
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(0, _app.Session.TapsUsed, "NEW RUN starts a clean run instead of continuing");
            Assert.IsFalse(_app.OverlayVisible);

            // ---- Daily: the try is spent at start, and killing the app does not refund it: CONTINUE restores the attempt.
            _app.ShowMainMenu(); // abandon the fresh endless run, back to the menu
            yield return null;
            Assert.IsFalse(_app.SavedRunAvailable, "leaving a run through the main menu clears the saved run");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.DailyButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.DailyMode);
            Assert.AreEqual(1, _app.DailyUsed, "the Daily try is spent at the start of the attempt");
            Assert.AreEqual(2, _app.DailyAttemptsLeft);
            BoomLevel dailyCfg = _app.Level;
            BoomSession dailyRef = new BoomSession(dailyCfg);
            int dailyTapCell = FindBurstNotClearing(dailyCfg);
            if (dailyTapCell < 0) dailyTapCell = FirstCellWithThreshold(dailyCfg, 2);
            Assert.GreaterOrEqual(dailyTapCell, 0, "the Daily board has a reachable tap");
            TapOutcome dailyFirst = dailyRef.Tap(dailyTapCell);
            int dailyExpectedPending = dailyFirst.PointsGained;
            yield return PressCell(_app, dailyTapCell);
            yield return WaitTapSettled(_app);
            Assert.IsTrue(_app.SavedRunAvailable, "Daily attempts are resumable too");

            _app.SimulateAppRestartForTests();
            yield return null;
            Assert.IsTrue(_app.Menu.ContinueButton.Rect.gameObject.activeInHierarchy);
            StringAssert.StartsWith("DAILY 1", _app.Menu.ContinueSubText);
            Assert.AreEqual(1, _app.DailyUsed, "killing the app never refunds the Daily try");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ContinueButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.DailyMode);
            Assert.AreEqual(1, _app.DailyUsed, "CONTINUE resumes the same Daily attempt without spending another try");
            Assert.AreEqual(DailyChallenge.SeedFor(20261225), _app.RunSeed);
            Assert.AreEqual(1, _app.Session.TapsUsed);
            Assert.AreEqual(dailyExpectedPending, _app.PendingScore);

            // Leaving the resumed Daily attempt through PAUSE -> MAIN MENU ends it (the try stays spent).
            _app.Hud.PauseButton.Rect.gameObject.SetActive(true);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton)); // MAIN MENU
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.AreEqual(1, _app.DailyUsed);
            Assert.IsTrue(_app.Menu.PlayButton.Rect.gameObject.activeInHierarchy, "with no saved run the menu shows the plain PLAY button again");
            Assert.IsFalse(_app.Menu.ContinueButton.Rect.gameObject.activeInHierarchy);
        }

        // ------------------------------------------------------------------ alpha 0.12.1: saved-run fixes

        [UnityTest]
        public IEnumerator SavedRun_KillOnLastTap_ReopensRescueOffer_InsteadOfRefundingTap()
        {
            yield return EnsureApp();
            _app.ResetBestForTests();
            _app.SetTodayForTests(20261225);
            _app.ShowMainMenu();
            yield return null;
            _app.NewRun(Seed, 1);
            yield return null;
            yield return null;
            SetHudButtons(_app, false);

            BoomLevel cfg = _app.Level;
            List<int> waste = WasteSequence(cfg, cfg.TapBudget);
            Assert.AreEqual(cfg.TapBudget, waste.Count);
            for (int i = 0; i < waste.Count - 1; i++)
            {
                yield return PressCell(_app, waste[i]);
                Assert.IsFalse(_app.IsBusy, "non-burst taps settle immediately");
            }
            Assert.AreEqual(cfg.TapBudget - 1, _app.Session.TapsUsed);
            Assert.IsFalse(_app.Session.IsOver);

            // Final tap: press it and "kill" the app in the same frame, before FailSequence can show the overlay.
            _app.PressAt(CellToScreen(_app, waste[waste.Count - 1]));
            Assert.AreEqual(cfg.TapBudget, _app.Session.TapsUsed);
            Assert.IsTrue(_app.Session.IsFailed);
            _app.SimulateAppRestartForTests();
            yield return null;
            Assert.IsTrue(_app.InMenu);
            Assert.IsTrue(_app.SavedRunAvailable, "the snapshot after the last tap is kept");
            StringAssert.StartsWith("LEVEL 1", _app.Menu.ContinueSubText);

            // CONTINUE: the spent tap stays spent and the rescue offer reopens.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ContinueButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.AreEqual(cfg.TapBudget, _app.Session.TapsUsed, "CONTINUE must not refund the final tap");
            Assert.IsTrue(_app.Session.IsFailed, "the restored board has no taps left");
            Assert.AreEqual(0, _app.Session.TapsLeft);
            Assert.AreEqual(BoomHud.OverlayKind.Rescue, _app.OverlayKind, "the rescue offer reopens instead of a free extra tap");
            Assert.AreEqual("WATCH AD   +" + cfg.RescueTaps + " TAPS", _app.Hud.OverlayButton.Label.text);
            Assert.IsTrue(_app.SavedRunAvailable, "a failed board with a rescue offer is still resumable");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"run_continue\"") && e.Contains("\"failed\":true")),
                "run_continue records that the restored board failed");

            // Killing the app again at the rescue offer reopens the same offer (never a free tap).
            _app.SimulateAppRestartForTests();
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ContinueButton));
            yield return null;
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Rescue, _app.OverlayKind);
            Assert.AreEqual(cfg.TapBudget, _app.Session.TapsUsed);
            Assert.AreEqual(0, _app.Session.TapsLeft);

            // WATCH AD grants the rescue taps and keeps the run resumable with them.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return WaitAdAndRescue(_app);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsFalse(_app.Session.IsOver, "after the rescue the run continues");
            Assert.AreEqual(cfg.RescueTaps, _app.Session.TapsLeft);
            Assert.AreEqual(cfg.RescueTaps, _app.Session.ExtraTaps);
            Assert.IsTrue(_app.SavedRunAvailable);
        }

        [UnityTest]
        public IEnumerator SavedRun_KillAfterRescue_KeepsExtraTaps_AndBoardStaysPlayable()
        {
            yield return EnsureApp();
            _app.ResetBestForTests();
            _app.SetTodayForTests(20261225);
            _app.ShowMainMenu();
            yield return null;
            _app.NewRun(Seed, 1);
            yield return null;
            yield return null;
            SetHudButtons(_app, false);
            BoomLevel cfg = _app.Level;

            // Fail the board and take the rescue through the simulated ad.
            List<int> waste = WasteSequence(cfg, cfg.TapBudget);
            Assert.AreEqual(cfg.TapBudget, waste.Count);
            foreach (int c in waste) yield return PressCell(_app, c);
            yield return WaitOverlay(_app, 6f);
            Assert.AreEqual(BoomHud.OverlayKind.Rescue, _app.OverlayKind);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayButton));
            yield return WaitAdAndRescue(_app);
            Assert.AreEqual(cfg.TapBudget, _app.Session.TapsUsed);
            Assert.AreEqual(cfg.TapBudget + cfg.RescueTaps, _app.Session.TapBudget);
            Assert.AreEqual(cfg.RescueTaps, _app.Session.TapsLeft);
            Assert.AreEqual(cfg.RescueTaps, _app.Session.ExtraTaps);

            // Pick a rescue-tap cell that does not clear the board, and simulate it independently.
            int tapCell = -1;
            TapOutcome tapped = null;
            BoomSession reference = null;
            for (int c = 0; c < cfg.CellCount; c++)
            {
                BoomSession sim = new BoomSession(cfg);
                sim.GrantExtraTaps(cfg.RescueTaps);
                foreach (int w in waste) sim.Tap(w);
                if (sim.RemainingAt(c) <= 0) continue;
                TapOutcome o = sim.Tap(c);
                if (o != null && !o.Solved)
                {
                    tapCell = c;
                    tapped = o;
                    reference = sim;
                    break;
                }
            }
            Assert.GreaterOrEqual(tapCell, 0, "a non-clearing rescue tap must exist");
            Assert.IsFalse(_app.Session.IsOver);

            yield return PressCell(_app, tapCell);
            if (_app.IsBusy) yield return WaitTapSettled(_app);
            Assert.AreEqual(cfg.TapBudget + 1, _app.Session.TapsUsed, "one rescue tap was spent");
            Assert.AreEqual(tapped.PointsGained, _app.PendingScore);
            CollectionAssert.AreEqual(reference.Remaining, _app.Session.Remaining);
            Assert.IsFalse(_app.OverlayVisible);

            // Kill the app and CONTINUE: the granted rescue taps must be re-granted BEFORE the taps are replayed.
            _app.SimulateAppRestartForTests();
            yield return null;
            Assert.IsTrue(_app.SavedRunAvailable);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ContinueButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.AreEqual(cfg.RescueTaps, _app.Session.ExtraTaps, "the rescue taps are restored");
            Assert.AreEqual(cfg.TapBudget + cfg.RescueTaps, _app.Session.TapBudget);
            Assert.AreEqual(cfg.TapBudget + 1, _app.Session.TapsUsed, "the rescue tap spent before the kill is replayed");
            Assert.AreEqual(cfg.RescueTaps - 1, _app.Session.TapsLeft);
            Assert.IsFalse(_app.Session.IsOver, "the restored board is not locked out of taps");
            Assert.IsFalse(_app.OverlayVisible, "no rescue offer is needed after the continue");
            Assert.AreEqual(tapped.PointsGained, _app.PendingScore, "pending points of the rescue tap are rebuilt");
            CollectionAssert.AreEqual(reference.Remaining, _app.Session.Remaining, "the restored board matches the reference simulation");
            Assert.AreEqual((cfg.TapBudget + 1) + " / " + (cfg.TapBudget + cfg.RescueTaps), FindText(_app, "TapsValue").text);

            // The restored board accepts taps: the next tap advances the tap counter immediately.
            int nextCell = _app.Session.GetHint(out int nextOpt);
            Assert.GreaterOrEqual(nextCell, 0);
            Assert.Greater(nextOpt, 0);
            _app.PressAt(CellToScreen(_app, nextCell));
            Assert.AreEqual(cfg.TapBudget + 2, _app.Session.TapsUsed, "the board is playable after CONTINUE");
            yield return null;
            if (_app.IsBusy) yield return WaitTapSettled(_app);
        }

        [UnityTest]
        public IEnumerator SavedRun_DailyLastTapKill_EndsTheTry_WithoutRefundOrRescue()
        {
            yield return EnsureApp();
            _app.ResetBestForTests();
            _app.SetTodayForTests(20261225);
            _app.ShowMainMenu();
            yield return null;
            _app.Telemetry.ClearMemory();

            _app.PressAt(ButtonCenterToScreen(_app.Menu.DailyButton));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.DailyMode);
            Assert.AreEqual(1, _app.DailyUsed);
            Assert.IsFalse(_app.ConfirmVisible, "no confirmation is needed when there is no saved run");
            SetHudButtons(_app, false);

            BoomLevel cfg = _app.Level;
            List<int> waste = WasteSequence(cfg, cfg.TapBudget);
            Assert.AreEqual(cfg.TapBudget, waste.Count);
            for (int i = 0; i < waste.Count - 1; i++) yield return PressCell(_app, waste[i]);
            Assert.AreEqual(cfg.TapBudget - 1, _app.Session.TapsUsed);

            // Last tap, then kill in the same frame.
            _app.PressAt(CellToScreen(_app, waste[waste.Count - 1]));
            Assert.IsTrue(_app.Session.IsFailed);
            _app.SimulateAppRestartForTests();
            yield return null;
            Assert.IsTrue(_app.SavedRunAvailable);
            StringAssert.StartsWith("DAILY 1", _app.Menu.ContinueSubText);

            // CONTINUE restores the failed board and settles the Daily attempt: DAILY DONE, no rescue, no refunded tap.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ContinueButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.AreEqual(cfg.TapBudget, _app.Session.TapsUsed, "the final tap stays spent in Daily too");
            Assert.IsTrue(_app.Session.IsFailed);
            Assert.AreEqual(BoomHud.OverlayKind.GameOver, _app.OverlayKind, "Daily out of taps ends on the game-over panel");
            Assert.AreEqual("DAILY DONE", FindText(_app, "PanelTitle").text);
            Assert.AreEqual(1, _app.DailyUsed, "the try is neither refunded nor spent twice");
            Assert.AreEqual(2, _app.DailyAttemptsLeft);
            Assert.IsFalse(_app.SavedRunAvailable, "a settled Daily run has nothing left to continue");
            Assert.AreEqual(1, _app.Telemetry.Events.Count(e => e.Contains("\"e\":\"run_end\"") && e.Contains("\"daily\":true") && e.Contains("\"cause\":\"out_of_taps\"")),
                "the settled Daily run logs exactly one run_end");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"daily_end\"") && e.Contains("\"used\":1")));
        }

        [UnityTest]
        public IEnumerator SavedRun_ConfirmBeforeDiscard_CancelAndEscapeKeepIt_ConfirmSwitchesMode()
        {
            yield return EnsureApp();
            _app.ResetBestForTests();
            _app.SetTodayForTests(20261225);
            _app.ShowMainMenu();
            yield return null;
            _app.Telemetry.ClearMemory();
            _app.NewRun(Seed, 1);
            yield return null;
            yield return null;
            SetHudButtons(_app, false);
            int tapCell = WasteSequence(_app.Level, 1)[0];
            yield return PressCell(_app, tapCell);
            yield return WaitTapSettled(_app);
            _app.SimulateAppRestartForTests();
            yield return null;
            Assert.IsTrue(_app.SavedRunAvailable);
            Assert.IsTrue(_app.Menu.ContinueButton.Rect.gameObject.activeInHierarchy);

            // DAILY while a run is waiting: asks first, consumes nothing.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.DailyButton));
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible, "DAILY asks before discarding the saved run");
            Assert.AreEqual("DISCARD SAVED RUN?", _app.Confirm.TitleText);
            StringAssert.Contains("LEVEL 1", _app.Confirm.SummaryText);
            StringAssert.Contains("SCORE 0", _app.Confirm.SummaryText);
            Assert.AreEqual("Starting DAILY CHALLENGE deletes this saved run.", _app.Confirm.MessageText);
            Assert.AreEqual("DISCARD & START", _app.Confirm.ConfirmButton.Label.text);
            Assert.AreEqual("KEEP RUN", _app.Confirm.CancelButton.Label.text);
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.IsTrue(_app.Menu.Visible);
            Assert.AreEqual(0, _app.DailyUsed, "the Daily try is not spent while the dialog is open");
            Assert.IsTrue(_app.SavedRunAvailable);

            // The dialog is modal: a tap on another menu card is swallowed.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.WeeklyButton));
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible, "the dialog stays open");
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.IsFalse(_app.WeeklyMode);
            Assert.AreEqual(0, _app.WeeklyUsed);

            // Escape cancels and keeps the saved run.
            _app.PressEscapeForTests();
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible);
            Assert.IsTrue(_app.SavedRunAvailable);
            Assert.IsTrue(_app.Menu.ContinueButton.Rect.gameObject.activeInHierarchy);
            StringAssert.StartsWith("LEVEL 1", _app.Menu.ContinueSubText);
            Assert.IsFalse(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"daily_open\"")), "a cancelled press does not log daily_open");

            // WEEKLY -> KEEP RUN keeps everything as well.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.WeeklyButton));
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible);
            Assert.AreEqual("Starting WEEKLY GAUNTLET deletes this saved run.", _app.Confirm.MessageText);
            _app.PressAt(ButtonCenterToScreen(_app.Confirm.CancelButton));
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible);
            Assert.AreEqual(0, _app.WeeklyUsed);
            Assert.IsTrue(_app.SavedRunAvailable);

            // NEW RUN -> confirm discards the old run and starts a fresh endless run.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.NewRunButton));
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible, "NEW RUN asks before discarding the saved run");
            StringAssert.Contains("LEVEL 1", _app.Confirm.SummaryText);
            Assert.AreEqual("A NEW RUN starts fresh and deletes this saved run.", _app.Confirm.MessageText);
            _app.PressAt(ButtonCenterToScreen(_app.Confirm.ConfirmButton));
            yield return null;
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible);
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsFalse(_app.DailyMode);
            Assert.IsFalse(_app.WeeklyMode);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(0, _app.Session.TapsUsed, "the fresh run starts clean");

            // Kill again: the fresh run is saved; DAILY -> confirm really starts Daily and replaces it.
            _app.SimulateAppRestartForTests();
            yield return null;
            StringAssert.StartsWith("LEVEL 1", _app.Menu.ContinueSubText);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.DailyButton));
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible);
            _app.PressAt(ButtonCenterToScreen(_app.Confirm.ConfirmButton));
            yield return null;
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible);
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.DailyMode);
            Assert.AreEqual(1, _app.DailyUsed, "the confirmed Daily start spends its try");
            Assert.AreEqual(DailyChallenge.SeedFor(20261225), _app.RunSeed);
            Assert.AreEqual(1, _app.Telemetry.Events.Count(e => e.Contains("\"e\":\"daily_open\"")), "daily_open is logged once, on the confirmed start");

            // Kill Daily: CONTINUE would resume Daily, but WEEKLY -> confirm replaces it.
            _app.SimulateAppRestartForTests();
            yield return null;
            StringAssert.StartsWith("DAILY 1", _app.Menu.ContinueSubText);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.WeeklyButton));
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible);
            StringAssert.StartsWith("DAILY 1", _app.Confirm.SummaryText);
            Assert.AreEqual("Starting WEEKLY GAUNTLET deletes this saved run.", _app.Confirm.MessageText);
            _app.PressAt(ButtonCenterToScreen(_app.Confirm.ConfirmButton));
            yield return null;
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible);
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.WeeklyMode);
            Assert.IsFalse(_app.DailyMode);
            Assert.AreEqual(1, _app.WeeklyUsed, "the confirmed Weekly start spends its try");
            Assert.IsTrue(_app.Telemetry.Events.Any(e => e.Contains("\"e\":\"weekly_open\"") && e.Contains("\"week\":20261221")));
        }

        [UnityTest]
        public IEnumerator SavedRun_PlayingPuzzle_KeepsTheSavedRun_AndLeavingReturnsToIt()
        {
            yield return EnsureApp();
            _app.ResetBestForTests();
            _app.SetTodayForTests(20261225);
            _app.ShowMainMenu();
            yield return null;
            _app.NewRun(Seed, 1);
            yield return null;
            yield return null;
            SetHudButtons(_app, false);
            int tapCell = WasteSequence(_app.Level, 1)[0];
            yield return PressCell(_app, tapCell);
            yield return WaitTapSettled(_app);
            int expectedPending = _app.PendingScore;
            _app.SimulateAppRestartForTests();
            yield return null;
            Assert.IsTrue(_app.SavedRunAvailable);
            StringAssert.StartsWith("LEVEL 1", _app.Menu.ContinueSubText);

            // Play puzzle 1 and leave it through PAUSE -> MAIN MENU: the endless run stays saved.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesButton));
            yield return new WaitForSecondsRealtime(0.28f);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzleButton(0)));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsTrue(_app.PuzzleModeOn);
            Assert.IsTrue(_app.SavedRunAvailable, "starting a puzzle must not clear the saved run");

            SetHudButtons(_app, true);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton)); // MAIN MENU
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.IsTrue(_app.SavedRunAvailable, "leaving a puzzle through MAIN MENU keeps the saved run");
            Assert.IsTrue(_app.Menu.ContinueButton.Rect.gameObject.activeInHierarchy, "CONTINUE is still offered");
            StringAssert.StartsWith("LEVEL 1", _app.Menu.ContinueSubText);

            // Play puzzle 1 again, clear it with hint play and leave through the result panel: still kept.
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesButton));
            yield return new WaitForSecondsRealtime(0.28f);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzleButton(0)));
            yield return null;
            yield return null;
            Assert.IsTrue(_app.PuzzleModeOn);
            SetHudButtons(_app, false);
            yield return FollowHintsUntilSolved(_app);
            yield return WaitOverlay(_app, 8f);
            Assert.AreEqual(BoomHud.OverlayKind.Puzzle, _app.OverlayKind);
            Assert.IsTrue(_app.Hud.PuzzleResultSolved);
            Assert.IsTrue(_app.SavedRunAvailable, "clearing a puzzle keeps the saved run");
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlaySecondaryButton)); // PUZZLES
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Menu, _app.CurrentScreen);
            Assert.AreEqual(BoomMenu.MenuPage.Puzzles, _app.Menu.Page);
            Assert.IsTrue(_app.SavedRunAvailable, "leaving the cleared puzzle keeps the saved run");
            _app.PressAt(ButtonCenterToScreen(_app.Menu.PuzzlesCloseButton));
            yield return null;
            Assert.AreEqual(BoomMenu.MenuPage.Main, _app.Menu.Page);

            // CONTINUE resumes the untouched endless run (tap and pending points restored).
            Assert.IsTrue(_app.Menu.ContinueButton.Rect.gameObject.activeInHierarchy);
            Assert.IsTrue(_app.SavedRunAvailable);
            _app.PressAt(ButtonCenterToScreen(_app.Menu.ContinueButton));
            yield return null;
            yield return null;
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsFalse(_app.PuzzleModeOn);
            Assert.IsFalse(_app.DailyMode);
            Assert.AreEqual(Seed, _app.RunSeed);
            Assert.AreEqual(1, _app.Session.TapsUsed, "the endless tap made before the puzzle is still there");
            Assert.AreEqual(expectedPending, _app.PendingScore);
            Assert.AreEqual(3, _app.PuzzleStarsFor(0), "the clean par clear of puzzle 1 was banked as well");
        }

        [UnityTest]
        public IEnumerator PauseNewRun_AsksFirst_CancelKeepsTheRun_ConfirmStartsFresh()
        {
            yield return Setup(1, Seed);
            SetHudButtons(_app, false);
            int tapCell = WasteSequence(_app.Level, 1)[0];
            yield return PressCell(_app, tapCell);
            yield return WaitTapSettled(_app);
            Assert.IsTrue(_app.SavedRunAvailable);

            SetHudButtons(_app, true);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayTertiaryButton)); // NEW RUN
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible, "NEW RUN from pause asks before discarding the saved run");
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind, "the pause panel stays underneath as the cancel target");
            Assert.AreEqual(1, _app.Session.TapsUsed, "no new run starts while the dialog is open");

            // KEEP RUN returns to the pause panel with the run intact.
            _app.PressAt(ButtonCenterToScreen(_app.Confirm.CancelButton));
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible);
            Assert.IsTrue(_app.Paused);
            Assert.AreEqual(BoomHud.OverlayKind.Pause, _app.OverlayKind);
            Assert.AreEqual(1, _app.Session.TapsUsed);
            Assert.AreEqual(0, _app.Score);

            // Escape cancels the dialog first, a second Escape resumes the board.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayTertiaryButton));
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible);
            _app.PressEscapeForTests();
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible);
            Assert.IsTrue(_app.Paused);
            _app.PressEscapeForTests();
            yield return null;
            Assert.IsFalse(_app.Paused);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.AreEqual(1, _app.Session.TapsUsed, "the run survived both cancels");

            // Pause -> NEW RUN -> DISCARD & START begins a clean run.
            _app.PressAt(ButtonCenterToScreen(_app.Hud.PauseButton));
            yield return null;
            _app.PressAt(ButtonCenterToScreen(_app.Hud.OverlayTertiaryButton));
            yield return null;
            Assert.IsTrue(_app.ConfirmVisible);
            _app.PressAt(ButtonCenterToScreen(_app.Confirm.ConfirmButton));
            yield return null;
            yield return null;
            Assert.IsFalse(_app.ConfirmVisible);
            Assert.AreEqual(AppScreen.Game, _app.CurrentScreen);
            Assert.IsFalse(_app.OverlayVisible);
            Assert.IsFalse(_app.Paused);
            Assert.AreEqual(1, _app.RoundNumber);
            Assert.AreEqual(0, _app.Score);
            Assert.AreEqual(0, _app.Session.TapsUsed);
        }

        /// <summary>Finds a 1-gem whose burst does not clear the whole board (so the round continues after the tap).</summary>
        private static int FindBurstNotClearing(BoomLevel cfg)
        {
            for (int c = 0; c < cfg.CellCount; c++)
            {
                if (cfg.Thresholds[c] != 1) continue;
                BoomSession sim = new BoomSession(cfg);
                TapOutcome o = sim.Tap(c);
                if (o != null && o.TappedBurst && !o.Solved) return c;
            }
            return -1;
        }

        /// <summary>Collects the three puzzle result star images from the HUD (null when missing).</summary>
        private static Image[] HudStars(BoomApp app)
        {
            Image[] stars = new Image[3];
            for (int i = 0; i < 3; i++) stars[i] = app.Hud.PuzzleStar(i);
            return stars;
        }

        /// <summary>Counts stars among the three result icons that are drawn in the earned gold colour.</summary>
        private static int CountFilledStars(Image[] stars)
        {
            int n = 0;
            for (int i = 0; i < stars.Length; i++)
            {
                Assert.IsNotNull(stars[i], "puzzle result star " + i + " missing");
                if (stars[i].color == BoomPalette.Gold) n++;
            }
            return n;
        }
    }
}
