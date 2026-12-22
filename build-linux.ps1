#!/usr/bin/env pwsh
<# 
.SYNOPSIS
    Build script for TaskApi - publishes to linux-x64, Release, framework-dependent.
    Output: ./publish/linux
#>

$ErrorActionPreference = 'Stop'

Write-Host "=== TaskApi Linux Build Script ===" -ForegroundColor Cyan

# Show current git branch and status
Write-Host "`n--- Git Status ---" -ForegroundColor Yellow
$branch = git rev-parse --abbrev-ref HEAD 2>$null
if ($LASTEXITCODE -ne 0) { $branch = "(not a git repo)" }
Write-Host "Branch: $branch"

$status = git status --porcelain 2>$null
if ($status) {
    Write-Host "Uncommitted changes:" -ForegroundColor Red
    $status | ForEach-Object { Write-Host "  $_" }
} else {
    Write-Host "Working tree clean" -ForegroundColor Green
}

$commit = git rev-parse --short HEAD 2>$null
if ($commit) { Write-Host "Commit: $commit" }

# Clean previous publish
$publishDir = "./publish/linux"
if (Test-Path $publishDir) {
    Write-Host "`n--- Cleaning previous publish ---" -ForegroundColor Yellow
    Remove-Item -Recurse -Force $publishDir
}

# Restore
Write-Host "`n--- dotnet restore ---" -ForegroundColor Yellow
dotnet restore TaskApi.sln
if ($LASTEXITCODE -ne 0) { Write-Error "dotnet restore failed"; exit $LASTEXITCODE }

# Build
Write-Host "`n--- dotnet build ---" -ForegroundColor Yellow
dotnet build TaskApi.sln --configuration Release --no-restore
if ($LASTEXITCODE -ne 0) { Write-Error "dotnet build failed"; exit $LASTEXITCODE }

# Publish
Write-Host "`n--- dotnet publish (linux-x64) ---" -ForegroundColor Yellow
dotnet publish TaskApi.csproj `
    --configuration Release `
    --runtime linux-x64 `
    --self-contained false `
    --output $publishDir `
    /p:PublishReadyToRun=true `
    /p:PublishSingleFile=false
if ($LASTEXITCODE -ne 0) { Write-Error "dotnet publish failed"; exit $LASTEXITCODE }

# Copy SQL Server migration script to publish output
Write-Host "`n--- Copying SQL Server migration script to publish output ---" -ForegroundColor Yellow
New-Item -ItemType Directory -Force -Path "$publishDir/SqlServer" | Out-Null
Copy-Item -Path "SqlServer/Migrate_TaskApiDb_SqlServer2022.sql" -Destination "$publishDir/SqlServer/Migrate_TaskApiDb_SqlServer2022.sql" -Force
if ($LASTEXITCODE -ne 0) { Write-Error "Failed to copy SqlServer migration script"; exit 1 }

# Verify output
Write-Host "`n--- Build Output ---" -ForegroundColor Green
$exe = "$publishDir/TaskApi"
if (Test-Path $exe) {
    Write-Host "Executable: $exe" -ForegroundColor Green
    $size = (Get-Item $exe).Length / 1MB
    Write-Host ("Size: {0:N2} MB" -f $size)
} else {
    Write-Warning "Executable not found at $exe"
}

Write-Host "`n=== Build completed successfully ===" -ForegroundColor Cyan
Write-Host "Publish directory: $publishDir"
Write-Host "To deploy: copy $publishDir to server:/var/www/taskapi"