$ErrorActionPreference = "Stop"
$ProjectDir = $PSScriptRoot
$DistDir = Join-Path $ProjectDir "dist"
$PublishDir = Join-Path $ProjectDir "publish"
$Utf8NoBom = New-Object System.Text.UTF8Encoding $false

Write-Host "=== 3xPik v2.0.0 PRO - Kompilacja ===" -ForegroundColor Cyan

if (-not (Test-Path $DistDir)) { New-Item -ItemType Directory -Path $DistDir | Out-Null }
foreach ($dir in @($PublishDir, (Join-Path $ProjectDir "bin"), (Join-Path $ProjectDir "obj"))) {
    if (Test-Path $dir) { Remove-Item -Recurse -Force $dir }
}

Write-Host "[1/3] Budowanie aplikacji .NET 8 (win-x64)..." -ForegroundColor Yellow
Push-Location $ProjectDir
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $PublishDir
if ($LASTEXITCODE -ne 0) { Pop-Location; throw "Blad kompilacji dotnet publish." }
Pop-Location

Write-Host "[2/3] Pakowanie wersji Portable ZIP..." -ForegroundColor Yellow
$ZipPath = Join-Path $DistDir "3xPik_v2.0.0_Portable_win-x64.zip"
Compress-Archive -Path "$PublishDir\*" -DestinationPath $ZipPath -Force
Write-Host "Gotowe Portable ZIP: $ZipPath" -ForegroundColor Green

Write-Host "[3/3] Budowanie instalatora Inno Setup..." -ForegroundColor Yellow
$iss = @"
[Setup]
AppName=3xPik PRO
AppVersion=2.0.0
AppPublisher=OGŚ
DefaultDirName={autopf}\3xPik
DefaultGroupName=3xPik PRO
OutputDir=$DistDir
OutputBaseFilename=3xPik_v2.0.0_Setup
SetupIconFile=$ProjectDir\app.ico
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "$PublishDir\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\3xPik PRO"; Filename: "{app}\3xPik.exe"; IconFilename: "{app}\3xPik.exe"
Name: "{autodesktop}\3xPik PRO"; Filename: "{app}\3xPik.exe"; IconFilename: "{app}\3xPik.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\3xPik.exe"; Description: "{cm:LaunchProgram,3xPik PRO}"; Flags: nowait postinstall skipifsilent
"@
$IssPath = Join-Path $ProjectDir "3xPik.iss"
[System.IO.File]::WriteAllText($IssPath, $iss, $Utf8NoBom)

$iscc = @(
    "C:\Program Files (x86)\Inno Setup 7\ISCC.exe",
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 7\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($iscc) {
    & $iscc $IssPath
    if ($LASTEXITCODE -ne 0) { throw "Blad kompilacji Inno Setup." }
    Write-Host "Gotowy instalator: $DistDir\3xPik_v2.0.0_Setup.exe" -ForegroundColor Green
} else {
    Write-Host "Nie znaleziono ISCC.exe - zbudowano tylko Portable ZIP i 3xPik.exe." -ForegroundColor DarkYellow
}

Write-Host "`n=== GOTOWE! Pliki znajdziesz w folderach 'publish' oraz 'dist'. ===" -ForegroundColor Cyan
