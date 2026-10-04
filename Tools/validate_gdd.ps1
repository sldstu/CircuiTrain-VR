param([string]$Project = (Join-Path $PSScriptRoot '..'))
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path $Project).Path
$gdd = Get-Content (Join-Path $root 'Docs/CircuiTrain_GDD.md') -Raw
$matrix = Get-Content (Join-Path $root 'Docs/Curriculum_and_Rule_Traceability.md') -Raw
$pattern = '(?ms)^### 29\.\d+ ([A-Z]+-[A-Z]+-(?:B)?\d+) [^\r\n]+\r?\n(.*?)(?=^### 29\.|^## 30 )'
$cards = [regex]::Matches($gdd, $pattern)
if ($cards.Count -ne 25) { throw "Expected 25 mission cards, found $($cards.Count)." }
$ids = @($cards | ForEach-Object { $_.Groups[1].Value })
if (($ids | Sort-Object -Unique).Count -ne 25) { throw 'Duplicate mission IDs.' }
$expected = @()
foreach ($module in @('HUB-TOOLS','HUB-DRAW','RES-TERM','SCH-ROUGH','FAC-LIGHT','PWR-PROT')) {
    foreach ($suffix in @('01','02','03')) { $expected += "$module-$suffix" }
    if ($module -eq 'PWR-PROT') { $expected += 'PWR-REF-01' }
    $expected += "$module-B01"
}
if (($ids -join ',') -ne ($expected -join ',')) { throw 'Route order or mission inventory differs from agreed scope.' }
$knownTags = @{}
$knownTags['SAFE.HAZARD'] = 'Orientation'
$registeredTags = @([regex]::Matches($matrix, '(?m)^\| ([A-Z]+\.[A-Z]+) \|') | ForEach-Object { $_.Groups[1].Value })
$scored = 0
$rubricItems = 0
$minMinutes = 0
$maxMinutes = 0
for ($i=0; $i -lt $cards.Count; $i++) {
    $id = $ids[$i]
    $body = $cards[$i].Groups[2].Value
    foreach ($field in @('Place and tutor','Unlock','Knowledge','Fixture and starting state','TESDA planning basis','Teaching before scoring','Playable flow','Expected finished state','Rule subset and gates','Failure and correction','Targeted refresher','Essential assets','Mission-specific verification')) {
        if (!$body.Contains("**${field}:**")) { throw "${id}: missing $field" }
    }
    if (!$gdd.Contains("<a id=`"$id`"></a>")) { throw "Missing anchor for $id" }
    if (!$matrix.Contains("| $id |") -or !$matrix.Contains("(CircuiTrain_GDD.md#$id)")) { throw "Missing matrix row/link for $id" }
    $next = [regex]::Match($body, '\*\*Next:\*\* ([^\r\n]+)').Groups[1].Value.TrimEnd('.')
    if ($i -lt 24 -and $next -ne $ids[$i+1]) { throw "Wrong next mission for $id" }
    $unlock = [regex]::Match($body, '\*\*Unlock:\*\* ([^\r\n]+)').Groups[1].Value
    if ($i -gt 0 -and !$unlock.Contains($ids[$i-1])) { throw "Missing predecessor for $id" }
    $knowledge = [regex]::Match($body, '(?m)^\*\*Knowledge:\*\* ([^\r\n]+)').Groups[1].Value.Split(';')
    foreach ($tagMatch in [regex]::Matches($knowledge[1], '[A-Z]+\.[A-Z]+')) {
        if (!$knownTags.ContainsKey($tagMatch.Value)) { throw "${id}: prerequisite tag not taught earlier: $($tagMatch.Value)" }
    }
    foreach ($tagMatch in [regex]::Matches($knowledge[0], '[A-Z]+\.[A-Z]+')) { $knownTags[$tagMatch.Value] = $id }
    foreach ($tagMatch in [regex]::Matches(($knowledge -join ';'), '[A-Z]+\.[A-Z]+')) {
        if ($tagMatch.Value -notin $registeredTags) { throw "Unregistered tag $($tagMatch.Value)" }
    }
    foreach ($tagMatch in [regex]::Matches($knowledge[3], '[A-Z]+\.[A-Z]+')) {
        if (!$knownTags.ContainsKey($tagMatch.Value)) { throw "${id}: assessed tag not taught: $($tagMatch.Value)" }
    }
    $rows = [regex]::Matches($body, '(?m)^\| ([TPAS]) (?:Completion|Procedure|Accuracy|Safety) \|[^\r\n]+')
    if ($id -eq 'PWR-REF-01') {
        if ($rows.Count -ne 0 -or $body -notmatch 'All six stations') { throw 'Refresher must have six unscored stations.' }
    } else {
        if ($rows.Count -ne 4 -or (($rows | ForEach-Object { $_.Groups[1].Value }) -join '') -ne 'TPAS') { throw "Bad rubric categories for $id" }
        foreach ($row in $rows) {
            $cells = @($row.Value.Split('|') | ForEach-Object { $_.Trim() } | Where-Object { $_ })
            if ($cells.Count -ne 6) { throw "${id}: rubric needs category plus five criteria." }
            $rubricItems += 5
        }
        $scored++
    }
    $duration = [regex]::Match($body, '\*\*Pacing:\*\* (\d+)-(\d+) minutes')
    if (!$duration.Success) { throw "Missing pacing estimate for $id" }
    $minMinutes += [int]$duration.Groups[1].Value
    $maxMinutes += [int]$duration.Groups[2].Value
}
if ($scored -ne 24 -or $rubricItems -ne 480) { throw 'Wrong scored rubric count.' }
if ($minMinutes -ne 272 -or $maxMinutes -ne 402) { throw 'Update the campaign pacing summary after changing durations.' }
foreach ($heading in 26..35) {
    if ($gdd -notmatch "(?m)^## $heading ") { throw "Missing section $heading" }
}
foreach ($link in [regex]::Matches($matrix, 'CircuiTrain_GDD\.md#([A-Z]+-[A-Z]+-(?:B)?\d+)')) {
    if ($link.Groups[1].Value -notin $ids) { throw 'Broken mission link.' }
}
[pscustomobject]@{ Status='PASS'; MissionCards=$cards.Count; ScoredMissions=$scored; UnscoredRefreshers=1; RubricItems=$rubricItems; CategoryMaximum=25; MissionMaximum=100; PacingMinutes="$minMinutes-$maxMinutes"; Scope='Document structure and declared learning route only; not runtime or electrical validation' }
