# Chainoku — alpha 0.9

> **Ime:** igra za sada ostaje **Chainoku** (radni brend; konačno ime se bira kasnije, na osnovu igre).
> Interna imena u kodu (folder `Assets/BoomChain`, namespace-ovi `BoomChain.*`, klase `BoomApp`…)
> su ostala iz radnog naziva „BoomChain“ i ne vide se igraču; korisnik vidi samo brend **Chainoku**
> (prozor, meni, ikonica, paket `com.hexflow.chainoku`). Ime je provereno pretragom Play prodavnice
> („No results for chainoku“) — to nije pravna garancija (vidi Ograničenja).

Tap-only endless puzzle sa **lančanim reakcijama**, po ugledu na Block Blast ritam: tabla se čistiš
tap po tap, svaka sledeća tabla je veća, a niz čistih čišćenja gradi **streak** koji multiplikuje
bonus. **Alpha 0.9** dodaje ručno polirane kristalne gemove (fasetirani crown + svetla unutrašnja
ploča, bevel, rim svetlo i odblesci), asteroid kamenje sa kraterima, **LITE** režim efekata,
**safe-area** raspored za telefone sa notčom/gesture barom i **Highlight** end-card na kraju
replay-a najboljeg lanca — preko svega iz alpha 0.8 (galaktički neon reskin).

## Preview (alpha 0.9)

**Web preview sa screenshotovima i download linkovima:** https://gligorijes.github.io/Playstore-game-with-no-name/

| Glavni meni | Tutorijal | Partija |
|---|---|---|
| ![Glavni meni](docs/screenshots/menu.png) | ![Tutorijal](docs/screenshots/tutorial.png) | ![Partija](docs/screenshots/gameplay.png) |

| Level clear | Replay Highlight | Profil |
|---|---|---|
| ![Level clear](docs/screenshots/clear.png) | ![Replay Highlight](docs/screenshots/highlight.png) | ![Profil](docs/screenshots/profile.png) |

| Settings (LITE) | Game Over |
|---|---|
| ![Settings](docs/screenshots/settings.png) | ![Game Over](docs/screenshots/gameover.png) |

- **Android APK (test):** [`Build/Android/Chainoku.apk`](Build/Android/Chainoku.apk)
- **Windows build:** [`Build/Chainoku-0.9.0-Windows.zip`](Build/Chainoku-0.9.0-Windows.zip)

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
- **Android (telefoni testera):** `Build\Android\Chainoku.apk` (**35.9 MB**; IL2CPP,
  `arm64-v8a` + `armeabi-v7a`, min Android 7.1 (API 25), target 36, zaključan portret).
  Dozvole: **samo `VIBRATE`** (haptika) + Unity/AndroidX interni `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`;
  **nema INTERNET dozvole** — igra je potpuno offline. `Assets/Plugins/Android/AndroidManifest.xml`
  dodaje VIBRATE; provereno `aapt2 dump badging/xmltree` posle builda.
  - `Build\Android\Chainoku.aab` (**35.8 MB**) je bundle za Play (potpisan debug ključem — treba
    release keystore za upload).
  - Build: meni **Chainoku → Build Android APK (testers)** / **Build Android App Bundle (Play)**,
    ili batchmode `-executeMethod BoomChain.EditorTools.BoomEditorTools.BuildAndroidApk` (odnosno
    `BuildAndroidAab`). Inkrementalni build ~30–90 s.
  - Profil i playtest log se čuvaju lokalno; **SETTINGS → EXPORT STATS** otvara folder sa logom
    (na Androidu obično `Android/data/com.hexflow.chainoku/files/`).

## Meniji i tokovi

```
GLAVNI MENI
 ├─ PLAY ──▶ (nov profil) TUTORIJAL (19 gemova) ─▶ ista partija: WARMUP tabla (nivo 2) ─▶ random 3+
 │           (stari profil) PARTIJA od nivoa 1
 ├─ DAILY CHALLENGE ──▶ današnji seed, nivo 1, 3 pokušaja, bez rescue-a
 │                       └─ GAME OVER „DAILY DONE“ ─▶ NEXT TRY (dok ima pokušaja) / PLAY ENDLESS
 ├─ HOW TO PLAY
 ├─ SETTINGS ── SOUND ON/OFF • VIBRATION ON/OFF • EXPORT STATS • RESET PROGRESS (2 klika) • BACK
 └─ PROFILE ── 8 statistika • RECENT RUNS (10 barova) • 6 tema • 18 dostignuća • BACK
```

