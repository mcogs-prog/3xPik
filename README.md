<p align="center">
  <img src="icon.png" alt="3xPik PRO Logo" width="128" />
</p>

<h1 align="center">3xPik v2.0.0 PRO</h1>

<p align="center">
  <strong>Offline'owe studio do tworzenia komiksów, webtoonów i zeszytów graficznych na Windows 11 (.NET 8 WPF)</strong><br/>
  Bez chmury • Bez abonamentów • Bez znaków wodnych • 100% offline z wbudowaną Tarczą Bezpieczeństwa
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2011%20x64-0078D6?style=for-the-badge&logo=windows" alt="Windows 11" />
  <img src="https://img.shields.io/badge/.NET-8.0%20WPF-512BD4?style=for-the-badge&logo=dotnet" alt=".NET 8 WPF" />
  <img src="https://img.shields.io/badge/Version-2.0.0%20PRO-FFD400?style=for-the-badge" alt="Version 2.0.0 PRO" />
  <img src="https://img.shields.io/badge/License-MIT-22C55E?style=for-the-badge" alt="MIT License" />
</p>

---

## Najważniejsze możliwości

### Układy plansz i geometria kadrów
- **64 gotowe układy plansz:** 26 poziomych, 26 pionowych oraz 12 ukośnych / dynamicznych w stylu mangi.
- **Własne pola kadrów:** wstawianie prostokątów, pól ukośnych i trapezów oraz swobodne przeciąganie **4 narożników** i regulacja skosu.
- **Style ramek:** grubość `0–10 px`, 5 kolorów oraz 4 style (*Klasyczna*, *Podwójna*, *Przerywana*, *Bez ramki*).
- **Wymiary i proporcje na żywo:** etykiety z dokładnym rozmiarem w pikselach i proporcjami każdego kadru (automatycznie ukrywane przy eksporcie).

### 120 stylów, kadrowanie i efekty strony
- **120 filtrów komiksowych** (Marvel/DC, Manga, Noir, Retro, Akwarela, Linoryt, 3D) z podglądem na żywo i suwakiem liczby kolorów (`0 = B&W` do `256`).
- **Pełna kontrola obrazu w kadrze:** przesuwanie myszką, krzyżakiem lub strzałkami, zoom (`25%–350%`), obrót (`-180°…+180°` oraz szybkie `±90°`), odbicie lustrzane oraz tryby dopasowania (*Wypełnij* / *Zmieść całość*).
- **Rastry Mangi (Screentones) i Globalny LUT:** nakładki rastrowe (*Kropki Mangi*, *Linie Ukośne*, *Papier Retro*, *Siatka*) oraz filtry spójnej kolorystyki całej strony (*Ciepły Retro*, *Zimny Noir*, *Kino Akcji*, *Sepia*).
- **Szybki import:** **Auto-Komiks** (wypełnienie całej strony wieloma zdjęciami naraz), wklejanie ze schowka (`Ctrl+V`) oraz pobieranie ze **skanera (WIA)**.

### Dymki, 100 efektów SFX i tablet graficzny
- Dymki mowy, myśli, krzyku, szeptu/radia, ramki narratora i swobodne napisy tytułowe z wyborem czcionki, kierunkiem ogonka (**Lewo / Prawo** + obrót **360°**), kolorami tła, suwakiem przezroczystości (`0–100%`), obrotem elementu, warstwami i klonowaniem.
- **100 gotowych efektów SFX** + własne napisy SFX oraz biblioteka naklejek i swobodnie osadzanych obrazów PNG.
- **Tablet graficzny (Windows Ink):** rysowanie piórkiem z obsługą nacisku, kolorami tuszu i gumką.

### Wielostronicowe zeszyty i eksport drukarski
- **Widok Storyboard:** podgląd miniatur wszystkich stron zeszytu w jednym oknie.
- **Zarządzanie stronami:** dodawanie, duplikowanie, usuwanie, zmiana kolejności (`⏪ / ⏩`), szybki spis stron, **Tryb okładki** (strona 1 bez numeru, numeracja od `STR. 2`), globalne `Ctrl+Z` / `Ctrl+Y` oraz Auto-Save (`.3xpik` z odczytem `.komiks`).
- **Rozdzielczość do druku:** wybór **150 DPI**, **192 DPI** lub **300 DPI** + opcjonalne **znaczniki cięcia i spady** w PDF.
- **Formaty eksportu:** wielostronicowy **PDF**, **EPUB 3** (e-booki/tablety), **CBZ** (czytniki komiksów), pionowy pasek **Webtoon PNG**, hurtowe **PNG**, pojedynczy **kadr PNG** oraz **PNG / JPG**.

### 🛡️ Tarcza Bezpieczeństwa (SecurityShield)
- **100% offline** — brak telemetrii i połączeń sieciowych.
- **Weryfikacja Magic Bytes** wczytywanych obrazów (blokuje pliki wykonywalne `EXE`/`DLL`/`MZ` podszywające się pod obrazy).
- **Ochrona ścieżek i pamięci** — blokada *Path Traversal* (`..`), ścieżek sieciowych UNC, ukrytych strumieni NTFS ADS oraz bomb dekompresji (limity `50 MB` / obraz, `25 MB` / projekt JSON, `MaxDepth = 16`).
- **Audyt SHA-256** integralności pliku wykonywalnego dostępny pod przyciskiem `🛡️`.

---

## Kompilacja ze źródeł (Windows 11)

### Wymagania
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (Windows x64)
- Opcjonalnie: [Inno Setup 6 / 7](https://jrsoftware.org/isinfo.php) do zbudowania instalatora `.exe`

### Szybkie budowanie
1. Sklonuj repozytorium:
   ```powershell
   git clone https://github.com/mcogs-prog/3xPik.git
   cd 3xPik
   ```
2. Uruchom dwuklikiem **`BUDUJ_3xPik.bat`** lub w PowerShell:
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
   ```
3. Gotowe pliki znajdziesz w:
   - `publish\3xPik.exe` — samodzielny plik wykonywalny (*single-file, self-contained*)
   - `dist\3xPik_v2.0.0_Portable_win-x64.zip` — wersja przenośna (Portable)
   - `dist\3xPik_v2.0.0_Setup.exe` — instalator Windows (jeśli zainstalowano Inno Setup)

---

## Interfejs i języki
- 4 języki interfejsu: **PL / EN / DE / FR**
- Motyw **Ciemny** i **Jasny** z zapamiętywaniem ustawień (`settings.json`)
- Zwijane sekcje (akordeon) w lewym i prawym panelu bocznym

---

## Licencja i autor
Projekt udostępniany na licencji **MIT** (szczegóły w pliku `LICENSE`).  
**Autor:** OGŚ ([mcogs-prog](https://github.com/mcogs-prog))
