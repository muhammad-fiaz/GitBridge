# GitBridge Build Script for Windows
# Publishes cross-platform builds using dotnet publish

param(
    [string]$Configuration = "Release",
    [switch]$WindowsOnly,
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$SolutionFile = Join-Path $ProjectRoot "GitBridge.sln"
$PublishDir = Join-Path $ProjectRoot "publish"
$GuiProject = Join-Path $ProjectRoot "src\GitBridge.Gui\GitBridge.Gui.csproj"

# Define runtime identifiers
$Runtimes = @{
    "win-x64" = "Windows x64"
    "win-arm64" = "Windows ARM64"
    "linux-x64" = "Linux x64"
    "linux-arm64" = "Linux ARM64"
    "osx-x64" = "macOS x64"
    "osx-arm64" = "macOS ARM64"
}

if ($WindowsOnly) {
    $Runtimes = @{
        "win-x64" = "Windows x64"
        "win-arm64" = "Windows ARM64"
    }
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "GitBridge Build & Publish Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Clean publish directory
if (-not $SkipPublish) {
    Write-Host "Cleaning publish directory..." -ForegroundColor Yellow
    if (Test-Path $PublishDir) {
        Remove-Item -Recurse -Force $PublishDir
    }
    New-Item -ItemType Directory -Force -Path $PublishDir | Out-Null
}

# Publish for each runtime
if (-not $SkipPublish) {
    foreach ($runtime in $Runtimes.GetEnumerator()) {
        Write-Host ""
        Write-Host "Publishing for $($runtime.Value) ($($runtime.Key))..." -ForegroundColor Green

        $outputDir = Join-Path $PublishDir $runtime.Key

        # Publish GUI application
        dotnet publish $GuiProject `
            -c $Configuration `
            -r $runtime.Key `
            --self-contained true `
            -o $outputDir

        if ($LASTEXITCODE -ne 0) {
            Write-Host "Failed to publish for $($runtime.Key)" -ForegroundColor Red
            exit 1
        }

        Write-Host "Published to: $outputDir" -ForegroundColor Green
    }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Build Complete!" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Published builds are in: $PublishDir" -ForegroundColor Green
Write-Host ""
Write-Host "Windows executable: $PublishDir\win-x64\GitBridge.exe" -ForegroundColor Yellow
Write-Host "Linux executable: $PublishDir\linux-x64\GitBridge" -ForegroundColor Yellow
Write-Host "macOS executable: $PublishDir\osx-x64\GitBridge" -ForegroundColor Yellow
