# Publica o MH Wilds Farm Check no GitHub:
# - cria o repositorio (se nao existir), faz push do codigo
# - cria a Release com o MHWildsFarmCheck.exe
# - gera o manifest.json de auto-update e imprime a URL RAW pra colar no app
#
# Uso:  powershell -ExecutionPolicy Bypass -File .\publicar-github.ps1
#       powershell -ExecutionPolicy Bypass -File .\publicar-github.ps1 -Private
param([string]$RepoName = "mh-wilds-farm-check", [switch]$Private)
$ErrorActionPreference = "Stop"
Set-Location (Split-Path -Parent $MyInvocation.MyCommand.Path)

function Refresh-Path {
    $env:Path = [System.Environment]::GetEnvironmentVariable("Path","Machine") + ";" + [System.Environment]::GetEnvironmentVariable("Path","User")
}
function Ensure-Cmd([string]$Name, [string]$WingetId) {
    if (Get-Command $Name -ErrorAction SilentlyContinue) { return }
    Write-Host "Instalando $Name via winget..."
    winget install --id $WingetId -e --accept-package-agreements --accept-source-agreements | Out-Null
    Refresh-Path
    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) { throw "Nao consegui instalar $Name. Instale manualmente e rode de novo." }
}

Ensure-Cmd "git" "Git.Git"
Ensure-Cmd "gh" "GitHub.cli"

# Login (abre o navegador na primeira vez)
gh auth status 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Fazendo login no GitHub (siga o fluxo no navegador)..."
    gh auth login --web --git-protocol https
}
$owner = (gh api user --jq .login).Trim()
if (-not $owner) { throw "Nao consegui obter seu usuario do GitHub." }
Write-Host "Usuario: $owner"

# Compila se nao existir exe
if (-not (Test-Path ".\MHWildsFarmCheck.exe")) {
    Write-Host "Compilando o app..."
    & powershell -NoProfile -ExecutionPolicy Bypass -File ".\build.ps1"
}

# Repo local
if (-not (Test-Path ".git")) { git init -b main | Out-Null }
git add -A
$pendente = git status --porcelain
if ($pendente) { git commit -m "MH Wilds Farm Check - checklist de farm (14 armas) + auto-update" | Out-Null }
$branch = (git branch --show-current).Trim()
if (-not $branch) { $branch = "main" }

# Repo remoto
$repoFull = "$owner/$RepoName"
$oldPref = $ErrorActionPreference; $ErrorActionPreference = "Continue"
gh repo view $repoFull 2>$null | Out-Null
$repoExists = ($LASTEXITCODE -eq 0)
$ErrorActionPreference = $oldPref
$visibilidade = "--public"; if ($Private) { $visibilidade = "--private" }
if (-not $repoExists) {
    Write-Host "Criando repositorio $repoFull ..."
    gh repo create $repoFull $visibilidade | Out-Null
}
$hasOrigin = $false
try { git remote get-url origin 2>$null | Out-Null; $hasOrigin = ($LASTEXITCODE -eq 0) } catch { }
if (-not $hasOrigin) { git remote add origin "https://github.com/$repoFull.git" }
git push -u origin $branch | Out-Null
Write-Host "Codigo publicado: https://github.com/$repoFull"

# Versao atual do fonte
$src = Get-Content ".\FarmCheck.cs" -Raw
$m = [regex]::Match($src, 'CurrentVersion\s*=\s*"([^"]+)"')
$ver = $m.Groups[1].Value
$tag = "v$ver"

# Release com o exe
$oldPref = $ErrorActionPreference; $ErrorActionPreference = "Continue"
gh release view $tag --repo $repoFull 2>$null | Out-Null
$releaseExists = ($LASTEXITCODE -eq 0)
$ErrorActionPreference = $oldPref
if (-not $releaseExists) {
    Write-Host "Criando Release $tag ..."
    gh release create $tag ".\MHWildsFarmCheck.exe" --repo $repoFull --target $branch --title "MH Wilds Farm Check $tag" --notes "Checklist de farm para as 14 armas do Monster Hunter Wilds. Exe portatil, sem instalacao." | Out-Null
} else {
    Write-Host "Release $tag ja existe; enviando a nova build do exe..."
    gh release upload $tag ".\MHWildsFarmCheck.exe" --repo $repoFull --clobber | Out-Null
}

# Manifest de auto-update
$sha = (Get-FileHash ".\MHWildsFarmCheck.exe" -Algorithm SHA256).Hash.ToLower()
$manifest = [ordered]@{
    version      = $ver
    downloadUrl  = "https://github.com/$repoFull/releases/download/$tag/MHWildsFarmCheck.exe"
    sha256       = $sha
    notes        = "MH Wilds Farm Check $tag"
}
$manifestJson = $manifest | ConvertTo-Json
[IO.File]::WriteAllText((Join-Path (Get-Location) "manifest.json"), $manifestJson, (New-Object Text.UTF8Encoding $false))
git add manifest.json
$pendente2 = git status --porcelain
if ($pendente2) { git commit -m "chore: manifest de update $tag" | Out-Null; git push origin $branch | Out-Null }

$raw = "https://raw.githubusercontent.com/$repoFull/$branch/manifest.json"
Write-Host ""
Write-Host "================================================================"
Write-Host "PRONTO! Repo:  https://github.com/$repoFull"
Write-Host "Release:     https://github.com/$repoFull/releases/tag/$tag"
Write-Host ""
Write-Host "Cole esta URL no app (botao 'URL de atualizacao...'):"
Write-Host $raw
Write-Host "================================================================"
