param(
    [switch]$SkipPublish,
    [string]$Version = "1.0.1.0",
    [string]$PackageName = "Zitramonio.28872D036D604",
    [string]$Publisher = "CN=FBE13DD2-2A26-4B36-B9A1-8B674B7465E5",
    [string]$PublisherDisplayName = "Zitramonio",
    [string]$DisplayName = "",
    [string]$OutputName = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($DisplayName)) {
    $DisplayName = -join @(
        [char]0x0421,
        [char]0x0442,
        [char]0x0435,
        [char]0x043D,
        [char]0x043E,
        [char]0x0433,
        [char]0x0440,
        [char]0x0430,
        [char]0x0444
    )
}

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\Autorecord.App\Autorecord.App.csproj"
$storeRoot = Join-Path $root "artifacts\store"
$publishDir = Join-Path $storeRoot "publish\Autorecord"
$stagingRoot = Join-Path $storeRoot "msix-staging"
$storeCatalog = Join-Path $root "models\catalog.store.json"
$appIcon = Join-Path $root "src\Autorecord.App\Assets\AppIcon.ico"
$gigaamWorker = Join-Path $root "artifacts\vendor\gigaam-worker"
$pyannoteWorker = Join-Path $root "artifacts\vendor\pyannote-community-worker"
$localDotnet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
$dotnet = if (Test-Path $localDotnet) { $localDotnet } else { "dotnet" }

if ([string]::IsNullOrWhiteSpace($OutputName)) {
    $OutputName = "Autorecord-Store-$Version-x64.msix"
}

$msixPath = Join-Path $storeRoot $OutputName

function Assert-ChildPath([string]$RootPath, [string]$ChildPath) {
    $fullRoot = [System.IO.Path]::GetFullPath($RootPath).TrimEnd('\')
    $fullChild = [System.IO.Path]::GetFullPath($ChildPath)
    if (!$fullChild.StartsWith($fullRoot + "\", [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to operate outside expected root. Root: $fullRoot; Path: $fullChild"
    }
}

function Assert-FileExists([string]$Path, [string]$Description) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "$Description is missing: $Path"
    }
}

function Assert-DirectoryExists([string]$Path, [string]$Description) {
    if (!(Test-Path -LiteralPath $Path -PathType Container)) {
        throw "$Description is missing: $Path"
    }
}

function Remove-DirectoryIfExists([string]$Path) {
    Assert-ChildPath $storeRoot $Path
    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Recurse -Force
    }
}

function Get-MakeAppx {
    $command = Get-Command makeappx.exe -ErrorAction SilentlyContinue
    if ($command) {
        return $command.Source
    }

    $sdkRoot = "${env:ProgramFiles(x86)}\Windows Kits\10\bin"
    if (Test-Path -LiteralPath $sdkRoot) {
        $candidate = Get-ChildItem -LiteralPath $sdkRoot -Recurse -Filter makeappx.exe -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -like "*\x64\makeappx.exe" } |
            Sort-Object FullName -Descending |
            Select-Object -First 1
        if ($candidate) {
            return $candidate.FullName
        }
    }

    throw "MakeAppx.exe was not found. Install the Windows SDK to build the Store MSIX package."
}

function Save-IconPng([string]$IconPath, [string]$OutputPath, [int]$Size) {
    Add-Type -AssemblyName System.Drawing
    $icon = [System.Drawing.Icon]::ExtractAssociatedIcon($IconPath)
    if ($null -eq $icon) {
        throw "Failed to extract icon: $IconPath"
    }

    $source = $icon.ToBitmap()
    $bitmap = New-Object System.Drawing.Bitmap($Size, $Size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.Clear([System.Drawing.Color]::Transparent)
        $graphics.DrawImage($source, 0, 0, $Size, $Size)
        $bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
        $source.Dispose()
        $icon.Dispose()
    }
}

function Escape-Xml([string]$Value) {
    return [System.Security.SecurityElement]::Escape($Value)
}

Assert-FileExists $project "Application project"
Assert-FileExists $storeCatalog "Store model catalog"
Assert-FileExists $appIcon "Application icon"
Assert-DirectoryExists $gigaamWorker "GigaAM worker"
Assert-FileExists (Join-Path $gigaamWorker "worker.exe") "GigaAM worker executable"
Assert-DirectoryExists $pyannoteWorker "Pyannote Community worker"
Assert-FileExists (Join-Path $pyannoteWorker "worker.exe") "Pyannote Community worker executable"

