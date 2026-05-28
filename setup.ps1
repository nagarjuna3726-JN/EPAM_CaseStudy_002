<#
Setup script for Windows PowerShell
Performs: restore, build, install dotnet-ef tool if missing, apply migrations, run tests and run the API
#>
param(
    [switch]$NoRun
)

Write-Host "Restoring packages..."
dotnet restore "HotelStay.Api"

Write-Host "Building solution..."
dotnet build "HotelStay.Api"

Write-Host "Checking dotnet-ef tool..."
try {
    dotnet ef --version > $null 2>&1
} catch {
    Write-Host "Installing dotnet-ef tool..."
    dotnet tool install --global dotnet-ef
    $env:PATH += ";$env:USERPROFILE\.dotnet\tools"
}

Write-Host "Applying migrations and updating database (SQLite)..."
dotnet ef database update --project "HotelStay.Api" --startup-project "HotelStay.Api"

Write-Host "Running tests..."
dotnet test "HotelStay.Tests"

if (-not $NoRun) {
    Write-Host "Starting API..."
    dotnet run --project "HotelStay.Api"
}
