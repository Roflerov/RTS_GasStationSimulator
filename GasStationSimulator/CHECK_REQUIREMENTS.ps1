param(
    [string]$AppFolder = ""
)

$ErrorActionPreference = "SilentlyContinue"

function Add-Result {
    param(
        [string]$Name,
        [ValidateSet('OK','WARN','FAIL')][string]$Status,
        [string]$Details
    )

    $script:Results += [pscustomobject]@{
        Check   = $Name
        Status  = $Status
        Details = $Details
    }
}

$script:Results = @()

if ([string]::IsNullOrWhiteSpace($AppFolder)) {
    $AppFolder = Split-Path -Parent $MyInvocation.MyCommand.Path
}

$resolvedPath = Resolve-Path $AppFolder
if ($null -eq $resolvedPath) {
    Write-Host "[FAIL] App folder not found: $AppFolder" -ForegroundColor Red
    exit 1
}

$AppFolder = $resolvedPath.Path

$candidateFolders = @(
    $AppFolder,
    (Join-Path $AppFolder "publish"),
    (Join-Path $AppFolder "bin\Release\net8.0-windows\win-x64\publish")
)

$detectedAppFolder = $null
foreach ($folder in $candidateFolders) {
    if ((Test-Path $folder) -and (Test-Path (Join-Path $folder "GasStationSimulator.exe"))) {
        $detectedAppFolder = $folder
        break
    }
}

if ($null -eq $detectedAppFolder) {
    $detectedAppFolder = $AppFolder
}

$exePath = Join-Path $detectedAppFolder "GasStationSimulator.exe"
$sqlitePath = Join-Path $detectedAppFolder "e_sqlite3.dll"

Write-Host "=== GasStationSimulator requirements check ===" -ForegroundColor Cyan
Write-Host "Check folder: $AppFolder" -ForegroundColor Gray
Write-Host "App folder: $detectedAppFolder" -ForegroundColor Gray
Write-Host ""

# 1) OS checks
$os = Get-CimInstance Win32_OperatingSystem
$osCaption = $os.Caption
$osVersion = [version]$os.Version
$is64 = [Environment]::Is64BitOperatingSystem

if ($is64) {
    Add-Result "OS architecture (x64)" "OK" "x64 OS detected"
} else {
    Add-Result "OS architecture (x64)" "FAIL" "x86 OS detected. x64 is required."
}

if ($osVersion.Major -ge 10) {
    Add-Result "Windows version (10/11+)" "OK" "$osCaption ($($os.Version))"
} else {
    Add-Result "Windows version (10/11+)" "FAIL" "$osCaption ($($os.Version)) - Windows 10/11 required"
}

# 2) App files
if (Test-Path $exePath) {
    Add-Result "GasStationSimulator.exe exists" "OK" $exePath
} else {
    Add-Result "GasStationSimulator.exe exists" "FAIL" "File not found: $exePath"
}

if (Test-Path $sqlitePath) {
    Add-Result "e_sqlite3.dll exists" "OK" $sqlitePath
} else {
    Add-Result "e_sqlite3.dll exists" "FAIL" "File not found: $sqlitePath"
}

# 3) Mark-of-the-Web (file blocked)
if (Test-Path $exePath) {
    $zoneInfo = Get-Item -Path $exePath -Stream Zone.Identifier
    if ($null -ne $zoneInfo) {
        Add-Result "EXE blocked flag (Zone.Identifier)" "WARN" "EXE has internet zone mark. Unblock file in Properties if needed."
    } else {
        Add-Result "EXE blocked flag (Zone.Identifier)" "OK" "No blocked flag detected"
    }
}

# 4) VC++ runtime
$vcRuntimeKey = "HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64"
$vcInstalled = $false
$vcVersion = "not found"

if (Test-Path $vcRuntimeKey) {
    $vcProps = Get-ItemProperty -Path $vcRuntimeKey
    if ($vcProps.Installed -eq 1) {
        $vcInstalled = $true
        if ($vcProps.Version) {
            $vcVersion = $vcProps.Version
        }
    }
}

if ($vcInstalled) {
    Add-Result "Microsoft Visual C++ Runtime x64" "OK" "Installed ($vcVersion)"
} else {
    Add-Result "Microsoft Visual C++ Runtime x64" "WARN" "Not found in registry. Install Microsoft Visual C++ Redistributable 2015-2022 (x64) if app fails to start."
}

# 5) Final app readiness
if (Test-Path $exePath) {
    Add-Result "Ready to launch" "OK" "You can run GasStationSimulator.exe"
} else {
    Add-Result "Ready to launch" "FAIL" "Main EXE is missing"
}

$okCount = ($Results | Where-Object { $_.Status -eq 'OK' }).Count
$warnCount = ($Results | Where-Object { $_.Status -eq 'WARN' }).Count
$failCount = ($Results | Where-Object { $_.Status -eq 'FAIL' }).Count

foreach ($row in $Results) {
    switch ($row.Status) {
        'OK'   { Write-Host (("[OK]   {0}: {1}" -f $row.Check, $row.Details)) -ForegroundColor Green }
        'WARN' { Write-Host (("[WARN] {0}: {1}" -f $row.Check, $row.Details)) -ForegroundColor Yellow }
        'FAIL' { Write-Host (("[FAIL] {0}: {1}" -f $row.Check, $row.Details)) -ForegroundColor Red }
    }
}

Write-Host ""
Write-Host (("Summary: OK={0}, WARN={1}, FAIL={2}" -f $okCount, $warnCount, $failCount)) -ForegroundColor Cyan

$reportPath = Join-Path $AppFolder ("requirements_report_{0}.txt" -f (Get-Date -Format "yyyyMMdd_HHmmss"))
$Results | Format-Table -AutoSize | Out-String | Set-Content -Path $reportPath -Encoding UTF8
Write-Host "Report saved: $reportPath" -ForegroundColor Gray

if ($failCount -gt 0) {
    exit 1
}

exit 0
