param(
    [string]$OutputDirectory
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$outputRoot = if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    Join-Path $root "artifacts\release-workers"
}
else {
    $OutputDirectory
}

$workers = @(
    [pscustomobject]@{
        Name = "GigaAM"
        Source = Join-Path $root "artifacts\vendor\gigaam-worker"
        RequiredFile = "worker.exe"
        ArchiveName = "autorecord-worker-gigaam-win-x64.zip"
    },
    [pscustomobject]@{
        Name = "Pyannote Community"
        Source = Join-Path $root "artifacts\vendor\pyannote-community-worker"
        RequiredFile = "worker.exe"
        ArchiveName = "autorecord-worker-pyannote-community-win-x64.zip"
    }
)

function Assert-ChildPath([string]$RootPath, [string]$ChildPath) {
    $fullRoot = [System.IO.Path]::GetFullPath($RootPath).TrimEnd('\')
    $fullChild = [System.IO.Path]::GetFullPath($ChildPath)
    if (!$fullChild.StartsWith($fullRoot + "\", [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to operate outside expected root. Root: $fullRoot; Path: $fullChild"
    }
}

New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null

$results = foreach ($worker in $workers) {
    if (!(Test-Path -LiteralPath $worker.Source -PathType Container)) {
        throw "$($worker.Name) worker directory is missing: $($worker.Source)"
    }

    $requiredPath = Join-Path $worker.Source $worker.RequiredFile
    if (!(Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "$($worker.Name) worker executable is missing: $requiredPath"
    }

    $archivePath = Join-Path $outputRoot $worker.ArchiveName
    Assert-ChildPath $outputRoot $archivePath
    if (Test-Path -LiteralPath $archivePath) {
        Remove-Item -LiteralPath $archivePath -Force
    }

    $items = Get-ChildItem -LiteralPath $worker.Source -Force
    Compress-Archive -Path $items.FullName -DestinationPath $archivePath -CompressionLevel Optimal -Force
    $archive = Get-Item -LiteralPath $archivePath
    $hash = Get-FileHash -LiteralPath $archivePath -Algorithm SHA256

    [pscustomobject]@{
        Worker = $worker.Name
        Archive = $archive.FullName
        SizeMiB = [math]::Round($archive.Length / 1MB, 1)
        Sha256 = $hash.Hash.ToLowerInvariant()
    }
}

$results | Format-List
