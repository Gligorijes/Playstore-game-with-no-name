# Chainoku — istorija izmena (alpha 0.7 – 0.12.1)

## Šta je novo u alpha 0.12.1 (popravke CONTINUE + zaštita sačuvane partije)

1. **Poslednji tap se više ne vraća (CONTINUE bug)** — `SaveRunState()` sada čuva i propalu tablu
   (uslov je `IsSolved` umesto `IsOver`), a `OnCellTap` snima posle svakog tapa koji ne očisti tablu,
   uključujući poslednji tap koji troši budžet. Prekid aplikacije u tom trenutku više ne vraća tap:
   CONTINUE rekonstruiše propalu tablu (0 tapova) i ponovo otvara rescue ponudu (endless) ili
   GAME OVER / DAILY DONE / WEEKLY DONE (Daily/Weekly). Snimak se i dalje briše u
   `ShowGameOverPanel` i na izlazak preko MAIN MENU.
2. **Rescue + gašenje više ne zaključava tablu** — `SavedRunState` / `SavedRunCodec` (novi
   `Logic/SavedRun.cs`) nose i `ExtraTaps` kao 22. polje (stari 0.12.0 blokovi sa 21 poljem se
   dekodiraju sa 0). `ContinueSavedRun` prvo poziva `GrantExtraTaps(st.ExtraTaps)` pa tek onda
   ponavlja tapove (ranije je `Tap` bio ignorisan jer je sesija bila propala), a ako je tabla i posle
   toga propala, poziva `ShowFailOverlay()`. `run_continue` telemetrija dobija `extra_taps` i `failed`.
3. **Potvrda pre brisanja sačuvane partije** — novi modal `BoomConfirm` (iznad menija i HUD-a):
   NEW RUN (meni i pauza), DAILY i WEEKLY pitaju `DISCARD SAVED RUN?` sa summary-jem (npr.
   `LEVEL 2 • SCORE 1,240`) i dugmadima `DISCARD & START` / `KEEP RUN`; Escape, Back i tap van
   dugmadi ne brišu ništa. `daily_open` / `weekly_open` se loguju tek kad partija stvarno krene.
   Kad nema sačuvane partije (uključujući tutorijal partiju) nema dijaloga.
4. **Puzzle ne briše sačuvanu partiju** — `NewRun` čisti saved run samo za `puzzle < 0`, a
   `ShowMainMenu` zove `ShowMenuInternal(!_puzzleMode, true)`. Start, retry, napuštanje i čišćenje
   puzla čuvaju saved endless/Daily/Weekly partiju; CONTINUE je i dalje tu.
5. **Čišćenje koda** — saved-run kodek izdvojen iz `BoomApp` u `Logic/SavedRun.cs`
   (`SavedRunState`, `SavedRunCodec.Encode/TryDecode`), potvrda u `View/BoomConfirm.cs`;
   `BoomApp.MaxStandardRescues` / `MaxFreeHints` dolaze iz codec konstanti.
6. **Verzija i testovi** — `Version = 0.12.1-alpha`, `VersionName 0.12.1`, `VersionCode 13`;
   **EditMode 35/35** (novi `SavedRunCodec_Roundtrip_KeepsExtraTaps_AndDecodesLegacyBlobs`),
   **PlayMode 35/35** (novi: `SavedRun_KillOnLastTap_ReopensRescueOffer_InsteadOfRefundingTap`,
   `SavedRun_KillAfterRescue_KeepsExtraTaps_AndBoardStaysPlayable`,
   `SavedRun_DailyLastTapKill_EndsTheTry_WithoutRefundOrRescue`,
   `SavedRun_ConfirmBeforeDiscard_CancelAndEscapeKeepIt_ConfirmSwitchesMode`,
   `SavedRun_PlayingPuzzle_KeepsTheSavedRun_AndLeavingReturnsToIt`,
   `PauseNewRun_AsksFirst_CancelKeepsTheRun_ConfirmStartsFresh`; ažurirani pause NEW RUN testovi i
   layout test za confirm panel).
