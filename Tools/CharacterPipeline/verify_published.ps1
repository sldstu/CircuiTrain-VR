param([string]$Project = (Join-Path $PSScriptRoot '../..'))
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path $Project).Path
$report = Get-Content (Join-Path $root 'Docs/AssetReports/unity_prefab_validation.json') -Raw | ConvertFrom-Json
if ($report.assets.Count -ne 13) { throw 'Expected 13 validated assets.' }
$guids = @{}
$searchFolders = @('Assets','Packages','Library/PackageCache') | ForEach-Object { Join-Path $root $_ } | Where-Object { Test-Path $_ }
if (Get-Command rg -ErrorAction SilentlyContinue) {
    foreach ($line in (& rg --no-ignore --glob '*.meta' --no-heading --with-filename --color never '^guid: [0-9a-f]{32}\r?$' @searchFolders)) {
        if ($line -match '^(.*):guid: ([0-9a-f]{32})\r?$') { $guids[$Matches[2]] = $Matches[1] }
    }
} else {
    foreach ($folder in $searchFolders) {
        foreach ($meta in Get-ChildItem $folder -Recurse -File -Filter '*.meta') {
            $match = Select-String -LiteralPath $meta.FullName -Pattern '^guid: ([0-9a-f]{32})$'
            if ($match) { $guids[$match.Matches[0].Groups[1].Value] = $meta.FullName }
        }
    }
}
$files = @(Get-ChildItem (Join-Path $root 'Assets/_CircuiTrain/Art') -Recurse -File |
    Where-Object { $_.FullName -match '\\Mobile\\' -and $_.Extension -in @('.mat','.controller') })
foreach ($asset in $report.assets) {
    if (!$asset.validAvatar -or !$asset.normalizedWeights -or !$asset.animationMovesMesh) { throw "Failed report: $($asset.asset)" }
    $files += Get-Item (Join-Path $root $asset.prefab)
}
$files += Get-Item (Join-Path $root 'Assets/_CircuiTrain/Scenes/ArtReview/CharacterAndBossReview.unity')
$referenceCount = 0
foreach ($file in $files) {
    $contents = Get-Content $file.FullName -Raw
    foreach ($match in [regex]::Matches($contents,'guid: ([0-9a-f]{32})')) {
        $guid = $match.Groups[1].Value
        if ($guid -match '^0000000000000000') { continue } # Unity built-in resources.
        if (!$guids.ContainsKey($guid)) { throw "Missing reference $guid in $($file.FullName)" }
        if ($guids[$guid] -match '\.glb.meta$') { throw "Raw high-poly source is referenced by $($file.Name)" }
        $referenceCount++
    }
    if ($file.Extension -eq '.controller') {
        $motions = [regex]::Matches($contents,'m_Motion: \{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: 3\}')
        if ($motions.Count -ne 3) { throw "Expected three assigned clips in $($file.Name)" }
        foreach ($motion in $motions) {
            if ($motion.Groups[1].Value -eq '0' -or $guids[$motion.Groups[2].Value] -notmatch '\.fbx.meta$') {
                throw "Invalid animation source in $($file.Name)"
            }
        }
    }
}
$sources = 0
foreach ($file in Get-ChildItem (Join-Path $root 'Docs/AssetReports') -Filter '*_optimization.json') {
    $entry = Get-Content $file.FullName -Raw | ConvertFrom-Json
    $actual = (Get-FileHash (Join-Path $root $entry.source) -Algorithm SHA256).Hash
    if ($actual -ne $entry.source_sha256) { throw "Original source changed: $($entry.id)" }
    $sources++
}
[pscustomobject]@{ Prefabs=$report.assets.Count; SerializedFiles=$files.Count; ResolvedReferences=$referenceCount; UnchangedOriginals=$sources; Status='PASS' }
