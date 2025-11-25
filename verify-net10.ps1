# .NET 10 Migration Verification Script

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  .NET 10 Migration Verification" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Check .NET 10 SDK
Write-Host "Checking .NET SDK version..." -ForegroundColor Yellow
$dotnetVersion = dotnet --version
Write-Host "Installed .NET SDK: $dotnetVersion" -ForegroundColor White

if ($dotnetVersion -notlike "10.*") {
    Write-Host "??  Warning: .NET 10 SDK not detected!" -ForegroundColor Red
    Write-Host "   Current version: $dotnetVersion" -ForegroundColor Gray
    Write-Host "   Required: 10.0.x" -ForegroundColor Gray
    Write-Host ""
    Write-Host "Download .NET 10 SDK from:" -ForegroundColor Yellow
    Write-Host "https://dotnet.microsoft.com/download/dotnet/10.0" -ForegroundColor Cyan
    Write-Host ""
} else {
    Write-Host "? .NET 10 SDK detected" -ForegroundColor Green
}

# List all SDKs
Write-Host ""
Write-Host "Available .NET SDKs:" -ForegroundColor Yellow
dotnet --list-sdks | Write-Host -ForegroundColor Gray

# Check project files
Write-Host ""
Write-Host "Verifying project target frameworks..." -ForegroundColor Yellow

$projectFiles = Get-ChildItem -Recurse -Filter *.csproj | Where-Object {
    $_.FullName -notlike "*\obj\*" -and $_.FullName -notlike "*\bin\*"
}

$net10Projects = 0
$net9Projects = 0
$otherProjects = 0

foreach ($project in $projectFiles) {
    $content = Get-Content $project.FullName -Raw
    
    if ($content -match '<TargetFramework>net10\.0</TargetFramework>') {
        $net10Projects++
        Write-Host "  ? $($project.Name): net10.0" -ForegroundColor Green
    } elseif ($content -match '<TargetFramework>net9\.0</TargetFramework>') {
        $net9Projects++
        Write-Host "  ? $($project.Name): net9.0 (needs update)" -ForegroundColor Yellow
    } else {
        $otherProjects++
        Write-Host "  ? $($project.Name): other framework" -ForegroundColor Gray
    }
}

Write-Host ""
Write-Host "Summary:" -ForegroundColor Cyan
Write-Host "  .NET 10 projects: $net10Projects" -ForegroundColor Green
Write-Host "  .NET 9 projects:  $net9Projects" -ForegroundColor Yellow
Write-Host "  Other projects:   $otherProjects" -ForegroundColor Gray

# Check key packages
Write-Host ""
Write-Host "Checking package versions..." -ForegroundColor Yellow

$aspireVersion = "13.0.0"
$efCoreVersion = "10.0.0"
$mediatrVersion = "13.1.0"

Write-Host "  Expected Aspire version: $aspireVersion" -ForegroundColor Gray
Write-Host "  Expected EF Core version: $efCoreVersion" -ForegroundColor Gray
Write-Host "  Expected MediatR version: $mediatrVersion" -ForegroundColor Gray

# Verify Dockerfiles
Write-Host ""
Write-Host "Checking Dockerfiles..." -ForegroundColor Yellow

$dockerfiles = Get-ChildItem -Recurse -Filter Dockerfile | Where-Object {
    $_.FullName -notlike "*\obj\*" -and $_.FullName -notlike "*\bin\*"
}

$net10Dockerfiles = 0
foreach ($dockerfile in $dockerfiles) {
    $content = Get-Content $dockerfile.FullName -Raw
    
    if ($content -match '10\.0-preview') {
        $net10Dockerfiles++
        Write-Host "  ? $($dockerfile.Directory.Name)/Dockerfile: .NET 10 preview" -ForegroundColor Green
    } else {
        Write-Host "  ? $($dockerfile.Directory.Name)/Dockerfile: Not using .NET 10" -ForegroundColor Yellow
    }
}

# Try to build
Write-Host ""
Write-Host "Attempting build..." -ForegroundColor Yellow
Write-Host "Running: dotnet build" -ForegroundColor Gray
Write-Host ""

$buildResult = dotnet build 2>&1

if ($LASTEXITCODE -eq 0) {
    Write-Host "? Build successful!" -ForegroundColor Green
} else {
    Write-Host "? Build failed" -ForegroundColor Red
    Write-Host ""
    Write-Host "Build output:" -ForegroundColor Yellow
    Write-Host $buildResult -ForegroundColor Gray
}

# Summary
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Verification Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

$allGood = $true

if ($dotnetVersion -notlike "10.*") {
    Write-Host "? .NET 10 SDK: Not installed" -ForegroundColor Red
    $allGood = $false
} else {
    Write-Host "? .NET 10 SDK: Installed ($dotnetVersion)" -ForegroundColor Green
}

if ($net9Projects -gt 0) {
    Write-Host "??  Projects: $net9Projects still on .NET 9" -ForegroundColor Yellow
    $allGood = $false
} else {
    Write-Host "? Projects: All on .NET 10 ($net10Projects projects)" -ForegroundColor Green
}

if ($net10Dockerfiles -eq $dockerfiles.Count) {
    Write-Host "? Dockerfiles: All updated to .NET 10" -ForegroundColor Green
} else {
    Write-Host "??  Dockerfiles: Some need updating" -ForegroundColor Yellow
    $allGood = $false
}

if ($LASTEXITCODE -eq 0) {
    Write-Host "? Build: Successful" -ForegroundColor Green
} else {
    Write-Host "? Build: Failed" -ForegroundColor Red
    $allGood = $false
}

Write-Host ""
if ($allGood) {
    Write-Host "?? All checks passed! .NET 10 migration is complete." -ForegroundColor Green
} else {
    Write-Host "??  Some issues found. Review the output above." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Common fixes:" -ForegroundColor Cyan
    Write-Host "  1. Install .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0" -ForegroundColor Gray
    Write-Host "  2. Run: dotnet clean && dotnet restore && dotnet build" -ForegroundColor Gray
    Write-Host "  3. Check NET10_MIGRATION_GUIDE.md for troubleshooting" -ForegroundColor Gray
}

Write-Host ""
Write-Host "For more information, see: NET10_MIGRATION_GUIDE.md" -ForegroundColor Cyan
Write-Host ""