7. **Alati i dokumentacija** — `Tools/analyze_stats.ps1` poznaje `weekly_*`, `puzzle_*`, `rank_up`,
   `run_continue`, `hint_ad`, share po modu i novu slack krivu; Play listing više ne pominje
   „poređenje rezultata“; README skraćen; buildovi idu u GitHub Releases (ne u git).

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

## Sta je novo u alpha 0.11 (Weekly Gauntlet + Best-Run Pace + HUD/UX)

1. **WEEKLY GAUNTLET — 5 tabli, 3 pokušaja nedeljno (offline takmičenje za celu nedelju)** —
   `WeeklyChallenge` u `BoomMeta.cs`:
   - **week key** = ponedeljak te lokalne nedelje (`yyyyMMdd`, npr. 20261221 za 21.–27.12.2026.);
     rollover je u ponedeljak 00:00 lokalnog vremena. Seed = `WeeklyChallenge.SeedFor(weekKey)`
     (FNV-1a 64 + SplitMix), pa svi igrači igraju isti niz od 5 tabli te nedelje (generator tierovi
     1–5: 19 → 19 → 22–26 → 22–26 → 26–30 polja, bombe od 3. table, kamenje na 5. tabli);
   - **3 pokušaja nedeljno** (`Chainoku.Weekly.Key/Used/Best`), bez rescue-a i bez tutorijala;
     pokušaj se troši na game over, END RUN ili napuštanje partije (pauza → MAIN MENU / NEW RUN),
     isto kao Daily. HUD: `WEEKLY n / 5`; pause panel: `Weekly n / 5   •   Score …`,
     `Weekly Gauntlet • leaving ends this try`;
   - **kraj:** pad na bilo kojoj tabli → GAME OVER `WEEKLY DONE`; svih 5 očišćeno → GAME OVER
     `GAUNTLET CLEARED` (bez 6. table); primarno dugme `NEXT TRY • n LEFT` dok ima pokušaja, inače
     `PLAY ENDLESS`; SHARE šalje `WeeklyChallenge.ShareText` (week label, score, `n/5 boards cleared`,
     best chain, tries used, `Can you beat this week's Gauntlet? #Chainoku`);
   - skor ulazi u lifetime best / recent runs / `_games` i može da podigne Chain Rank (za razliku od
     Puzzle moda); nedeljni best se čuva odvojeno i prikazuje na WEEKLY kartici u meniju
     (`3 TRIES LEFT` / `2 TRIES LEFT` / `DONE • NEXT 3d 00h`, druga linija `BEST …` / `NO SCORE YET`);
   - telemetrija: `weekly_open`, `weekly_end` (week, score, used, best_week, boards, completed),
     `run_end`/`board_start`/`board_clear`/`board_fail`/`share` dobijaju `weekly`/`week` polja.
2. **Best-Run Pace — duh tvoje najbolje partije** — `BestRunPace` u `BoomMeta.cs` + `_bestPace` /
   `_runPace` u `BoomApp`:
   - posle svake očišćene table (endless / Daily / Weekly) tekuća partija beleži kumulativni
     bankovani skor (`_runPace`); kada partija postavi novi lifetime best, ti splitovi se kopiraju u
     `_bestPace` i čuvaju kao `Chainoku.BestPace` (CSV, do 400 splita);
   - HUD info strip druge linije: `BEST RUN PACE • SET IT WITH YOUR FIRST CLEAR` (bez pace-a),
     `VS BEST RUN • 810 TO BEAT` (pre prvog clear-a), `+120 AHEAD` (zlatno), `−40 BEHIND`,
     `DEAD EVEN`; poređenje je sa splitom na istom broju očišćenih tabli, a posle kraja najbolje
     partije sa njenim poslednjim splitom;
   - u pause/replay toku se ne menja; RESET PROGRESS briše i pace; stari profili bez `Chainoku.BestPace`
     i dalje rade (`VS BEST RUN • {best} TO BEAT`).
