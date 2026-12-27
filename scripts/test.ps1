param([switch]$Hardware)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path $csc)) { throw 'Windows x64 with the .NET Framework compiler is required.' }
$outDir = Join-Path $root 'artifacts\tests'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
function Invoke-ShiftTest([string]$Name, [string[]]$Sources) {
    $exe = Join-Path $outDir "$Name.exe"
    & $csc /nologo /codepage:65001 /platform:x64 "/out:$exe" @Sources
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed for $Name" }
    & $exe
    if ($LASTEXITCODE -ne 0) { throw "Test failed: $Name" }
}
Push-Location (Join-Path $root 'src')
try {
    & .\build.ps1
    Copy-Item -LiteralPath .\ShiftOne.exe -Destination $outDir -Force
    Invoke-ShiftTest 'LanguageTests' @('LanguageTests.cs','Language.cs')
    Invoke-ShiftTest 'ModeTests' @('ModeTests.cs','Language.cs','Modes.cs')
    Invoke-ShiftTest 'CpuMeterTests' @('CpuMeterTests.cs','/r:ShiftOne.exe')
    Invoke-ShiftTest 'MeterTest' @('MeterTest.cs','/r:ShiftOne.exe')
    Invoke-ShiftTest 'AutoTests' @('AutoTests.cs','/r:ShiftOne.exe')
    Invoke-ShiftTest 'StudioTests' @('StudioTests.cs','/r:ShiftOne.exe')
    Invoke-ShiftTest 'CenterTests' @('CenterTests.cs','/r:ShiftOne.exe')
    Invoke-ShiftTest 'AutoCalcTests' @('AutoCalcTests.cs','/r:ShiftOne.exe')
    Invoke-ShiftTest 'TuneTests' @('TuneTests.cs','/r:ShiftOne.exe')
    Invoke-ShiftTest 'MemoryTests' @('MemoryTests.cs','/r:ShiftOne.exe')
    Invoke-ShiftTest 'CompetitiveTests' @('CompetitiveTests.cs','/r:ShiftOne.exe')
    if ($Hardware) {
        Invoke-ShiftTest 'PolicyTest' @('PolicyTest.cs','/r:ShiftOne.exe')
        & (Join-Path $outDir 'MeterTest.exe') --hardware
        if ($LASTEXITCODE -ne 0) { throw 'Sensor check failed' }
    }
} finally { Pop-Location }
