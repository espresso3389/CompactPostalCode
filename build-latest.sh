#!/usr/bin/env sh
set -eu

ROOT=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
CSV_PATH="$ROOT/utf_ken_all.csv"
GENERATED_PATH="$ROOT/PostalAddressDb.cs"

echo "Downloading latest CSV and generating PostalAddressDb.cs..."
dotnet run --project "$ROOT/Generator.csproj" -- --latest "$CSV_PATH" "$GENERATED_PATH"

echo "Building CompactPostalCode..."
dotnet build "$ROOT/CompactPostalCode.csproj" -c Release

echo "Done."
echo "Generated:"
echo "  $GENERATED_PATH"
echo "  $ROOT/bin/Release/net8.0"
