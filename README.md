# Chainoku — alpha 0.12

> **Ime:** igra za sada ostaje **Chainoku** (radni brend; konačno ime se bira kasnije, na osnovu igre).
> Interna imena u kodu (folder `Assets/BoomChain`, namespace-ovi `BoomChain.*`, klase `BoomApp`…)
> su ostala iz radnog naziva „BoomChain“ i ne vide se igraču; korisnik vidi samo brend **Chainoku**
> (prozor, meni, ikonica, paket `com.hexflow.chainoku`). Ime je provereno pretragom Play prodavnice
> („No results for chainoku“) — to nije pravna garancija (vidi Ograničenja).

Tap-only endless puzzle sa **lančanim reakcijama**. **Alpha 0.12** je balansna i „fair-play“ runda
posle spoljne recenzije: **teži balans** (rezervni tapovi svedeni na +70% / +4 / +3 / +2, rescue
max(3, 15% budžeta), streak množitelj ograničen na **×5**, pragovi rangova prekalibrisani),
**pošteni hintovi** (3 besplatna po partiji, dalje uz simuliranu nagradnu reklamu; Daily i Weekly
bez hintova; puzzle sa hintom vredi najviše 1★), **CONTINUE posle gašenja aplikacije** (auto-save
endless / Daily / Weekly partije + tiho ponavljanje tapova tekuće table), **pokušaji Daily/Weekly
se troše na startu** (nema refund-a gašenjem aplikacije), **prvo pokretanje ide pravo u tutorijal**,
tablet-safe skaliranje, Android Back izlazi iz igre na glavnom meniju, SHARE poruke nose Play
Store link, a shockwave/mega prstenovi su smanjeni da ne prekrivaju tablu. Sve iz 0.11 (Weekly
Gauntlet, Best-Run Pace, velika PAUSE, info kartica) i 0.10 (Chain Rank, 12 PUZZLES) ostaje.

## Preview (alpha 0.12)

**Web preview sa screenshotovima i download linkovima:** https://gligorijes.github.io/Playstore-game-with-no-name/

| Glavni meni | CONTINUE posle app kill | Prvo pokretanje → tutorijal |
|---|---|---|
| ![Glavni meni](docs/screenshots/menu.png) | ![CONTINUE](docs/screenshots/continue.png) | ![Tutorijal](docs/screenshots/tutorial.png) |

| Weekly Gauntlet (NO HINTS) | Weekly pauza | Partija (HINT ×3 + info strip) |
|---|---|---|
| ![Weekly Gauntlet](docs/screenshots/weekly.png) | ![Weekly pauza](docs/screenshots/weekly_pause.png) | ![Partija](docs/screenshots/gameplay.png) |

| Game Over + Chain Rank | Puzzles | Puzzle 1 |
|---|---|---|
| ![Game Over](docs/screenshots/gameover.png) | ![Puzzles](docs/screenshots/puzzles.png) | ![Puzzle 1](docs/screenshots/puzzle.png) |

| Puzzle rezultat ★★★ (bez hint-a) | Profil | Settings |
|---|---|---|
| ![Puzzle rezultat](docs/screenshots/puzzle_result.png) | ![Profil](docs/screenshots/profile.png) | ![Settings](docs/screenshots/settings.png) |

- **Android APK (test):** [`Build/Android/Chainoku.apk`](Build/Android/Chainoku.apk) (**33.3 MB**)
- **Android AAB (Play, debug-signed):** [`Build/Android/Chainoku.aab`](Build/Android/Chainoku.aab) (**33.3 MB**)
- **Windows build:** [`Build/Chainoku-0.12.0-Windows.zip`](Build/Chainoku-0.12.0-Windows.zip) (**31.5 MB**)

## Šta je novo u alpha 0.12 (balans, hintovi, CONTINUE, fair-play)

