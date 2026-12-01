$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path $root 'dist'

if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }

dotnet publish (Join-Path $root 'src\FolderEx\FolderEx.csproj') `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none `
    -o $dist

if ($LASTEXITCODE -ne 0) { throw "publish failed: $LASTEXITCODE" }

Write-Host ""
Get-ChildItem $dist | ForEach-Object { "  $($_.Name)  $([math]::Round($_.Length/1mb,2)) MB" }
Write-Host ""
Write-Host "dist ready -> $dist"
