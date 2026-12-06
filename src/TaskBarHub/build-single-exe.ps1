[CmdletBinding()]
param(
    [string]$ProjectDir = $PSScriptRoot,
    [string]$OutputDir = "",
    [string]$Runtime = 'win-x64',
    [string]$Configuration = 'Release',
    [switch]$Launch
)

$ErrorActionPreference = 'Stop'

function Write-Step([string]$msg) {
    Write-Host "`n=== $msg ===" -ForegroundColor Cyan
}

function Assert-SafeOutputDir([string]$path) {
    if (-not $path) { throw 'OutputDir is required, for example: -OutputDir "D:\dist\TaskBarHub"' }
    $full = [System.IO.Path]::GetFullPath($path)
    $protected = @(
        [System.IO.Path]::GetPathRoot($full)
        $env:USERPROFILE
        $env:SystemRoot
        $env:ProgramFiles
        ${env:ProgramFiles(x86)}
        $ProjectDir
    ) | Where-Object { $_ }

    foreach ($candidate in $protected) {
        if ($full.TrimEnd('\') -ieq [System.IO.Path]::GetFullPath($candidate).TrimEnd('\')) {
            throw "Refusing to use -OutputDir '$full': the script wipes that directory before copying. Pick a dedicated folder."
        }
    }
    return $full
}

function Stop-RunningHub([string]$dir) {
    $exe = Join-Path $dir 'TaskBarHub.exe'
    $running = Get-Process -Name 'TaskBarHub' -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$dir*" }
    if (-not $running) { return }
    if (Test-Path $exe) {
        Start-Process -FilePath $exe -ArgumentList '--exit' -Wait
        $running | ForEach-Object { $_.WaitForExit(5000) | Out-Null }
    }
    Get-Process -Name 'TaskBarHub' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -like "$dir*" } |
        Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 500
}

$CsprojPath = Join-Path $ProjectDir 'TaskBarHub.csproj'
$PublishDir = Join-Path $ProjectDir "bin\$Configuration\net9.0\$Runtime\publish"

if (-not (Test-Path $CsprojPath)) {
    throw "Project not found: $CsprojPath"
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'dotnet SDK not found in PATH'
}

$OutputDir = Assert-SafeOutputDir $OutputDir

Write-Step 'Publishing single-file exe'
if (Test-Path $PublishDir) { Remove-Item $PublishDir -Recurse -Force }
& dotnet publish $CsprojPath `
    -c $Configuration -r $Runtime --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=false `
    -p:IncludeAllContentForSelfExtract=false `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None -p:DebugSymbols=false `
    -p:NoWarn=MSB3246
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

Write-Step "Copying to $OutputDir"
Stop-RunningHub $OutputDir
$settingsFile = Join-Path $OutputDir 'settings.json'
$savedSettings = $null
if (Test-Path $settingsFile) { $savedSettings = [System.IO.File]::ReadAllBytes($settingsFile) }
if (Test-Path $OutputDir) { Remove-Item $OutputDir -Recurse -Force }
New-Item -ItemType Directory -Path $OutputDir | Out-Null
Copy-Item (Join-Path $PublishDir '*') $OutputDir -Recurse -Force
if ($savedSettings) {
    [System.IO.File]::WriteAllBytes($settingsFile, $savedSettings)
    Write-Host 'settings.json preserved' -ForegroundColor Green
}

Write-Host "`nDone. Artifacts in: $OutputDir" -ForegroundColor Green

if ($Launch) {
    Start-Process -FilePath (Join-Path $OutputDir 'TaskBarHub.exe') -WorkingDirectory $OutputDir
}
