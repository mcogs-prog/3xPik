# Skrypt szybkiego wrzucenia projektu 3xPik v2.0.0 PRO na GitHub
# Uruchom w folderze projektu (tam gdzie znajduje sie 3xPik.csproj i README.md)

$RepoUrl = "https://github.com/mcogs-prog/3xPik.git"

Write-Host "=== Inicjalizacja repozytorium Git dla 3xPik ===" -ForegroundColor Cyan

if (-not (Test-Path ".git")) {
    git init
    git branch -M main
}

git add .
git commit -m "3xPik v2.0.0 PRO - pelne wydanie (OGS)"

$remotes = git remote
if ($remotes -contains "origin") {
    git remote set-url origin $RepoUrl
} else {
    git remote add origin $RepoUrl
}

Write-Host "Wysylanie na GitHub: $RepoUrl" -ForegroundColor Yellow
git push -u origin main

Write-Host "=== GOTOWE! Projekt zostal opublikowany na GitHubie. ===" -ForegroundColor Green
