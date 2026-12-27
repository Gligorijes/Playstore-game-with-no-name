# Chainoku — alpha 0.12.1

> **Ime:** igra za sada ostaje **Chainoku** (radni brend; konačno ime se bira kasnije). Interna imena u
> kodu (`Assets/BoomChain`, `BoomChain.*`, `BoomApp`…) su iz radnog naziva „BoomChain“ i ne vide se
> igraču; korisnik vidi brend **Chainoku** (prozor, meni, ikonica, paket `com.hexflow.chainoku`).

Tap-only endless puzzle sa **lančanim reakcijama**. **Alpha 0.12.1** je hotfix za CONTINUE posle
gašenja aplikacije (tri greške koje je našla spoljna recenzija 0.12) + zaštita sačuvane partije.
Baza je 0.12: teži balans, budžetirani hintovi, streak ×5, prekalibrisani Chain Rank, prvi start u
tutorijal, tablet-safe skaliranje, Play link u SHARE porukama. Sve iz 0.10/0.11 (Chain Rank, 12
puzli, Weekly Gauntlet, Best-Run Pace, velika PAUSE) ostaje. Detaljna istorija je u
[CHANGELOG.md](CHANGELOG.md).

## Preview, buildovi, telefon

- **Web preview:** https://gligorijes.github.io/Playstore-game-with-no-name/ (screenshotovi, opisi, linkovi)
- **GitHub Releases v0.12.1:** [APK](https://github.com/Gligorijes/Playstore-game-with-no-name/releases/download/v0.12.1/Chainoku-0.12.1.apk) (33.3 MB, test) ·
  [AAB](https://github.com/Gligorijes/Playstore-game-with-no-name/releases/download/v0.12.1/Chainoku-0.12.1.aab) (33.3 MB, debug-signed za Play) ·
  [Windows zip](https://github.com/Gligorijes/Playstore-game-with-no-name/releases/download/v0.12.1/Chainoku-0.12.1-Windows.zip) (31.5 MB)
- Isti fajlovi lokalno: `Build/Android/Chainoku.apk`, `Build/Android/Chainoku.aab`, `Build/Chainoku-0.12.1-Windows.zip`,
  `Build/Windows/Chainoku.exe`. `Build/` više nije u gitu (vidi `.gitignore`); istorija starih buildova je ostala u git istoriji.
- **Screenshotovi:** `docs/screenshots/` (Windows 360×640, uključujući novi `confirm.png`) i `docs/device/`
  (sirovi 1080×2340 snimci sa Galaxy A56 5G: CONTINUE posle update-a, potvrda, OUT OF TAPS posle CONTINUE, igriva tabla posle rescue-a).

## Šta je novo u alpha 0.12.1

1. **Poslednji tap se više ne vraća** — `SaveRunState()` čuva i propalu tablu (`IsSolved` umesto
   `IsOver`), a `OnCellTap` snima posle svakog tapa koji ne očisti tablu, uključujući poslednji tap
   koji troši budžet. Kill na 0 tapova → CONTINUE rekonstruiše propalu tablu i ponovo otvara rescue
   ponudu (endless) ili GAME OVER / DAILY DONE / WEEKLY DONE (Daily/Weekly). Nema više besplatnog tapa
   ni u Daily/Weekly.
2. **Rescue + gašenje više ne zaključava tablu** — `SavedRunState` / `SavedRunCodec` (`Logic/SavedRun.cs`)
   nose `ExtraTaps` kao 22. polje (0.12.0 blokovi sa 21 poljem se dekodiraju sa 0). `ContinueSavedRun`
   prvo zove `GrantExtraTaps(st.ExtraTaps)` pa ponavlja tapove, i na kraju zove `ShowFailOverlay()` ako
   je tabla i dalje propala. `run_continue` telemetrija ima `extra_taps` i `failed`.
3. **Potvrda pre brisanja sačuvane partije** — novi modal `View/BoomConfirm.cs` (iznad menija i HUD-a):
   NEW RUN (meni i pauza), DAILY i WEEKLY pitaju `DISCARD SAVED RUN?` sa sačuvanim skorom
   (`LEVEL n • SCORE s`) i dugmadima `DISCARD & START` / `KEEP RUN`. Escape/Back i tap van dugmadi ne
   brišu ništa; `daily_open`/`weekly_open` se loguju tek kad potvrđena partija stvarno krene. Kad nema
   sačuvane partije (uključujući tutorijal partiju) dijaloga nema. Summary prikazuje **bankovani** skor
   sačuvanog snimka (bez poena nedovršene table, koji se rekonstruišu replay-em).
4. **Puzzle ne briše sačuvanu partiju** — `NewRun` čisti saved run samo za `puzzle < 0`, a
   `ShowMainMenu` zove `ShowMenuInternal(!_puzzleMode, true)`. Start, retry, napuštanje i čišćenje
   puzla čuvaju endless/Daily/Weekly partiju; CONTINUE je i dalje u meniju.
5. **Verzija:** `Version = 0.12.1-alpha`, `VersionName 0.12.1`, `VersionCode 13`.

## Funkcije (ukratko)

- **Osnovna igra:** tapni gem → broj −1; na 0 pukne i udari svakog suseda za 1; lanac se sam širi.
  Zlatne ×2 bombe udaraju dvaput, sivi kamenovi ne pucaju i blokiraju lanac. Svaka tabla ima budžet
  tapova; čišćenje pre budžeta bankuje poene i bonus (100 + 25 × preostalih tapova) × streak.
- **Modovi:** Endless (seed po partiji, rast table 19 → ~44 polja), **Daily Challenge** (datumski seed,
  3 pokušaja, bez rescue-a i hintova, streak, deljenje), **Weekly Gauntlet** (seed nedelje od
  ponedeljka, 5 tabli, 3 pokušaja, bez rescue-a/hintova, nedeljni best + countdown), **Puzzles**
  (12 fiksnih tabli, 3★ na paru / 2★ do polu-slack-a / 1★ unutar budžeta ili sa hintom, 36 zvezdica,
  otključavanje redom).
- **Meta:** Chain Rank (10 rangova, pragovi 0 / 400 / 1.200 / 3.000 / 5.000 / 8.000 / 12.000 / 17.000 /
  25.000 / 35.000), Best-Run Pace (splitovi najbolje partije u HUD info kartici), 18 dostignuća,
  6 tema (Midnight, Sunset, Ocean, Neon, Forest, Royal), profil sa statistikom i poslednjih 10 partija.
- **Fair-play:** 3 besplatna hinta po partiji pa simulirana rewarded reklama (`HINT • AD`); Daily/Weekly
  `NO HINTS`; streak množitelj najviše ×5 (rescue resetuje streak); 2 standardna rescue-a + 1 bonus
  (svaki uz simuliranu reklamu); Daily/Weekly pokušaji se troše na startu; AUTO-SAVE + CONTINUE za
  endless/Daily/Weekly (puzzles i tutorijal se ne snimaju).
- **Onboarding i UX:** prvi start vodi pravo u tutorijal (19 gemova, 3 koraka, SKIP), zatim warmup
  tabla (nivo 2) u istoj partiji; jednokratni saveti za bombe/kamenje/streak; velika PAUSE i HINT
  dugmad, zoom `+`/`−` + pinch/pan; Android Back (zatvara podstranice / pauzira / izlazi iz menija);
  safe-area za notch i gesture bar; LITE režim efekata; procedurna muzika i haptika; SHARE preko
  Android share sheeta (clipboard na desktopu) sa Play Store linkom.
- **Offline:** bez INTERNET dozvole, bez naloga, bez praćenja; sve se čuva lokalno (PlayerPrefs +
  `chainoku_stats.jsonl` u `Android/data/com.hexflow.chainoku/files/`). Reklame su **simulirane**.

## Balans (0.12)

- Rezervni tapovi (`LevelGenerator.SlackFor`): runde 1–2 `max(2, round(planned × 0.70))`; runde 3–6
  **+4**, 7–14 **+3**, 15+ **+2**. Rescue (`RescueTapsFor`): `max(3, round(budget × 0.15))`.
- Simulacija (200 partija bota „tapni najmanji broj“): ~7. nivo bez rescue-a, ~12–13 sa 3 rescue-a
  (ranije 26+). Savršen bot sa ×5 capom: ~16k posle 10 tabli, ~25k posle 15, ~35k posle 21, ~51k posle 30
  → odatle pragovi rangova.

## Kako pokrenuti i buildovati

- **Windows exe:** `Build\Windows\Chainoku.exe` (360×640 prozor). Argumenti: `-reset` (briše profil i
  prvi start vodi u tutorijal), `-seed N` / `-round N` (dev: preskače meni i tutorijal).
- **Unity:** editor 6000.3.10f1, projekat `Projekti\BoomChain`, Play iz bilo koje scene (bootstrap u kodu).
- **Build (batchmode):**
  `Unity.exe -batchmode -quit -projectPath <proj> -executeMethod BoomChain.EditorTools.BoomEditorTools.BuildWindows -logFile <log>`
  (ili `BuildAndroidApk`, `BuildAndroidAab`). Ako Android build visi, obrisati `Library\Bee\TundraBuildState.state*`
  i ubiti zaostali `bee_backend`/`UnityLinker`.
- **Android:** IL2CPP, `arm64-v8a` + `armeabi-v7a`, minSdk 25 (Android 7.1), targetSdk 36, portret.
  Manifest (`Assets/Plugins/Android/AndroidManifest.xml`): `com.hexflow.chainoku`, `UnityPlayerActivity`
  `enabled/exported` + MAIN/LAUNCHER, **samo `VIBRATE`** dozvola; nema INTERNET-a. Provereno `aapt2`
  posle 0.12.1 builda (versionCode 13, versionName 0.12.1).
- **Telemetrija:** `Tools\analyze_stats.ps1 [-Path <jsonl>]` — poznaje `weekly_*`, `puzzle_*`, `rank_up`,
  `run_continue` (`failed`, `extra_taps`), `hint_ad`, share po modu i bucket-e po novoj slack krivoj.

## Struktura

```
Assets/BoomChain/
  Scripts/Logic/   BoomSession (pravila), LevelGenerator (tierovi, slack, rescue), BoomSolver/Planner,
                   HexShape, BoomMeta (Daily, Weekly, ChainRank, BestRunPace, share, teme, dostignuća),
                   BoomChallenges (PuzzleMode), SavedRun (SavedRunState + SavedRunCodec), Rng
  Scripts/View/    BoomApp (tok igre, input, save/restore, CONTINUE, testne kuke), BoomConfirm (modal),
                   BoomHud, BoomMenu, BoomBoardView, ProcSprites, ProcAudio, BoomHaptics, BoomShare,
                   BoomTelemetry, PointerInput, UiKit, UiStyle, BoomThemes
  Editor/          BoomEditorTools (buildovi, verzija, ikonica)
  Tests/EditMode/  BoomLogicTests (35 testa), Tests/PlayMode/ BoomPlayModeTests (35 testova)
  Icon/, Scenes/, Plugins/Android/AndroidManifest.xml
docs/              index.html (GitHub Pages) + screenshots/ (Windows) + device/ (Galaxy A56 5G)
Tools/             analyze_stats.ps1, play_store_listing.md (ASO EN/SR + checklist)
Build/             lokalni buildovi (u .gitignore; u Release-u)
```

## Testovi

- **EditMode 35/35**, **PlayMode 35/35** (poslednji run posle svih izmena 0.12.1). Komande:
  `Unity.exe -batchmode -nographics -projectPath <proj> -runTests -testPlatform EditMode|PlayMode -testResults <xml> -logFile <log>`.
- **Novo u 0.12.1:**
  - EditMode `SavedRunCodec_Roundtrip_KeepsExtraTaps_AndDecodesLegacyBlobs` — round-trip svih polja,
    `ExtraTaps`, 21-poljni legacy blob → 0, prazne liste, clamp/negativne vrednosti, odbijanje korumpiranih.
  - PlayMode `SavedRun_KillOnLastTap_ReopensRescueOffer_InsteadOfRefundingTap` — kill na poslednjem tapu
    (pre FailSequence), CONTINUE → 0 tapova + rescue ponuda, ponovni kill na ponudi → ista ponuda, WATCH AD → +taps.
  - PlayMode `SavedRun_KillAfterRescue_KeepsExtraTaps_AndBoardStaysPlayable` — rescue → 1 tap → kill →
    CONTINUE: `ExtraTaps`/budžet/tapovi/pending/`Remaining` isti kao referentna simulacija, sledeći tap radi.
  - PlayMode `SavedRun_DailyLastTapKill_EndsTheTry_WithoutRefundOrRescue` — Daily kill na zadnjem tapu →
    CONTINUE → `DAILY DONE` (game over, bez rescue-a), `DailyUsed` 1, tačno jedan `run_end`.
  - PlayMode `SavedRun_ConfirmBeforeDiscard_CancelAndEscapeKeepIt_ConfirmSwitchesMode` — dijalog je modal,
    Escape/KEEP RUN čuvaju partiju, potvrda startuje novi run / Daily / Weekly; `daily_open`/`weekly_open` tek na potvrdu.
  - PlayMode `SavedRun_PlayingPuzzle_KeepsTheSavedRun_AndLeavingReturnsToIt` — start/pause-izlazak/clear puzla
    ne brišu saved run; CONTINUE vraća netaknut endless (tap, pending, 3★ upisan).
  - PlayMode `PauseNewRun_AsksFirst_CancelKeepsTheRun_ConfirmStartsFresh` — pauza → NEW RUN traži potvrdu,
    KEEP RUN i Escape vraćaju u pauzu, tek DISCARD & START počinje čist run.
  - Ažurirani: `SavedRun_ContinueAfterAppKill_...` (NEW RUN sada potvrđuje), 4 testa koji idu kroz pauza → NEW RUN,
    layout test (confirm panel: naslov/summary/poruka/dugmad staju). Tutorijal run nema saved run pa nema ni dijaloga.
- **0.12:** balans (`Scoring_StreakMultiplier_CapsAtFive_And_SlackCurve_Tightens`), hinted puzzle 1★,
  hint budžet (3 + ad), Weekly, Pace, Chain Rank, Puzzles, prvih 5 minuta, itd. Detalji u CHANGELOG-u.
- Napomena: batchmode ne upisuje PlayerPrefs; perzistencija se proverava kroz exe i pravi Android.

## Verifikacija alpha 0.12.1

**Windows exe (stvarni proces, 360×640):** `-reset` → pravo u tutorijal; SKIP → normalna partija →
PAUSE → NEW RUN → `DISCARD SAVED RUN?` → KEEP RUN vraća u pauzu → RESUME → 2 tapa → `Kill` procesa →
relaunch → meni `CONTINUE (LEVEL 1 • SCORE 0) + NEW RUN`; NEW RUN → potvrda → KEEP RUN; DAILY → potvrda
(`Starting DAILY CHALLENGE deletes this saved run.`) → KEEP RUN; CONTINUE → tabla vraćena sa `TAPS 2 / 7`
(telemetrija `run_continue ... board_taps:2, extra_taps:0, failed:false`, `app_open version 0.12.1-alpha`).

**Galaxy A56 5G (SM-A566B, Android 17, 1080×2340, ADB):**
- `adb install -r` 0.12.0 → 0.12.1: profil sačuvan (best 22.450, Architect); **partija u toku je preživela
  update** — meni je pokazao `CONTINUE LEVEL 3 • SCORE 2,550`, a CONTINUE je vratio istu tablu
  (`run_continue round:3, board_taps:3, pending:350`).
- Pauza → NEW RUN → dijalog `DISCARD SAVED RUN?` (`LEVEL 6 • SCORE 6,840`) → KEEP RUN se vratio u pauzu
  sa istom partijom; DISCARD & START je počeo čist LEVEL 1 (budžet 5).
- 4 tapa → poslednji (5.) tap → `OUT OF TAPS` (Taps 5 / 5, Rescue 1 / 2, `WATCH AD +3 TAPS`) →
  `am force-stop` → relaunch → `CONTINUE (LEVEL 1 • SCORE 0)` → CONTINUE ponovo otvara `OUT OF TAPS`
  sa **Taps 5 / 5** (`run_continue failed:true, extra_taps:0`) — poslednji tap nije vraćen.
- `WATCH AD` (simulirana reklama ~1.8 s) → `TAPS 5 / 8` (`rescue_grant budget:8, used:5`) → 1 tap (6/8) →
  `am force-stop` → relaunch → CONTINUE → tabla vraćena sa **TAPS 6 / 8**, sledeći tap radi (7/8);
  telemetrija `run_continue board_taps:6, extra_taps:3, failed:false`.
- Pad na 8/8 → `OUT OF TAPS` → END RUN → `GAME OVER` (0, BEST 22450) → SHARE otvara native Android
  share sheet (`com.android.intentresolver/.ChooserActivityLauncher`) sa tekstom; Back → MAIN MENU.
- Haptika: `dumpsys vibrator_manager` beleži vibracije aplikacije (usage TOUCH, 14–86 ms).
- Screenshotovi sa telefona su u `docs/device/`. **Nije pojedinačno provereno na telefonu:** pinch/pan,
  zvuk (telefon je igrao sa Sound: OFF), tablet/notch iznad standardnog safe-area, baterija/perf.
- **APK manifest:** `aapt2` potvrđuje `com.hexflow.chainoku` 0.12.1 (13), targetSdk 36, minSdk 25,
  arm64-v8a + armeabi-v7a, `UnityPlayerActivity` exported + MAIN/LAUNCHER, samo `VIBRATE`, bez INTERNET-a;
  debug potpis (isti debug ključ kao 0.12.0 → `install -r` radi).

## Ograničenja (alpha 0.12.1)

- **Nema online sloja:** nema leaderboarda, naloga, multiplayer-a, cloud save-a; Daily/Weekly koriste
  deterministički seed sa lokalnog sata uređaja (isti niz tabli za sve, ali bez provere rezultata na serveru).
- **Reklame su simulirane** (AdMob/IAP još nisu ugrađeni); nema zarade. Uvođenje pravih reklama znači
  INTERNET dozvolu, AdMob/UMP/privacy policy/Data safety.
- **Analitika je lokalna** (JSONL); nema Firebase-a ni automatskog upload-a.
- **Spremnost za Play je niska:** AAB je debug-potpisan (treba release keystore), nema feature grafike
  1024×500, Play screenshotovi 1080×1920 tek treba da se iseku iz 1080×2340 snimaka, nema privacy policy
  URL-a, zatvoreni test 12 testera / 14 dana tek predstoji; ime „Chainoku“ je radno.
- **Iz recenzije još nije urađeno:** UNDO (1 besplatan + ad), tutorska tabla za redosled poteza, puzzle
  hint budžet po puzlu (RETRY trenutno daje nova 3 hinta), uklanjanje `+`/`−` zoom dugmadi (pinch
  nije potvrđen na uređaju), lokalizacija (UI je na engleskom), deljenje `BoomApp.cs` na više fajlova.
- `BoomApp.cs` je i dalje velik (~3.3k linija) sa `...ForTests` kukama u produkcijskoj klasi (saved-run
  kodek i confirm su izdvojeni u 0.12.1). Git istorija sadrži stare buildove (APK/zip do 0.12.0);
  novi buildovi se ne commit-uju.
- **Bez iOS-a** (nema Apple Developer naloga) i bez web builda.

## Sledeći koraci

1. **Ručno na telefonu:** pinch/pan, zvuk/muzika, haptika po burstovima, Daily/Weekly tok i SHARE link,
   tablet/notch, baterija; podeliti APK krug testera i skupiti `chainoku_stats.jsonl` (analiza: `Tools\analyze_stats.ps1`).
2. **Odluka o internet sloju:** Firebase analytics + AdMob rewarded/interstitial sa UMP/privacy/Data safety
   (ili ostati offline), Play Games leaderboard/nalozi ako se odustane od offline garancije.
3. **Gameplay sledeće:** UNDO preko tap-replay mehanike, tutorska tabla za redosled, puzzle hint per-puzzle,
   balans iz podataka (clear rate po nivoima, hinted 1★ stopa, dužina partija).
4. **Izdavanje:** release keystore, feature graphic + 1080×1920 screenshotovi, privacy policy, zatvoreni test
   12+ testera 14 dana, ASO iz `Tools/play_store_listing.md`, finalno ime.