3. **Info kartica u HUD-u (zamena statičkih pravila posle onboardinga)** — kartica na vrhu je
   pomerena malo više (y −262 umesto −300, `SpecialRule` −356), a tekst joj zavisi od konteksta:
   - tokom prve (tutorijal) partije: stara pravila (`Tap a gem to hit it…` / `Clear each board…`);
   - endless / Daily / Weekly: linija 1 = `NEXT RANK • CHAINER AT 1,200 (390 TO GO)` (ili
     `CHAIN RANK • CHAIN LEGEND • TOP RANK`), linija 2 = Best-Run Pace (zlatna kad si ispred);
   - Puzzles: `PUZZLE 1 / 12 • BEST 0 / 3 STARS` / `TOTAL STARS 0 / 36 • PAR 3 TAPS`.
4. **Thumb-friendly HUD / bez slučajnog restarta** — veliko **PAUSE** dugme (466×168) je sada dole
   desno pored HINT-a, a malo PAUSE dugme ispod TAPS kartice i HUD **NEW RUN** dugme su uklonjeni.
   NEW RUN / RETRY žive u pause panelu (`RETRY` u puzlu, `NEW RUN` u ostalom; u Daily/Weekly
   napuštanje troši pokušaj uz jasnu poruku). Zoom `+`/`−` su ostali iznad PAUSE. Ovo menja i stari
   test „brzi restart“ u test koji dokazuje da nema `RestartButtonText`/`SkipButtonText` i da
   PAUSE → NEW RUN radi.
5. **Glavni meni: DAILY | WEEKLY | PUZZLES** — tri kartice 300×186 u istom redu ispod PLAY-a
   (ikonice: tangerine gem + zvezdica, pink sparkle, cyan star); Daily kartica je kompaktnija:
   `3 TRIES LEFT` ili `3 TRIES • STREAK 14`, druga linija `BEST …` / `NO SCORE YET`, u DONE stanju
   `DONE • NEXT 23:59:59` + `BEST …`. Tip linija: `Daily + Weekly • 12 puzzles • 10 ranks • plays offline`.
6. **Verzija i testovi** — `Version = 0.11.0-alpha`, `VersionName 0.11.0`, `VersionCode 11`;
   **EditMode 33/33** (novi: `WeeklyChallenge_WeekKeys_Seeds_Countdown_AndShareText`,
   `BestRunPace_EncodeDecode_AndDescribe`), **PlayMode 27/27** (novi:
   `Weekly_Gauntlet_FiveBoards_ThreeTries_Share_And_WeekRollover`,
   `BestRunPace_StoresSplits_AndDrivesHudInfoStrip`; `PauseButton_ReplacesQuickRestart_...`,
   dopunjen layout test za info strip, 300px kartice i pause label).
7. **Buildovi** — Windows exe, `Chainoku.apk` (33.3 MB), `Chainoku.aab` (33.3 MB),
   `Chainoku-0.11.0-Windows.zip` (31.5 MB); APK manifest: `com.hexflow.chainoku` 0.11.0 (11),
   `UnityPlayerActivity` `enabled=true`/`exported=true`, MAIN/LAUNCHER, samo `VIBRATE` (+ interni
   receiver permission), **bez INTERNET-a**.

## Šta je novo u alpha 0.10 (Chain Rank + 12 puzli + HUD/UX)

