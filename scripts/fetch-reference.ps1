# Fetch the upstream Tabulator source used as the porting reference into reference/tabulator.
param([string]$Commit = '6a77caf8bb09714b3dfff9666ad53435ae734d6a')
$ErrorActionPreference = 'Stop'
$dest = Join-Path $PSScriptRoot '..\reference\tabulator'
if (-not (Test-Path (Join-Path $dest '.git'))) {
    git clone --filter=blob:none https://github.com/tabulator-tables/tabulator.git $dest
}
git -C $dest fetch --depth 1 origin $Commit
git -C $dest -c advice.detachedHead=false checkout $Commit
Write-Host "reference/tabulator at $(git -C $dest rev-parse --short HEAD)"
