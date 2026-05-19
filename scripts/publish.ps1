$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\Autorecord.App\Autorecord.App.csproj"
$output = Join-Path $root "artifacts\publish\Autorecord"
$localDotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
$dotnet = if (Test-Path $localDotnet) { $localDotnet } else { "dotnet" }

function Assert-ChildPath([string]$RootPath, [string]$ChildPath) {
    $fullRoot = [System.IO.Path]::GetFullPath($RootPath).TrimEnd('\')
    $fullChild = [System.IO.Path]::GetFullPath($ChildPath)
    if (!$fullChild.StartsWith($fullRoot + "\", [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to operate outside expected root. Root: $fullRoot; Path: $fullChild"
    }
}

Assert-ChildPath $root $output
if (Test-Path $output) {
    Remove-Item $output -Recurse -Force
}

& $dotnet publish $project `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output $output

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host "Done: $(Join-Path $output 'Autorecord.App.exe')"