1. **Chain Rank — 10 rangova (offline takmičenje sa sobom)** — pragovi lifetime best skora:
   `ROOKIE 0`, `SPARK 400`, `CHAINER 1.200`, `TACTICIAN 3.000`, `ORBITER 6.000`, `MASTER 10.000`,
   `GRANDMASTER 16.000`, `ARCHITECT 25.000`, `COSMIC LEGEND 40.000`, `CHAIN LEGEND 65.000`.
   Rang se računa iz `_best` (nikad ne pada; samo ga RESET PROGRESS briše). Prikazan je:
   - u **glavnom meniju** kao pilula iznad grba (`CHAIN RANK • SPARK` + zlatni progress bar +
     `810 / 1.200 • NEXT: CHAINER`),
   - na **PROFILE** stranici kao zlatni red iznad footer-a (`CHAIN RANK • SPARK • NEXT: CHAINER AT 1,200`),
   - na **Game Over** panelu kao strip sa progress barom (`PanelRank` + `PanelRankTrack/Fill`).
   Prelazak praga na clear-u prikazuje toast `RANK UP • SPARK` (`Next: CHAINER at 1,200`), 60 ms
   haptiku i loguje `rank_up` (preskače se samo tokom tutorijala). Pure logika: `ChainRank` u
   `BoomMeta.cs`; menu/panel tekstovi su formatteri (`MenuTitle`, `MenuDetail`, `Line`, `RankUpTitle/Detail`).
2. **PUZZLES — 12 fiksnih tabli, 36 zvezdica** — `PuzzleMode` u `BoomChallenges.cs`:
   - svaka tabla ima svoj deterministički seed (`SeedFor(i)`, FNV-1a + SplitMix) i generator tier
     (`GeneratorRounds = 1, 2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 20`): od čistog 19-poljnog heksagona
     do velike table sa bombama, kamenjem i 4-gemovima; `PuzzleMode.Generate(i)` vraća istu tablu
     na svakom uređaju;
   - **zvezdice:** 3★ = čišćenje za `PlannedTaps` (par; egzaktni optimum ≤19 gemova, planer za veće),
     2★ = `PlannedTaps + max(1, slack/2)`, 1★ = bilo gde unutar `TapBudget`; preko budžeta = 0★;
   - **otključavanje:** puzzle 1 je uvek otvoren; puzzle `i` se otvara kad prethodni ima ≥1★;
     najbolje zvezdice se čuvaju (`max`, nikad se ne gube osim RESET PROGRESS);
   - **tok:** iz menija `PUZZLES` kartica → stranica sa 3×4 čipova (`PLAY` / `CLEARED` /
     `MASTERED` / `LOCKED`, 3 zvezdice po čipu, `TOTAL STARS n / 36` + bar, zaključan čip ispiše
     `LOCKED • Clear Puzzle N to unlock Puzzle N+1`). Start otvara jednu tablu (`PUZZLE n` u HUD-u,
     pravilo `3 STARS IN 3 TAPS • 2 STARS IN 4 • 1 STAR IN 5`), bez tutorijala i bez rescue-a.
     Clear pušta `PUZZLE CLEARED` baner sa 3 zvezdice i rezultat panel (`PUZZLES` tip overlaya):
     3 velike zvezdice, `CLEARED IN N TAPS`, par/pragovi, `NEW BEST STARS` ili `BEST n / 3 STARS •
     TOTAL n / 36`, dugmad `NEXT PUZZLE` / `BACK TO PUZZLES` / `RETRY PUZZLE`, `SHARE` (za rešene),
     `PUZZLES` / `MAIN MENU`. Pad pokazuje `OUT OF TAPS`, 0★, `RETRY PUZZLE` + `PUZZLES`, bez SHARE-a.
     Pause panel u puzlu ima `Puzzle n • leaving abandons the try` i `RETRY`; donji desni HUD taster
     je `RETRY` (umesto `NEW RUN`);
   - **izolacija od rang liste:** puzzle čišćenje NE menja `_best`, `_bestLevel`, `_games`,
     recent scores, Daily statistiku ni rang; skor unutar puzla je samo dekoracija (`BEST` kartica
     ostaje lifetime best, HUD ne prikazuje streak multiplikator u puzlu). Achievementi koji zavise
     od lifetime chain/board brojača i dalje mogu da se otključaju (npr. FIRST CLEAR, CHAIN ×N);
   - **deljenje:** `PuzzleMode.ShareText` → `Chainoku Puzzle 3/12 — ★★☆` / `12 taps used (par 13) • 14/36 stars` /
     `Can you beat it? #Chainoku`;
   - **čuvanje:** `Chainoku.Puzzle.Stars` = 12-cifreni string (0–3 po puzlu) u PlayerPrefs; RESET
     PROGRESS briše i zvezdice; `-reset` takođe (svi pref key-evi u `AllPrefKeys`);
   - **telemetrija:** `puzzles_open`, `puzzle_locked`, `puzzle_open`, `puzzle_start`, `puzzle_solved`,
     `puzzle_fail`, `puzzle_end` (stars/best_stars/taps/par/total_stars/solved/cause/sec), `share`
     dobija `puzzle`/`puzzle_index`/`stars` polja. Puzzle partije ne pišu `run_end`, `board_start`,
     `board_clear` ni `board_fail`, pa ne kvare endless statistiku.
