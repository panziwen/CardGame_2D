param(
    [string]$Project = "Assembly-CSharp.csproj",
    [string]$BaselinePath = "Tools/BuildWarningBaseline.txt",
    [switch]$UpdateBaseline
)

$ErrorActionPreference = "Stop"

function Get-WarningRecords {
    param([string[]]$Lines)

    $records = New-Object System.Collections.Generic.HashSet[string]
    foreach ($line in $Lines) {
        if ([string]::IsNullOrWhiteSpace($line)) { continue }
        if ($line -notmatch 'warning\s+([A-Z]{2,}\d+):') { continue }

        $id = $matches[1]
        $project = "unknown"
        if ($line -match '\[([^\[\]]+\.csproj)\]') {
            $project = [System.IO.Path]::GetFileName($matches[1])
        }

        $null = $records.Add("$id|$project")
    }

    return @($records)
}

Push-Location (Join-Path $PSScriptRoot "..")
try {
    $rawOutput = & dotnet build $Project -nologo 2>&1
    $outputLines = @($rawOutput | ForEach-Object { $_.ToString() })
    $warningRecords = @(Get-WarningRecords -Lines $outputLines)
    $sortedActual = @($warningRecords | Sort-Object -Unique)

    if ($LASTEXITCODE -ne 0) {
        $outputLines | ForEach-Object { Write-Host $_ }
        throw "dotnet build failed with exit code $LASTEXITCODE"
    }

    if ($UpdateBaseline) {
        $baselineLines = @("# Build warning baseline (id|project)") + $sortedActual
        Set-Content -Path $BaselinePath -Value $baselineLines -Encoding UTF8
        Write-Host "[WarningCheck] Baseline updated: $BaselinePath"
        exit 0
    }

    if (-not (Test-Path $BaselinePath)) {
        throw "Baseline file not found: $BaselinePath"
    }

    $baselineLines = Get-Content $BaselinePath |
        Where-Object { $_ -and -not $_.TrimStart().StartsWith("#") } |
        ForEach-Object { $_.Trim() } |
        Where-Object { $_.Length -gt 0 }

    $baselineSet = New-Object System.Collections.Generic.HashSet[string]
    foreach ($line in $baselineLines) {
        $null = $baselineSet.Add($line)
    }

    $unexpected = @()
    foreach ($record in $sortedActual) {
        if (-not $baselineSet.Contains($record)) {
            $unexpected += $record
        }
    }

    $resolved = @()
    foreach ($record in $baselineLines) {
        if ($record -notin $warningRecords) {
            $resolved += $record
        }
    }

    Write-Host "[WarningCheck] current=$($sortedActual.Count), baseline=$($baselineLines.Count), unexpected=$($unexpected.Count), resolved=$($resolved.Count)"
    if ($resolved.Count -gt 0) {
        Write-Host "[WarningCheck] Resolved warnings (can remove from baseline):"
        $resolved | ForEach-Object { Write-Host "  - $_" }
    }

    if ($unexpected.Count -gt 0) {
        Write-Host "[WarningCheck] Unexpected warnings:"
        $unexpected | ForEach-Object { Write-Host "  - $_" }
        throw "Warning baseline check failed."
    }

    Write-Host "[WarningCheck] Warning baseline check passed."
}
finally {
    Pop-Location
}
