Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$Root = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($Root)) {
    $Root = (Get-Location).Path
}

$CsvPath = Join-Path $Root "utf_ken_all.csv"
$GeneratedPath = Join-Path $Root "PostalAddressDb.cs"

Write-Host "Downloading latest CSV and generating PostalAddressDb.cs..."
dotnet run --project (Join-Path $Root "Generator.csproj") -- --latest $CsvPath $GeneratedPath

Write-Host "Building CompactPostalCode..."
dotnet build (Join-Path $Root "CompactPostalCode.csproj") -c Release

Write-Host "Done."
Write-Host "Generated:"
Write-Host "  $GeneratedPath"
Write-Host "  $(Join-Path $Root "bin\Release\net8.0")"