3. **Glavni meni i dnevni izazov** — red ispod PLAY-a sada ima dve kartice: **DAILY CHALLENGE**
   (levo: gem bedž, `3 TRIES LEFT • STREAK n` / `DONE • NEXT IN HH:MM:SS`, druga linija
   `BEST …` / `NO SCORE YET`) i **PUZZLES** (desno: zvezdica, `n / 36 STARS`, `NEXT: PUZZLE n`).
   Tip linija: `3 daily tries • 12 puzzles • 10 ranks • plays offline`. HOW TO / SETTINGS / PROFILE
   su ostali na istim velikim touch targetima; `DAILY CHALLENGE` label je 34 px u 408 px slotu.
4. **Gameplay/UX ispravke** — uklonjen **SKIP** taster iz HUD-a (staro dugme je besplatno prebacivalo
   na sledeći nivo i kvarilo integritet skora/ranga; `-seed`/`-round` i dalje služe za testiranje);
   clear baner dobija `• PAR!` sufiks kada se tabla očisti na paru bez hint-a (i kad je streak ≤2 i
   lanac <12 da tekst ne bi prelio slot); novi-best confetti je sada između dim sloja i panela (ne
   prekriva više tekst `NEW BEST` / skor); `Game Over` panel čuva `PLAY AGAIN`, `REPLAY ×N`, `SHARE`,
   `MAIN MENU` i dobija rank strip; `PROFILE` footer je pomeren niže da primi rank red; SETTINGS
   reset nota glasi `Clears scores, stars, achievements, streaks and stats`.
5. **Verzija i testovi** — `Version = 0.10.0-alpha`, `VersionName 0.10.0`, `VersionCode 10`;
   **EditMode 31/31** (novi: `ChainRank_Ladder_Thresholds_Progress_AndRankUps`,
   `PuzzleMode_Boards_Stars_Unlock_Encoding_AndShare`), **PlayMode 25/25** (novi:
   `ChainRank_ShowsOnMenu_Profile_GameOver_AndRanksUpLive`,
   `Puzzles_Page_Play_Clear_Unlock_Share_Fail_Retry_And_Reset`; ažuriran layout test i testovi bez SKIP-a).
6. **Buildovi** — Windows exe, `Chainoku.apk` (33.3 MB), `Chainoku.aab` (33.3 MB),
   `Chainoku-0.10.0-Windows.zip` (31.5 MB); APK manifest proveren `aapt2`: `com.hexflow.chainoku`
   0.10.0 (10), `UnityPlayerActivity` `enabled=true`/`exported=true`, MAIN/LAUNCHER, dozvole samo
   `VIBRATE` + interni receiver permission, **bez INTERNET-a**.

## Šta je novo u alpha 0.9 (gem art + phone-ready polish)

