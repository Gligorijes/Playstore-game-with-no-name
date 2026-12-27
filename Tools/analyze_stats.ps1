param(
    [string]$Path = "",
    [int]$SessionGapMinutes = 30
)

# Chainoku playtest log analyzer (offline).
# Reads chainoku_stats.jsonl (written by the game next to its PlayerPrefs; Settings > EXPORT STATS
# opens that folder) and prints the numbers that matter for the alpha playtest:
# onboarding funnel, run/board outcome per level, hints, rescues (ad opt-in), returning players.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File Tools\analyze_stats.ps1
#   powershell -ExecutionPolicy Bypass -File Tools\analyze_stats.ps1 -Path C:\some\chainoku_stats.jsonl

if (-not $Path -or $Path -eq "") {
    $Path = Join-Path $env:USERPROFILE "AppData\LocalLow\HexFlow\Chainoku\chainoku_stats.jsonl"
}
if (-not (Test-Path $Path)) {
    Write-Output "No stats file found at: $Path"
    Write-Output "Play the built exe first, then use SETTINGS > EXPORT STATS or pass -Path to this script."
    exit 1
}

$events = New-Object System.Collections.ArrayList
$badLines = 0
foreach ($line in Get-Content -Path $Path) {
    if ($null -eq $line -or $line.Trim().Length -eq 0) { continue }
    try { [void]$events.Add(($line | ConvertFrom-Json)) } catch { $badLines++ }
}
if ($events.Count -eq 0) {
    Write-Output "No events could be read from $Path"
    exit 1
}

function Get-Val($ev, [string]$name) {
    if ($null -eq $ev) { return $null }
    $p = $ev.PSObject.Properties[$name]
    if ($null -eq $p) { return $null }
    return $p.Value
}
function Get-DateOf($ev) {
    try { return [datetime]::Parse((Get-Val $ev "t")) } catch { return $null }
}
function Get-CountBy($list, [string]$name) {
    $d = @{}
    foreach ($e in $list) { $v = [string](Get-Val $e $name); if (-not $d.ContainsKey($v)) { $d[$v] = 0 }; $d[$v]++ }
    return $d
}
function Get-Avg($list, [string]$name) {
    $sum = 0.0; $n = 0
    foreach ($e in $list) { $v = Get-Val $e $name; if ($null -ne $v) { $sum += [double]$v; $n++ } }
    if ($n -eq 0) { return 0 }
    return $sum / $n
}
function Get-Median($list, [string]$name) {
    $vals = @()
    foreach ($e in $list) { $v = Get-Val $e $name; if ($null -ne $v) { $vals += [double]$v } }
    if ($vals.Count -eq 0) { return 0 }
    $sorted = $vals | Sort-Object
    return $sorted[[int]([math]::Floor($sorted.Count / 2))]
}
function Get-RoundBucket([int]$round) {
    # Mirrors the alpha 0.12 slack curve: generous onboarding 1-2, +4 taps 3-6, +3 7-14, +2 15+.
    if ($round -le 2) { return "1-2" }
    if ($round -le 6) { return "3-6" }
    if ($round -le 14) { return "7-14" }
    return "15+"
}
function Select-ByEvent([string]$name) {
    $out = @()
    foreach ($e in $events) { if ((Get-Val $e "e") -eq $name) { $out += $e } }
    return $out
}

