# Changelog — 3xPik PRO

## [2.0.0] — 2026-11-27
### Dodano
- **Tarcza Bezpieczeństwa (`SecurityShield.cs`):** tryb 100% offline, weryfikacja sygnatur binarnych (*Magic Bytes*) obrazów, blokada plików wykonywalnych (`EXE`/`DLL`/`MZ`), ochrona przed *Path Traversal*, UNC, NTFS ADS, limity pamięci (50 MB / obraz, 25 MB / projekt JSON) oraz raport audytu z sumą kontrolną `SHA-256`.
- **Zwijane sekcje (akordeon):** uporządkowane, zwijane panele `Expander` w lewej i prawej kolumnie.
- **Jakość drukarska 300 DPI + spady i znaczniki cięcia:** wybór rozdzielczości eksportu (`150` / `192` / `300 DPI`) oraz opcja `✂️ Znaczniki cięcia i spady` dla eksportu PDF.
- **Widok Storyboard:** podgląd miniatur wszystkich stron zeszytu w jednym oknie.
- **Rastry Mangi (Screentones) i Globalny LUT:** nakładki rastrowe (*Kropki Mangi*, *Linie Ukośne*, *Papier Retro*, *Siatka*) oraz filtry kolorystyczne całej strony (*Ciepły Retro*, *Zimny Noir*, *Kino Akcji*, *Sepia*).
- **Eksport do EPUB 3 oraz pojedynczego kadru PNG.**
- **Globalne Cofnij / Ponów (`Ctrl+Z` / `Ctrl+Y`)** dla całej strony.
- **Trwałe ustawienia (`settings.json`):** zapamiętywanie motywu, języka, DPI, znaczników cięcia i rozmiaru okna.
- **4 języki interfejsu:** `PL / EN / DE / FR`.

## [1.0.2] — 2026-11-27
### Poprawiono
- Własny styl `ToggleButton` w `App.xaml` (pełny kontrast i złota ramka aktywnych przycisków).
- Wyrównanie etykiet przycisków dopasowania kadru, kierunku ogonka oraz poszerzenie listy wyboru stron.

## [1.0.1] — 2026-11-27
### Poprawiono
- Poprawka `RootNamespace` (`Pik3x`) w `3xPik.csproj` eliminująca błąd XAML `MC6029` przy nazwie pliku wyjściowego `3xPik.exe`.

## [1.0.0] — 2026-11-27
### Dodano
- Rebranding na **3xPik PRO**, dedykowana ikona (`.ico` / `.png`) oraz format projektów `.3xpik` (z pełnym odczytem `.komiks`).
- 64 układy plansz (poziome, pionowe, 12 ukośnych/dynamicznych), własne pola kadrów z edycją 4 narożników, podgląd wymiarów i proporcji kadrów.
- 120 stylów graficznych, obrót i dopasowanie zdjęć w kadrze, style/grubość/kolory ramek, zmiana kolejności stron, obrót naklejek/SFX, tablet graficzny (Windows Ink), 100 SFX, skaner WIA, Auto-Komiks, eksport PDF / CBZ / Webtoon PNG / PNG / JPG.
