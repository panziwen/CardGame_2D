param(
    [string]$RoundCsv = "",
    [string]$SessionCsv = "",
    [string]$MetricsDir = "",
    [switch]$Core,
    [switch]$Strict,
    [int]$MinRounds = 100,
    [double]$MinAvgLinkage = 3.0,
    [double]$MaxLongRoundRate = 10.0,
    [double]$MaxDominanceRate = 70.0
)

$ErrorActionPreference = "Stop"
if ($Core -and $Strict) {
    throw "Use either -Core or -Strict, not both."
}

$gateMode = if ($Strict) {
    "Strict"
}
elseif ($Core) {
    "Core"
}
else {
    "None"
}

function Parse-CsvLine {
    param([string]$Line)

    $values = New-Object System.Collections.Generic.List[string]
    if ($null -eq $Line) {
        $values.Add("")
        return $values
    }

    $current = New-Object System.Text.StringBuilder
    $inQuotes = $false
    for ($i = 0; $i -lt $Line.Length; $i++) {
        $ch = $Line[$i]
        if ($ch -eq '"') {
            if ($inQuotes -and $i + 1 -lt $Line.Length -and $Line[$i + 1] -eq '"') {
                [void]$current.Append('"')
                $i++
                continue
            }

            $inQuotes = -not $inQuotes
            continue
        }

        if ($ch -eq ',' -and -not $inQuotes) {
            $values.Add($current.ToString())
            [void]$current.Clear()
            continue
        }

        [void]$current.Append($ch)
    }

    $values.Add($current.ToString())
    return $values
}

function Try-ParseInt {
    param([string]$Raw, [ref]$Value)

    $parsed = 0
    $ok = [int]::TryParse($Raw, [System.Globalization.NumberStyles]::Integer,
        [System.Globalization.CultureInfo]::InvariantCulture, [ref]$parsed)
    $Value.Value = $parsed
    return $ok
}

function Is-LikelyBooleanInt {
    param([string]$Raw)

    $n = 0
    if (-not (Try-ParseInt -Raw $Raw -Value ([ref]$n))) { return $false }
    return ($n -eq 0 -or $n -eq 1)
}

function Apply-LegacyRoundTailMapping {
    param(
        [hashtable]$Row,
        [System.Collections.Generic.List[string]]$Values,
        [int]$ExtraStart
    )

    if ($null -eq $Row -or $null -eq $Values -or $ExtraStart -ge $Values.Count) {
        return
    }

    $extras = New-Object System.Collections.Generic.List[string]
    for ($i = $ExtraStart; $i -lt $Values.Count; $i++) {
        $extras.Add(([string]$Values[$i]).Trim())
    }

    if ($extras.Count -eq 0) { return }

    $tmp = 0
    if (-not $Row.ContainsKey("linkage_count") -and (Try-ParseInt -Raw $extras[0] -Value ([ref]$tmp))) {
        $Row["linkage_count"] = $extras[0]
        $extras.RemoveAt(0)
    }

    $extraIndex = 1
    foreach ($valueRaw in $extras) {
        $value = [string]$valueRaw
        if ([string]::IsNullOrWhiteSpace($value)) { continue }

        if (-not $Row.ContainsKey("linkage_sources") -and ($value.Contains(":") -or $value.Contains("|"))) {
            $Row["linkage_sources"] = $value
            continue
        }

        if (-not $Row.ContainsKey("is_long_round") -and (Is-LikelyBooleanInt -Raw $value)) {
            $Row["is_long_round"] = $value
            continue
        }

        if (-not $Row.ContainsKey("linkage_count") -and (Try-ParseInt -Raw $value -Value ([ref]$tmp))) {
            $Row["linkage_count"] = $value
            continue
        }

        if (-not $Row.ContainsKey("linkage_sources")) {
            $Row["linkage_sources"] = $value
            continue
        }

        $Row["extra_col_$extraIndex"] = $value
        $extraIndex++
    }
}