$open = @(Select-ByEvent "app_open")
$runStart = @(Select-ByEvent "run_start")
$runEnd = @(Select-ByEvent "run_end")
$boardStart = @(Select-ByEvent "board_start")
$boardClear = @(Select-ByEvent "board_clear")
$boardFail = @(Select-ByEvent "board_fail")
$tutStart = @(Select-ByEvent "tutorial_start")
$tutDone = @(Select-ByEvent "tutorial_done")
$tutSkip = @(Select-ByEvent "tutorial_skip")
$tutStep = @(Select-ByEvent "tutorial_step")
$hints = @(Select-ByEvent "hint")
$rescueOffer = @(Select-ByEvent "rescue_offer")
$rescueAd = @(Select-ByEvent "rescue_ad")
$rescueGrant = @(Select-ByEvent "rescue_grant")
$rescueDecline = @(Select-ByEvent "rescue_decline")
$dailyOpen = @(Select-ByEvent "daily_open")
$dailyEnd = @(Select-ByEvent "daily_end")
$achEvents = @(Select-ByEvent "achievement")
$tips = @(Select-ByEvent "tip")
$shares = @(Select-ByEvent "share")
$replays = @(Select-ByEvent "replay")
$themeEvents = @(Select-ByEvent "theme")
$weeklyOpen = @(Select-ByEvent "weekly_open")
$weeklyEnd = @(Select-ByEvent "weekly_end")
$puzzleStart = @(Select-ByEvent "puzzle_start")
$puzzleSolved = @(Select-ByEvent "puzzle_solved")
$puzzleFail = @(Select-ByEvent "puzzle_fail")
$rankUps = @(Select-ByEvent "rank_up")
$resumes = @(Select-ByEvent "run_continue")
$hintAds = @(Select-ByEvent "hint_ad")

$first = Get-DateOf $events[0]
$last = Get-DateOf $events[$events.Count - 1]
Write-Output "======================================================================"
Write-Output " Chainoku playtest report"
Write-Output " file      : $Path"
Write-Output (" events    : {0} (unreadable lines: {1})" -f $events.Count, $badLines)
if ($null -ne $first -and $null -ne $last) {
    Write-Output (" window    : {0:yyyy-MM-dd HH:mm} .. {1:yyyy-MM-dd HH:mm}" -f $first, $last)
}
Write-Output "======================================================================"

# ---------------------------------------------------------------- sessions / retention
$sessions = 0
$lastOpen = $null
$days = @{}
foreach ($o in $open) {
    $d = Get-DateOf $o
    if ($null -ne $d) {
        $days[$d.ToString("yyyy-MM-dd")] = 1
        if ($null -eq $lastOpen -or ($d - $lastOpen).TotalMinutes -gt $SessionGapMinutes) { $sessions++ }
        $lastOpen = $d
    }
}
$firstTimes = @()
$returning = 0
foreach ($o in $open) { if ((Get-Val $o "tutorial_done") -eq $true) { $returning++ } else { $firstTimes += $o } }
$newPlayers = $firstTimes.Count
$returnOpens = 0
$firstDay = $null
if ($open.Count -gt 0) { $d0 = Get-DateOf $open[0]; if ($null -ne $d0) { $firstDay = $d0.ToString("yyyy-MM-dd") } }
$returningDays = @()
foreach ($key in $days.Keys) { if ($key -ne $firstDay) { $returningDays += $key } }

Write-Output ""
Write-Output "SESSIONS & RETENTION"
Write-Output ("  app launches           : {0}   (sessions: {1}, gap > {2} min)" -f $open.Count, $sessions, $SessionGapMinutes)
Write-Output ("  distinct days played   : {0}" -f $days.Count)
Write-Output ("  first-ever launches    : {0}  (fresh profile)" -f $newPlayers)
Write-Output ("  launches after tutorial: {0}  (returning players)" -f $returning)
Write-Output ("  days after first day   : {0}  -> {1}" -f $returningDays.Count, (($returningDays | Sort-Object) -join ", "))

# ---------------------------------------------------------------- tutorial funnel
Write-Output ""
Write-Output "TUTORIAL (first-run onboarding)"
$started = $tutStart.Count
$done = $tutDone.Count
$skipped = $tutSkip.Count
$totalFinished = $done + $skipped
$doneRate = 0
if ($totalFinished -gt 0) { $doneRate = 100.0 * $done / $totalFinished }
Write-Output ("  started        : {0}" -f $started)
Write-Output ("  finished       : {0}  (avg {1:0.0} s)" -f $done, (Get-Avg $tutDone "sec"))
Write-Output ("  skipped        : {0}  (avg at step {1:0.0}, {2:0.0} s)" -f $skipped, (Get-Avg $tutSkip "step"), (Get-Avg $tutSkip "sec"))
Write-Output ("  completion     : {0:0}% of finished tutorials   ({1:0}% of all started)" -f $doneRate, $(if ($started -gt 0) { 100.0 * $done / $started } else { 0 }))
$step1 = 0; $step2 = 0
foreach ($s in $tutStep) { $st = Get-Val $s "step"; if ($st -eq 1) { $step1++ }; if ($st -eq 2) { $step2++ } }
Write-Output ("  step taps      : step1={0}  step2={1}  (2nd-tap conversion: {2:0}%)" -f $step1, $step2, $(if ($started -gt 0) { 100.0 * $step2 / $started } else { 0 }))

