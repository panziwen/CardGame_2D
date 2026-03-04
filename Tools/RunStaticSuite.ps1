param(
    [ValidateSet("Static", "Core", "Strict", "Both")]
    [string]$Mode = "Core",
    [string]$UnityPath = "",
    [string]$ProjectPath = "",
    [string]$LogDir = "Logs",
    [switch]$AllowProjectOpen
)

$ErrorActionPreference = "Stop"

function Resolve-DefaultUnityPath {
    $candidates = @(
        $env:UNITY_EXE,
        "D:\UnityEditor\2022.3.62f2c1\Editor\Unity.exe",
        "C:\Program Files\Unity\Hub\Editor\2022.3.62f2c1\Editor\Unity.exe",
        "C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Unity.exe"
    )

    foreach ($candidate in $candidates) {
        if ([string]::IsNullOrWhiteSpace($candidate)) { continue }
        if (Test-Path $candidate) {
            return (Resolve-Path $candidate).Path
        }
    }

    return ""
}

function Normalize-FullPath {
    param([string]$PathValue)
    if ([string]::IsNullOrWhiteSpace($PathValue)) {
        return ""
    }

    return [System.IO.Path]::GetFullPath($PathValue).TrimEnd('\', '/')
}

function Get-UnityProjectHolders {
    param([string]$ProjectPathValue)

    $projectNorm = (Normalize-FullPath $ProjectPathValue).ToLowerInvariant()
    if ([string]::IsNullOrWhiteSpace($projectNorm)) {
        return @()
    }

    $projectNormForward = $projectNorm.Replace('\', '/')
    $holders = @()
    $processes = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue
    if ($null -eq $processes) {
        return @()
    }

    foreach ($process in $processes) {
        $cmd = [string]$process.CommandLine
        if ([string]::IsNullOrWhiteSpace($cmd)) { continue }

        $cmdNorm = $cmd.ToLowerInvariant().Replace('\', '/')
        if ($cmdNorm.Contains($projectNormForward)) {
            $holders += $process
        }
    }

    return $holders
}

function Invoke-UnityExecuteMethod {
    param(
        [string]$UnityExe,
        [string]$ProjectPathValue,
        [string]$ExecuteMethod,
        [string]$LogFilePath
    )

    Write-Host "[StaticSuite] Running method: $ExecuteMethod"
    Write-Host "[StaticSuite] Log file: $LogFilePath"

    $arguments = @(
        "-batchmode",
        "-nographics",
        "-quit",
        "-projectPath", $ProjectPathValue,
        "-executeMethod", $ExecuteMethod,
        "-logFile", $LogFilePath
    )

    $process  = Start-Process -FilePath $UnityExe -ArgumentList $arguments -NoNewWindow -Wait -PassThru
    $exitCode = if ($null -eq $process) { -1 } else { [int]$process.ExitCode }
    $waitMs = 0
    while (-not (Test-Path $LogFilePath) -and $waitMs -lt 8000) {
        Start-Sleep -Milliseconds 250
        $waitMs += 250
    }

    if (-not (Test-Path $LogFilePath)) {
        $defaultEditorLog = Join-Path $env:LOCALAPPDATA "Unity\Editor\Editor.log"
        if (Test-Path $defaultEditorLog) {
            Write-Host "[StaticSuite] logFile missing; fallback tail from default editor log: $defaultEditorLog"
            Get-Content -Path $defaultEditorLog -Tail 60 | ForEach-Object { Write-Host $_ }
        }

        throw "[StaticSuite] Unity log file not created: $LogFilePath"
    }

    $highlights = Select-String -Path $LogFilePath -Pattern "\[RegressionSuite\]|\[RegressionReport\]|Fatal Error|Aborting batchmode due to failure|executeMethod class" -ErrorAction SilentlyContinue
    if ($highlights) {
        Write-Host "[StaticSuite] Log highlights:"
        $highlights | Select-Object -Last 20 | ForEach-Object { Write-Host $_.Line }
    }

    if ($exitCode -ne 0) {
        throw "[StaticSuite] Unity exited with code $exitCode. See log: $LogFilePath"
    }

    if (Select-String -Path $LogFilePath -Pattern "Fatal Error|Aborting batchmode due to failure|\[RegressionReport\].*gate failed" -ErrorAction SilentlyContinue) {
        throw "[StaticSuite] Suite failed by log inspection. See log: $LogFilePath"
    }
}

if ([string]::IsNullOrWhiteSpace($ProjectPath)) {
    $ProjectPath = Normalize-FullPath (Join-Path $PSScriptRoot "..")
}
else {
    $ProjectPath = Normalize-FullPath $ProjectPath
}

if (-not (Test-Path $ProjectPath)) {
    throw "Project path not found: $ProjectPath"
}

if ([string]::IsNullOrWhiteSpace($UnityPath)) {
    $UnityPath = Resolve-DefaultUnityPath
}

if ([string]::IsNullOrWhiteSpace($UnityPath) -or -not (Test-Path $UnityPath)) {
    throw "Unity.exe not found. Set -UnityPath or UNITY_EXE env var."
}

if ([string]::IsNullOrWhiteSpace($LogDir)) {
    $LogDir = "Logs"
}

if ([System.IO.Path]::IsPathRooted($LogDir)) {
    $LogDir = Normalize-FullPath $LogDir
}
else {
    $LogDir = Normalize-FullPath (Join-Path $ProjectPath $LogDir)
}

if (-not (Test-Path $LogDir)) {
    New-Item -ItemType Directory -Path $LogDir -Force | Out-Null
}

$holders = Get-UnityProjectHolders -ProjectPathValue $ProjectPath
if (-not $AllowProjectOpen -and $holders.Count -gt 0) {
    $ids = ($holders | Select-Object -ExpandProperty ProcessId) -join ", "
    throw "Project is currently open in Unity process(es): $ids. Close Unity editor first, then rerun."
}

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$runs = @()
switch ($Mode) {
    "Static" {
        $runs += @{ Label = "static"; Method = "RegressionSuiteRunner.RunStaticSuite" }
    }
    "Core" {
        $runs += @{ Label = "core"; Method = "RegressionSuiteRunner.RunStaticSuiteBatch" }
    }
    "Strict" {
        $runs += @{ Label = "strict"; Method = "RegressionSuiteRunner.RunStaticSuiteStrictBatch" }
    }
    "Both" {
        $runs += @{ Label = "core"; Method = "RegressionSuiteRunner.RunStaticSuiteBatch" }
        $runs += @{ Label = "strict"; Method = "RegressionSuiteRunner.RunStaticSuiteStrictBatch" }
    }
}

foreach ($run in $runs) {
    $logFile = Join-Path $LogDir ("run_static_suite_{0}_{1}.log" -f $run.Label, $timestamp)
    Invoke-UnityExecuteMethod -UnityExe $UnityPath `
        -ProjectPathValue $ProjectPath `
        -ExecuteMethod $run.Method `
        -LogFilePath $logFile
    Write-Host "[StaticSuite] $($run.Label) passed."

    for ($retry = 0; $retry -lt 60; $retry++) {
        if ((Get-UnityProjectHolders -ProjectPathValue $ProjectPath).Count -eq 0) {
            break
        }

        Start-Sleep -Milliseconds 500
    }
}

Write-Host "[StaticSuite] All requested runs passed."
