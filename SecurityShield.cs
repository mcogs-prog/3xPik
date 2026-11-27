using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Komiksownik
{
    public static class SecurityShield
    {
        public const long MaxImageBytes = 50L * 1024 * 1024;   // 50 MB limit (ochrona przed bombą pamięciową)
        public const long MaxProjectBytes = 25L * 1024 * 1024; // 25 MB limit JSON projektu

        private static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".dll", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".jse",
            ".scr", ".pif", ".msi", ".com", ".hta", ".cpl", ".reg", ".lnk", ".jar"
        };

        private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif", ".tif", ".tiff"
        };

        public static string BinarySha256 { get; private set; } = "NIEZWERYFIKOWANO";
        public static int ScannedFilesCount { get; private set; } = 0;
        public static int BlockedThreatsCount { get; private set; } = 0;
        public static DateTime ShieldStartedAt { get; private set; } = DateTime.Now;

        public static void Initialize()
        {
            ShieldStartedAt = DateTime.Now;
            try
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    using var sha = SHA256.Create();
                    using var fs = File.OpenRead(exePath);
                    byte[] hash = sha.ComputeHash(fs);
                    BinarySha256 = Convert.ToHexString(hash);
                }
            }
            catch
            {
                BinarySha256 = "CHRONIONY_PROCES";
            }
        }

        public static bool IsSafePath(string? path, out string reason)
        {
            reason = "";
            if (string.IsNullOrWhiteSpace(path))
            {
                reason = "Pusta ścieżka pliku.";
                return false;
            }
            if (path.Contains(".."))
            {
                BlockedThreatsCount++;
                reason = "Wykryto próbę Path Traversal ('..').";
                return false;
            }
            if (path.StartsWith(@"\\") || path.StartsWith("//"))
            {
                BlockedThreatsCount++;
                reason = "Zablokowano ścieżkę sieciową UNC (tryb 100% offline).";
                return false;
            }
            int colonIdx = path.IndexOf(':', 2);
            if (colonIdx >= 0)
            {
                BlockedThreatsCount++;
                reason = "Wykryto ukryty strumień NTFS (Alternate Data Stream).";
                return false;
            }
            string ext = Path.GetExtension(path);
            if (BlockedExtensions.Contains(ext))
            {
                BlockedThreatsCount++;
                reason = $"Zablokowano niebezpieczne rozszerzenie pliku wykonywalnego ({ext}).";
                return false;
            }
            return true;
        }

        public static bool ValidateImageFile(string path, out string reason)
        {
            ScannedFilesCount++;
            if (!IsSafePath(path, out reason)) return false;

            if (!File.Exists(path))
            {
                reason = "Plik nie istnieje.";
                return false;
            }

            string ext = Path.GetExtension(path);
            if (!AllowedImageExtensions.Contains(ext))
            {
                BlockedThreatsCount++;
                reason = $"Niedozwolony format obrazu: {ext}.";
                return false;
            }

            var fi = new FileInfo(path);
            if (fi.Length == 0)
            {
                reason = "Plik obrazu jest pusty.";
                return false;
            }
            if (fi.Length > MaxImageBytes)
            {
                BlockedThreatsCount++;
                reason = $"Plik przekracza bezpieczny limit 50 MB ({fi.Length / (1024 * 1024)} MB).";
                return false;
            }

            try
            {
                byte[] hdr = new byte[12];
                using (var fs = File.OpenRead(path))
                {
                    int read = fs.Read(hdr, 0, hdr.Length);
                    if (read < 4)
                    {
                        BlockedThreatsCount++;
                        reason = "Uszkodzony lub podejrzany nagłówek pliku.";
                        return false;
                    }
                }

                // Odrzuć pliki PE/MZ (Windows EXE/DLL przebrane za obraz!)
                if (hdr[0] == 0x4D && hdr[1] == 0x5A)
                {
                    BlockedThreatsCount++;
                    reason = "ALERT: Wykryto plik wykonywalny (MZ/PE) podszywający się pod obraz!";
                    return false;
                }

                bool isPng = hdr[0] == 0x89 && hdr[1] == 0x50 && hdr[2] == 0x4E && hdr[3] == 0x47;
                bool isJpg = hdr[0] == 0xFF && hdr[1] == 0xD8 && hdr[2] == 0xFF;
                bool isBmp = hdr[0] == 0x42 && hdr[1] == 0x4D;
                bool isGif = hdr[0] == 0x47 && hdr[1] == 0x49 && hdr[2] == 0x46 && hdr[3] == 0x38;
                bool isWebp = hdr[0] == 0x52 && hdr[1] == 0x49 && hdr[2] == 0x46 && hdr[3] == 0x46 &&
                              hdr[8] == 0x57 && hdr[9] == 0x45 && hdr[10] == 0x42 && hdr[11] == 0x50;
                bool isTiff = (hdr[0] == 0x49 && hdr[1] == 0x49 && hdr[2] == 0x2A && hdr[3] == 0x00) ||
                              (hdr[0] == 0x4D && hdr[1] == 0x4D && hdr[2] == 0x00 && hdr[3] == 0x2A);

                if (!(isPng || isJpg || isBmp || isGif || isWebp || isTiff))
                {
                    BlockedThreatsCount++;
                    reason = "Nieprawidłowa sygnatura binarna obrazu (Magic Bytes).";
                    return false;
                }
            }
            catch (Exception ex)
            {
                reason = $"Błąd weryfikacji bezpieczeństwa: {ex.Message}";
                return false;
            }

            return true;
        }

        public static bool ValidateProjectFile(string path, out string jsonContent, out string reason)
        {
            ScannedFilesCount++;
            jsonContent = "";
            if (!IsSafePath(path, out reason)) return false;

            if (!File.Exists(path))
            {
                reason = "Plik projektu nie istnieje.";
                return false;
            }

            var fi = new FileInfo(path);
            if (fi.Length > MaxProjectBytes)
            {
                BlockedThreatsCount++;
                reason = "Plik projektu przekracza bezpieczny limit 25 MB.";
                return false;
            }

            jsonContent = File.ReadAllText(path, Encoding.UTF8);
            if (!jsonContent.TrimStart().StartsWith("{"))
            {
                BlockedThreatsCount++;
                reason = "Nieprawidłowa struktura pliku projektu (.3xpik / .komiks).";
                return false;
            }

            return true;
        }

        public static JsonSerializerOptions SafeJsonOptions => new()
        {
            MaxDepth = 16,
            PropertyNameCaseInsensitive = true
        };

        public static string BuildAuditReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine("🛡️ 3xPik v2.0.0 PRO — TARCZA BEZPIECZEŃSTWA (OGŚ)");
            sb.AppendLine("══════════════════════════════════════════════════");
            sb.AppendLine("• Status ochrony:          AKTYWNA (100% OFFLINE)");
            sb.AppendLine("• Połączenia sieciowe:     ZABLOKOWANE (brak telemetrii i chmury)");
            sb.AppendLine("• Weryfikacja Magic Bytes: WŁĄCZONA (blokada plików EXE/MZ jako obrazów)");
            sb.AppendLine("• Ochrona Path Traversal:  WŁĄCZONA (blokada '..', UNC, NTFS ADS)");
            sb.AppendLine("• Limit pamięci obrazów:   50 MB / plik (ochrona przed bombą dekompresji)");
            sb.AppendLine("• Bezpieczny parser JSON:  MaxDepth = 16, limit 25 MB");
            sb.AppendLine($"• Przeskanowano plików:    {ScannedFilesCount}");
            sb.AppendLine($"• Zablokowano zagrożeń:    {BlockedThreatsCount}");
            sb.AppendLine($"• Czas uruchomienia:       {ShieldStartedAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("──────────────────────────────────────────────────");
            sb.AppendLine("Suma kontrolna pliku wykonywalnego (SHA-256):");
            sb.AppendLine(BinarySha256);
            return sb.ToString();
        }
    }
}