# ---------------------------------------------------------------- runs
Write-Output ""
Write-Output "RUNS"
$runStartsNormal = 0
foreach ($r in $runStart) { if ((Get-Val $r "tutorial") -ne $true) { $runStartsNormal++ } }
Write-Output ("  run starts     : {0}  (tutorial runs: {1}, normal runs: {2})" -f $runStart.Count, ($runStart.Count - $runStartsNormal), $runStartsNormal)
if ($runEnd.Count -gt 0) {
    $causes = Get-CountBy $runEnd "cause"
    $causeText = @()
    foreach ($k in ($causes.Keys | Sort-Object)) { $causeText += ("{0}={1}" -f $k, $causes[$k]) }
    Write-Output ("  run ends       : {0}   causes: {1}" -f $runEnd.Count, ($causeText -join ", "))
    Write-Output ("  score          : avg {0:0}   median {1:0}   max {2:0}" -f (Get-Avg $runEnd "score"), (Get-Median $runEnd "score"), (($runEnd | ForEach-Object { [double](Get-Val $_ "score") } | Measure-Object -Maximum).Maximum))
    Write-Output ("  level reached  : avg {0:0.0}   max {1:0}" -f (Get-Avg $runEnd "round"), (($runEnd | ForEach-Object { [double](Get-Val $_ "round") } | Measure-Object -Maximum).Maximum))
    Write-Output ("  run length     : avg {0:0} s   ({1:0.0} min)" -f (Get-Avg $runEnd "sec"), ((Get-Avg $runEnd "sec") / 60.0))
    $nb = 0
    foreach ($r in $runEnd) { if ((Get-Val $r "new_best") -eq $true) { $nb++ } }
    Write-Output ("  new bests      : {0}  ({1:0}% of runs)" -f $nb, $(if ($runEnd.Count -gt 0) { 100.0 * $nb / $runEnd.Count } else { 0 }))
    $endEndless = 0; $endDaily = 0; $endWeekly = 0
    foreach ($r in $runEnd) {
        if ((Get-Val $r "weekly") -eq $true) { $endWeekly++ } elseif ((Get-Val $r "daily") -eq $true) { $endDaily++ } else { $endEndless++ }
    }
    Write-Output ("  run ends by mode: endless {0}   daily {1}   weekly {2}" -f $endEndless, $endDaily, $endWeekly)
}

# ---------------------------------------------------------------- boards by level bucket
Write-Output ""
Write-Output "BOARDS (clear rate by level bucket)"
$buckets = @("1-2", "3-6", "7-14", "15+")
foreach ($b in $buckets) {
    $c = 0; $f = 0; $firstTry = 0; $tapsSum = 0.0
    foreach ($e in $boardClear) { if ((Get-RoundBucket ([int](Get-Val $e "round"))) -eq $b) { $c++; $tapsSum += [double](Get-Val $e "taps") } }
    foreach ($e in $boardFail) { if ((Get-RoundBucket ([int](Get-Val $e "round"))) -eq $b) { $f++ } }
    $attempts = $c + $f
    if ($attempts -eq 0) { continue }
    $rate = 100.0 * $c / $attempts
    $avgTaps = 0
    if ($c -gt 0) { $avgTaps = $tapsSum / $c }
    Write-Output ("  levels {0,-5} : attempts {1,3}   cleared {2,3}   failed {3,3}   clear rate {4,5:0}%   avg taps/clear {5:0.0}" -f $b, $attempts, $c, $f, $rate, $avgTaps)
}
$hintClears = 0; $noHintClears = 0; $rescuedClears = 0
foreach ($e in $boardClear) {
    if ((Get-Val $e "hint") -eq $true) { $hintClears++ } else { $noHintClears++ }
    if ((Get-Val $e "rescued") -eq $true) { $rescuedClears++ }
}
Write-Output ("  clears with a hint: {0}   without: {1}   after a rescue: {2}" -f $hintClears, $noHintClears, $rescuedClears)
$pauseCount = @(Select-ByEvent "pause").Count
Write-Output ("  hint button presses: {0}   pause opened: {1}" -f $hints.Count, $pauseCount)

