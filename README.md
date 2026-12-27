# Chainoku — alpha 0.11

> **Ime:** igra za sada ostaje **Chainoku** (radni brend; konačno ime se bira kasnije, na osnovu igre).
> Interna imena u kodu (folder `Assets/BoomChain`, namespace-ovi `BoomChain.*`, klase `BoomApp`…)
> su ostala iz radnog naziva „BoomChain“ i ne vide se igraču; korisnik vidi samo brend **Chainoku**
> (prozor, meni, ikonica, paket `com.hexflow.chainoku`). Ime je provereno pretragom Play prodavnice
> („No results for chainoku“) — to nije pravna garancija (vidi Ograničenja).

Tap-only endless puzzle sa **lančanim reakcijama**. **Alpha 0.11** dodaje **WEEKLY GAUNTLET** —
5 tabli sa istim nedeljnim seed-om za sve, 3 pokušaja nedeljno, bez rescue-a, sa nedeljnim best
skorom, countdown-om do ponedeljka i SHARE tekstom — zatim **Best-Run Pace** (duh tvoje najbolje
partije: info strip uživo poredi bankovani skor sa kumulativnim skorovima najbolje partije posle
svake table) i **thumb-friendly HUD**: veliko **PAUSE** dugme dole desno (NEW RUN je sada bezbedno
unutar pause panela, nema slučajnog restarta), a statička pravila u info kartici zamenjuje živi
status (rang / pace / puzzle par) posle tutorijal partije. Preko toga stoji sve iz alpha 0.10
(Chain Rank sa 10 rangova, 12 PUZZLES sa 36 zvezdica, SHARE, Daily Challenge) i 0.9 (fasetirani
kristali, LITE režim, safe-area, Replay Highlight).

## Preview (alpha 0.11)

**Web preview sa screenshotovima i download linkovima:** https://gligorijes.github.io/Playstore-game-with-no-name/

| Glavni meni (DAILY · WEEKLY · PUZZLES) | Weekly Gauntlet (1 / 5) | Weekly pauza |
|---|---|---|
| ![Glavni meni](docs/screenshots/menu.png) | ![Weekly Gauntlet](docs/screenshots/weekly.png) | ![Weekly pauza](docs/screenshots/weekly_pause.png) |

| Partija (info strip + velika PAUSE) | Game Over + Chain Rank | Puzzle 1 (novi info strip) |
|---|---|---|
| ![Partija](docs/screenshots/gameplay.png) | ![Game Over](docs/screenshots/gameover.png) | ![Puzzle 1](docs/screenshots/puzzle.png) |

| Puzzles (MASTERED / PLAY / LOCKED) | Puzzle rezultat ★★★ | Profil (rank + teme) |
|---|---|---|
| ![Puzzles](docs/screenshots/puzzles.png) | ![Puzzle rezultat](docs/screenshots/puzzle_result.png) | ![Profil](docs/screenshots/profile.png) |

| Replay Highlight | Settings |
|---|---|
| ![Replay Highlight](docs/screenshots/highlight.png) | ![Settings](docs/screenshots/settings.png) |

- **Android APK (test):** [`Build/Android/Chainoku.apk`](Build/Android/Chainoku.apk) (**33.3 MB**)
- **Android AAB (Play, debug-signed):** [`Build/Android/Chainoku.aab`](Build/Android/Chainoku.aab) (**33.3 MB**)
- **Windows build:** [`Build/Chainoku-0.11.0-Windows.zip`](Build/Chainoku-0.11.0-Windows.zip) (**31.5 MB**)

## Šta je novo u alpha 0.11 (Weekly Gauntlet + Best-Run Pace + HUD/UX)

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

## Kako pokrenuti