function Read-CsvRows {
    param([string]$Path)

    if (-not (Test-Path $Path)) {
        throw "CSV not found: $Path"
    }

    $lines = Get-Content -Path $Path
    if ($null -eq $lines -or $lines.Count -le 1) {
        return @()
    }

    $headers = Parse-CsvLine -Line $lines[0]
    if ($headers.Count -eq 0) {
        return @()
    }

    $rows = New-Object System.Collections.Generic.List[hashtable]
    for ($lineIndex = 1; $lineIndex -lt $lines.Count; $lineIndex++) {
        $line = $lines[$lineIndex]
        if ([string]::IsNullOrWhiteSpace($line)) { continue }

        $values = Parse-CsvLine -Line $line
        $row = @{}
        for ($c = 0; $c -lt $headers.Count; $c++) {
            $key = ([string]$headers[$c]).Trim()
            if ([string]::IsNullOrWhiteSpace($key)) { continue }
            $row[$key] = if ($c -lt $values.Count) { ([string]$values[$c]).Trim() } else { "" }
        }

        if ($values.Count -gt $headers.Count) {
            Apply-LegacyRoundTailMapping -Row $row -Values $values -ExtraStart $headers.Count
        }

        $rows.Add($row)
    }

    return $rows
}

function Resolve-RoundCsv {
    param(
        [string]$RoundCsvParam,
        [string]$MetricsDirParam
    )

    if (-not [string]::IsNullOrWhiteSpace($RoundCsvParam)) {
        if (-not (Test-Path $RoundCsvParam)) {
            throw "Round CSV not found: $RoundCsvParam"
        }
        return (Resolve-Path $RoundCsvParam).Path
    }

    if ([string]::IsNullOrWhiteSpace($MetricsDirParam)) {
        throw "Provide -RoundCsv or -MetricsDir."
    }

    if (-not (Test-Path $MetricsDirParam)) {
        throw "Metrics directory not found: $MetricsDirParam"
    }

    $latest = Get-ChildItem -Path $MetricsDirParam -Filter "*_round.csv" -File |
        Sort-Object LastWriteTimeUtc -Descending |
        Select-Object -First 1

    if ($null -eq $latest) {
        throw "No *_round.csv found in metrics directory: $MetricsDirParam"
    }

    return $latest.FullName
}

function Resolve-SessionCsv {
    param(
        [string]$RoundCsvPath,
        [string]$SessionCsvParam
    )

    if (-not [string]::IsNullOrWhiteSpace($SessionCsvParam)) {
        if (-not (Test-Path $SessionCsvParam)) {
            throw "Session CSV not found: $SessionCsvParam"
        }
        return (Resolve-Path $SessionCsvParam).Path
    }

    $roundName = [System.IO.Path]::GetFileName($RoundCsvPath)
    if (-not $roundName.EndsWith("_round.csv", [System.StringComparison]::OrdinalIgnoreCase)) {
        return ""
    }

    $prefix = $roundName.Substring(0, $roundName.Length - "_round.csv".Length)
    $candidate = Join-Path ([System.IO.Path]::GetDirectoryName($RoundCsvPath)) "$prefix`_session.csv"
    if (Test-Path $candidate) {
        return (Resolve-Path $candidate).Path
    }

    return ""
}

function Parse-NameWeightPairs {
    param([string]$Raw)

    $map = @{}
    $total = 0

    if ([string]::IsNullOrWhiteSpace($Raw)) {
        return @{
            map = $map
            total = $total
        }
    }

    $segments = $Raw -split '\|'
    foreach ($segmentRaw in $segments) {
        $segment = $segmentRaw.Trim()
        if ([string]::IsNullOrWhiteSpace($segment)) { continue }

        $split = $segment.LastIndexOf(':')
        if ($split -le 0 -or $split -ge $segment.Length - 1) { continue }

        $source = $segment.Substring(0, $split).Trim()
        $weightRaw = $segment.Substring($split + 1)
        $weight = 0
        if (-not [int]::TryParse($weightRaw, [ref]$weight)) { continue }
        if ($weight -le 0) { continue }
        if ([string]::IsNullOrWhiteSpace($source)) { continue }

        if ($map.ContainsKey($source)) {
            $map[$source] += $weight
        }
        else {
            $map[$source] = $weight
        }

        $total += $weight
    }

    return @{
        map = $map
        total = $total
    }
}

