param(
    [ValidateSet("Build", "Run", "All")]
    [string]$Mode = "All",
    [int]$Port = 4281
)

$ErrorActionPreference = "Stop"
$project = "src/TechBash.StaticGen/TechBash.StaticGen.csproj"

function Invoke-SiteBuild {
    Write-Host "Running static site compiler..." -ForegroundColor Cyan
    dotnet run --project $project -- build
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    if (-not (Test-Path "node_modules")) {
        Write-Host "Installing Node asset dependencies..." -ForegroundColor Cyan
        npm install --no-fund --no-audit
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    Write-Host "Running asset pipeline..." -ForegroundColor Cyan
    npm run assets
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

switch ($Mode) {
    "Build" {
        Invoke-SiteBuild
    }
    "Run" {
        if (-not (Test-Path "dist")) {
            Invoke-SiteBuild
        }
        dotnet run --project $project -- serve --port $Port
    }
    "All" {
        Invoke-SiteBuild
        dotnet run --project $project -- serve --port $Port
    }
}