- **Najbrže:** pokreni `Build\Windows\Chainoku.exe` (prozor 360×640, bez Editora).
  - `-reset` — briše ceo profil (kao nov igrač): skorove, dostignuća, streak, statistiku, savete,
    temu, zvuk/vibraciju i tutorial flag; prvi **PLAY** posle toga pokreće tutorijal.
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
GLAVNI MENI
 ├─ [CHAIN RANK pilula] ── ROOKIE … CHAIN LEGEND + progress bar ka sledećem rangu
 ├─ PLAY ──▶ (nov profil) TUTORIJAL (19 gemova) ─▶ ista partija: WARMUP tabla (nivo 2) ─▶ random 3+
 │           (stari profil) PARTIJA od nivoa 1
 ├─ DAILY ──▶ današnji seed, nivo 1, 3 pokušaja, bez rescue-a
 │            └─ GAME OVER „DAILY DONE“ ─▶ NEXT TRY (dok ima pokušaja) / PLAY ENDLESS
 ├─ WEEKLY ──▶ ovonedeljni seed, 5 tabli (tierovi 1–5), 3 pokušaja nedeljno, bez rescue-a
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
- **3 pokušaja po danu** (`DailyUsed` se čuva); pokušaj se troši kad se Daily partija završi (game
  over, END RUN, izlazak u meni preko pauze ili NEW RUN). Zato pauza u Daily-ju piše
  „Daily Challenge • leaving ends this try“.
- Nema rescue-a i nema reklamnog overlay-a u Daily-ju. Nivo 1 je uvek random 19-poljna tabla.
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
  `Tries used: 2/3 • Daily streak 5` / `Can you beat today's Chainoku Daily?`

### Weekly Gauntlet (pravila)

- **Week key** = ponedeljak lokalne nedelje (`yyyyMMdd`), npr. 21.12.2026. za nedelju 21.–27.12.;
  `WeeklyChallenge.SeedFor(weekKey)` (FNV-1a 64 + SplitMix) daje isti niz od **5 tabli** (generator
  `LevelGenerator.Generate(seed, round)` za runde 1–5: 19, 19, 22–26, 22–26, 26–30 polja) svima.
- **3 pokušaja nedeljno** (`Chainoku.Weekly.Key/Used/Best`); pokušaj se troši na game over, END RUN
  ili napuštanje partije (pauza → MAIN MENU/NEW RUN, kao Daily). Nema rescue-a ni tutorijala.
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
  `Tries used: 2/3` / `Can you beat this week's Gauntlet? #Chainoku`

### Chain Rank (10 rangova, offline takmičenje)

| # | Rang | Min. lifetime best |
|---|---|---|
| 0 | ROOKIE | 0 |
| 1 | SPARK | 400 |
| 2 | CHAINER | 1.200 |
| 3 | TACTICIAN | 3.000 |
| 4 | ORBITER | 6.000 |
| 5 | MASTER | 10.000 |
| 6 | GRANDMASTER | 16.000 |
| 7 | ARCHITECT | 25.000 |
| 8 | COSMIC LEGEND | 40.000 |
| 9 | CHAIN LEGEND | 65.000 |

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
- **Zvezdice:** 3★ = `taps ≤ PlannedTaps` (par; egzaktni optimum ≤19 gemova, planer za veće),
  2★ = `taps ≤ PlannedTaps + max(1, slack/2)`, 1★ = `taps ≤ TapBudget`; preko budžeta = 0★ (pad).
  Par je provereno izvršiv (EditMode replay-uje plan za svih 12 tabli).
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

## Pravila (nepromenjena)

Osnovna pravila, generator tier-ovi, budžeti i formule skora iz 0.6–0.9 su ostali isti; 0.10 je
dodala meta slojeve (Chain Rank, Puzzles sa zvezdicama) i uklonila SKIP dugme, a 0.11 dodaje
Weekly Gauntlet, Best-Run Pace i informativni HUD bez promena pravila. Puzzles, Daily i Weekly
koriste ista pravila table, samo bez rescue-a. Weekly koristi generator tierove 1–5 za 5 tabli.

- Tabla je heksagonalna mreža; svaki gem ima broj **1–4** (koliko hitova mu je ostalo).
- **Tap na gem** = 1 hit (broj −1). Kad gem dođe na **0** — pukne i svakom susedu skine po 1; svaki
  sused koji time dođe na 0 pukne takođe → lančana reakcija.
- Tabla je očišćena kad nema gemova → prelaziš na sledeću tablu.
- **Tap budget:** svaka tabla ima ograničen broj tapova (`Planirani + slack`); kad se potroši bez
  čišćenja → OUT OF TAPS. Tap na već pukao gem ili kamen je besplatan i ignoriše se.