function Parse-LinkageSources {
    param([string]$Raw)
    return Parse-NameWeightPairs -Raw $Raw
}

$resolvedRoundCsv = Resolve-RoundCsv -RoundCsvParam $RoundCsv -MetricsDirParam $MetricsDir
$resolvedSessionCsv = Resolve-SessionCsv -RoundCsvPath $resolvedRoundCsv -SessionCsvParam $SessionCsv

$roundRows = Read-CsvRows -Path $resolvedRoundCsv
if ($null -eq $roundRows -or $roundRows.Count -eq 0) {
    throw "Round CSV has no data rows: $resolvedRoundCsv"
}

$roundCount = [int]$roundRows.Count
$totalLinkage = 0
$totalTurnActions = 0
$longRoundCount = 0
$bigJokerUseTotal = 0
$bigJokerOverLimitRoundCount = 0
$streetResetViolationTotal = 0
$aiLevelMap = @{}
$linkageSourceMap = @{}
$failureReasonMap = @{}
$totalLinkageSourceWeight = 0

foreach ($row in $roundRows) {
    $linkage = 0
    [void](Try-ParseInt -Raw ([string]$row["linkage_count"]) -Value ([ref]$linkage))
    $totalLinkage += $linkage

    $turnActions = 0
    [void](Try-ParseInt -Raw ([string]$row["turn_actions"]) -Value ([ref]$turnActions))
    $totalTurnActions += $turnActions

    $isLong = 0
    [void](Try-ParseInt -Raw ([string]$row["is_long_round"]) -Value ([ref]$isLong))
    if ($isLong -gt 0) { $longRoundCount++ }

    $bigJokerCount = 0
    [void](Try-ParseInt -Raw ([string]$row["big_joker_count"]) -Value ([ref]$bigJokerCount))
    if ($bigJokerCount -gt 0) {
        $bigJokerUseTotal += $bigJokerCount
        if ($bigJokerCount -gt 1) {
            $bigJokerOverLimitRoundCount++
        }
    }

    $streetResetViolation = 0
    [void](Try-ParseInt -Raw ([string]$row["street_reset_violation"]) -Value ([ref]$streetResetViolation))
    if ($streetResetViolation -gt 0) {
        $streetResetViolationTotal += $streetResetViolation
    }

    $aiLevel = [string]$row["ai_level"]
    if (-not [string]::IsNullOrWhiteSpace($aiLevel)) {
        if ($aiLevelMap.ContainsKey($aiLevel)) {
            $aiLevelMap[$aiLevel] += 1
        }
        else {
            $aiLevelMap[$aiLevel] = 1
        }
    }

    $parsed = Parse-LinkageSources -Raw ([string]$row["linkage_sources"])
    foreach ($key in $parsed.map.Keys) {
        if ($linkageSourceMap.ContainsKey($key)) {
            $linkageSourceMap[$key] += $parsed.map[$key]
        }
        else {
            $linkageSourceMap[$key] = $parsed.map[$key]
        }
    }
    $totalLinkageSourceWeight += [int]$parsed.total

    $parsedFailures = Parse-NameWeightPairs -Raw ([string]$row["failure_reasons"])
    foreach ($key in $parsedFailures.map.Keys) {
        if ($failureReasonMap.ContainsKey($key)) {
            $failureReasonMap[$key] += $parsedFailures.map[$key]
        }
        else {
            $failureReasonMap[$key] = $parsedFailures.map[$key]
        }
    }
}

$avgLinkage = if ($roundCount -gt 0) { [double]$totalLinkage / $roundCount } else { 0.0 }
$avgTurnActions = if ($roundCount -gt 0) { [double]$totalTurnActions / $roundCount } else { 0.0 }
$longRoundRate = if ($roundCount -gt 0) { [double]$longRoundCount * 100.0 / $roundCount } else { 0.0 }