1. **Novi kristalni gemovi (full-colour proceduralna umetnost)** — svaki gem se sada generiše kao
   pravi fasetirani kristal: šest crown faseta oko svetle unutrašnje ploče (table), zakošeni bevel,
   svetli rim sa gornje strane, duboka indigo senka dole, mutni odsjaj i mali četvorokraki glint.
   Boje su življe: 4 = electric cyan, 3 = neon violet, 2 = **tangerine** (sada se jasno razlikuje
   od zlatnih bombi), 1 = hot magenta. Isti spriteovi se koriste na tabli, u meniju, HOW TO PLAY
   mini-gemovima i u tutorial kartici.
2. **Bombe i kamenje** — zlatne ×2 bombe su dobile svetliji zlatni bezel i veći, sjajniji `×2`
   bedž; kamenje je sada tamni fasetirani **asteroid** sa kraterima (tamna činija + osvetljeni
   rub) i hladnim violet rim svetlom, umesto ravne sive ploče.
3. **LITE režim efekata** — u SETTINGS je dodato treće dugme `EFFECTS: FULL / LITE` (pamti se kao
   `Chainoku.ReduceFx`). LITE smanjuje zvezdano polje (34 umesto 84 zvezde), zamrzava orbit/glow
   animacije u meniju, isključuje screen shake, bljesak i MEGA CHAIN prstenove, smanjuje broj
   iskrica i shardova i stišava halo — korisno za slabije telefone, bateriju i osetljivost na
   svetlost. FULL vraća pun neon doživljaj.
4. **Safe area za telefone** — HUD i meni se sidre unutar `Screen.safeArea`, pa gornje kartice ne
   idu pod kameru/notch, a donja dugmad ne ulaze u gesture bar; raspored se automatski osvežava
   ako se safe area promeni. Na desktopu i u test runneru (gde je safe area = ceo ekran) izgled je
   nepromenjen.
5. **Replay Highlight end-card** — posle najboljeg lanca replay se završava klip-format karticom:
   `CHAINOKU • HIGHLIGHT`, veliki `BEST CHAIN ×N`, `ROUND N • N GEMS IN ONE TAP`, `SCORE N`,
   zlatni `CAN YOU BEAT IT?` bedž i `TAP TO CONTINUE`. Savršeno za snimanje ekrana za TikTok/Shorts;
   tap i dalje preskače replay, a statistika se ne menja.
6. **Ekran ne spava tokom partije** — u toku runa je `Screen.sleepTimeout = NeverSleep`, a u meniju
   se vraća na sistemsko podešavanje.
7. **Verzija i testovi** — `0.9.0` (versionCode 9), EditMode **29/29**, PlayMode **23/23**;
   layout test sada proverava i nove Settings redove i Highlight end-card.
8. **Ispravka Android launcher-a** — `PlayerSettings.Android.applicationEntry` je vraćen na
   `Activity` i `UnityPlayerActivity` u custom manifestu ima `android:enabled="true"` +
   `exported="true"`. Ranije je `GameActivity` režim (uz custom manifest koji deklariše
   `UnityPlayerActivity`) ostavljao launcher activity sa `enabled=false`, pa se APK instalirao ali
   se aplikacija nije pojavljivala u drawer-u / na home ekranu (nije bilo ikone). Sada je
   `launchable-activity` `com.unity3d.player.UnityPlayerActivity` i `enabled=true`.

## Šta je novo u alpha 0.8 (galaktički neon reskin)

1. **Svemirska pozadina** — dubok indigo → violet gradijent, slojevita magenta/cyan/violet nebula,
   dijagonalni pojas „Mlečni put“ i **zvezdano polje** (84 sitne zvezde i četvorokrake iskrice koje
   trepere i polako lebde). Tri velika nebula sjaja dišu i pomeraju se iza svega; vinjeta je dublja.
2. **Nova paleta kristala** — 4 = electric cyan, 3 = neon violet, 2 = solar amber, 1 = hot magenta;
   `Hex` sprite je prerađen (jači gradijent, facet, bevel i unutrašnji rim), a svaki gem sada ima
   neonski halo koji pulsira, svetao rim, gloss i malu zvezdicu-odblesak. Kamenje izgleda kao tamni
   asteroid sa rupama i ljubičastim rimom; zlatne bombe imaju jači shimmer i `×2` bedž.