### Partija (tok)

```
PLAY ─▶ tabla ── tap ──▶ quick hit (broj −1) ili burst → kaskada (CHAIN ×N za 3+, MEGA CHAIN ×N za 12+)
          │
          ├─ tabla očišćena ─▶ LEVEL CLEAR baner (roll-up poena + ×N STREAK + N-CHAIN) ─▶ sledeća tabla
          ├─ ostalo 0 tapova ─▶ OUT OF TAPS:
          │      klasična partija: WATCH AD (+N tapova; 2 standardna + 1 bonus rescue) ili END RUN
          │      Daily: nema rescue-a → odmah GAME OVER („DAILY DONE“)
          └─ GAME OVER panel: rezultat, NEW BEST/BEST, nivo, boardi, [PLAY AGAIN | NEXT TRY],
                 [REPLAY ×N] [SHARE] [MAIN MENU], confetti za novi rekord, achievement toasti,
                 achievement/streak/daily poruke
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
- `DAILY CHALLENGE` dugme: `N TRIES LEFT • BEST … • STREAK …` dok ima pokušaja; kad se potroše
  `DONE • BEST … • NEXT IN HH:MM:SS` (countdown se osvežava svake sekunde u meniju; pritisak ne
  startuje partiju). Posle ponoći `EnsureDailyRollover` resetuje pokušaje i dnevni best, streak
  ostaje (ako je juče igrano).
- **Share tekst (Daily):**
  `Chainoku Daily • Dec 25` / `Score 12,340 • Level 7 • Best chain ×14` /
  `Tries used: 2/3 • Daily streak 5` / `Can you beat today's Chainoku Daily?`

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
  `How long can you keep the chain going? #Chainoku`; Daily šalje `DailyChallenge.ShareText(...)`.
- Posle deljenja: toast `SHARE READY` sa „Pick an app to share your run“ (Android) ili „Result
  copied to clipboard“, i telemetrijski `share` događaj.

### Pauza i auto-pauza

- **PAUSE** dugme (gore levo ispod TAPS chip-a) ili **Esc** / Android Back. Panel: `PAUSED`,
  `Level n • Score n`, `BEST n` (+ `STREAK ×N`), `Rescues left: R of 3` (klasično) ili
  `Daily Challenge • leaving ends this try` (Daily), dugmad **RESUME**, **NEW RUN**, **MAIN MENU**,
  **SOUND: ON/OFF**.
- Gubitak fokusa / background automatski pauzira živu partiju (ne tokom reklame, dijaloga ili
  replay-a); ako je kaskada u toku, pauza se primenjuje odmah po njenom završetku.
- `+` / `−` i točkić = zoom (1×–2.4×); prevlačenje mišem = pan kada je zumirano; pinch + dvoprsti
  pan na dodirnom ekranu (nikad ne pravi tap); auto-fit tako da tabla uvek staje bez zumiranja.

## Pravila (nepromenjena)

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

