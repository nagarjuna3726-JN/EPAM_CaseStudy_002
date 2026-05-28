#!/usr/bin/env bash
set -euo pipefail

echo "Restoring packages..."
dotnet restore "HotelStay.Api"

echo "Building..."
dotnet build "HotelStay.Api"

echo "Checking dotnet-ef tool..."
if ! command -v dotnet-ef >/dev/null 2>&1; then
  echo "Installing dotnet-ef tool..."
  dotnet tool install --global dotnet-ef
  export PATH="$PATH:$HOME/.dotnet/tools"
fi

echo "Applying migrations and updating database..."
dotnet ef database update --project "HotelStay.Api" --startup-project "HotelStay.Api"

echo "Running tests..."
dotnet test "HotelStay.Tests"

echo "Starting API..."
dotnet run --project "HotelStay.Api"