3. **Orbite i play mat** — okrugla staklasta ploča ispod table je sada svetlija violet staklo-ploča
   sa nebula sjajem u sebi, dvostrukim cyan/violet rimom, iskricama u uglovima i **dve zakrivljene
   orbite** oko nje; po jednoj orbiti polako kruži mala cyan planeta. Ista dva orbitalna prstena
   (sa cyan i pink planetom) kruže i oko grba na glavnom meniju.
4. **Eksplozije** — bez vatrene lopte: burst sada baca mekani neonski prsten (glow halo + oštra
   linija), **zvezdanu prašinu** (kombinacija glow čestica i četvorokrakih iskrica) i hex shardove
   kad se tabla čisti. Bombe prave zlatni dvostruki talas; **MEGA CHAIN ×12+** dobija cyan-beli
   bljesak, kratak hit-stop i **dva ogromna prstena** (cyan + magenta) iz centra table.
5. **Meni i HUD** — novi tagline `GALACTIC CHAIN PUZZLE`; staklaste kartice i paneli imaju topao
   violet halo u pozadini, dugmad su u electric-indigo/cyan/pink paleti, stat kartice i PROFIL
   koriste nove akcente, a HOW TO PLAY / SETTINGS / PROFILE mini-gemovi prate novu paletu.
   Svi veliki touch targeti, raspored i tekstovi iz 0.7 ostali su isti (testovi layouta prolaze).
6. **6 tema** — sve teme (MIDNIGHT, SUNSET, OCEAN, NEON, FOREST, ROYAL) su prekalibrisane na
   neonske boje i dublje svemirske pozadine; MIDNIGHT je sada podrazumevani galaktički neon.
7. **Ikona i verzija** — nova proceduralna ikona (magenta kristal u zlatnom prstenu, cyan i amber
   gem, orbita i zvezde); verzija **0.8.0**, versionCode **8**, ime za sada ostaje Chainoku.
8. **Testovi i buildovi** — EditMode **29/29**, PlayMode **23/23**; Windows exe, Android APK i AAB
  rebuildovani; APK manifest: `com.hexflow.chainoku` 0.8.0 (8), bez INTERNET dozvole.

## Šta je novo u alpha 0.7 (uz sve iz 0.6)

1. **Daily Challenge** — datumski seed (isti niz tabla za sve, istog dana), **3 pokušaja dnevno**,
   bez rescue-a. Dugme na glavnom meniju pokazuje `3 TRIES LEFT` / `BEST` / `STREAK` ili
   `DONE • BEST N • NEXT IN HH:MM:SS` (countdown do ponoći). **Dnevni streak** (2/3/7/14 dana) i
   deljenje rezultata (Wordle stil, bez spojlera table).
2. **18 dostignuća** (achievements) — čuvaju se kao bitmaska, prikazuju se kao toast kad se otključaju
   i na novoj **PROFILE** stranici (2 kolone × 9 redova, ✓ za otključano).
3. **6 tema boja** — Midnight (default), Sunset (2 dana streak), Ocean (3), Neon (8 dostignuća),
   Forest (7), Royal (14). Biraju se na PROFILE stranici; promena oboji gemove, akcenat i pozadinu
   (UI se jednom rebuild-uje iz menija) i pamti se.
4. **PROFILE stranica** — 8 lifetime statistika (best score, best level, best chain, boards,
   runs, daily streak, best daily, achievements), mini-dijagram **poslednjih 10 partija**, lista
   dostignuća sa opisima i 6 theme chipova.