Događaji (0.7 dodaje zadnje):
`app_open` (verzija, best, tutorial_done, sound, vibration, theme, achievements, daily_streak),
`run_start` (seed, round, tutorial, daily, date), `board_start` (round, cells, planned, budget,
bombs, stones, warmup, daily), `board_clear` (points, streak, banner_mult, chain, hint, rescued,
new_best, daily), `board_fail`, `rescue_offer`, `rescue_ad`, `rescue_grant`, `rescue_decline`,
`hint`, `pause`, `run_end` (cause, score, round, boards, best_chain, daily, tutorial_run),
`tutorial_start`, `tutorial_step`, `tutorial_done`, `tutorial_skip`, `howto_close`, `sound`,
`vibration`, `reset_progress`, `stats_open`, **`daily_open`, `daily_end` (date, score, used,
best_today, streak, best_streak), `tip` (bomb/stone/streak), `achievement` (id), `share` (daily),
`replay` (chain, prior_taps), `theme`, `theme_locked`, `profile_open`**.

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
                         BoomThemeRules (6 tema, uslovi), BoomAchievements (18 + Evaluate)
    Scripts/View/     (asmdef BoomChain.View, UnityEngine.UI)
      BoomApp.cs         bootstrap, profil (PlayerPrefs), tok partije, tutorijal, saveti, Daily,
                         dostignuća, teme + rebuild canvas-a, replay, share, haptika pozivi, telemetrija
      BoomMenu.cs        glavni meni (logo, stats, PLAY, DAILY, HOW TO PLAY, SETTINGS, PROFILE)
                         + kartice: HOW TO PLAY, SETTINGS (sound/vibration/export/reset), PROFILE
      BoomHud.cs         HUD, tutorijal/savet kartica, toast red, paneli (rescue/game over/pause),
                         simulirana reklama, confetti, TAPS pulse
      BoomBoardView.cs   tabla za bilo koji oblik (auto-fit), burst/kaskade, bomba shake/flash,
                         baneri (CHAIN / MEGA CHAIN / LEVEL CLEAR roll-up), marker, SyncSilent za replay
      BoomThemes.cs      6 paleta + Apply (menja BoomPalette i invalidira pozadinu)
      BoomShare.cs       Android ACTION_SEND share sheet / clipboard fallback
      BoomHaptics.cs     Android Vibrator (JNI) / iOS Handheld.Vibrate
      BoomTelemetry.cs   lokalni JSONL log
      ProcSprites.cs     proceduralne teksture (uklj. gradijent pozadine iz BoomPalette.BgBottom/Top)
      ProcAudio.cs       proceduralni SFX + muzički pad i streak sloj (loop klipovi) + mute
      PointerInput.cs    miš/tap/scroll/Esc + drugi prst za pinch
      UiKit.cs           BoomPalette (promenljive boje tema) + uGUI helperi + tween + sistemski font
      UiStyle.cs         deljeni skin: gradijent tasteri/kartice, gloss, rim, senke, text shadow, divider
    Editor/BoomEditorTools.cs   Main scene, Build Windows / Android APK / Android AAB, ikona
    Icon/ChainokuIcon.png
    Scenes/Main.unity
    Tests/EditMode/     29 testova logike (uklj. Daily, achievements, teme, warmup)
    Tests/PlayMode/     23 end-to-end testa (uklj. Daily tok, teme, saveti, replay, share, layout)
  Assets/Plugins/Android/AndroidManifest.xml   VIBRATE dozvola (bez INTERNET-a)
  Tools/analyze_stats.ps1      offline analiza chainoku_stats.jsonl
  Tools/play_store_listing.md  ASO paket (EN/SR opisi, Data safety, checklista)
  docs/                        GitHub Pages preview (index.html) + screenshots/
  Build/Windows/               Chainoku.exe (Windows prototip, ~85 MB folder)
  Build/Chainoku-0.9.0-Windows.zip  Windows build za download (31.5 MB)
  Build/Android/               Chainoku.apk (35.9 MB, testeri) + Chainoku.aab (35.8 MB, Play)
  README.md