- **Bomb gem** (zlatni ram + „×2“): kad pukne, susedi dobijaju 2 hita. **Kamen**: ne tapka se, ne
  prima hitove, blokira lanac. **Gem 4**: 4 hita (tirkizan).
- **Skor:** gem koji pukne u lancu vredi `10 × (1 + talas)` (bomba duplo). Clear bonus =
  `100 + 25 × preostalih tapova`, pomnožen streak množiteljem (streak 0 → ×1, 1 → ×2, 2 → ×3…).
  Poeni se bankuju kad tabla padne; ako ostaneš bez tapova, poeni nedovršene table se gube — osim
  ako ih spaseš rescue-om. Sa rescue-om na tabli streak pada na 0 i ne raste za tu tablu.
- **Rescue (klasična partija, simulirana rewarded reklama):** 2 standardna + 1 bonus rescue;
  `WATCH AD +RescueTaps` (1.8 s u exe-u, 0.25 s u batch-u) dodaje tapove (`max(5, 20% budžeta)`),
  `END RUN` odmah vodi na Game Over. **Daily nema rescue.**

### Random oblici i rast table

Generator (deterministički po seed-u i nivou) pravi **nasumičan povezan oblik** unutar 61-poljne
heks mreže (radijus 4): blob (~56 %), krpasta ploča (~16 %), prsten/donut (~14 %), krst/plus/T (~14 %),
sa povremenim rupama. Veličine i težine po tieru:

| Nivoi | Polja | W1/W2/W3/W4 (%) | Bombe | Kamenja | Planirani tapovi | Slack budžeta |
|---|---|---|---|---|---|---|
| 1–2 | 19 | 14/50/36/0 | 0 | 0 | 2–4 | +70 % |
| 3–4 | 22–26 | 0/30/70/0 | 2 | 0 | 6–11 | +60 % |
| 5–6 | 26–30 | 0/34/58/8 | 3 | 2 | 10–15 | +55 % |
| 7–8 | 29–33 | 0/32/60/8 | 3 | 2 | 12–17 | +50 % |
| 9–11 | 32–36 | 0/28/58/14 | 4 | 3 | 15–21 | +46 % |
| 12–15 | 34–39 | 0/26/56/18 | 5 | 4 | 17–23 | +42 % |
| 16–19 | 36–41 | 2/22/54/22 | 5 | 4 | 20–26 | +38 % |
| 20+ | 38–44 | 2/20/52/26 | 6 | 4 | 22–30 | +34 % (−1 % po nivou do 24 %) |

- Maksimalno **46 polja**; view sam skalira sadržaj prema opsegu oblika (19 polja 1×, veći do ~0.6×).
- **Planirani tapovi** = dužina verifikovanog plana čišćenja (egzaktni subset DP za ≤ 19 gemova,
  `BoomPlanner` za veće table); kandidati se filtriraju planerom, DP se pušta jednom na izabranoj
  tabli. **Budžet = planirani + slack**, pa je svaka tabla uvek rešiva.
- **RescueTaps** = `max(5, round(0.20 × budžet))`.
- Nivoi 1–2 (random partije) su 19-poljni oblici; **warmup** i **tutorijal** su posebne ručne table
  (takođe 19 polja, klasičan heksagon) i ne prolaze kroz random generator.

## Playtest log i analiza (lokalno, offline)

Igra uz svaki bitan događaj dopisuje jedan JSON red u
`%USERPROFILE%\AppData\LocalLow\HexFlow\Chainoku\chainoku_stats.jsonl` (na Androidu folder pored
PlayerPrefs-a; ništa se ne šalje na internet; u batch testovima se ne piše na disk).