New-Item -ItemType Directory -Path $storeRoot -Force | Out-Null
Remove-DirectoryIfExists $publishDir
Remove-DirectoryIfExists $stagingRoot

if (!$SkipPublish) {
    & $dotnet publish $project `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        --output $publishDir

    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}

Assert-DirectoryExists $publishDir "Publish output"
Assert-FileExists (Join-Path $publishDir "Autorecord.App.exe") "Autorecord executable"

New-Item -ItemType Directory -Path $stagingRoot -Force | Out-Null
Copy-Item -Path (Join-Path $publishDir "*") -Destination $stagingRoot -Recurse -Force

New-Item -ItemType Directory -Path (Join-Path $stagingRoot "models") -Force | Out-Null
Copy-Item -LiteralPath $storeCatalog -Destination (Join-Path $stagingRoot "models\catalog.json") -Force

New-Item -ItemType Directory -Path (Join-Path $stagingRoot "workers\gigaam") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $stagingRoot "workers\pyannote-community") -Force | Out-Null
Copy-Item -Path (Join-Path $gigaamWorker "*") -Destination (Join-Path $stagingRoot "workers\gigaam") -Recurse -Force
Copy-Item -Path (Join-Path $pyannoteWorker "*") -Destination (Join-Path $stagingRoot "workers\pyannote-community") -Recurse -Force

$assetsRoot = Join-Path $stagingRoot "Assets"
New-Item -ItemType Directory -Path $assetsRoot -Force | Out-Null
Save-IconPng $appIcon (Join-Path $assetsRoot "StoreLogo150.png") 150
Save-IconPng $appIcon (Join-Path $assetsRoot "StoreLogo44.png") 44

$manifest = @"
<?xml version="1.0" encoding="utf-8"?>
<Package
  xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
  xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10"
  xmlns:uap10="http://schemas.microsoft.com/appx/manifest/uap/windows10/10"
  xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"
  IgnorableNamespaces="uap uap10 rescap">
  <Identity Name="$(Escape-Xml $PackageName)" Version="$(Escape-Xml $Version)" Publisher="$(Escape-Xml $Publisher)" ProcessorArchitecture="x64" />
  <Properties>
    <DisplayName>$(Escape-Xml $DisplayName)</DisplayName>
    <PublisherDisplayName>$(Escape-Xml $PublisherDisplayName)</PublisherDisplayName>
    <Logo>Assets\StoreLogo150.png</Logo>
  </Properties>
  <Resources>
    <Resource Language="ru-ru" />
  </Resources>
  <Dependencies>
    <TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.19041.0" MaxVersionTested="10.0.26100.0" />
  </Dependencies>
  <Capabilities>
    <rescap:Capability Name="runFullTrust" />
  </Capabilities>
  <Applications>
    <Application Id="Autorecord" Executable="Autorecord.App.exe" uap10:RuntimeBehavior="packagedClassicApp" uap10:TrustLevel="mediumIL">
      <uap:VisualElements DisplayName="$(Escape-Xml $DisplayName)" Description="Локальная запись и транскрибация встреч." Square150x150Logo="Assets\StoreLogo150.png" Square44x44Logo="Assets\StoreLogo44.png" BackgroundColor="transparent" />
    </Application>
  </Applications>
</Package>
"@

Set-Content -LiteralPath (Join-Path $stagingRoot "AppxManifest.xml") -Value $manifest -Encoding UTF8

if (Test-Path -LiteralPath $msixPath) {
    Remove-Item -LiteralPath $msixPath -Force
}

$makeAppx = Get-MakeAppx
& $makeAppx pack /v /h SHA256 /d $stagingRoot /p $msixPath /o

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Assert-FileExists $msixPath "Store MSIX package"

$msix = Get-Item -LiteralPath $msixPath
[pscustomobject]@{
    Package = $msix.FullName
    PackageMiB = [math]::Round($msix.Length / 1MB, 1)
    Version = $Version
    PackageName = $PackageName
    Publisher = $Publisher
    IncludesBundledWorkers = $true
    Catalog = "models\catalog.store.json"
    Signed = $false
} | Format-List