5. **Onboarding** — posle tutorijala ista partija ide na **ručno napravljenu warmup tablu**
   (klasičan heksagon 19 polja, plan 4 tapa, budžet 7, bez bombi/kamenja) pa tek od nivoa 3 random
   oblici. **One-time micro-tutorijali**: prva tabla sa zlatnim ×2 bombama (nivo 3+) prikaže karticu
   „GOLD ×2 BOMBS“ + prsten/strelicu na prvu bombu (6.5 s, ne blokira tapove); prva tabla sa
   kamenjem (nivo 5+) isto „GREY STONES“; prvi očišćen nivo daje toast „STREAK STARTED — Clear the
   next board for a ×2 bonus“. Sve tri vrste saveta se pamte i nikad ne ponavljaju.
6. **Juice** — lanac ≥ 12: kratak flash + 0.06 s hit-stop + veći „MEGA CHAIN ×N“ baner; talas u kom
   pukne bomba: jači shake (18) + topao flash; **LEVEL CLEAR** baner sada **roll-up-uje poene**
   (+ streak ×N i N-CHAIN); TAPS chip zatrese kad ostane 1 tap.
7. **Haptika** — Android `Vibrator` preko JNI (API 31+ `vibrator_manager` → `getDefaultVibrator`,
   stariji `getSystemService("vibrator")`), iOS `Handheld.Vibrate()`; **VIBRATION ON/OFF** u
   SETTINGS. Vibrira na burst (14–40 ms), bombu (36 ms), level clear (18–28 ms) i rekord (60 ms).
   Na Windowsu/editoru/batch-u je no-op.
8. **Proceduralna muzika** — tihi 8-sekundni looping pad (A2/E3/A3/C#4/E4) + **streak sloj**: viši
   arpeggio loop (mekani pluck na 0.5 s) koji se pojačava i ubrzava sa streak-om (0 na streak 0,
   do ~0.10 na streak 5+). `SOUND: OFF` zaustavlja i SFX i muziku.
9. **SHARE** na Game Over panelu — Android native share sheet (`Intent.ACTION_SEND` +
   `createChooser`), na ostalim platformama kopira tekst u clipboard; toast „SHARE READY“.
   Daily deli datumski format, klasična partija skor/nivo/boarde/najbolji lanac.
10. **REPLAY ×N** na Game Over panelu — ponavlja **najbolji lanac partije**: brzo premota tapove
    pre njega (bez animacije), pa pustí taj tap kroz punu kaskadu na tabli gde se desio (radi i za
    tutorial lanac ×19). Tap ili Esc preskače; panel se vraća bez ikakve promene statistike.
11. **ASO paket** — `Tools/play_store_listing.md` (naslovi, kratki/puni opis na EN i SR, checklista
    za grafike/screenshotove, Data safety odgovori).
12. **Vizuelni refresh** — ceo UI je doteran: sistemski font (Segoe UI / Roboto) umesto podrazumevanog,
    gradient gemovi sa bevelom i mekim senkama, staklasti gradijent tasteri sa sjajem, rimom i senkom,
    nova pozadina (aurora bloom + lebdeći heksagoni + vinjeta), **play mat** ispod table u partiji,
    TAPS kartica sa progress barom, BEST kartica sa zvezdicom, pravila u staklastoj kartici, nova
    **grb/amblem** iznad logotipa sa rotirajućim heks prstenovima, tri odvojene stat kartice, DAILY
    dugme sa gem bedžom, info pilule, staklasti paneli sa senkom, PROFIL sa palette swatch-evima na
    temama i zvezdicama na dostignućima, dzabe-glave animacije (disanje glowa, obrtanje prstenova,
    zvezdica u toastu). **Veliki touch targeti**: svi tasteri su uvećani (PLAY 940×232, DAILY 940×186,
    HOW TO PLAY / SETTINGS 460×162, PROFILE 940×132, HUD HINT / NEW RUN 466×168, PAUSE / SKIP
    196×116, zoom 116×116, overlay primari 800×170 i red 250–368×136, teme 3×2 po 306×112,
    SETTINGS BACK 780×150, HOW TO PLAY GOT IT 720×164, PROFILE BACK 680×144) — lako se pogađaju
    prstom na telefonu, a i tekst je krupniji (rules 28, paneli 52–104, profil 36/24/19).