# ---------------------------------------------------------------- rescues / ad opt-in
Write-Output ""
Write-Output "RESCUES (simulated rewarded ad)"
$optIn = 0
if ($rescueOffer.Count -gt 0) { $optIn = 100.0 * $rescueAd.Count / $rescueOffer.Count }
Write-Output ("  offers shown   : {0}" -f $rescueOffer.Count)
Write-Output ("  ad watched     : {0}   (opt-in {1:0}%)" -f $rescueAd.Count, $optIn)
Write-Output ("  rescued        : {0}   ended run: {1}" -f $rescueGrant.Count, $rescueDecline.Count)
$lost = 0.0
foreach ($e in $rescueDecline) { $lost += [double](Get-Val $e "pending_lost") }
Write-Output ("  points forfeited by ending: {0:0}" -f $lost)

# ---------------------------------------------------------------- profile / settings
Write-Output ""
Write-Output "PROFILE & SETTINGS"
$soundOn = 0; $soundOff = 0
foreach ($e in (Select-ByEvent "sound")) { if ((Get-Val $e "on") -eq $true) { $soundOn++ } else { $soundOff++ } }
Write-Output ("  sound toggles  : on={0} off={1}" -f $soundOn, $soundOff)
$resetCount = @(Select-ByEvent "reset_progress").Count
$statsOpenCount = @(Select-ByEvent "stats_open").Count
Write-Output ("  reset progress : {0}   stats folder opened: {1}" -f $resetCount, $statsOpenCount)

# ---------------------------------------------------------------- daily / achievements / growth (alpha 0.7)
Write-Output ""
Write-Output "DAILY CHALLENGE, ONBOARDING TIPS & GROWTH (alpha 0.7)"
Write-Output ("  daily runs started   : {0}   finished attempts: {1}   days played: {2}" -f $dailyOpen.Count, $dailyEnd.Count, @($dailyEnd | ForEach-Object { [string](Get-Val $_ "date") } | Sort-Object -Unique).Count)
if ($dailyEnd.Count -gt 0) {
    $dailyMax = (($dailyEnd | ForEach-Object { [double](Get-Val $_ "score") } | Measure-Object -Maximum).Maximum)
    $dailyStreakMax = (($dailyEnd | ForEach-Object { [double](Get-Val $_ "best_streak") } | Measure-Object -Maximum).Maximum)
    Write-Output ("  daily score          : avg {0:0}   median {1:0}   max {2:0}   best streak reached: {3:0}" -f (Get-Avg $dailyEnd "score"), (Get-Median $dailyEnd "score"), $dailyMax, $dailyStreakMax)
    $finishedOnce = @()
    foreach ($grp in ($dailyEnd | Group-Object { [string](Get-Val $_ "date") })) { if ($grp.Count -gt 0) { $finishedOnce += $grp } }
    Write-Output ("  daily attempts / day : avg {0:0.0}" -f ($dailyEnd.Count / [double][Math]::Max(1, $finishedOnce.Count)))
}
$achIds = @($achEvents | ForEach-Object { [string](Get-Val $_ "id") } | Sort-Object -Unique)
Write-Output ("  achievements unlocked: {0} events   distinct achievements: {1}" -f $achEvents.Count, $achIds.Count)
if ($achIds.Count -gt 0) { Write-Output ("  unlocked list        : {0}" -f ($achIds -join ", ")) }
$tipBomb = 0; $tipStone = 0; $tipStreak = 0
foreach ($t in $tips) {
    $k = [string](Get-Val $t "kind")
    if ($k -eq "bomb") { $tipBomb++ } elseif ($k -eq "stone") { $tipStone++ } elseif ($k -eq "streak") { $tipStreak++ }
}
Write-Output ("  one-time tips shown  : bomb {0}   stone {1}   streak {2}" -f $tipBomb, $tipStone, $tipStreak)
Write-Output ("  shares               : {0}   replays watched: {1}   theme switches: {2}" -f $shares.Count, $replays.Count, $themeEvents.Count)
$dailyShares = 0; $weeklyShares = 0; $puzzleShares = 0
foreach ($s in $shares) {
    if ((Get-Val $s "weekly") -eq $true) { $weeklyShares++ }
    elseif ((Get-Val $s "puzzle") -eq $true) { $puzzleShares++ }
    elseif ((Get-Val $s "daily") -eq $true) { $dailyShares++ }
}
Write-Output ("  shares by mode       : daily {0}   weekly {1}   puzzle {2}   classic {3}" -f $dailyShares, $weeklyShares, $puzzleShares, ($shares.Count - $dailyShares - $weeklyShares - $puzzleShares))
$warmupStarts = 0
foreach ($b in $boardStart) { if ((Get-Val $b "warmup") -eq $true) { $warmupStarts++ } }
Write-Output ("  warmup boards seen   : {0}" -f $warmupStarts)