1. **Teži balans (kritika #1 iz recenzije)** — `LevelGenerator.Finish` više ne koristi procentualni
   slack po tieru; nova kriva `SlackFor(round, plannedTaps)`:
   - runde 1–2: `max(2, round(planned × 0.70))` (generozan onboarding),
   - runde 3–6: **+4** tapa, runde 7–14: **+3**, runde 15+: **+2**.
   `RescueTapsFor(budget) = max(3, round(budget × 0.15))` (ranije max(5, 20%)). Simulacija u
   projektu (200 partija bota „tapni najmanji broj“, isti seedovi): sa novom krivom bot bez rescue-a
   stiže do ~7. nivoa (72 tapa), sa 3 rescue-a do ~12–13. nivoa; ranije je sa rescue-ima išao 26+.
   Pametan igrač i dalje ide daleko, ali od 3. nivoa planiranje počinje da odlučuje.
   **Streak množitelj je ograničen na ×5** (`BoomSession.StreakMultiplier`, `MaxStreakMultiplier = 5`):
   HUD/pauza prikazuju `STREAK ×5` kao maksimum, clear bonus se više ne množi beskonačno.
   **Chain Rank pragovi su prekalibrisani** za novu ekonomiju (perfect bot sa ×5 capom: ~16k posle
   10 tabli, ~25k posle 15, ~35k posle 21, ~51k posle 30): `ROOKIE 0`, `SPARK 400`, `CHAINER 1.200`,
   `TACTICIAN 3.000`, `ORBITER 5.000`, `MASTER 8.000`, `GRANDMASTER 12.000`, `ARCHITECT 17.000`,
   `COSMIC LEGEND 25.000`, `CHAIN LEGEND 35.000`.
2. **Hintovi više nisu besplatni/neograničeni (kritika #2)** — `BoomApp.MaxFreeHints = 3` po partiji:
   - HUD dugme: `HINT ×3` → `HINT ×2` → `HINT ×1` → `HINT • AD`; kada se potroše besplatni,
     pritisak pokreće **simuliranu nagradnu reklamu** (ista `PlaySimulatedAd` infrastruktura, 1.8 s u
     exe-u / 0.25 s u batch-u), pa deli još jedan hint (`_hintAdPending` → `OnAdFinished` →
     `ShowHintNow(true)`; telemetrija `hint_ad`, `hint` sa `ad`/`free_left`/`puzzle` poljima);
   - **Daily i Weekly**: hint je ukinut — dugme je zatamnjeno i piše `NO HINTS`, `HintsAllowed=false`,
     `OnHint`/tap na dugme se ignorišu;
   - **PUZZLES**: hint je dozvoljen i troši isti budžet od 3, ali `PuzzleMode.StarsForTaps(level, taps,
     hintUsed: true)` vraća najviše **1★** (bez obzira na par); `_boardHintUsed` se čuva po tabli,
     `ShowPuzzleResult` i `PUZZLE CLEARED` baner koriste istu funkciju, pa hinted clear nikad ne
     daje 2★/3★ (i ne može da „pokvari“ postojeće 3★ jer `MergeStars` čuva najbolje).
3. **CONTINUE posle gašenja aplikacije (kritika #3)** — `Chainoku.SavedRun` (+ parses `SavedRunState`):
   - `SaveRunState()` se zove posle svake „sletele“ promene: kraj `LoadRound`-a (nova tabla), posle
     quick hita, posle kaskade koja ne čisti tablu, posle rescue-a, posle hint-a; ne snima se tokom
     replay-a, u Puzzle modu, u prvoj (tutorijal) partiji, ni kad je run već gotov;
   - čuva: mode (E/D/W), seed, nivo, daily/week ključeve, bankovani skor, streak, iskorišćene rescue-e
     (standard/bonus + rescue na tabli), boarde, best chain, ukupne tapove, startBest (all-time /
     daily / weekly), preostale hintove, boardHintUsed, listu tapova tekuće table i Best-Run Pace
     splitove;
   - na sledećem pokretanju (ili posle `SimulateAppRestartForTests`) meni umesto PLAY dugmeta
     prikazuje **CONTINUE** (620×232, sa podnaslovom `LEVEL 4 • SCORE 2,310` / `DAILY 3 • SCORE …`
     / `WEEKLY 2/5 • SCORE …`) i **NEW RUN** (300×232). CONTINUE diže nivo, rebuild-uje tablu,
     tiho odigra sačuvane tapove (`BoomSession.Tap` + `Board.SyncSilent`), sabere `PendingScore`
     iz `PointsGained` tih tapova i vrati HUD; loguje `run_continue`;
   - Daily/Weekly save se odbacuje ako je datum/nedelja u međuvremenu promenjena; gašenje aplikacije
     više ne vraća pokušaj jer se pokušaji troše na startu (tačka 4);
   - izlazak iz partije preko PAUSE → MAIN MENU i game over brišu saved run; promena teme/LITE
     (rebuild canvasa) i obično otvaranje menija ga NE brišu.
4. **Daily/Weekly pokušaji se troše na startu (kritika #4)** — `StartDailyRun` / `StartWeeklyRun`
   inkrementiraju `_dailyUsed` / `_weeklyUsed` i odmah čuvaju profil; `EndDailyAttempt` /
   `EndWeeklyAttempt` više ne uvećavaju brojač, samo upisuju best/streak/statistiku. Prekidanje
   aplikacije usred Daily/Weekly partije zato ne osvežava pokušaj (a CONTINUE omogućava da se isti
   pokušaj nastavi).
5. **SHARE link (kritika #7)** — `ShareLinks.PlayStore = https://play.google.com/store/apps/details?id=com.hexflow.chainoku`
   se dodaje na kraj svih četiri share poruke (`RunShare`, `DailyChallenge.ShareText`,
   `WeeklyChallenge.ShareText`, `PuzzleMode.ShareText`). Link će raditi kada igra izađe na Play;
   do tada je to pravi package link.
6. **Prvi minut i Android UX** —
   - nov profil (`!_tutorialDone`) pri pokretanju ide **pravo u tutorijal** (`Awake` → `StartRunFromUi`),
     bez menija; posle tutorijala/partije meni je normalno dostupan;
   - **Android Back** na glavnom meniju (kad nijedna podstranica nije otvorena) izlazi iz igre
     (`Application.Quit()`, no-op u editoru i batch testovima);
   - **CanvasScaler**: u portretu, uređaji širi od 9:16 (tableti) skaliraju po visini (canvas je
     uvek ≥ 1920 visok i ≥ 1080 širok), viši telefoni po širini; pejzažni test runner zadržava staro
     ponašanje;
   - shockwave prstenovi (200 umesto 250 baze, 1.55–1.95× umesto 2.15–2.75×, slabiji halo) i MEGA
     CHAIN prstenovi (520 baze, 2.35× umesto 620/3.30×) su manji da lanac ostane čitljiv;
   - `HINT` dugme menja label (`HINT ×3` / `HINT • AD` / `NO HINTS`); velika PAUSE i HINT su i dalje
     dole (466×168).
7. **Verzija i testovi** — `Version = 0.12.0-alpha`, `VersionName 0.12.0`, `VersionCode 12`;
   **EditMode 34/34** (novi `Scoring_StreakMultiplier_CapsAtFive_And_SlackCurve_Tightens`,
   prošireni `PuzzleMode_...` za hint cap, `ChainRank_...` za nove pragove, share testovi za Play link),
   **PlayMode 29/29** (novi `Puzzle_HintCapsStarsAtOne_AndHintsAreBudgeted`,
   `SavedRun_ContinueAfterAppKill_RestoresEndlessAndDaily_NewRunDiscardsIt`; prošireni hint test za
   3 besplatna hinta + ad, Daily/Weekly testovi za trošenje na startu i `NO HINTS`, layout test za
   CONTINUE/NEW RUN red, hint labele i ×5 cap).
8. **Buildovi** — Windows exe, `Chainoku.apk` (33.3 MB), `Chainoku.aab` (33.3 MB),
   `Chainoku-0.12.0-Windows.zip` (31.5 MB); APK manifest: `com.hexflow.chainoku` 0.12.0 (12),
   `UnityPlayerActivity` `enabled=true`/`exported=true`, MAIN/LAUNCHER, samo `VIBRATE` (+ interni
   receiver permission), **bez INTERNET-a**.

## Istorija izmena

Starije verzije (alpha 0.7 – 0.11: Weekly Gauntlet, Best-Run Pace, Chain Rank, Puzzles, LITE itd.)
su u [CHANGELOG.md](CHANGELOG.md).

## Kako pokrenuti

- **Najbrže:** pokreni `Build\Windows\Chainoku.exe` (prozor 360×640, bez Editora).
  - `-reset` — briše ceo profil (kao nov igrač): skorove, dostignuća, streak, statistiku, savete,
    temu, zvuk/vibraciju, saved run i tutorial flag; **prvo pokretanje posle toga ide pravo u tutorijal**
    (meni se preskače dok se tutorijal ne završi ili preskoči).
  - `-seed N` / `-round N` — dev prečica: preskače meni i tutorijal i odmah kreće normalna partija
    sa tim seed-om, odnosno od tog nivoa (npr. `Chainoku.exe -round 3 -seed 12345`).
- **Iz Unity-ja:** Unity Hub → Add → `Projekti\BoomChain` (editor 6000.3.10f1) → otvori
  `Assets/BoomChain/Scenes/Main.unity` → **Play** (radi i u praznoj sceni).
- **Ponovni build exe-a:** meni **Chainoku → Build Windows Prototype**, ili batchmode:
  `Unity.exe -batchmode -quit -projectPath <proj> -executeMethod BoomChain.EditorTools.BoomEditorTools.BuildWindows -logFile <log>`
- **Android (telefoni testera):** `Build\Android\Chainoku.apk` (**33.3 MB**; IL2CPP,
  `arm64-v8a` + `armeabi-v7a`, min Android 7.1 (API 25), target 36, zaključan portret).
  Dozvole: **samo `VIBRATE`** (haptika) + Unity/AndroidX interni `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`;
  **nema INTERNET dozvole** — igra je potpuno offline. `Assets/Plugins/Android/AndroidManifest.xml`
  dodaje VIBRATE; provereno `aapt2 dump badging/xmltree` posle builda.
  - `Build\Android\Chainoku.aab` (**33.3 MB**) je bundle za Play (potpisan debug ključem — treba
    release keystore za upload).
  - Build: meni **Chainoku → Build Android APK (testers)** / **Build Android App Bundle (Play)**,
    ili batchmode `-executeMethod BoomChain.EditorTools.BoomEditorTools.BuildAndroidApk` (odnosno
    `BuildAndroidAab`). Inkrementalni build ~30–90 s.
  - Profil i playtest log se čuvaju lokalno; **SETTINGS → EXPORT STATS** otvara folder sa logom
    (na Androidu obično `Android/data/com.hexflow.chainoku/files/`).

## Meniji i tokovi

```
(prvo pokretanje novog profila: odmah TUTORIJAL, bez menija)
GLAVNI MENI
 ├─ [CHAIN RANK pilula] ── ROOKIE … CHAIN LEGEND + progress bar ka sledećem rangu
 ├─ PLAY ──▶ (nov profil) TUTORIJAL (19 gemova) ─▶ ista partija: WARMUP tabla (nivo 2) ─▶ random 3+
 │           (stari profil) PARTIJA od nivoa 1
 ├─ [ako postoji sačuvana partija: PLAY se menja u CONTINUE (LEVEL/DAILY/WEEKLY n • SCORE s) + NEW RUN]
 │           CONTINUE ─▶ vraća saved run (tiho ponavlja tapove tekuće table, pending, streak, rescue-e, hintove)
 │           NEW RUN  ─▶ počinje novu partiju (stari saved run se briše)
 ├─ DAILY ──▶ današnji seed, nivo 1, 3 pokušaja (troše se na startu), bez rescue-a i hintova (NO HINTS)
 │            └─ GAME OVER „DAILY DONE“ ─▶ NEXT TRY (dok ima pokušaja) / PLAY ENDLESS
 ├─ WEEKLY ──▶ ovonedeljni seed, 5 tabli (tierovi 1–5), 3 pokušaja (troše se na startu), bez rescue-a i hintova
 │             ├─ 5/5 očišćeno ─▶ GAME OVER „GAUNTLET CLEARED“ (nema 6. table)
 │             ├─ pad ─▶ GAME OVER „WEEKLY DONE“ (nema rescue-a)
 │             ├─ [NEXT TRY • n LEFT | PLAY ENDLESS] [SHARE] [MAIN MENU]
 │             └─ kartica: 3 TRIES LEFT / DONE • NEXT 2d 05h  +  BEST … / NO SCORE YET
 ├─ PUZZLES ──▶ stranica 3×4 čipova (12 tabli, ★ 0–3, TOTAL STARS n / 36)
 │               ├─ zaključan čip ─▶ „LOCKED • Clear Puzzle N to unlock Puzzle N+1“
 │               └─ otvoren čip ─▶ PUZZLE n (fiksna tabla, par pragovi, bez rescue-a)
 │                                   ├─ clear ─▶ PUZZLE CLEARED baner + ★★★ rezultat panel
 │                                   │            [NEXT PUZZLE] [SHARE] [PUZZLES] (poslednji: BACK/MAIN MENU)
 │                                   └─ pad ─▶ OUT OF TAPS (0★) [RETRY PUZZLE] [PUZZLES]
 ├─ HOW TO PLAY
 ├─ SETTINGS ── SOUND ON/OFF • VIBRATION ON/OFF • EFFECTS FULL/LITE • EXPORT STATS
 │               • RESET PROGRESS (2 klika: briše i zvezdice i rang) • BACK
 └─ PROFILE ── 8 statistika • RECENT RUNS (10 barova) • 6 tema • 18 dostignuća
               • chain rank red • BACK
```

### Partija (tok)

```
PLAY ─▶ tabla ── tap ──▶ quick hit (broj −1) ili burst → kaskada (CHAIN ×N za 3+, MEGA CHAIN ×N za 12+)
          │
          ├─ tabla očišćena ─▶ LEVEL CLEAR baner (roll-up poena + ×N STREAK + N-CHAIN + „PAR!“ ako je bez
          │                    hint-a na paru) ─▶ sledeća tabla; novi best preko praga ranga ─▶ RANK UP toast;
          │                    posle svake table info strip ažurira Best-Run Pace (VS BEST RUN …)
          ├─ ostalo 0 tapova ─▶ OUT OF TAPS:
          │      klasična partija: WATCH AD (+N tapova; 2 standardna + 1 bonus rescue) ili END RUN
          │      Daily / Weekly: nema rescue-a → odmah GAME OVER („DAILY DONE“ / „WEEKLY DONE“)
          └─ GAME OVER panel: rezultat, NEW BEST/BEST, nivo, boardi, [PLAY AGAIN | NEXT TRY],
                 [REPLAY ×N] [SHARE] [MAIN MENU], CHAIN RANK strip + progress bar, confetti iza panela
```

### Daily Challenge (pravila)

- Seed = `DailyChallenge.SeedFor(yyyyMMdd)` (FNV-1a 64 + SplitMix finalizer) — deterministički, pa
  svi igrači dobijaju isti niz tabla za isti lokalni datum.
- **3 pokušaja po danu** (`DailyUsed` se čuva); **pokušaj se troši odmah na startu** Daily partije
  (0.12), pa gašenje aplikacije ne vraća pokušaj. Ako je partija u toku, auto-save omogućava
  CONTINUE istog dana; posle ponoći se sačuvani Daily odbacuje. Izlazak u meni preko pauze ili
  NEW RUN napušta pokušaj (pokušaj ostaje potrošen). Zato pauza u Daily-ju piše
  „Daily Challenge • leaving ends this try“.
- Nema rescue-a, nema reklamnog overlay-a i **nema hintova** (`NO HINTS`) u Daily-ju. Nivo 1 je uvek
  random 19-poljna tabla.
- **Streak:** prvi završen pokušaj dana (bilo koji skor ≥ 0) produžava niz ako je juče igrano
  (`+1`), inače počinje od 1; ostali pokušaji istog dana ne menjaju streak. „Alive“ streak se
  prikazuje danas i sutra (jednodnevni grace), posle praznog dana je 0. Lifetime best streak se
  čuva i otključava teme.
- `DAILY` kartica u meniju (leva od tri kartice u redu ispod PLAY-a): prva linija
  `3 TRIES LEFT` ili `3 TRIES  •  STREAK n` (u DONE stanju `DONE  •  NEXT HH:MM:SS`, countdown se
  osvežava svake sekunde), druga linija `BEST 12,345` / `NO SCORE YET` (posle ponoći
  `EnsureDailyRollover` resetuje pokušaje i dnevni best, streak ostaje ako je juče igrano; pritisak
  kad su pokušaji potrošeni ne startuje partiju).
- **Share tekst (Daily):**
  `Chainoku Daily • Dec 25` / `Score 12,340 • Level 7 • Best chain ×14` /
  `Tries used: 2/3 • Daily streak 5` / `Can you beat today's Chainoku Daily?` + Play Store link
  (`ShareLinks.PlayStore`).

### Weekly Gauntlet (pravila)

- **Week key** = ponedeljak lokalne nedelje (`yyyyMMdd`), npr. 21.12.2026. za nedelju 21.–27.12.;
  `WeeklyChallenge.SeedFor(weekKey)` (FNV-1a 64 + SplitMix) daje isti niz od **5 tabli** (generator
  `LevelGenerator.Generate(seed, round)` za runde 1–5: 19, 19, 22–26, 22–26, 26–30 polja) svima.
- **3 pokušaja nedeljno** (`Chainoku.Weekly.Key/Used/Best`); **pokušaj se troši odmah na startu**
  (0.12), pa gašenje aplikacije ne refundira pokušaj (auto-save omogućava CONTINUE u istoj nedelji).
  Izlazak u meni preko pauze ili NEW RUN napušta pokušaj. Nema rescue-a, tutorijala ni hintova
  (`NO HINTS`).
- **Tok:** HUD `WEEKLY n / 5`; pad → GAME OVER `WEEKLY DONE`; svih 5 tabli → GAME OVER
  `GAUNTLET CLEARED` (nema 6. table). Primarno dugme `NEXT TRY • n LEFT` dok ima pokušaja, inače
  `PLAY ENDLESS`. Skor ulazi u lifetime best, recent runs, `_games` i Chain Rank (za razliku od
  Puzzles); nedeljni best se čuva odvojeno. Rollover na sledeći ponedeljak 00:00 resetuje
  pokušaje i nedeljni best, seed se menja.
- **Kartica u meniju:** `3 TRIES LEFT` / `1 TRY LEFT` / `DONE • NEXT 2d 05h` (ili `HH:MM:SS` kad je
  manje od dana) + `BEST …` / `NO SCORE YET`. Kada nema pokušaja, pritisak ne startuje partiju.
- **Pauza:** `Weekly n / 5   •   Score …` / `Weekly Gauntlet • leaving ends this try`.
- **Share tekst (Weekly):**
  `Chainoku Weekly Gauntlet • Week of Dec 21` / `Score 12,340 • 3/5 boards cleared • Best chain ×14` /
  `Tries used: 2/3` / `Can you beat this week's Gauntlet? #Chainoku` + Play Store link.

### Chain Rank (10 rangova, offline takmičenje)

| # | Rang | Min. lifetime best |
|---|---|---|
| 0 | ROOKIE | 0 |
| 1 | SPARK | 400 |
| 2 | CHAINER | 1.200 |
| 3 | TACTICIAN | 3.000 |
| 4 | ORBITER | 5.000 |
| 5 | MASTER | 8.000 |
| 6 | GRANDMASTER | 12.000 |
| 7 | ARCHITECT | 17.000 |
| 8 | COSMIC LEGEND | 25.000 |
| 9 | CHAIN LEGEND | 35.000 |

(Pragovi su u 0.12 prekalibrisani za ×5 streak cap i teži slack; vidi simulaciju u pravilima.)

- Rang se izvodi iz `_best` (lifetime best skor iz endless/Daily partija; **puzzle skor ne ulazi**).
  Nikad ne pada (samo RESET PROGRESS / `-reset` ga brišu).
- Meni: pilula iznad grba `CHAIN RANK • SPARK`, zlatni progress bar u rangu i
  `810 / 1.200 • NEXT: CHAINER` (na top rangu `TOP RANK REACHED • BEST 65,000`).
- Game Over: strip ispod dugmadi `CHAIN RANK • SPARK • NEXT: CHAINER AT 1,200` + gold bar (zlatna
  kad je novi best); PROFILE: isti red iznad footer-a.
- Prelazak praga: toast `RANK UP • SPARK` (`Next: CHAINER at 1,200`), 60 ms haptika, `rank_up`
  telemetrija; preskače se u tutorijalu.
- Pure logika i formatteri: `ChainRank` u `BoomMeta.cs` (`IndexFor`, `Progress`, `MenuTitle`,
  `MenuDetail`, `Line`, `RankUpIndex`, `RankUpTitle/Detail`).

### Best-Run Pace + info kartica u HUD-u

- `BestRunPace` (`BoomMeta.cs`) + `_bestPace` / `_runPace` (`BoomApp`): posle svake očišćene table
  u endless / Daily / Weekly partiji `_runPace` dobija kumulativni bankovani skor; kada partija
  postavi novi lifetime best, `CopyRunPaceToBest()` kopira splitove u `_bestPace` i `SaveProfile()`
  ih čuva kao `Chainoku.BestPace` (CSV, najviše 400 splita). RESET PROGRESS i `-reset` brišu i pace.
- `BestRunPace.Describe(pace, completedBoards, bankedScore, bestToBeat, out ahead)` vraća liniju:
  `BEST RUN PACE  •  SET IT WITH YOUR FIRST CLEAR` (nema pace-a ni best-a),
  `VS BEST RUN  •  810 TO BEAT` (pre prvog clear-a u partiji ili stari profil bez splita),
  `VS BEST RUN  •  +120 AHEAD` (`ahead = true`, zlatna), `−40 BEHIND`, `DEAD EVEN`. Poredi se sa
  splitom na istom broju očišćenih tabli; kad je partija duža od najbolje, sa njenim poslednjim
  splitom. Pošto se pace ažurira tek kad partija pretekne best, partija koja obara rekord vidi
  `DEAD EVEN` na svakoj tabli („na svom najboljem tempu“), a stara najbolja partija služi kao rival
  svim ostalim pokušajima.
- **Info kartica** (bivši `RulesCard`, dva `Text` polja `Rule1`/`Rule2`, sada pomereno na y −262,
  `SpecialRule` na −356):
  - tokom prve/tutorijal partije (`_tutorialActive || _runWasTutorial`) → stara pravila
    (`Tap a gem to hit it…` / `Clear each board…`);
  - endless / Daily / Weekly → linija 1 `NEXT RANK  •  CHAINER AT 1,200  (390 TO GO)` (ili
    `CHAIN RANK  •  CHAIN LEGEND  •  TOP RANK`), linija 2 = Best-Run Pace (zlatna kad si ispred);
  - Puzzles → `PUZZLE 1 / 12  •  BEST 0 / 3 STARS` / `TOTAL STARS 0 / 36  •  PAR 3 TAPS`.
  `RefreshHudInfo()` se zove u `LoadRound`, posle svakog clear-a i iz test seama; `SpecialRule`
  i dalje nosi poruku o bombama/kamenju na endless tablama, odnosno par pragove u puzlu.

### Puzzles (12 tabli, 36 zvezdica)

| # | Generator tier | Tip table |
|---|---|---|
| 1–2 | 1–2 | 19 polja, čist heksagon, bez bombi/kamenja |
| 3–4 | 3–4 | 22–26 polja, 2 bombe |
| 5–6 | 5–6 | 26–30 polja, 3 bombe + 2 kamena |
| 7 | 8 | 29–33 polja |
| 8 | 10 | 32–36 polja, 4 bombe + 3 kamena |
| 9 | 12 | 34–39 polja, 5 bombi + 4 kamena |
| 10 | 14 | 34–39 polja |
| 11 | 16 | 36–41 polja, 5 bombi + 4 kamena + 4-gemovi |
| 12 | 20 | 38–44 polja, 6 bombi + 4 kamena, uži budžet |

- Seed = `PuzzleMode.SeedFor(i)` = FNV-1a 64 nad `"chainoku-puzzle-v1-" + (i+1)` + SplitMix finalizer;
  `GeneratorRound(i)` fiksira tier; `PuzzleMode.Generate(i)` vraća istu tablu (ista pravila kao
  random table, `Round = i+1`). Pure logika: `BoomChallenges.cs`.
- **Zvezdice:** 3★ = `taps ≤ PlannedTaps` **bez hint-a** (par; egzaktni optimum ≤19 gemova, planer
  za veće), 2★ = `taps ≤ PlannedTaps + max(1, slack/2)` bez hint-a, 1★ = `taps ≤ TapBudget` ili
  bilo koje čišćenje sa hintom (hint capuje na 1★); preko budžeta = 0★ (pad). Par je provereno
  izvršiv (EditMode replay-uje plan za svih 12 tabli).
- **Otključavanje:** puzzle 1 uvek otvoren; puzzle `i` se otvara kad prethodni ima ≥1★. Najbolje
  zvezdice se čuvaju (`MergeStars = max`), nikad se ne smanjuju.
- **Tok:** `PUZZLES` kartica u meniju → stranica `PUZZLES` (3×4 čipova: broj, 3 zvezdice, status
  `PLAY`/`CLEARED`/`MASTERED`/`LOCKED`, zlatni ram za 3/3, `TOTAL STARS n / 36` + bar, nota za
  zaključane, BACK). Start otvara `PUZZLE n` bez tutorijala/rescue-a; HUD ima `PUZZLE n`, specijalno
  pravilo `3 STARS IN N TAPS • 2 STARS IN M • 1 STAR IN B`, `RETRY` umesto `NEW RUN`; pause panel
  `Puzzle n • leaving abandons the try` + `RETRY`. Clear: `PUZZLE CLEARED` baner sa 3 zvezdice +
  rezultat panel (3 velike zvezdice, `CLEARED IN n TAPS`, `PAR p • 2 STARS UP TO m • BUDGET b`,
  `NEW BEST STARS` / `BEST n / 3 STARS • TOTAL n / 36`, `TOTAL STARS n / 36`, dugmad `NEXT PUZZLE` /
  `BACK TO PUZZLES`, `SHARE`, `PUZZLES`/`MAIN MENU`). Pad: `OUT OF TAPS`, 0★, `RETRY PUZZLE`, `PUZZLES`.
- **Izolacija:** puzzle ne menja `_best`, `_bestLevel`, `_games`, recent scores, Daily niti rang;
  skor u puzlu je dekorativan (HUD ne prikazuje streak multiplikator u puzlu); `run_end`/`board_*`
  telemetrija se ne piše za puzzle (pišu se `puzzle_*` događaji).
- **Čuvanje:** `Chainoku.Puzzle.Stars` (12 cifara 0–3), RESET PROGRESS briše zvezdice.
- **Share tekst (Puzzle):**
  `Chainoku Puzzle 3/12 — ★★☆` / `12 taps used (par 13) • 14/36 stars` / `Can you beat it? #Chainoku`

### Dostignuća (18)

| # | Naslov | Uslov |
|---|---|---|
| 0 | FIRST CLEAR | očisti prvu tablu |
| 1–4 | CHAIN ×5 / ×10 / ×15 / MEGA CHAIN ×20 | burstuj 5 / 10 / 15 / 20 gemova jednim tapom |
| 5–8 | LEVEL 5 / 10 / 15 / 20 | stigni do nivoa 5 / 10 / 15 / 20 |
| 9–10 | SCORE 10K / SCORE 50K | skor 10.000 / 50.000 u jednoj partiji |
| 11–12 | STREAK ×3 / STREAK ×5 | očisti 3 / 5 tabla u nizu |
| 13 | CLEAN SWEEP | očisti 5 tabla bez hint-a i bez rescue-a na njima |
| 14 | UNTOUCHED | stigni do nivoa 5 u partiji bez rescue-a |
| 15 | DAILY PLAYER | završi Daily Challenge |
| 16–17 | DAILY STREAK 3 / 7 | igraj Daily 3 / 7 dana u nizu |

Procena je čista (`BoomAchievements.Evaluate(stats, mask)`), bitmaska se čuva kao string u
PlayerPrefs; novi bitovi se loguju (`achievement`) i idu u toast red (ne prekidaju tutorijal; čuvaju
se dok je tutorial kartica na ekranu).

### Teme

| # | Ime | Otključavanje |
|---|---|---|
| 0 | MIDNIGHT | od starta (originalne boje) |
| 1 | SUNSET | 2 dana Daily streak |
| 2 | OCEAN | 3 dana Daily streak |
| 3 | NEON | 8 dostignuća |
| 4 | FOREST | 7 dana Daily streak |
| 5 | ROYAL | 14 dana Daily streak |

Otključavanje je trajno (lifetime best streak / broj dostignuća). U PROFILE-u dodir na zaključanu
temu ispiše uslov (`LOCKED • Reach a 3-day Daily streak`), a na otključanu primeni paletu: gemovi
(4/3/2/1), akcenat (`Gold`), bomba (`BombGold`) i gradijent pozadine; canvas se rebuild-uje i
PROFILE se ponovo otvori sa novom paletom. Tema se pamti (`Chainoku.Theme`).

### Onboarding: tutorijal + saveti

- **Tutorijal** (prvi PLAY novog profila): ručna tabla 19 polja (klasičan heksagon, bez bombi i
  kamenja), target gem `TutorialTargetCell = 5` (broj 2). Koraci: „TAP THE GEM“ → „TAP IT AGAIN“ →
  „CHAIN REACTION!“; pogrešni gemovi i HUD dugmad su ignorisani (osim PAUSE i SKIP u kartici).
  Drugi tap pokrene lanac od 19 gemova koji čisti tablu; kada se učita sledeća tabla tutorijal je
  završen i **ista partija se nastavlja** (bez ponavljanja tutorijala kasnije).
- **Warmup tabla (nivo 2 prve partije)**: `LevelGenerator.GenerateWarmup()` — klasičan heksagon 19
  polja, pragovi `2,3,2,3,2,2,3,2,2,3,2,2,3,1,2,3,2,3,2` (pogledaj `LevelGenerator`), plan 4 tapa,
  budžet 7, rescue 5. Random oblici tek od nivoa 3.
- **Micro-tutorijali (jednom, u normalnim i Daily partijama):** prva tabla sa bombom →
  kartica „GOLD ×2 BOMBS / They hit every neighbour TWICE when they burst“ + marker (prsten +
  strelica) na prvu bombu; prva tabla sa kamenom → „GREY STONES / Grey stones never burst and
  block the chain“ + marker na prvi kamen. Kartica traje 6.5 s, ne blokira tapove, nema SKIP; ako
  označeni gem pukne pre isteka, kartica se sklanja ranije. Flagovi `Tip.Bomb`, `Tip.Stone`.
- **Streak savet**: posle prvog očišćenog nivoa (kad streak postane ≥ 1) toast „STREAK STARTED /
  Clear the next board for a ×2 bonus“ — jednom (`Tip.Streak`); i posle tutoriala na warmup tabli.
- **RESET PROGRESS** vraća i ove flagove, pa saveti ponovo izlaze (korisno za testiranje).

### Juice / audio / haptika

- Lanac **≥ 12**: warm flash preko ekrana + 0.06 s pauza pre talasa + shake 15/0.36 + veći baner
  `MEGA CHAIN ×N` (92 px umesto 68).
- Bomba pukne u nekom talasu: shake 18/0.36 + narandžasti flash + postojeći dvostruki shockwave.
- **LEVEL CLEAR** baner: poeni se roll-up-uju (0 → +N u 0.26 s) uz sufiks `×N STREAK` i `N-CHAIN!`
  (kad je lanac ≥ 12); ukupan hold je produžen (0.92 s pre sledeće table).
- **Haptika** (`BoomHaptics`): Android JNI Vibrator uz `VIBRATE` dozvolu; iOS `Handheld.Vibrate()`;
  Windows/editor/batch ništa. Poštuje `VibrationOn` (SETTINGS → VIBRATION ON/OFF, `Chainoku.Vibration`).
- **Muzika** (`ProcAudio`): dva proceduralna loop klipa (pad + spark), `Tick(dt)` ih fade-uje;
  `SetStreak(streak)` pojačava spark sloj i blago diže pitch sa streak-om; `SetMuted(true)` stopira
  sve. Mute je isti SOUND prekidač.
- SFX ostaju kao pre (tick, burst, chain, win, fail, hint) + mute.

### Replay najboljeg lanca (Game Over)

- Tokom partije, kad tap napravi novi najbolji lanac, pamti se: tabla (`_bestChainLevel`), indeks
  tapa, runda i lista prethodnih tapova na toj tabli.
- Ako je najbolji lanac ≥ 2, Game Over panel prikazuje `REPLAY ×N` (pored `SHARE` i `MAIN MENU`).
- Replay: sklanja panel, rebuild-uje tu tablu, `SyncSilent`-om preslika stanje posle prethodnih
  tapova (bez animacija), pa pušta finalni tap kroz `PlayCascade` + `ShowChainBanner` (za lanac ≥ 3)
  i zvuk/haptiku. Kartica gore: `REPLAY • BEST CHAIN ×N / Round R — tap to skip`.
- Tap bilo gde ili Esc preskače; posle ~2.4 s (ili preskakanja) panel se vraća sa istim
  rezultatima. Replay **ne menja** skor, streak, statistiku, dostignuća, ni `Games`.
- Zgodno za snimanje klipa: uključi snimanje ekrana na telefonu, otvori Game Over, pritisni REPLAY.

### Deljenje (SHARE)

- `BoomShare.Share(text, "Share Chainoku")`: na Androidu `Intent.ACTION_SEND` (`text/plain`) kroz
  `Intent.createChooser` preko `UnityPlayer.currentActivity`; na svim ostalim platformama (i ako
  JNI ne uspe) kopira u clipboard. U batch testovima ne dira clipboard.
- Game Over: klasična partija šalje `RunShare.Text(score, level, boards, bestChain)`:
  `I scored 12,340 in Chainoku!` / `Level 7 • 6 boards cleared • Best chain ×14` /
  `How long can you keep the chain going? #Chainoku`; Daily šalje `DailyChallenge.ShareText(...)`;
  Puzzles (samo na rešenom puzlu) šalju `PuzzleMode.ShareText(...)`.
- Posle deljenja: toast `SHARE READY` sa „Pick an app to share your run“ (Android) ili „Result
  copied to clipboard“, i telemetrijski `share` događaj (sa `daily`/`puzzle` poljima).

### Pauza i auto-pauza

- **PAUSE** je veliko dugme dole desno (466×168, pored HINT-a; `+`/`−` zoom su iznad njega), ili
  **Esc** / Android Back. Nema više malog PAUSE-a ispod TAPS kartice niti HUD NEW RUN dugmeta —
  restart je samo u pause panelu. Panel: `PAUSED`, `Level n • Score n`, `BEST n` (+ `STREAK ×N`),
  `Rescues left: R of 3` (klasično) ili `Daily Challenge • leaving ends this try` (Daily) ili
  `Weekly n / 5   •   Score n` + `Weekly Gauntlet • leaving ends this try` (Weekly); u puzlu
  `Puzzle n   •   Score n`, `Puzzle n • leaving abandons the try`; dugmad **RESUME**, **NEW RUN**
  (u puzlu **RETRY**), **MAIN MENU**, **SOUND: ON/OFF**. Automatska pauza na gubitak
  fokusa/background radi u svim modovima.
- Gubitak fokusa / background automatski pauzira živu partiju (ne tokom reklame, dijaloga ili
  replay-a); ako je kaskada u toku, pauza se primenjuje odmah po njenom završetku.
- `+` / `−` i točkić = zoom (1×–2.4×); prevlačenje mišem = pan kada je zumirano; pinch + dvoprsti
  pan na dodirnom ekranu (nikad ne pravi tap); auto-fit tako da tabla uvek staje bez zumiranja.

## Pravila (osnovna ista; balans 0.12)

Osnovna pravila, generator tier-ovi i raspored table iz 0.6–0.9 su isti; 0.10 je dodala meta slojeve
(Chain Rank, Puzzles sa zvezdicama) i uklonila SKIP, 0.11 Weekly Gauntlet + Best-Run Pace + info HUD,
a **0.12 menja balans**: tap-budžet slack (`SlackFor`), rescue tapove (`RescueTapsFor`), cap streak
množioca na ×5, hint budžet (3 besplatna + ad; bez hintova u Daily/Weekly; hinted puzzle max 1★),
trošenje Daily/Weekly pokušaja na startu i auto-save + CONTINUE. Generator tierovi (veličine,
bombe, kamenje, prozori planiranih tapova) nisu dirani. Puzzles, Daily i Weekly koriste ista
pravila table, samo bez rescue-a; Weekly koristi tierove 1–5 za 5 tabli.

- Tabla je heksagonalna mreža; svaki gem ima broj **1–4** (koliko hitova mu je ostalo).
- **Tap na gem** = 1 hit (broj −1). Kad gem dođe na **0** — pukne i svakom susedu skine po 1; svaki
  sused koji time dođe na 0 pukne takođe → lančana reakcija.
- Tabla je očišćena kad nema gemova → prelaziš na sledeću tablu.
- **Tap budget:** svaka tabla ima ograničen broj tapova (`Planirani + slack`); kad se potroši bez
  čišćenja → OUT OF TAPS. Tap na već pukao gem ili kamen je besplatan i ignoriše se.
- **Bomb gem** (zlatni ram + „×2“): kad pukne, susedi dobijaju 2 hita. **Kamen**: ne tapka se, ne
  prima hitove, blokira lanac. **Gem 4**: 4 hita (tirkizan).
- **Skor:** gem koji pukne u lancu vredi `10 × (1 + talas)` (bomba duplo). Clear bonus =
  `100 + 25 × preostalih tapova`, pomnožen streak množiteljem `min(1 + streak, 5)` — streak 0 → ×1,
  1 → ×2, 4+ → **×5 (maksimum)**. Poeni se bankuju kad tabla padne; ako ostaneš bez tapova, poeni
  nedovršene table se gube — osim ako ih spaseš rescue-om. Sa rescue-om na tabli streak pada na 0 i
  ne raste za tu tablu.
- **Rescue (klasična partija, simulirana rewarded reklama):** 2 standardna + 1 bonus rescue;
  `WATCH AD +RescueTaps` (1.8 s u exe-u, 0.25 s u batch-u) dodaje `max(3, round(15% budžeta))`
  tapova (tipično 3, na najvećim tablama 4–5), `END RUN` odmah vodi na Game Over. **Daily i Weekly
  nemaju rescue.**
- **Hintovi (0.12):** 3 besplatna hinta po partiji (`HINT ×3` → `×2` → `×1`), zatim `HINT • AD`
  (simulirana rewarded reklama daje još jedan hint, bez dopune besplatnih). **Daily i Weekly nemaju
  hintove** (`NO HINTS`). U **Puzzles** je hint dozvoljen, ali čišćenje sa hintom vredi najviše
  **1★** (bez obzira na par). Hint ne troši tap i ne prekida niz; `BoardHintUsed` isključuje
  CLEAN SWEEP i utiče na 3★ u puzlu.

### Random oblici i rast table

Generator (deterministički po seed-u i nivou) pravi **nasumičan povezan oblik** unutar 61-poljne
heks mreže (radijus 4): blob (~56 %), krpasta ploča (~16 %), prsten/donut (~14 %), krst/plus/T (~14 %),
sa povremenim rupama. Veličine i težine po tieru:

| Nivoi | Polja | W1/W2/W3/W4 (%) | Bombe | Kamenja | Planirani tapovi | Slack budžeta (0.12) |
|---|---|---|---|---|---|---|
| 1–2 | 19 | 14/50/36/0 | 0 | 0 | 2–4 | max(2, +70 % plana) |
| 3–4 | 22–26 | 0/30/70/0 | 2 | 0 | 6–11 | +4 |
| 5–6 | 26–30 | 0/34/58/8 | 3 | 2 | 10–15 | +4 |
| 7–8 | 29–33 | 0/32/60/8 | 3 | 2 | 12–17 | +3 |
| 9–11 | 32–36 | 0/28/58/14 | 4 | 3 | 15–21 | +3 |
| 12–15 | 34–39 | 0/26/56/18 | 5 | 4 | 17–23 | +3 |
| 16–19 | 36–41 | 2/22/54/22 | 5 | 4 | 20–26 | +2 |
| 20+ | 38–44 | 2/20/52/26 | 6 | 4 | 22–30 | +2 |

- Maksimalno **46 polja**; view sam skalira sadržaj prema opsegu oblika (19 polja 1×, veći do ~0.6×).
- **Planirani tapovi** = dužina verifikovanog plana čišćenja (egzaktni subset DP za ≤ 19 gemova,
  `BoomPlanner` za veće table); kandidati se filtriraju planerom, DP se pušta jednom na izabranoj
  tabli. **Budžet = planirani + `SlackFor(round, planned)`**, pa je svaka tabla uvek rešiva.
- **RescueTaps** = `RescueTapsFor(budget) = max(3, round(0.15 × budžet))`.
- **Balans simulacija (0.12):** „glupi“ bot (uvek tapne gem sa najmanjim preostalim brojem) sa novom
  krivom bez rescue-a stiže do ~6.6 nivoa (72 tapa), sa 3 rescue-a ~12.4 nivoa; stara kriva je
  dozvoljavala 26+ nivoa. Savršena igra sa ×5 capom: ~810 posle 1. table, ~16.1k posle 10, ~25k
  posle 15, ~35k posle 21, ~51k posle 30 (odatle pragovi rangova do 35k).
- Nivoi 1–2 (random partije) su 19-poljni oblici; **warmup** i **tutorijal** su posebne ručne table
  (takođe 19 polja, klasičan heksagon) i ne prolaze kroz random generator.

## Playtest log i analiza (lokalno, offline)

Igra uz svaki bitan događaj dopisuje jedan JSON red u
`%USERPROFILE%\AppData\LocalLow\HexFlow\Chainoku\chainoku_stats.jsonl` (na Androidu folder pored
PlayerPrefs-a; ništa se ne šalje na internet; u batch testovima se ne piše na disk).

Događaji (0.12 dodaje **boldovane**):
`app_open` (verzija, best, best_level, runs, tutorial_done, sound, vibration, lite, theme, achievements,
daily_streak, rank, puzzle_stars, weekly_best, weekly_used, pace_splits, dev),
`run_start` (seed, round, tutorial, daily, date, puzzle, puzzle_index, weekly, week),
`board_start` (round, cells, planned, budget, bombs, stones, warmup, daily, weekly, week),
`board_clear` (points, streak, banner_mult, chain, hint, rescued, new_best, daily, weekly, week),
`board_fail` (+ weekly, week), `rescue_offer`, `rescue_ad`, `rescue_grant`, `rescue_decline`,
`hint` (round, optimal, **free_left, ad, puzzle**), **`hint_ad` (round, puzzle)**,
`pause` (+puzzle, weekly, week), `run_end` (cause, score, round, boards, best_chain, daily,
tutorial_run, weekly, week, weekly_completed; `cause` može biti `gauntlet_cleared`),
**`run_continue` (mode, round, score, pending, board_taps, hints_left)**,
`first_launch` (nov profil ide pravo u tutorijal),
`tutorial_start`, `tutorial_step`, `tutorial_done`, `tutorial_skip`, `howto_close`, `sound`,
`vibration`, `reset_progress`, `stats_open`, `daily_open`, `daily_end` (date, score, used,
best_today, streak, best_streak), `weekly_open` (week, used, best), `weekly_end` (week, score,
used, best_week, boards, completed), `tip` (bomb/stone/streak), `achievement` (id), `share` (daily,
puzzle, puzzle_index, stars, weekly, week), `replay` (chain, prior_taps), `theme`,
`theme_locked`, `profile_open`, `rank_up` (index, rank, from, best, round, daily, weekly),
`puzzles_open` (stars), `puzzle_locked` (index), `puzzle_open` (index, number, best_stars),
`puzzle_start` (index, number, cells, planned, two_star, budget, bombs, stones, seed),
`puzzle_solved` (index, number, taps, par, budget, stars, chain, hint, sec), `puzzle_fail`
(index, number, taps, budget, sec, alive, hint), `puzzle_end` (index, number, solved, cause,
stars, best_stars, new_best_stars, taps, par, budget, total_stars, sec).
Puzzle pokušaji NE pišu `run_end`, `board_start`, `board_clear` ni `board_fail` — ne mešaju se sa
endless/Daily/Weekly statistikom. Weekly pokušaji pišu normalne `run_end`/`board_*` događaje sa
`weekly:true` i dodatno `weekly_end`; analizator (`Tools/analyze_stats.ps1`) još ne poznaje
`weekly_*`, `puzzle_*`, `rank_up`, `run_continue`, `hint_ad` ni `pace` polja (sirovi JSONL se
čita ručno).

```powershell
powershell -ExecutionPolicy Bypass -File Tools\analyze_stats.ps1 -Path C:\put\do\chainoku_stats.jsonl
# bez -Path čita podrazumevanu lokaciju na ovoj mašini
```

Analizator (radi na PowerShell 5.1) daje: sesije i dane, prva pokretanja vs povratke, tutorski
funnel (started/finished/skipped, konverzija 2. tapa), broj partija i uzroke završetka, skor/nivo/
dužinu, **clear rate po opsegu nivoa**, hint/clear odnos, rescue tok (opt-in %), zvuk/reset, i novo:
**Daily** (startovi, završeni pokušaji, dani, skor avg/median/max, najveći streak, attempts/dan),
**dostignuća** (broj evenata, distinct, lista), **saveti** (bomb/stone/streak), **share/replay/teme**
i broj viđenih warmup tabla. Testeri šalju `chainoku_stats.jsonl` kroz SETTINGS → EXPORT STATS.

## Struktura

```
BoomChain/
  Assets/BoomChain/
    Scripts/Logic/    (asmdef BoomChain.Logic, bez UnityEngine — čist C#)
      Rng.cs, HexShape.cs, BoomLevel.cs, BoomSolver.cs, BoomPlanner.cs, BoomSession.cs (streak cap ×5)
      LevelGenerator.cs  tier-ovi, random oblici, GenerateTutorial(), GenerateWarmup(),
                         SlackFor() kriva budžeta (0.12), RescueTapsFor()
      BoomMeta.cs        DailyChallenge, RunShare, ShareLinks (Play Store link),
                         WeeklyChallenge, BestRunPace, ChainRank (10 rangova, 0.12 pragovi),
                         BoomThemeRules (6 tema, uslovi), BoomAchievements (18 + Evaluate)
      BoomChallenges.cs  PuzzleMode (12 fiksnih tabli, seedovi, par/2★/1★ pragovi, unlock,
                         encode/decode zvezdica, TotalStars, NextToPlay, ShareText, StarGlyphs)
    Scripts/View/     (asmdef BoomChain.View, UnityEngine.UI)
      BoomApp.cs         bootstrap (prvo pokretanje → tutorijal), profil (PlayerPrefs + Chainoku.Puzzle.Stars
                         + Weekly.Key/Used/Best + Chainoku.BestPace + Chainoku.SavedRun), tok partije,
                         tutorijal, saveti, Daily, Weekly Gauntlet (pokušaji na startu), Best-Run Pace +
                         info strip, hint budžet (3 + ad), auto-save/CONTINUE, Puzzles tok, dostignuća,
                         teme + rebuild canvas-a, replay, share, haptika, telemetrija, tablet scaler
      BoomMenu.cs        glavni meni (logo, Chain Rank pilula, stats, PLAY | CONTINUE+NEW RUN, DAILY |
                         WEEKLY | PUZZLES kartice, HOW TO PLAY, SETTINGS, PROFILE) + stranice: HOW TO PLAY,
                         SETTINGS, PROFILE, PUZZLES
      BoomHud.cs         HUD (TAPS / LEVEL|DAILY|WEEKLY n/5|PUZZLE / BEST / info kartica / SpecialRule /
                         HINT ×n|• AD|NO HINTS + veliki PAUSE dole desno / zoom), tutorijal/savet kartica,
                         toast red, paneli (rescue / game over + rank strip / pause / puzzle rezultat +
                         3 zvezdice), simulirana reklama, confetti (iza panela), TAPS pulse, ×5 streak cap
      BoomBoardView.cs   tabla za bilo koji oblik (auto-fit), burst/kaskade, bomba shake/flash,
                         baneri (CHAIN / MEGA CHAIN / LEVEL CLEAR roll-up + PAR!, PUZZLE CLEARED + zvezdice),
                         marker, SyncSilent za replay
      BoomThemes.cs      6 paleta + Apply (menja BoomPalette i invalidira pozadinu)
      BoomShare.cs       Android ACTION_SEND share sheet / clipboard fallback
      BoomHaptics.cs     Android Vibrator (JNI) / iOS Handheld.Vibrate
      BoomTelemetry.cs   lokalni JSONL log
      ProcSprites.cs     proceduralne teksture (uklj. gradijent pozadine iz BoomPalette.BgBottom/Top)
      ProcAudio.cs       proceduralni SFX + muzički pad i streak sloj (loop klipovi) + mute
      PointerInput.cs    miš/tap/scroll/Esc + drugi prst za pinch
      UiKit.cs           BoomPalette (promenljive boje tema) + uGUI helperi + tween + sistemski font
      UiStyle.cs         deljeni skin: gradijent tasteri/kartice, gloss, rim, senke, text shadow, divider
    Editor/BoomEditorTools.cs   Main scene, Build Windows / Android APK / Android AAB, ikona (0.12.0 / 12)
    Icon/ChainokuIcon.png
    Scenes/Main.unity
    Tests/EditMode/     34 testa logike (uklj. Daily, WeeklyChallenge, BestRunPace, ChainRank, PuzzleMode,
                         streak cap/slack kriva, achievements, teme, warmup)
    Tests/PlayMode/     29 end-to-end testa (uklj. Daily, Weekly Gauntlet, Best-Run Pace, ChainRank, Puzzles,
                         hint budžet i hinted 1★, CONTINUE posle app kill, teme, saveti, replay, share, layout)
  Assets/Plugins/Android/AndroidManifest.xml   VIBRATE dozvola (bez INTERNET-a)
  Tools/analyze_stats.ps1      offline analiza chainoku_stats.jsonl
  Tools/play_store_listing.md  ASO paket (EN/SR opisi, Data safety, checklista)
  docs/                        GitHub Pages preview (index.html) + screenshots/
  Build/Windows/               Chainoku.exe (Windows prototip, ~85 MB folder)
  Build/Chainoku-0.12.0-Windows.zip  Windows build za download (31.5 MB)
  Build/Android/               Chainoku.apk (33.3 MB, testeri) + Chainoku.aab (33.3 MB, Play)
  README.md, CHANGELOG.md
```

## Testovi

**EditMode 34/34** — logika: `HexShape` (klasični + proizvoljni oblici), `BoomSolver`/`BoomPlanner`
protiv brute-force-a, hint igre, pravila sesije (talasi, bombe, kamenje, fail, rescue, poeni),
generator invarijante i raznovrsnost oblika, tutorial tabla, fuzz 90 partija sa rescue-ima,
**`Daily_DateKeys_AndSeeds_AreDeterministic`** (kalendarski ključevi, prestupna godina, 400
uzastopnih dana bez duplikata seed-a, isti seed → ista tabla), **`Daily_Streak_Rules_AndShareText`**
(isti dan bez promene, juče→+1, preskok→1, alive grace, prelaz godine, 14 dana, format share
teksta), **`Achievements_Evaluate_AllThresholds_AndBits`** (svih 18 pragova, monotoničnost, bitovi),
**`Warmup_Board_IsCleanClassicHexagon_SolvableInFourTaps`**, **`Themes_UnlockRules_...`**
(2/3/7/14 dana + 8 dostignuća, maska) i novi:
- **`ChainRank_Ladder_Thresholds_Progress_AndRankUps`** — 10 jedinstvenih imena, strogo rastući
  pragovi (svaki prag = tačan ulaz u rang, prag−1 ostaje prethodni), clamp za negativne/ogromne
  skorove, NextThreshold/PointsToNext, Progress 0/0.5/1 i top rang, RankUpIndex (uklj. preskok
  više rangova), svi menu/profile/game-over/rank-up tekstovi.
- **`PuzzleMode_Boards_Stars_Unlock_Encoding_AndShare`** — svih 12 tabli: jedinstveni seedovi,
  deterministična regeneracija, tier opsezi, povezan oblik, par > 0, budžet > par, 2★ prag strogo
  između para i budžeta; star granice (0 / 1★ na budžetu / 2★ do two / 3★ na paru / 0 preko budžeta);
  **replay-uje verificirani plan svake table** i dobija 3★ u paru; raznovrsnost veličina, bombe i
  kamenje u kasnijim puzlima, prvi puzzle čist; unlock pravilo (1★ otvara sledeći), NextToPlay,
  MergeStars(max), Encode/Decode round-trip + malformed, TotalStars, StarGlyphs, ShareText.
- **`WeeklyChallenge_WeekKeys_Seeds_Countdown_AndShareText`** — 5 tabli / 3 pokušaja; week key je
  ponedeljak (isti za sve dane Mon–Sun, uklj. prelaz godine 28.12.2026 → 04.01.2027), Next/PrevWeekKey,
  seed deterministički i jedinstven kroz 80 nedelja (različit od Daily seed-a), countdown do
  ponedeljka 00:00 (7 dana na početku, 1 s u nedelju 23:59:59, 4d12h u sredu podne), ShareText
  (week label, score, n/5 boards cleared + clamp, chain, tries 1..3, #Chainoku).
- **`BestRunPace_EncodeDecode_AndDescribe`** — CSV encode/decode (round-trip, negativi → 0,
  malformed preskočen, cap 400), Describe: `SET IT WITH YOUR FIRST CLEAR`, `810 TO BEAT`,
  `+90 AHEAD` (ahead=true), `−100 BEHIND`, `DEAD EVEN`, clamp na poslednji split kad je partija
  duža, hiljadne zapete.
- **`Scoring_StreakMultiplier_CapsAtFive_And_SlackCurve_Tightens`** — `StreakMultiplier` 0→×1 …
  4+→×5 (negativ clamp), `SlackFor` (runde 1–2 70% min 2, 3–6 +4, 7–14 +3, 15+ +2),
  `RescueTapsFor` (max(3, 15%)). Uz to: `PuzzleMode.StarsForTaps(..., hintUsed:true)` vraća 1★
  (i za hinted par), a share testovi proveravaju `ShareLinks.PlayStore` u sve četiri poruke.

**PlayMode 29/29** — sve iz 0.6–0.9 (boot, tapovi kroz ekranske koordinate, hint, streak, rescue kroz
simuliranu reklamu, game over/play again, zoom/pan, pinch + auto-pauza, menu, HOW TO PLAY,
SETTINGS, reset, tutorijal 3 koraka + skip, telemetrija, svi nivoi 1–20 grade random oblike,
Daily tok, warmup/replay/share, saveti) plus:

- `PauseButton_ReplacesQuickRestart_AndThereIsNoSkipOrRestartExploit` — nema `SkipButtonText` ni
  `RestartButtonText` u HUD-u; veliko PAUSE otvara panel, NEW RUN iz panela startuje čist run,
- `Layout_TextsFitSlots_AndUseARealFont` — svi HUD/meni/panel tekstovi (uklj. info strip: rang
  meta, pace `AHEAD`/`BEHIND`/`SET IT…`, klasična pravila, najgori slučajevi; 300px DAILY | WEEKLY |
  PUZZLES kartice sa dve linije; Chain Rank pilula/profil/game over; PUZZLES čipovi/stranica; puzzle
  rezultat i fail panel; game over sa replay/share; daily NEXT TRY/PLAY ENDLESS; toast, saveti,
  replay kartica, PROFILE statovi/18 dostignuća/teme; PAUSE label) staju u okvire i imaju font,
- **`ChainRank_ShowsOnMenu_Profile_GameOver_AndRanksUpLive`** — ROOKIE na startu, top rang preko
  seama, best 390 → clear round 1 → SPARK (rank_up telemetrija + `RANK UP • SPARK` toast + 60 ms
  haptika), Game Over `PanelRank` sa `NEXT: CHAINER AT 1,200`, meni i PROFILE prate rang.
- **`Puzzles_Page_Play_Clear_Unlock_Share_Fail_Retry_And_Reset`** — PUZZLES kartica → stranica
  (PLAY/LOCKED, `TOTAL STARS 0 / 36`), zaključan čip objašnjava uslov, puzzle 1 start (fiksna tabla,
  `PUZZLE 1`, par pravilo, `RETRY`), pause wording + RETRY, hint playthrough → 3★, `PUZZLE 1 CLEARED`
  panel (3 zlatne zvezdice, `CLEARED IN 3 TAPS`, `TOTAL STARS 3 / 36`, NEXT/SHARE/PUZZLES), SHARE
  tekst, NEXT PUZZLE → puzzle 2, waste svih tapova → `OUT OF TAPS` (0★, bez SHARE-a, RETRY/PUZZLES),
  RETRY → 3★ → 6/36, nazad na PUZZLES stranicu (MASTERED/MASTERED/PLAY/LOCKED, 6/36), RESET
  PROGRESS briše zvezdice i vraća ROOKIE; dokazano da puzzle ne dira `Best`, `BestLevel`,
  `GamesPlayed`, `run_end`/`board_clear` telemetriju.
- **`Weekly_Gauntlet_FiveBoards_ThreeTries_Share_And_WeekRollover`** — WEEKLY kartica (3 TRIES LEFT /
  NO SCORE YET) → week seed 21.12.2026, `WEEKLY 1 / 5`, bez tutorijala, pause wording + RESUME,
  hint playthrough 5 tabli → GAME OVER `GAUNTLET CLEARED` (nema 6. table), WeeklyUsed 1, WeeklyBest
  = Best = Score, BestPace 5 splita, NEXT TRY • 2 LEFT, SHARE (Week of Dec 21, 5/5 boards cleared,
  Tries used 1/3), NEXT TRY → isti seed, 2. pokušaj pad → `WEEKLY DONE` (bez rescue-a, 1 LEFT),
  3. pokušaj pad → PLAY ENDLESS, kartica `DONE • NEXT …` + BEST i ne startuje partiju; drugi dan
  iste nedelje (26.12.) čuva stanje, a prelazak u sledeću nedelju (01.01.2027 → week 28.12.2026)
  resetuje pokušaje/best i daje novi seed.
- **`BestRunPace_StoresSplits_AndDrivesHudInfoStrip`** — info strip na startu (`NEXT RANK • SPARK AT
  400`, `BEST RUN PACE • SET IT WITH YOUR FIRST CLEAR`), prvi clear beleži split = bankovani skor,
  linija 1 prelazi na `CHAINER AT 1,200`, linija 2 `DEAD EVEN`; novi run pokazuje `VS BEST RUN • 810
  TO BEAT` (dinamički best), uz `SetBestForTests(5000)` + `SetBestPaceForTests(700,1500,2500)` clear
  nije novi best → pace se ne prepisuje, prikaz `+110 AHEAD` zlatno; `SetBestPaceForTests(900,…)` →
  `−90 BEHIND` (nije zlatno), `810` → `DEAD EVEN`; ResetBestForTests briše pace.
- **`Puzzle_HintCapsStarsAtOne_AndHintsAreBudgeted`** — u puzlu HINT ×3 radi i troši budžet, hinted
  clear na paru daje 1★ (`PuzzleResultEarnedStars == 1`, `TOTAL STARS 1 / 36`, 1 zlatna zvezdica),
  `puzzle_solved` loguje `stars:1, hint:true`.
- **`SavedRun_ContinueAfterAppKill_RestoresEndlessAndDaily_NewRunDiscardsIt`** — endless: tap koji
  burstuje bez čišćenja → `SimulateAppRestartForTests` → meni pokazuje CONTINUE + NEW RUN (PLAY
  sakriven), podnaslov `LEVEL 1 • SCORE 0`; CONTINUE → isti seed, `TapsUsed 1`, gem nestao,
  `PendingScore` jednak referentnoj simulaciji, `Remaining` identičan; dalje hint clear → nivo 2;
  ponovni kill → CONTINUE `LEVEL 2 • SCORE …`; NEW RUN → čist nivo 1. Daily: start troši try
  (`DailyUsed 1`), tap → kill → CONTINUE (`DAILY 1 …`) vraća isti seed i pending bez trošenja
  novog pokušaja; PAUSE → MAIN MENU napušta pokušaj (used ostaje 1) i meni vraća običan PLAY.
- `HintButton_ShowsAdvice...` proširen: `HINT ×3` → ×2 → ×1 → `HINT • AD`, 4. pritisak pokreće
  simuliranu reklamu (`AdPlaying`), posle nje `hint_ad` + `hint(ad:true)` i hint je prikazan.
- Daily/Weekly testovi: pokušaj se troši na startu (`DailyUsed 1` odmah, `WeeklyUsed 1/2/3` na
  startu svakog pokušaja), `NO HINTS` label i `HintsAllowed == false`, share nosi Play link.
- `Daily_Challenge_ThreeTries_Streak_Share_Themes_AndVibration`, `Onboarding_Warmup...`,
  `Onboarding_OneTimeTips...` — ažurirani za tri kartice, kompaktne Daily stringove i PAUSE → NEW RUN;
  tutorijal test proverava da prva partija drži pravila u info kartici, a naredna `NEXT RANK…`.

Napomene: u batchmode-u se ne upisuje profil u PlayerPrefs niti telemetrija na disk; PlayerPrefs
upis je uvek isključen u batch-u, pa se perzistencija na pravoj mašini proverava kroz exe (u ovoj
sesiji provereno u exe-u: `Chainoku.Puzzle.Stars` (6/36), `Chainoku.BestPace` (splitovi), skor/nivo/
daily/weekly stanje/tema se vraćaju posle restarta; `Chainoku.SavedRun` posle stvarnog `Kill`-a
procesa vraća CONTINUE sa istim tapovima). Simulirana reklama traje 0.25 s u batch-u (1.8 s u
exe-u). PlayMode runner je 640×480 pejzaž, pa testovi koji tapkaju polja privremeno sakriju HUD
dugmad.

## Ručna verifikacija alpha 0.12 (Windows exe)

- **Sve novo je provereno kroz `PrintWindow` screenshot-ove finalnog exe-a (360×640)**:
  - `-reset` + pokretanje bez argumenata: **odmah tutorijal** (HUD `LEVEL 1`, `TAPS 0 / 4`, kartica
    `TAP THE GEM`, pravila u info kartici, `HINT ×3`, velika `PAUSE`) — meni se ne prikazuje;
  - posle SKIP → PAUSE → MAIN MENU i prelaska na nivo 5 (dev `-seed 12345 -round 5`): HUD
    `HINT ×3`, info strip `NEXT RANK • CHAINER AT 1,200 (390 TO GO)` / `VS BEST RUN • 810 TO BEAT`,
    `SpecialRule` za bombe/kamenje, smanjeni prstenovi; tabla na nivou 5 ima budžet 14 (bilo 16);
  - WEEKLY GAUNTLET: HUD `WEEKLY 1 / 5`, dole levo zatamnjeno `NO HINTS`, desno `PAUSE`;
    pauza `Weekly 1 / 5 • Score 0`, `Weekly Gauntlet • leaving ends this try`;
  - PUZZLE 1: `HINT ×3` (hint dozvoljen, ali hinted clear daje 1★ — provereno PlayMode testom),
    par linija `3 STARS IN 3 TAPS • 2 STARS IN 4 • 1 STAR IN 5`, 3 tapa bez hint-a → `PUZZLE 1
    CLEARED` sa 3 zvezdice; puzzle 2 → 6 / 36;
  - PROFILE (`CHAIN RANK • SPARK • NEXT: CHAINER AT 1,200`), SETTINGS `CHAINOKU • ALPHA 0.12`;
  - **stvarni app kill:** posle dva tapa u random endless partiji proces je ubijen (`Kill`), pa
    pokrenut ponovo bez argumenata → meni je pokazao **CONTINUE** (`LEVEL 1 • SCORE 0`) + **NEW RUN**
    umesto PLAY; klik na CONTINUE vratio je tablu sa `TAPS 2 / 4` i istim gemovima (tapovi primenjeni).
  Screenshotovi su u `docs/screenshots/` (menu, continue, tutorial, weekly, weekly_pause, gameplay,
  gameover, puzzles, puzzle, puzzle_result, profile, settings).
- **Perzistencija u exe-u:** pored ranije proverenih (`Chainoku.Puzzle.Stars` 6/36,
  `Chainoku.BestPace`, skor/nivo/tema), sada je proveren i `Chainoku.SavedRun` kroz stvarni kill
  procesa; `app_open` log i dalje beleži `version: 0.12.0-alpha`.
- `Chainoku.apk` manifest proveren `aapt2`: `com.hexflow.chainoku`, versionName **0.12.0**,
  versionCode **12**, targetSdk 36, minSdk 25, native-code `arm64-v8a` + `armeabi-v7a`, dozvole samo
  `VIBRATE` (+ interni `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`), label `Chainoku`; **nema INTERNET
  dozvole**. `aapt2 dump xmltree` potvrđuje `UnityPlayerActivity` `enabled=true`, `exported=true` i
  MAIN/LAUNCHER intent-filterom.
- **Testovi:** EditMode **34/34**, PlayMode **29/29** posle finalnih izmena; buildovi Windows exe,
  APK, AAB i zip napravljeni iz istog koda.
- Safe-area sidrenje je provereno na desktopu i u PlayMode layout testu (gde je safe area = ceo
  ekran); pravi notch/gesture-bar test tek sledi na telefonu. LITE perzistencija (`Chainoku.ReduceFx`)
  radi kao i ostale opcije preko `PlayerPrefs`; u batch testovima `SaveEnabled=false`.
- Starija funkcionalna verifikacija (0.7–0.11) i dalje važi: tutorijal, warmup, bomba/stone saveti,
  Save/restore profila, Daily/Weekly tok, SHARE, REPLAY, teme, haptika/muzika, Chain Rank, Puzzles,
  Best-Run Pace.

## Ograničenja alpha 0.12

- **Nema online takmičenja**: Chain Rank, PUZZLES zvezdice, Daily Challenge, Weekly Gauntlet i
  Best-Run Pace su **lokalni** (isti seed za sve, ali bez servera, naloga, globalnih rang lista i bez
  INTERNET dozvole). „Takmičenje“ je protiv sopstvenog najboljeg skora / tempa / zvezdica / streak-a
  i kroz SHARE izazov drugarima; pravi online leaderboard (npr. Play Games Services) bi zahtevao
  backend/konzolu, naloge/privatnost i INTERNET dozvolu (odluka tek kad korisnik kaže).
- **Reklame su i dalje simulirane** (overlay sa odbrojavanjem) — nema AdMob-a, IAP-a, interstitial-a
  ni zarade; `HINT • AD`, rescue i „WATCH AD“ su placeholderi za pravu rewarded reklamu. Uvođenje
  pravih reklama znači INTERNET dozvolu, AdMob nalog, privacy policy/UMP i izmene Data safety.
- **Analitika je lokalna** (JSONL na uređaju); nema Firebase/remote analytics i nema automatskog
  upload-a. Analizator (`Tools/analyze_stats.ps1`) još ne poznaje `weekly_*`, `puzzle_*`, `rank_up`,
  `run_continue`, `hint_ad` ni `pace` polja.
- **Share link** vodi na `https://play.google.com/store/apps/details?id=com.hexflow.chainoku`, ali
  igra još nije objavljena na Play-u, pa link radi tek posle objave.
- **Nije urađeno iz recenzije:** pravi UNDO (1 besplatan + ad), dodatna tutorska tabla za redosled
  poteza, uklanjanje `+`/`−` zoom dugmadi (pinch postoji, ali nije proveren na telefonu), online
  leaderboard, lokalizacija (PT-BR/ES/DE), deljenje `BoomApp.cs` na više fajlova i izdvajanje
  `...ForTests` metoda iz produkcijske klase. `+`/`−` su zadržani dok se pinch ne proveri na uređaju.
- Profil je **lokalan** (PlayerPrefs): nema cloud save-a; Daily/Weekly datum i nedelja se uzimaju sa
  lokalnog sata uređaja (promena sata menja „današnji“ izazov / nedeljni seed).
- **Haptika i Android share (JNI)** su implementirani i provereni kroz build/manifest, ali **nisu
  pokrenuti na pravom Android uređaju** u ovoj sesiji (nije bilo priključenog telefona). JNI
  pozivi su u try/catch i imaju clipboard fallback; prvi pravi test je na testerovom telefonu.
  Isto važi za pinch, safe-area/notch, tablet skaliranje i CONTINUE posle pravog Android app-killa.
- Muzika je proceduralna (dva loop klipa); jačina/ukus se mogu podesiti posle slušanja na telefonu.
- Postoji **LITE** režim efekata (SETTINGS → EFFECTS), ali nema odvojenog „reduce transparency“ niti
  lokalizacije UI-ja (UI je na engleskom; Play listing ima EN i SR tekst u `Tools/play_store_listing.md`).
- Random oblici žive unutar radijusa 4 (61 polje), maksimalno 46 polja; egzaktni solver samo do 19
  gemova, veće table koriste planer. Weekly koristi tierove 1–5 (5 tabli), Puzzle tierove 1–20 (12 tabli).
- **Git:** APK i Windows zip su još u `Build/` na HEAD-u (repo istorija je velika); prebacivanje u
  GitHub Releases i čišćenje istorije nije urađeno. Repo je javan (svako može da klonira); privatnost
  bi ugasila GitHub Pages na besplatnom planu.
- `Chainoku.aab` je potpisan debug ključem; za Play upload treba sopstveni release keystore (i
  zatvoreni test sa 12+ testera 14 dana za novi lični Play nalog). **iOS build nije urađen**.
- Ime „Chainoku“ je provereno pretragom Play prodavnice i web-a, ali to nije pravna garancija
  (trademark pretraga/registracija ostaje na korisniku).

## Sledeći koraci

1. **Android test na pravom telefonu** (najvažnije): instaliraj `Build\Android\Chainoku.apk`
   (33.3 MB, 0.12.0 / 12), proveri ikonu/launcher, prvi start (odlazak pravo u tutorijal), tutorijal,
   warmup, HINT ×3 → ad, NO HINTS u Daily/Weekly, hinted puzzle = 1★, balans (gde pada „glupi“ a gde
   normalan igrač), CONTINUE posle stvarnog app-killa, Daily/Weekly pokušaj potrošen na startu,
   pinch/pan, haptiku, SHARE sheet sa Play linkom, back izlaz iz menija, tablet/notch skaliranje,
   EXPORT STATS; podeli APK krugu testera i pokupi `chainoku_stats.jsonl`.
2. **Balans iz podataka**: clear rate po nivoima posle nove slack krive (runde 3–6 +4, 7–14 +3,
   15+ +2), prosek nivoa po partiji, da li je rescue 3–5 tapova dovoljno, tipičan best skor za
   pragove rangova (35k vrh), hinted 1★ stopa u puzlima; po potrebi podesiti `SlackFor`,
   `RescueTapsFor` ili pragove.
3. **Sledeće gameplay stvari iz recenzije**: UNDO (1 besplatan + rewarded ad) preko istog tap-replay
   mehanizma kao CONTINUE; tutorska tabla za redosled poteza; opciono uklanjanje zoom dugmadi posle
   potvrde pincha na uređaju.
4. **Analiza telemetrije**: dodati `weekly_*`, `puzzle_*`, `rank_up`, `run_continue`, `hint_ad` i
   `pace` u `Tools/analyze_stats.ps1`.
5. **Odluke koje traže korisnika:** pravi AdMob (rewarded: rescue/hint/undo/extra Daily try,
   interstitial samo na kraju partije/puzla, nikad u prve 2–3 partije) + „Remove Ads“ IAP + Play
   Console/keystore/18+ nalog + privacy policy/UMP + Data safety; online leaderboard preko Play
   Games Services (ili drugog backenda) ako se odustane od offline ograničenja; Firebase/remote
   analytics; finalno ime i store title (npr. „Chainoku: Gem Chain Reaction“).
6. **Izdavanje:** GitHub Releases za APK/ZIP (i čišćenje velikih fajlova iz istorije), ASO grafike
   (feature graphic 1024×500, screenshotovi 1080×1920), zatvoreni test 12+ testera 14 dana,
   release keystore; zatim monetizacija tek posle podataka o retenciji (cilj D1 ≥ 30 %, D7 ≥ 8 %).
7. **Opciono:** lokalizacija (PT-BR, ES, DE, SR), deljenje `BoomApp.cs` na parcijalne klase i
   izdvajanje test seama, iOS kad se plati Apple Developer ($99).