Događaji (0.11 dodaje **boldovane**):
`app_open` (verzija, best, best_level, runs, tutorial_done, sound, vibration, lite, theme, achievements,
daily_streak, rank, puzzle_stars, **weekly_best, weekly_used, pace_splits**, dev),
`run_start` (seed, round, tutorial, daily, date, puzzle, puzzle_index, **weekly, week**),
`board_start` (round, cells, planned, budget, bombs, stones, warmup, daily, **weekly, week**),
`board_clear` (points, streak, banner_mult, chain, hint, rescued, new_best, daily, **weekly, week**),
`board_fail` (+ **weekly, week**), `rescue_offer`, `rescue_ad`, `rescue_grant`, `rescue_decline`,
`hint`, `pause` (+puzzle, **weekly, week**), `run_end` (cause, score, round, boards, best_chain, daily,
tutorial_run, **weekly, week, weekly_completed**; `cause` može biti `gauntlet_cleared`),
`tutorial_start`, `tutorial_step`, `tutorial_done`, `tutorial_skip`, `howto_close`, `sound`,
`vibration`, `reset_progress`, `stats_open`, `daily_open`, `daily_end` (date, score, used,
best_today, streak, best_streak), `weekly_open` (week, used, best), `weekly_end` (week, score,
used, best_week, boards, completed), `tip` (bomb/stone/streak), `achievement` (id), `share` (daily,
puzzle, puzzle_index, stars, **weekly, week**), `replay` (chain, prior_taps), `theme`,
`theme_locked`, `profile_open`, `rank_up` (index, rank, from, best, round, daily, **weekly**),
`puzzles_open` (stars), `puzzle_locked` (index), `puzzle_open` (index, number, best_stars),
`puzzle_start` (index, number, cells, planned, two_star, budget, bombs, stones, seed),
`puzzle_solved` (index, number, taps, par, budget, stars, chain, hint, sec), `puzzle_fail`
(index, number, taps, budget, sec, alive, hint), `puzzle_end` (index, number, solved, cause,
stars, best_stars, new_best_stars, taps, par, budget, total_stars, sec).
Puzzle pokušaji NE pišu `run_end`, `board_start`, `board_clear` ni `board_fail` — ne mešaju se sa
endless/Daily/Weekly statistikom. Weekly pokušaji pišu normalne `run_end`/`board_*` događaje sa
`weekly:true` i dodatno `weekly_end`; analizator (`Tools/analyze_stats.ps1`) još ne poznaje
`weekly_*`, `puzzle_*`, `rank_up` ni `pace` polja (sirovi JSONL se čita ručno).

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
      Rng.cs, HexShape.cs, BoomLevel.cs, BoomSolver.cs, BoomPlanner.cs, BoomSession.cs
      LevelGenerator.cs  tier-ovi, random oblici, GenerateTutorial(), GenerateWarmup()
      BoomMeta.cs        DailyChallenge (seed, DateKey, streak, ShareText), RunShare,
                         WeeklyChallenge (week key, seed, 5 boards, 3 tries, countdown, ShareText),
                         BestRunPace (split encode/decode, Describe vs best run),
                         ChainRank (10 rangova, pragovi, progress, rank-up),
                         BoomThemeRules (6 tema, uslovi), BoomAchievements (18 + Evaluate)
      BoomChallenges.cs  PuzzleMode (12 fiksnih tabli, seedovi, par/2★/1★ pragovi, unlock,
                         encode/decode zvezdica, TotalStars, NextToPlay, ShareText, StarGlyphs)
    Scripts/View/     (asmdef BoomChain.View, UnityEngine.UI)
      BoomApp.cs         bootstrap, profil (PlayerPrefs + Chainoku.Puzzle.Stars + Weekly.Key/Used/Best
                         + Chainoku.BestPace), tok partije, tutorijal, saveti, Daily, Weekly Gauntlet,
                         Best-Run Pace + info strip, Puzzles tok/rezultat/otključavanje, dostignuća,
                         teme + rebuild canvas-a, replay, share, haptika pozivi, telemetrija
      BoomMenu.cs        glavni meni (logo, Chain Rank pilula, stats, PLAY, DAILY | WEEKLY | PUZZLES
                         kartice, HOW TO PLAY, SETTINGS, PROFILE) + stranice: HOW TO PLAY, SETTINGS,
                         PROFILE, PUZZLES
      BoomHud.cs         HUD (TAPS / LEVEL|DAILY|WEEKLY n/5|PUZZLE / BEST / info kartica Rule1+Rule2 /
                         SpecialRule / HINT + veliki PAUSE dole desno / zoom), tutorijal/savet kartica,
                         toast red, paneli (rescue / game over + rank strip / pause / puzzle rezultat +
                         3 zvezdice), simulirana reklama, confetti (iza panela), TAPS pulse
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
    Editor/BoomEditorTools.cs   Main scene, Build Windows / Android APK / Android AAB, ikona (0.11.0 / 11)
    Icon/ChainokuIcon.png
    Scenes/Main.unity
    Tests/EditMode/     33 testa logike (uklj. Daily, WeeklyChallenge, BestRunPace, ChainRank, PuzzleMode,
                         achievements, teme, warmup)
    Tests/PlayMode/     27 end-to-end testa (uklj. Daily, Weekly Gauntlet, Best-Run Pace, ChainRank, Puzzles
                         tok, teme, saveti, replay, share, layout)
  Assets/Plugins/Android/AndroidManifest.xml   VIBRATE dozvola (bez INTERNET-a)
  Tools/analyze_stats.ps1      offline analiza chainoku_stats.jsonl
  Tools/play_store_listing.md  ASO paket (EN/SR opisi, Data safety, checklista)
  docs/                        GitHub Pages preview (index.html) + screenshots/
  Build/Windows/               Chainoku.exe (Windows prototip, ~85 MB folder)
  Build/Chainoku-0.11.0-Windows.zip  Windows build za download (31.5 MB)
  Build/Android/               Chainoku.apk (33.3 MB, testeri) + Chainoku.aab (33.3 MB, Play)
  README.md
