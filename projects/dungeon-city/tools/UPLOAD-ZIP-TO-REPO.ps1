param(
    [Parameter(Mandatory = $true)]
    [string]$ZipPath,

    [Parameter(Mandatory = $true)]
    [string]$RepoPath
)

$ErrorActionPreference = "Stop"
$Branch = "dungeon-city/qa-fixes-2026-12-18"
$RelativeTarget = "projects/dungeon-city/reference/source-archive/DUNGEON-CITY-original.zip"

if (-not (Test-Path -LiteralPath $ZipPath -PathType Leaf)) {
    throw "ZIP nicht gefunden: $ZipPath"
}
if (-not (Test-Path -LiteralPath (Join-Path $RepoPath ".git") -PathType Container)) {
    throw "RepoPath ist kein Git-Repository: $RepoPath"
}

$zip = Get-Item -LiteralPath $ZipPath
if ($zip.Length -ge 100MB) {
    throw "Die ZIP ist mindestens 100 MB groß. GitHub akzeptiert normale Git-Dateien nicht in dieser Größe; Git LFS wäre nötig."
}

git -C $RepoPath fetch origin $Branch
if ($LASTEXITCODE -ne 0) { throw "Git fetch fehlgeschlagen." }

git -C $RepoPath switch $Branch
if ($LASTEXITCODE -ne 0) {
    git -C $RepoPath switch --create $Branch --track "origin/$Branch"
    if ($LASTEXITCODE -ne 0) { throw "Branch konnte nicht ausgecheckt werden." }
}

$target = Join-Path $RepoPath $RelativeTarget
$targetDir = Split-Path -Parent $target
New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
Copy-Item -LiteralPath $ZipPath -Destination $target -Force

git -C $RepoPath add -- $RelativeTarget
if ($LASTEXITCODE -ne 0) { throw "Git add fehlgeschlagen." }

git -C $RepoPath diff --cached --quiet
if ($LASTEXITCODE -eq 0) {
    Write-Host "Die ZIP ist bereits unverändert im Branch vorhanden."
    exit 0
}

git -C $RepoPath commit -m "chore(dungeon-city): archive original source ZIP"
if ($LASTEXITCODE -ne 0) { throw "Git commit fehlgeschlagen." }

git -C $RepoPath push origin $Branch
if ($LASTEXITCODE -ne 0) { throw "Git push fehlgeschlagen. Der Commit bleibt lokal erhalten." }

Write-Host "Original-ZIP wurde in $RelativeTarget hochgeladen."
