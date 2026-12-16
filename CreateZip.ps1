param(
    [string]$TargetPath,
    [string]$ProjectDir
)

$ErrorActionPreference = "Stop"
$ProjectDir = $ProjectDir.TrimEnd('\', '/')

$staging = Join-Path $env:TEMP "ZorkFixesZipStaging"
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
New-Item -ItemType Directory -Path "$staging\ZorkFixes" | Out-Null

Copy-Item $TargetPath "$staging\ZorkFixes\"
Copy-Item "$ProjectDir\LICENSE" "$staging\ZorkFixes\LICENSE.txt"

$zipPath = "$ProjectDir\bin\Release\ZorkFixes.zip"
New-Item -ItemType Directory -Path (Split-Path $zipPath) -Force | Out-Null
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

Compress-Archive -Path "$staging\ZorkFixes" -DestinationPath $zipPath
Remove-Item $staging -Recurse -Force

Write-Host "Created release zip: $zipPath"