```

## Testovi

**EditMode 33/33** — logika: `HexShape` (klasični + proizvoljni oblici), `BoomSolver`/`BoomPlanner`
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

**PlayMode 27/27** — sve iz 0.6–0.9 (boot, tapovi kroz ekranske koordinate, hint, streak, rescue kroz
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
- `Daily_Challenge_ThreeTries_Streak_Share_Themes_AndVibration`, `Onboarding_Warmup...`,
  `Onboarding_OneTimeTips...` — ažurirani za tri kartice, kompaktne Daily stringove i PAUSE → NEW RUN;
  tutorijal test proverava da prva partija drži pravila u info kartici, a naredna `NEXT RANK…`.

Napomene: u batchmode-u se ne upisuje profil u PlayerPrefs niti telemetrija na disk; PlayerPrefs
upis je uvek isključen u batch-u, pa se perzistencija na pravoj mašini proverava kroz exe (u ovoj
sesiji provereno u exe-u: `Chainoku.Puzzle.Stars` (6/36), `Chainoku.BestPace` (splitovi), skor/nivo/
daily/weekly stanje/tema se vraćaju posle restarta). Simulirana reklama traje 0.25 s u batch-u
(1.8 s u exe-u). PlayMode runner je 640×480 pejzaž, pa testovi koji tapkaju polja privremeno
sakriju HUD dugmad.

## Ručna verifikacija alpha 0.11 (Windows exe)

- **Sve novo je provereno kroz `PrintWindow` screenshot-ove finalnog exe-a (360×640)**:
  - glavni meni: Chain Rank pilula `CHAIN RANK • SPARK` (`810 / 1.200 • NEXT: CHAINER`), tri stat
    kartice, red **DAILY | WEEKLY | PUZZLES** (`3 TRIES LEFT / NO SCORE YET`, `3 TRIES LEFT / NO SCORE
    YET`, `6 / 36 STARS / NEXT: PUZZLE 3`), tip linija `Daily + Weekly • 12 puzzles • 10 ranks • plays offline`;
  - WEEKLY GAUNTLET: start sa istim nedeljnim seed-om → HUD `WEEKLY 1 / 5`, info strip
    `NEXT RANK • CHAINER AT 1,200 (390 TO GO)` / `VS BEST RUN • 810 TO BEAT`, velika **HINT** i
    **PAUSE** dugmad dole; pauza `PAUSED` / `Weekly 1 / 5 • Score 0` / `BEST 810` /
    `Weekly Gauntlet • leaving ends this try` / RESUME / NEW RUN / MAIN MENU / SOUND: ON;
  - partija (dev `-seed 12345`): runda 1 očišćena na par (3 tapa) → `RANK UP • SPARK`, runda 2
    opadne budžet → rescue → END RUN → GAME OVER sa `CHAIN RANK • SPARK • NEXT: CHAINER AT 1,200`,
    zlatni bar, confetti iza panela; (u PlayMode testu i kroz tok) `GAUNTLET CLEARED` za 5/5 i
    `WEEKLY DONE` za pad;
  - nivo 5 (dev `-seed 12345 -round 5`): info strip `NEXT RANK • CHAINER AT 1,200 (390 TO GO)` /
    `VS BEST RUN • 810 TO BEAT`, `SpecialRule` `Gold ×2 bombs…`, bombe/kamenje/4-gemovi, HINT +
    PAUSE dole;
  - PUZZLE 1: info strip `PUZZLE 1 / 12 • BEST 0 / 3 STARS` / `TOTAL STARS 0 / 36 • PAR 3 TAPS`,
    pravilo `3 STARS IN 3 TAPS • 2 STARS IN 4 • 1 STAR IN 5`, 3 tapa → `PUZZLE 1 CLEARED` panel
    (3 zlatne zvezdice, `TOTAL STARS 3 / 36`), puzzle 2 → 6 / 36; PUZZLES stranica `01/02 MASTERED`,
    `03 PLAY`, ostali `LOCKED`, `TOTAL STARS 6 / 36` + bar;
  - PROFILE (`CHAIN RANK • SPARK • NEXT: CHAINER AT 1,200`, `RECENT RUNS` bar), SETTINGS
    `CHAINOKU • ALPHA 0.11` i reset nota.
  Screenshotovi su u `docs/screenshots/` (menu, weekly, weekly_pause, gameplay, gameover, puzzles,
  puzzle, puzzle_result, profile, settings, highlight).
- **Perzistencija u exe-u:** posle rešena prva dva puzla, par clear-a i restarta (bez `-reset`)
  `app_open` log pokazuje `puzzle_stars: 6`, `best: 810`, `rank: "SPARK"`, `pace_splits: 1`
  (`Chainoku.BestPace` sačuvan); `Chainoku.Puzzle.Stars`, `Chainoku.Weekly.*` i `Chainoku.BestPace`
  koriste isti `SaveProfile/LoadProfile` (batch testovi imaju `SaveEnabled=false`).
- `Chainoku.apk` manifest proveren `aapt2`: `com.hexflow.chainoku`, versionName **0.11.0**,
  versionCode **11**, targetSdk 36, minSdk 25, native-code `arm64-v8a` + `armeabi-v7a`, dozvole samo
  `VIBRATE` (+ interni `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`), label `Chainoku`; **nema INTERNET
  dozvole**. `aapt2 dump xmltree` potvrđuje `UnityPlayerActivity` `enabled=true`, `exported=true` i
  MAIN/LAUNCHER intent-filterom.
- **Testovi:** EditMode **33/33**, PlayMode **27/27** posle finalnih izmena; buildovi Windows exe,
  APK, AAB i zip napravljeni iz istog koda.
- Safe-area sidrenje je provereno na desktopu i u PlayMode layout testu (gde je safe area = ceo
  ekran); pravi notch/gesture-bar test tek sledi na telefonu. LITE perzistencija (`Chainoku.ReduceFx`)
  radi kao i ostale opcije preko `PlayerPrefs`; u batch testovima `SaveEnabled=false`.
- Starija funkcionalna verifikacija (0.7–0.10) i dalje važi: tutorijal, warmup, bomba/stone saveti,
  Save/restore profila, Daily tok, SHARE, REPLAY, teme, haptika/muzika, Chain Rank, Puzzles.

## Ograničenja alpha 0.11

- **Nema online takmičenja**: Chain Rank, PUZZLES zvezdice, Daily Challenge, Weekly Gauntlet i
  Best-Run Pace su **lokalni** (isti seed za sve, ali bez servera, naloga, globalnih rang lista i bez
  INTERNET dozvole). „Takmičenje“ je protiv sopstvenog najboljeg skora / tempa / zvezdica / streak-a
  i kroz SHARE izazov drugarima; pravi online leaderboard bi zahtevao backend, nalozi/privatnost i
  INTERNET dozvolu (odluka tek kad korisnik kaže).
- Profil je **lokalan** (PlayerPrefs): nema cloud save-a; Daily/Weekly datum i nedelja se uzimaju sa
  lokalnog sata uređaja (promena sata menja „današnji“ izazov / nedeljni seed).
- Playtest log je lokalni fajl; nema automatskog upload-a (analizator u `Tools/analyze_stats.ps1`
  ne poznaje još `weekly_*`, `puzzle_*`, `rank_up` ni `pace` polja — sirovi JSONL se može čitati ručno).
- Reklame su **i dalje simulirane** (overlay sa odbrojavanjem) — nema AdMob-a, IAP-a, interstitial-a.
- **Haptika i Android share (JNI)** su implementirani i provereni kroz build/manifest, ali **nisu
  pokrenuti na pravom Android uređaju** u ovoj sesiji (nije bilo priključenog telefona). JNI
  pozivi su u try/catch i imaju clipboard fallback; prvi pravi test je na testerovom telefonu.
- Muzika je proceduralna (dva loop klipa); jačina/ukus se mogu podesiti posle slušanja na telefonu.
- Postoji **LITE** režim efekata (SETTINGS → EFFECTS), ali nema odvojenog „reduce transparency“ niti
  lokalizacije UI-ja (UI je na engleskom; Play listing ima EN i SR tekst u `Tools/play_store_listing.md`).
- Random oblici žive unutar radijusa 4 (61 polje), maksimalno 46 polja; egzaktni solver samo do 19
  gemova, veće table koriste planer. Weekly koristi tierove 1–5 (5 tabli), Puzzle tierove 1–20 (12 tabli).
- `Chainoku.aab` je potpisan debug ključem; za Play upload treba release keystore. **iOS build
  nije urađen** (čeka Apple Developer nalog).
- Ime „Chainoku“ je provereno pretragom Play prodavnice i web-a, ali to nije pravna garancija
  (trademark pretraga/registracija ostaje na korisniku).

## Sledeći koraci

1. **Android test na pravom telefonu** (najvažnije): instaliraj `Build\Android\Chainoku.apk`
   (33.3 MB, 0.11.0 / 11), proveri ikonu/launcher, tutorijal, warmup, bombu/stone savet, pinch/pan,
   haptiku (SETTINGS → VIBRATION), muziku, SHARE sheet (run/daily/weekly/puzzle), REPLAY, Daily tok,
   WEEKLY GAUNTLET (5 tabli → GAUNTLET CLEARED, pad → WEEKLY DONE, 3 pokušaja, perzistencija posle
   restarta, rollover u ponedeljak), Best-Run Pace info strip, veliki PAUSE + NEW RUN u panelu,
   PUZZLES tok i Chain Rank pilulu; podeli APK prvom krugu testera i pokupi `chainoku_stats.jsonl`.
2. **Balans iz podataka**: clear rate po nivoima, gde partije pucaju, koliko Daily/Weekly pokušaja i
   PUZZLES tabli ljudi troše, tipičan best skor (pragovi rangova 400…65.000), da li je Weekly (5
   tabli, 3 pokušaja) pretežak/prelak; po potrebi podesiti tier-ove/slack, parove puzli ili pragove.
3. **Analiza telemetrije**: dodati `weekly_*`, `puzzle_*`, `rank_up` i `pace` u
   `Tools/analyze_stats.ps1` (weekly funnel, 3★ stopa po puzlu, rank distribucija, gauntlet clear rate).
4. **ASO grafike**: 4–8 screenshotova u 1080×1920 + feature graphic 1024×500 + kratak klip
   (replay najboljeg lanca je gotov snimak); release keystore, Data safety, closed test.
5. **Monetizacija tek kad korisnik kaže** (posle podataka o retenciji): prava rewarded reklama na
   WATCH AD (samo klasična partija, nikad Daily/Weekly/Puzzles), eventualno „remove ads“ IAP; tada
   ažurirati Ads deklaraciju u Play Console.
6. **Opciono iz F / ako se odustane od offline ograničenja**: online leaderboard / nedeljna liga za
   Weekly i Daily (backend + INTERNET dozvola + privacy), kolekcija skinova, lokalizacija UI-ja
   (sr/en), iOS kad se plati Apple Developer ($99).