$dominantSource = ""
$dominantWeight = 0
if ($linkageSourceMap.Count -gt 0) {
    $top = $linkageSourceMap.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 1
    $dominantSource = [string]$top.Key
    $dominantWeight = [int]$top.Value
}
$dominanceRate = if ($totalLinkageSourceWeight -gt 0) { [double]$dominantWeight * 100.0 / $totalLinkageSourceWeight } else { 0.0 }

$aiSummary = if ($aiLevelMap.Count -eq 0) {
    "n/a"
}
else {
    (($aiLevelMap.GetEnumerator() | Sort-Object Value -Descending) | ForEach-Object { "$($_.Key):$($_.Value)" }) -join " | "
}

$linkageSummary = if ($linkageSourceMap.Count -eq 0) {
    "n/a"
}
else {
    (($linkageSourceMap.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 5) |
        ForEach-Object { "$($_.Key):$($_.Value)" }) -join " | "
}

$failureSummary = if ($failureReasonMap.Count -eq 0) {
    "n/a"
}
else {
    (($failureReasonMap.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 5) |
        ForEach-Object { "$($_.Key):$($_.Value)" }) -join " | "
}

Write-Host "[BattleMetrics] roundCsv=$resolvedRoundCsv"
Write-Host "[BattleMetrics] sessionCsv=$(if ([string]::IsNullOrWhiteSpace($resolvedSessionCsv)) { 'n/a' } else { $resolvedSessionCsv })"
Write-Host ("[BattleMetrics] rounds={0}, avgTurnActions={1:F2}, avgLinkage={2:F2}, longRound={3}({4:F2}%)" -f $roundCount, $avgTurnActions, $avgLinkage, $longRoundCount, $longRoundRate)
Write-Host ("[BattleMetrics] bigJokerTotal={0}, bigJokerOverLimitRounds={1}, streetResetViolation={2}" -f $bigJokerUseTotal, $bigJokerOverLimitRoundCount, $streetResetViolationTotal)
Write-Host ("[BattleMetrics] dominantLinkage={0}:{1} ({2:F2}%), totalLinkageWeight={3}" -f $(if ([string]::IsNullOrWhiteSpace($dominantSource)) { 'n/a' } else { $dominantSource }), $dominantWeight, $dominanceRate, $totalLinkageSourceWeight)
Write-Host "[BattleMetrics] aiLevels=$aiSummary"
Write-Host "[BattleMetrics] topLinkageSources=$linkageSummary"
Write-Host "[BattleMetrics] topFailures=$failureSummary"
Write-Host "[BattleMetrics] gateMode=$gateMode"

if ($gateMode -ne "None") {
    $fails = @()
    if ($roundCount -lt $MinRounds) {
        $fails += "round_count=$roundCount < $MinRounds"
    }
    if ($gateMode -eq "Strict" -and $avgLinkage -lt $MinAvgLinkage) {
        $fails += ("avg_linkage={0:F3} < {1:F1}" -f $avgLinkage, $MinAvgLinkage)
    }
    if ($longRoundRate -gt $MaxLongRoundRate) {
        $fails += ("long_round_rate={0:F2}% > {1:F1}%" -f $longRoundRate, $MaxLongRoundRate)
    }
    if ($bigJokerOverLimitRoundCount -gt 0) {
        $fails += ("big_joker_over_limit_rounds={0} > 0" -f $bigJokerOverLimitRoundCount)
    }
    if ($streetResetViolationTotal -gt 0) {
        $fails += ("street_reset_violation_total={0} > 0" -f $streetResetViolationTotal)
    }
    if ($totalLinkageSourceWeight -le 0) {
        $fails += "no linkage source data (total_linkage_source_weight=0)"
    }
    elseif ($dominanceRate -gt $MaxDominanceRate) {
        $fails += ("dominant_linkage_rate={0:F2}% > {1:F1}% ({2})" -f $dominanceRate, $MaxDominanceRate, $dominantSource)
    }

    if ($fails.Count -gt 0) {
        Write-Error ("[BattleMetrics] $gateMode gate failed:`n- " + ($fails -join "`n- "))
    }
    else {
        Write-Host "[BattleMetrics] $gateMode gate passed."
    }
}