```

## Testovi

**EditMode 29/29** — logika: `HexShape` (klasični + proizvoljni oblici), `BoomSolver`/`BoomPlanner`
protiv brute-force-a, hint igre, pravila sesije (talasi, bombe, kamenje, fail, rescue, poeni),
generator invarijante i raznovrsnost oblika, tutorial tabla, fuzz 90 partija sa rescue-ima,
**`Daily_DateKeys_AndSeeds_AreDeterministic`** (kalendarski ključevi, prestupna godina, 400
uzastopnih dana bez duplikata seed-a, isti seed → ista tabla), **`Daily_Streak_Rules_AndShareText`**
(isti dan bez promene, juče→+1, preskok→1, alive grace, prelaz godine, 14 dana, format share
teksta), **`Achievements_Evaluate_AllThresholds_AndBits`** (svih 18 pragova, monotoničnost, bitovi),
**`Warmup_Board_IsCleanClassicHexagon_SolvableInFourTaps`**, **`Themes_UnlockRules_...`**
(2/3/7/14 dana + 8 dostignuća, maska).

**PlayMode 23/23** — sve iz 0.6 (boot, tapovi kroz ekranske koordinate, hint, streak, rescue kroz
simuliranu reklamu, game over/play again, zoom/pan, pinch + auto-pauza, menu, HOW TO PLAY,
SETTINGS, reset, tutorijal 3 koraka + skip, telemetrija, svi nivoi 1–20 grade random oblike) plus:

- `Menu_Navigation_HowTo_Settings_Sound_Reset_AndPlay` (ažuriran za novi meni),
- `Layout_TextsFitSlots_AndUseARealFont` — svi HUD/meni/panel tekstovi (uklj. Daily info u
  najgorim slučajevima, game over sa replay/share, daily NEXT TRY/PLAY ENDLESS, toast, saveti,
  replay kartica, PROFILE statovi/18 dostignuća/teme) staju u okvire i imaju font,
- **`Daily_Challenge_ThreeTries_Streak_Share_Themes_AndVibration`** — Daily dugme, datumski seed,
  bez tutorijala, pauza sa daily tekstom, 3 pokušaja bez rescue-a, `DAILY DONE` panel, NEXT TRY,
  treći pokušaj → PLAY ENDLESS, DONE + countdown, sutrašnji dan resetuje pokušaje i daje streak 2,
  PROFILE statistika, zaključana tema odbija promenu, SUNSET se primenjuje (paleta + rebuild +
  ponovni PROFILE), povratak na MIDNIGHT, VIBRATION ON/OFF, muzika staje/vraća se sa SOUND.
- **`Onboarding_WarmupAfterTutorial_Share_AndBestChainReplay`** — tutorijal → nivo 2 je warmup
  heksagon (tačni pragovi/plan/budžet), streak tip, pad na warmup tabli → Game Over sa `REPLAY ×19`,
  dostignuća iz tutorial lanca, SHARE tekst + toast, replay brzo premota prvi tap (1 / 4), sam
  odradi lanac i vrati panel bez promene statistike/dostignuća; drugi replay se preskače tapom.
- **`Onboarding_OneTimeTips_ForBombs_Stones_AndStreak`** — nivo 3 (bombe) → kartica „GOLD ×2
  BOMBS“ jednom; nivo 5 (kamenje) → „GREY STONES“ jednom; prvi clear → „STREAK STARTED“ toast
  jednom; kasnije se ne ponavlja.

Napomene: u batchmode-u se ne upisuje profil u PlayerPrefs niti telemetrija na disk; PlayerPrefs
upis je uvek isključen u batch-u, pa se perzistencija na pravoj mašini proverava kroz exe (u ovoj
sesiji provereno: skor/nivo/daily used/streak/tema se vraćaju posle restarta). Simulirana reklama
traje 0.25 s u batch-u (1.8 s u exe-u). PlayMode runner je 640×480 pejzaž, pa testovi koji tapkaju
polja privremeno sakriju HUD dugmad.

## Ručna verifikacija alpha 0.9 (Windows exe)

- **Novi gem art** proveren kroz `PrintWindow` screenshot-ove (360×640 i 450×800 prozor) iz finalnog
  builda: glavni meni i HOW TO PLAY sa novim mini-gemovima, tutorijal (fasetirani 2/3/1 kristali sa
  bakarnim/zlatnim odsjajem i markerom), warmup tabla, nivo 5 (cyan 4, violet 3, tangerine 2,
  zlatni ×2 bezel bombe i tamni asteroidi sa kraterima), burst sa prstenovima i zvezdanom prašinom,
  `SETTINGS` sa tri reda (SOUND / VIBRATION / EFFECTS FULL→LITE→FULL), LITE rebuild canvasa,
  PROFILE, GAME OVER i **Replay Highlight** end-card (`CHAINOKU • HIGHLIGHT`, `BEST CHAIN ×19`,
  score, `CAN YOU BEAT IT?`). Screenshotovi su u `docs/screenshots/` (menu, howto, tutorial,
  gameplay, clear, highlight, profile, settings, gameover).
- `Chainoku.apk` manifest proveren `aapt2`: `com.hexflow.chainoku`, versionName **0.9.0**,
  versionCode **9**, targetSdk 36, native-code `arm64-v8a` + `armeabi-v7a`, dozvole samo `VIBRATE`
  (+ interni `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`), label `Chainoku`; **nema INTERNET dozvole**.
  `aapt2 dump xmltree` potvrđuje `UnityPlayerActivity` sa `enabled=true`, `exported=true` i
  MAIN/LAUNCHER intent-filterom.
- Safe-area sidrenje je provereno na desktopu i u PlayMode layout testu (gde je safe area = ceo
  ekran); pravi notch/gesture-bar test tek sledi na telefonu. LITE perzistencija (`Chainoku.ReduceFx`)
  radi kao i ostale opcije preko `PlayerPrefs`; u batch testovima `SaveEnabled=false`.
- Starija funkcionalna verifikacija (0.7/0.8) i dalje važi: tutorijal, warmup, bomba/stone saveti,
  Save/restore profila, Daily tok, SHARE, REPLAY, teme, haptika/muzika; EditMode **29/29** i
  PlayMode **23/23** prolaze.

## Ograničenja alpha 0.9

- Profil je **lokalan** (PlayerPrefs): nema naloga, cloud save-a, globalnih rang lista; Daily je
  „isti seed za sve“, ali nema servera koji čuva rezultate. Datum se uzima sa lokalnog sata uređaja
  (promena sata menja „današnji“ izazov).
- Playtest log je lokalni fajl; nema automatskog upload-a.
- Reklame su **i dalje simulirane** (overlay sa odbrojavanjem) — nema AdMob-a, IAP-a, interstitial-a.
- **Haptika i Android share (JNI)** su implementirani i provereni kroz build/manifest, ali **nisu
  pokrenuti na pravom Android uređaju** u ovoj sesiji (nije bilo priključenog telefona). JNI
  pozivi su u try/catch i imaju clipboard fallback; prvi pravi test je na testerovom telefonu.
- Muzika je proceduralna (dva loop klipa); jačina/ukus se mogu podesiti posle slušanja na telefonu.
- Postoji **LITE** režim efekata (SETTINGS → EFFECTS), ali nema odvojenog „reduce transparency“ niti
  lokalizacije UI-ja (UI je na engleskom; Play listing ima EN i SR tekst u `Tools/play_store_listing.md`).
- Random oblici žive unutar radijusa 4 (61 polje), maksimalno 46 polja; egzaktni solver samo do 19
  gemova, veće table koriste planer.
- `Chainoku.aab` je potpisan debug ključem; za Play upload treba release keystore. **iOS build
  nije urađen** (čeka Apple Developer nalog).
- Ime „Chainoku“ je provereno pretragom Play prodavnice i web-a, ali to nije pravna garancija
  (trademark pretraga/registracija ostaje na korisniku).

## Sledeći koraci

1. **Android test na pravom telefonu** (najvažnije): instaliraj `Build\Android\Chainoku.apk`,
   proveri tutorijal, warmup, bombu/stone savet, pinch/pan, haptiku (SETTINGS → VIBRATION),
   muziku, SHARE sheet, REPLAY, Daily tok i EXPORT STATS; podeli APK prvom krugu testera i pokupi
   `chainoku_stats.jsonl`.
2. **Balans iz podataka**: clear rate po nivoima, gde partije pucaju, koliko Daily pokušaja ljudi
   troše, koliko traju sesije; po potrebi podesiti tier-ove/slack i težinu Daily-ja.
3. **ASO grafike**: 4–8 screenshotova u 1080×1920 + feature graphic 1024×500 + kratak klip
   (replay najboljeg lanca je gotov snimak); release keystore, Data safety, closed test.
4. **Monetizacija tek kad korisnik kaže** (posle podataka o retenciji): prava rewarded reklama na
   WATCH AD (samo klasična partija, nikad Daily), eventualno „remove ads“ IAP; tada ažurirati Ads
   deklaraciju u Play Console.
5. **Opciono iz F**: lokalizacija UI-ja (sr/en), dodatni režimi (Challenge Mode / kolekcija), iOS kad se plati
   Apple Developer ($99).