# ---------------------------------------------------------------- weekly / puzzles / ranks / continue / hints (0.10-0.12)
Write-Output ""
Write-Output "WEEKLY, PUZZLES, RANKS, CONTINUE & HINTS (alpha 0.10-0.12)"
Write-Output ("  weekly runs started  : {0}   weekly attempts ended: {1}" -f $weeklyOpen.Count, $weeklyEnd.Count)
if ($weeklyEnd.Count -gt 0) {
    $wc = 0
    foreach ($w in $weeklyEnd) { if ((Get-Val $w "completed") -eq $true) { $wc++ } }
    $weeklyMax = (($weeklyEnd | ForEach-Object { [double](Get-Val $_ "score") } | Measure-Object -Maximum).Maximum)
    Write-Output ("  gauntlets cleared    : {0}   best weekly score: {1:0}   avg boards/attempt: {2:0.0}" -f $wc, $weeklyMax, (Get-Avg $weeklyEnd "boards"))
}
Write-Output ("  puzzle starts        : {0}   solved: {1}   out of taps: {2}" -f $puzzleStart.Count, $puzzleSolved.Count, $puzzleFail.Count)
if ($puzzleSolved.Count -gt 0) {
    $p3 = 0; $p2 = 0; $p1 = 0; $p0 = 0
    foreach ($p in $puzzleSolved) {
        $s = [int](Get-Val $p "stars")
        if ($s -ge 3) { $p3++ } elseif ($s -eq 2) { $p2++ } elseif ($s -eq 1) { $p1++ } else { $p0++ }
    }
    Write-Output ("  puzzle clear stars   : 3 stars {0}   2 stars {1}   1 star {2}   0 stars {3}" -f $p3, $p2, $p1, $p0)
    $hinted = 0
    foreach ($p in $puzzleSolved) { if ((Get-Val $p "hint") -eq $true) { $hinted++ } }
    Write-Output ("  puzzle clears with a hint: {0}  (capped at 1 star)" -f $hinted)
}
if ($rankUps.Count -gt 0) {
    $ranks = @($rankUps | ForEach-Object { [string](Get-Val $_ "rank") })
    Write-Output ("  rank ups             : {0}  -> {1}" -f $rankUps.Count, ($ranks -join ", "))
}
$resumeFailed = 0; $resumeExtra = 0
foreach ($c in $resumes) {
    if ((Get-Val $c "failed") -eq $true) { $resumeFailed++ }
    $extra = Get-Val $c "extra_taps"
    if ($null -ne $extra -and [int]$extra -gt 0) { $resumeExtra++ }
}
Write-Output ("  CONTINUE resumes     : {0}   (failed board reopening rescue/game over: {1}, with rescue taps: {2})" -f $resumes.Count, $resumeFailed, $resumeExtra)
$hintViaAd = 0
foreach ($h in $hints) { if ((Get-Val $h "ad") -eq $true) { $hintViaAd++ } }
Write-Output ("  hints shown          : free {0}   via ad {1}   (hint ads started: {2})" -f ($hints.Count - $hintViaAd), $hintViaAd, $hintAds.Count)
Write-Output ""
Write-Output "NOTE: this is local data from the device(s) whose chainoku_stats.jsonl you analyzed."
Write-Output "      With several testers, merge their files first (one JSON object per line)."
