using System.Text;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Komiksownik
{
    public enum ComicStyle
    {
        Original,
        AmericanModern,
        American1950s,
        GoldenAge1940s,
        SilverAge1960s,
        BronzeAge1970s,
        ModernIndieComic,
        LigneClaire,
        EuropeanBD,
        PopArtLichtenstein,
        PopArtWarhol,
        SuperHeroGloss,
        GraphicNovelGritty,
        SundayNewspaper,
        PulpMagazine1930,
        VertigoDarkComic,
        ImageComics90s,
        UndergroundComix,
        British2000AD,
        ItalianFumetti,
        SpanishComicArt,
        MangaBW,
        MangaSeinen,
        MangaShoujo,
        MangaShonen,
        MangaHorrorJunji,
        AnimeColor,
        Anime90sRetro,
        Anime80sCityPop,
        AnimeModernUfotable,
        StudioGhibli,
        MakotoShinkai,
        KoreanWebtoon,
        ManhwaSoloLeveling,
        ChineseManhua,
        NihongaUkiyoe,
        SumiEInkWash,
        MechaAnime,
        IsekaiFantasy,
        ChibiKawaiiAnime,
        VisualNovelCG,
        PixarClassic3D,
        PixarToyWorld,
        PixarInsideGlow,
        PixarSoulJazz,
        PixarCocoFiesta,
        DreamWorks3D,
        Disney3DFairy,
        DisneyClassic2D,
        DisneyRenaissance90s,
        SpiderVerseComic3D,
        ArcanePainted3D,
        ClaymationAardman,
        StopMotionLaika,
        IlluminationMinion,
        BlenderToonShader,
        UnrealStylized,
        LegoBrick3D,
        PlushToy3D,
        OrigamiPaper3D,
        Storybook3D,
        RubberHose1930s,
        Technicolor1940s,
        LooneyTunesClassic,
        HannaBarbera60s,
        ScoobyDoo70s,
        SaturdayMorning80s,
        CartoonNetwork90s,
        DexterLabStyle,
        PowerpuffPop,
        Nickelodeon90s,
        VectorFlash2000s,
        YellowSatireSimpsons,
        SouthParkCutout,
        AdultSwimNight,
        RickMortySciFi,
        AdventureTimeCandy,
        GravityFallsMystery,
        KawaiiOutline,
        StickerPopDieCut,
        ColoringBookClean,
        NoirSinCityRed,
        NoirSinCityYellow,
        NoirSinCityCyan,
        NoirSinCityGreen,
        NoirPureBW,
        CyberpunkNeon,
        BladeRunner2049,
        MatrixDigitalGreen,
        VaporwaveSynth80s,
        OutrunSunset,
        SciFiChrome,
        TronGridNeon,
        ThermalPredator,
        NightVisionOps,
        XRayNegative,
        SteampunkBrass,
        Dieselpunk1930,
        GothicDarkFantasy,
        HorrorPulpBlood,
        PostApocalypseWasteland,
        WatercolorSoft,
        WatercolorVivid,
        OilPaintingComic,
        ImpastoBrush,
        PastelChalk,
        CrayonKids,
        ColoredPencils,
        InkSketchPaper,
        BallpointBluePen,
        CharcoalDrawing,
        GraphitePencil,
        WoodcutLinocut,
        RisographCoralNavy,
        RisographTealGold,
        StainedGlassLead,
        BlueprintTech,
        ChalkboardGreen,
        PixelArt8Bit,
        GameBoyClassic,
    }

    public class ComicSettings
    {
        public ComicStyle Style { get; set; } = ComicStyle.AmericanModern;
        public double EdgeStrength { get; set; } = 0.55;
        public int ColorLevels { get; set; } = 6;
        public double HalftoneAmount { get; set; } = 0.35;
        public double Contrast { get; set; } = 1.15;
        public double Brightness { get; set; } = 0.0; // -0.50 (ściemnienie) .. +0.50 (rozjaśnienie)

        public ComicSettings Clone() => new()
        {
            Style = Style,
            EdgeStrength = EdgeStrength,
            ColorLevels = ColorLevels,
            HalftoneAmount = HalftoneAmount,
            Contrast = Contrast,
            Brightness = Brightness
        };
    }

    public static class ComicProcessor
    {
        private readonly record struct StyleRecipe(int Algo, float P1, float P2, float P3, float P4);

        private static readonly Dictionary<ComicStyle, StyleRecipe> Recipes = new()
        {
            [ComicStyle.Original] = new(0, 0f, 0f, 0f, 0f),
            [ComicStyle.AmericanModern] = new(1, 1.35f, 0.35f, 15f, 0f),
            [ComicStyle.American1950s] = new(1, 1.15f, 0.75f, 32f, 1f),
            [ComicStyle.GoldenAge1940s] = new(1, 0.82f, 0.65f, 38f, 1f),
            [ComicStyle.SilverAge1960s] = new(1, 1.45f, 0.55f, 22f, 1f),
            [ComicStyle.BronzeAge1970s] = new(1, 1.25f, 0.4f, 20f, 2f),
            [ComicStyle.ModernIndieComic] = new(1, 1.1f, 0.25f, 18f, 0f),
            [ComicStyle.LigneClaire] = new(1, 1.2f, 0.0f, 24f, 0f),
            [ComicStyle.EuropeanBD] = new(1, 1.38f, 0.15f, 30f, 3f),
            [ComicStyle.PopArtLichtenstein] = new(10, 1.9f, 3f, 0.85f, 0.72f),
            [ComicStyle.PopArtWarhol] = new(10, 2.2f, 3f, 0.2f, 0.8f),
            [ComicStyle.SuperHeroGloss] = new(1, 1.65f, 0.2f, 10f, 0f),
            [ComicStyle.GraphicNovelGritty] = new(1, 0.75f, 0.45f, 12f, 2f),
            [ComicStyle.SundayNewspaper] = new(1, 1.05f, 0.6f, 40f, 1f),
            [ComicStyle.PulpMagazine1930] = new(1, 1.3f, 0.5f, 35f, 1f),
            [ComicStyle.VertigoDarkComic] = new(1, 0.68f, 0.3f, 14f, 2f),
            [ComicStyle.ImageComics90s] = new(1, 1.55f, 0.35f, 8f, 0f),
            [ComicStyle.UndergroundComix] = new(1, 1.4f, 0.55f, 16f, 1f),
            [ComicStyle.British2000AD] = new(1, 1.22f, 0.45f, 10f, 2f),
            [ComicStyle.ItalianFumetti] = new(1, 1.15f, 0.3f, 22f, 1f),
            [ComicStyle.SpanishComicArt] = new(1, 1.48f, 0.15f, 28f, 3f),
            [ComicStyle.MangaBW] = new(2, 72f, 175f, 0f, 0f),
            [ComicStyle.MangaSeinen] = new(2, 92f, 165f, 1f, 0f),
            [ComicStyle.MangaShoujo] = new(2, 52f, 195f, 2f, 0f),
            [ComicStyle.MangaShonen] = new(2, 80f, 170f, 0f, 1f),
            [ComicStyle.MangaHorrorJunji] = new(2, 105f, 155f, 1f, 1f),
            [ComicStyle.AnimeColor] = new(5, 1.45f, 22f, 35f, 0f),
            [ComicStyle.Anime90sRetro] = new(5, 1.28f, 12f, 28f, 1f),
            [ComicStyle.Anime80sCityPop] = new(5, 1.52f, 26f, 30f, 2f),
            [ComicStyle.AnimeModernUfotable] = new(5, 1.62f, 35f, 25f, 3f),
            [ComicStyle.StudioGhibli] = new(5, 1.32f, 18f, 48f, 4f),
            [ComicStyle.MakotoShinkai] = new(5, 1.55f, 38f, 40f, 3f),
            [ComicStyle.KoreanWebtoon] = new(5, 1.25f, 24f, 46f, 0f),
            [ComicStyle.ManhwaSoloLeveling] = new(6, 1f, 0f, 0f, 0f),
            [ComicStyle.ChineseManhua] = new(5, 1.42f, 28f, 38f, 4f),
            [ComicStyle.NihongaUkiyoe] = new(1, 0.78f, 0.15f, 42f, 1f),
            [ComicStyle.SumiEInkWash] = new(8, 244f, 24f, 1f, 0f),
            [ComicStyle.MechaAnime] = new(5, 1.48f, 20f, 18f, 0f),
            [ComicStyle.IsekaiFantasy] = new(5, 1.5f, 30f, 42f, 4f),
            [ComicStyle.ChibiKawaiiAnime] = new(7, 0.3f, 1.25f, 0.75f, 1f),
            [ComicStyle.VisualNovelCG] = new(5, 1.38f, 28f, 44f, 3f),
            [ComicStyle.PixarClassic3D] = new(4, 1.38f, 24f, 1f, 0f),
            [ComicStyle.PixarToyWorld] = new(4, 1.62f, 28f, 1f, 1f),
            [ComicStyle.PixarInsideGlow] = new(4, 1.55f, 34f, 2f, 1f),
            [ComicStyle.PixarSoulJazz] = new(4, 1.3f, 22f, 1f, 2f),
            [ComicStyle.PixarCocoFiesta] = new(4, 1.72f, 26f, 1f, 2f),
            [ComicStyle.DreamWorks3D] = new(4, 1.48f, 20f, 0f, 1f),
            [ComicStyle.Disney3DFairy] = new(4, 1.44f, 32f, 2f, 0f),
            [ComicStyle.DisneyClassic2D] = new(5, 1.34f, 14f, 52f, 4f),
            [ComicStyle.DisneyRenaissance90s] = new(5, 1.46f, 18f, 45f, 4f),
            [ComicStyle.SpiderVerseComic3D] = new(1, 1.68f, 0.65f, 14f, 3f),
            [ComicStyle.ArcanePainted3D] = new(1, 1.42f, 0.15f, 26f, 2f),
            [ComicStyle.ClaymationAardman] = new(4, 1.3f, 10f, 1f, 3f),
            [ComicStyle.StopMotionLaika] = new(4, 0.92f, 14f, 3f, 3f),
            [ComicStyle.IlluminationMinion] = new(4, 1.65f, 30f, 1f, 1f),
            [ComicStyle.BlenderToonShader] = new(5, 1.4f, 22f, 20f, 0f),
            [ComicStyle.UnrealStylized] = new(4, 1.54f, 25f, 2f, 1f),
            [ComicStyle.LegoBrick3D] = new(4, 1.75f, 36f, 0f, 1f),
            [ComicStyle.PlushToy3D] = new(7, 0.22f, 1.2f, 0.8f, 2f),
            [ComicStyle.OrigamiPaper3D] = new(1, 1.18f, 0.0f, 180f, 0f),
            [ComicStyle.Storybook3D] = new(4, 1.26f, 24f, 1f, 0f),
            [ComicStyle.RubberHose1930s] = new(2, 85f, 165f, 3f, 0f),
            [ComicStyle.Technicolor1940s] = new(1, 1.5f, 0.2f, 34f, 1f),
            [ComicStyle.LooneyTunesClassic] = new(10, 1.78f, 5f, 0.15f, 0.85f),
            [ComicStyle.HannaBarbera60s] = new(1, 1.32f, 0.1f, 28f, 1f),
            [ComicStyle.ScoobyDoo70s] = new(1, 1.18f, 0.15f, 30f, 2f),
            [ComicStyle.SaturdayMorning80s] = new(9, 1f, 6f, 1.45f, 1f),
            [ComicStyle.CartoonNetwork90s] = new(10, 1.68f, 4f, 0.0f, 0.65f),
            [ComicStyle.DexterLabStyle] = new(10, 1.75f, 4f, 0.0f, 0.6f),
            [ComicStyle.PowerpuffPop] = new(10, 1.85f, 4f, 0.1f, 0.62f),
            [ComicStyle.Nickelodeon90s] = new(1, 1.58f, 0.25f, 16f, 0f),
            [ComicStyle.VectorFlash2000s] = new(5, 1.35f, 15f, 22f, 0f),
            [ComicStyle.YellowSatireSimpsons] = new(1, 1.55f, 0.0f, 12f, 4f),
            [ComicStyle.SouthParkCutout] = new(7, 0.12f, 1.45f, 1.0f, 2f),
            [ComicStyle.AdultSwimNight] = new(6, 2f, 0f, 0f, 0f),
            [ComicStyle.RickMortySciFi] = new(5, 1.52f, 24f, 18f, 2f),
            [ComicStyle.AdventureTimeCandy] = new(5, 1.48f, 26f, 36f, 0f),
            [ComicStyle.GravityFallsMystery] = new(5, 1.34f, 20f, 44f, 4f),
            [ComicStyle.KawaiiOutline] = new(7, 0.28f, 1.25f, 0.6f, 3f),
            [ComicStyle.StickerPopDieCut] = new(10, 1.74f, 4f, 0.0f, 0.7f),
            [ComicStyle.ColoringBookClean] = new(8, 253f, 18f, 3f, 0f),
            [ComicStyle.NoirSinCityRed] = new(3, 125f, 1f, 0f, 0f),
            [ComicStyle.NoirSinCityYellow] = new(3, 125f, 2f, 0f, 0f),
            [ComicStyle.NoirSinCityCyan] = new(3, 125f, 3f, 0f, 0f),
            [ComicStyle.NoirSinCityGreen] = new(3, 125f, 4f, 0f, 0f),
            [ComicStyle.NoirPureBW] = new(3, 120f, 0f, 0f, 0f),
            [ComicStyle.CyberpunkNeon] = new(6, 3f, 0f, 0f, 0f),
            [ComicStyle.BladeRunner2049] = new(6, 4f, 0f, 0f, 0f),
            [ComicStyle.MatrixDigitalGreen] = new(6, 5f, 0f, 0f, 0f),
            [ComicStyle.VaporwaveSynth80s] = new(6, 6f, 0f, 0f, 0f),
            [ComicStyle.OutrunSunset] = new(6, 7f, 0f, 0f, 0f),
            [ComicStyle.SciFiChrome] = new(6, 8f, 0f, 0f, 0f),
            [ComicStyle.TronGridNeon] = new(8, 12f, 40f, 4f, 0f),
            [ComicStyle.ThermalPredator] = new(6, 9f, 0f, 0f, 0f),
            [ComicStyle.NightVisionOps] = new(6, 5f, 0f, 0f, 0f),
            [ComicStyle.XRayNegative] = new(6, 10f, 0f, 0f, 0f),
            [ComicStyle.SteampunkBrass] = new(6, 11f, 0f, 0f, 0f),
            [ComicStyle.Dieselpunk1930] = new(1, 0.65f, 0.4f, 24f, 2f),
            [ComicStyle.GothicDarkFantasy] = new(1, 0.42f, 0.35f, 10f, 2f),
            [ComicStyle.HorrorPulpBlood] = new(3, 110f, 5f, 0f, 0f),
            [ComicStyle.PostApocalypseWasteland] = new(6, 12f, 0f, 0f, 0f),
            [ComicStyle.WatercolorSoft] = new(7, 0.24f, 1.18f, 0.65f, 0f),
            [ComicStyle.WatercolorVivid] = new(7, 0.16f, 1.48f, 0.55f, 0f),
            [ComicStyle.OilPaintingComic] = new(1, 1.5f, 0.0f, 45f, 3f),
            [ComicStyle.ImpastoBrush] = new(1, 1.6f, 0.1f, 60f, 3f),
            [ComicStyle.PastelChalk] = new(7, 0.32f, 1.2f, 0.78f, 2f),
            [ComicStyle.CrayonKids] = new(7, 0.08f, 1.52f, 0.55f, 2f),
            [ComicStyle.ColoredPencils] = new(7, 0.14f, 1.32f, 0.45f, 2f),
            [ComicStyle.InkSketchPaper] = new(8, 248f, 22f, 0f, 0f),
            [ComicStyle.BallpointBluePen] = new(8, 246f, 28f, 5f, 0f),
            [ComicStyle.CharcoalDrawing] = new(8, 236f, 20f, 2f, 0f),
            [ComicStyle.GraphitePencil] = new(8, 242f, 48f, 2f, 0f),
            [ComicStyle.WoodcutLinocut] = new(2, 118f, 119f, 3f, 0f),
            [ComicStyle.RisographCoralNavy] = new(6, 13f, 0f, 0f, 0f),
            [ComicStyle.RisographTealGold] = new(6, 14f, 0f, 0f, 0f),
            [ComicStyle.StainedGlassLead] = new(10, 1.82f, 5f, 0.0f, 0.58f),
            [ComicStyle.BlueprintTech] = new(8, 24f, 235f, 6f, 0f),
            [ComicStyle.ChalkboardGreen] = new(8, 32f, 238f, 7f, 0f),
            [ComicStyle.PixelArt8Bit] = new(9, 8f, 5f, 1.35f, 0f),
            [ComicStyle.GameBoyClassic] = new(9, 6f, 4f, 1.2f, 2f),
        };

        public static BitmapSource ProcessToBitmapImage(string filePath, ComicSettings settings, int maxDim = 1150)
        {
            using var img = Image.Load<Rgba32>(filePath);

            if (img.Width > maxDim || img.Height > maxDim)
            {
                double scale = Math.Min((double)maxDim / img.Width, (double)maxDim / img.Height);
                img.Mutate(x => x.Resize((int)(img.Width * scale), (int)(img.Height * scale)));
            }

            if (settings.Style == ComicStyle.Original)
            {
                if (Math.Abs(settings.Brightness) > 0.005 || Math.Abs(settings.Contrast - 1.0) > 0.005 || settings.ColorLevels < 256)
                {
                    ApplyOriginalAdjustments(img, (float)settings.Brightness, (float)settings.Contrast, settings.ColorLevels);
                }
            }
            else if (Recipes.TryGetValue(settings.Style, out var recipe) && recipe.Algo != 0)
            {
                ApplyRecipe(img, settings, recipe);
            }

            return ToBitmapSource(img);
        }

        public static BitmapSource? LoadEmbeddedPngIcon(string resourceName)
        {
            try
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
                if (stream == null) return null;
                using var img = Image.Load<Rgba32>(stream);
                return ToBitmapSource(img);
            }
            catch
            {
                return null;
            }
        }

        public static void SaveBgraPixels(byte[] bgraPixels, int width, int height, string filePath, bool isJpg)
        {
            int stride = width * 4;
            using var outImg = new Image<Rgba32>(width, height);
            outImg.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    int rowOffset = y * stride;
                    for (int x = 0; x < width; x++)
                    {
                        int idx = rowOffset + x * 4;
                        row[x] = new Rgba32(bgraPixels[idx + 2], bgraPixels[idx + 1], bgraPixels[idx], 255);
                    }
                }
            });

            if (isJpg)
                outImg.SaveAsJpeg(filePath, new JpegEncoder { Quality = 95 });
            else
                outImg.SaveAsPng(filePath);
        }

        public static byte[] EncodeBgraToPngBytes(byte[] bgraPixels, int width, int height, bool preserveAlpha = false)
        {
            int stride = width * 4;
            using var outImg = new Image<Rgba32>(width, height);
            outImg.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    int rowOffset = y * stride;
                    for (int x = 0; x < width; x++)
                    {
                        int idx = rowOffset + x * 4;
                        byte a = preserveAlpha ? bgraPixels[idx + 3] : (byte)255;
                        row[x] = new Rgba32(bgraPixels[idx + 2], bgraPixels[idx + 1], bgraPixels[idx], a);
                    }
                }
            });
            using var ms = new MemoryStream();
            outImg.SaveAsPng(ms);
            return ms.ToArray();
        }

        public static byte[] EncodeBgraToJpegBytes(byte[] bgraPixels, int width, int height, int quality = 92)
        {
            int stride = width * 4;
            using var outImg = new Image<Rgba32>(width, height);
            outImg.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    int rowOffset = y * stride;
                    for (int x = 0; x < width; x++)
                    {
                        int idx = rowOffset + x * 4;
                        row[x] = new Rgba32(bgraPixels[idx + 2], bgraPixels[idx + 1], bgraPixels[idx], 255);
                    }
                }
            });
            using var ms = new MemoryStream();
            outImg.SaveAsJpeg(ms, new JpegEncoder { Quality = quality });
            return ms.ToArray();
        }

        public static void SaveCbzArchive(List<byte[]> pngPages, string cbzPath, string title)
        {
            using var fs = new FileStream(cbzPath, FileMode.Create, FileAccess.Write);
            using var zip = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Create);

            var infoEntry = zip.CreateEntry("ComicInfo.xml");
            using (var sw = new StreamWriter(infoEntry.Open(), System.Text.Encoding.UTF8))
            {
                string safeTitle = System.Security.SecurityElement.Escape(title) ?? "KOMIKSOWNIK";
                sw.WriteLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
                sw.WriteLine("<ComicInfo>");
                sw.WriteLine($"  <Title>{safeTitle}</Title>");
                sw.WriteLine($"  <PageCount>{pngPages.Count}</PageCount>");
                sw.WriteLine("  <Writer>OGŚ - 3xPik v2.0.0 PRO</Writer>");
                sw.WriteLine("</ComicInfo>");
            }

            for (int i = 0; i < pngPages.Count; i++)
            {
                var entry = zip.CreateEntry($"{i + 1:D3}.png", System.IO.Compression.CompressionLevel.Optimal);
                using var es = entry.Open();
                es.Write(pngPages[i], 0, pngPages[i].Length);
            }
        }

        public static void SaveWebtoonStripPng(List<(byte[] BgraPixels, int Width, int Height)> pages, string outPath, int gapPx = 14)
        {
            if (pages.Count == 0) return;
            int maxW = pages.Max(p => p.Width);
            int totalH = pages.Sum(p => p.Height) + Math.Max(0, pages.Count - 1) * gapPx;

            using var canvas = new Image<Rgba32>(maxW, totalH, new Rgba32(255, 255, 255, 255));
            int yCursor = 0;
            foreach (var p in pages)
            {
                int xOffset = (maxW - p.Width) / 2;
                int stride = p.Width * 4;
                canvas.ProcessPixelRows(accessor =>
                {
                    for (int y = 0; y < p.Height; y++)
                    {
                        var dstRow = accessor.GetRowSpan(yCursor + y);
                        int srcRowOff = y * stride;
                        for (int x = 0; x < p.Width; x++)
                        {
                            int idx = srcRowOff + x * 4;
                            dstRow[xOffset + x] = new Rgba32(p.BgraPixels[idx + 2], p.BgraPixels[idx + 1], p.BgraPixels[idx], 255);
                        }
                    }
                });
                yCursor += p.Height + gapPx;
            }
            canvas.SaveAsPng(outPath);
        }

        public static void SaveMultiPagePdf(List<(byte[] JpegBytes, int PixelWidth, int PixelHeight)> pages, string pdfPath)
        {
            // Minimal, clean PDF 1.4 generator embedding DCTDecode JPEG images per page
            using var fs = new FileStream(pdfPath, FileMode.Create, FileAccess.Write);
            void WriteAscii(string s)
            {
                var bytes = System.Text.Encoding.ASCII.GetBytes(s);
                fs.Write(bytes, 0, bytes.Length);
            }

            var offsets = new List<long> { 0 }; // object 0 unused
            WriteAscii("%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");

            int pageCount = pages.Count;
            // Object 1: Catalog
            offsets.Add(fs.Position);
            WriteAscii("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

            // Object 2: Pages
            offsets.Add(fs.Position);
            var kids = string.Join(" ", System.Linq.Enumerable.Range(0, pageCount).Select(i => $"{3 + i * 3} 0 R"));
            WriteAscii($"2 0 obj\n<< /Type /Pages /Kids [ {kids} ] /Count {pageCount} >>\nendobj\n");

            for (int i = 0; i < pageCount; i++)
            {
                var (jpeg, pw, ph) = pages[i];
                // Convert pixels (at 192 DPI) to PDF points (72 DPI): pt = px * 72 / 192 = px * 0.375
                double ptW = Math.Round(pw * 0.375, 2);
                double ptH = Math.Round(ph * 0.375, 2);
                string ptWStr = ptW.ToString(System.Globalization.CultureInfo.InvariantCulture);
                string ptHStr = ptH.ToString(System.Globalization.CultureInfo.InvariantCulture);

                int pageObj = 3 + i * 3;
                int contentObj = pageObj + 1;
                int imgObj = pageObj + 2;

                // Page object
                offsets.Add(fs.Position);
                WriteAscii($"{pageObj} 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {ptWStr} {ptHStr}] /Resources << /XObject << /Im0 {imgObj} 0 R >> >> /Contents {contentObj} 0 R >>\nendobj\n");

                // Content stream drawing image full page
                string cmd = $"q\n{ptWStr} 0 0 {ptHStr} 0 0 cm\n/Im0 Do\nQ\n";
                offsets.Add(fs.Position);
                WriteAscii($"{contentObj} 0 obj\n<< /Length {cmd.Length} >>\nstream\n{cmd}endstream\nendobj\n");

                // Image XObject (JPEG)
                offsets.Add(fs.Position);
                WriteAscii($"{imgObj} 0 obj\n<< /Type /XObject /Subtype /Image /Width {pw} /Height {ph} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {jpeg.Length} >>\nstream\n");
                fs.Write(jpeg, 0, jpeg.Length);
                WriteAscii("\nendstream\nendobj\n");
            }

            long xrefStart = fs.Position;
            WriteAscii($"xref\n0 {offsets.Count}\n");
            WriteAscii("0000000000 65535 f \n");
            for (int i = 1; i < offsets.Count; i++)
            {
                WriteAscii($"{offsets[i]:D10} 00000 n \n");
            }
            WriteAscii($"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\nstartxref\n{xrefStart}\n%%EOF\n");
        }

        private static void ApplyOriginalAdjustments(Image<Rgba32> img, float brightness, float contrast, int colorLevels)
        {
            float brightShift = brightness * 255f;
            img.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < img.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < img.Width; x++)
                    {
                        var p = row[x];
                        float r = Clamp255(((p.R / 255f - 0.5f) * contrast + 0.5f) * 255f + brightShift);
                        float g = Clamp255(((p.G / 255f - 0.5f) * contrast + 0.5f) * 255f + brightShift);
                        float b = Clamp255(((p.B / 255f - 0.5f) * contrast + 0.5f) * 255f + brightShift);
                        if (colorLevels == 0)
                        {
                            float bw = 0.299f * r + 0.587f * g + 0.114f * b;
                            r = g = b = bw;
                        }
                        else if (colorLevels < 256)
                        {
                            r = Quantize(r, colorLevels);
                            g = Quantize(g, colorLevels);
                            b = Quantize(b, colorLevels);
                        }
                        row[x] = new Rgba32((byte)r, (byte)g, (byte)b, p.A);
                    }
                }
            });
        }

        private static BitmapSource ToBitmapSource(Image<Rgba32> img)
        {
            int w = img.Width;
            int h = img.Height;
            int stride = w * 4;
            byte[] pixels = new byte[h * stride];
            img.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < h; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    int rowOffset = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        var p = row[x];
                        int idx = rowOffset + x * 4;
                        pixels[idx] = p.B;
                        pixels[idx + 1] = p.G;
                        pixels[idx + 2] = p.R;
                        pixels[idx + 3] = p.A;
                    }
                }
            });
            var bmp = BitmapSource.Create(w, h, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, pixels, stride);
            bmp.Freeze();
            return bmp;
        }

        private static void ApplyRecipe(Image<Rgba32> img, ComicSettings s, StyleRecipe rec)
        {
            int w = img.Width;
            int h = img.Height;

            if (rec.Algo == 9)
            {
                int block = s.ColorLevels <= 16 ? Math.Max(3, (int)rec.P1 + Math.Max(0, 10 - s.ColorLevels)) : (int)rec.P1;
                int sw = Math.Max(16, w / block);
                int sh = Math.Max(16, h / block);
                img.Mutate(x => x
                    .Resize(sw, sh, KnownResamplers.NearestNeighbor)
                    .Resize(w, h, KnownResamplers.NearestNeighbor));
            }

            // Capture original luminance before smoothing for sharp edges & 3D surface normals
            byte[,] lum = new byte[w, h];
            img.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < h; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < w; x++)
                    {
                        var p = row[x];
                        lum[x, y] = (byte)(0.299 * p.R + 0.587 * p.G + 0.114 * p.B);
                    }
                }
            });

            if (rec.Algo is 1 or 5 or 10)
            {
                img.Mutate(x => x.GaussianBlur(1.35f));
            }
            else if (rec.Algo == 4)
            {
                // 3D / Pixar CGI: strong smooth shading base (like 3D subsurface mesh)
                img.Mutate(x => x.GaussianBlur(3.4f));
            }
            else if (rec.Algo == 7)
            {
                img.Mutate(x => x.GaussianBlur(2.2f));
            }

            float contrast = (float)s.Contrast;
            int levels = Math.Clamp(s.ColorLevels, 0, 256);
            double edgeThresh = (1.15 - s.EdgeStrength) * 140.0;
            double halftone = s.HalftoneAmount;

            img.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < h; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < w; x++)
                    {
                        var p = row[x];

                        float brightShift = (float)s.Brightness * 255f;
                        float r = Clamp255(((p.R / 255f - 0.5f) * contrast + 0.5f) * 255f + brightShift);
                        float g = Clamp255(((p.G / 255f - 0.5f) * contrast + 0.5f) * 255f + brightShift);
                        float b = Clamp255(((p.B / 255f - 0.5f) * contrast + 0.5f) * 255f + brightShift);

                        double edge = 0;
                        if (x > 0 && x < w - 1 && y > 0 && y < h - 1)
                        {
                            int gx = -lum[x - 1, y - 1] - 2 * lum[x - 1, y] - lum[x - 1, y + 1]
                                     + lum[x + 1, y - 1] + 2 * lum[x + 1, y] + lum[x + 1, y + 1];
                            int gy = -lum[x - 1, y - 1] - 2 * lum[x, y - 1] - lum[x + 1, y - 1]
                                     + lum[x - 1, y + 1] + 2 * lum[x, y + 1] + lum[x + 1, y + 1];
                            edge = Math.Sqrt(gx * gx + gy * gy);
                        }

                        bool isEdge = edge > edgeThresh && s.EdgeStrength > 0.05;
                        float gray = 0.299f * r + 0.587f * g + 0.114f * b;

                        double dotPattern = ((x % 6) - 2.5) * ((x % 6) - 2.5) + ((y % 6) - 2.5) * ((y % 6) - 2.5);
                        bool inDot = dotPattern < (halftone * 11.0);
                        int grain = (((x * 374761393 + y * 668265263) ^ (x * y)) & 31) - 16;

                        switch (rec.Algo)
                        {
                            case 1: // ClassicComic: P1=sat, P2=halftoneBoost, P3=edgeDarkness, P4=tintMode
                                r = Quantize(r, levels); g = Quantize(g, levels); b = Quantize(b, levels);
                                BoostSaturation(ref r, ref g, ref b, rec.P1);
                                if (rec.P4 == 1) { r = Clamp255(r * 0.96f + 20f); g = Clamp255(g * 0.92f + 14f); b = Clamp255(b * 0.80f + 6f); }
                                else if (rec.P4 == 2) { r *= 0.88f; g *= 0.90f; b = Clamp255(b * 0.98f + 10f); }
                                else if (rec.P4 == 3) { r = Clamp255(r + 12f); g = Clamp255(g + 8f); b = Clamp255(b + 16f); }
                                else if (rec.P4 == 4) { r = Clamp255(r * 1.12f + 18f); g = Clamp255(g * 1.08f + 14f); b *= 0.82f; }
                                double ht = Math.Max(halftone, rec.P2);
                                if (ht > 0.05 && gray < 185 && dotPattern < ht * 11.0) { r *= 0.82f; g *= 0.82f; b *= 0.82f; }
                                if (isEdge) { r = rec.P3; g = rec.P3 * 0.95f; b = rec.P3 * 0.95f; }
                                break;

                            case 2: // MangaBW: P1=blackThresh, P2=whiteThresh, P3=paperMode, P4=crosshatch
                                if (isEdge || gray < rec.P1)
                                {
                                    r = g = b = 15;
                                }
                                else if (gray < rec.P2)
                                {
                                    bool screen = ((x + y) % 4 == 0) && ((x - y + 1000) % 4 == 0);
                                    bool hatch = rec.P4 > 0 && ((x + y) % 5 == 0 || (x - y + 1000) % 6 == 0);
                                    float v = (halftone > 0.08 && (inDot || screen || hatch)) ? 48f : 236f;
                                    r = g = b = v;
                                }
                                else
                                {
                                    r = g = b = 250;
                                }
                                if (rec.P3 == 1) { b *= 0.94f; }
                                else if (rec.P3 == 2) { r = Clamp255(r + 4); b = Clamp255(b + 4); }
                                else if (rec.P3 == 3) { r = Clamp255(r * 0.96f + 12f + grain * 0.6f); g = Clamp255(g * 0.92f + 8f + grain * 0.6f); b = Clamp255(b * 0.80f + 2f + grain * 0.6f); }
                                break;

                            case 3: // NoirAccent: P1=thresh, P2=accentColor (0=none,1=red,2=yellow,3=cyan,4=green,5=blood)
                                bool keep = false;
                                if (rec.P2 == 1 && r > 130 && r > g * 1.42f && r > b * 1.42f) { r = 225; g = 22; b = 28; keep = true; }
                                else if (rec.P2 == 2 && r > 140 && g > 130 && b < 95) { r = 245; g = 210; b = 20; keep = true; }
                                else if (rec.P2 == 3 && b > 135 && b > r * 1.35f) { r = 20; g = 215; b = 245; keep = true; }
                                else if (rec.P2 == 4 && g > 125 && g > r * 1.25f && g > b * 1.25f) { r = 35; g = 220; b = 85; keep = true; }
                                else if (rec.P2 == 5 && r > 115 && r > g * 1.35f && r > b * 1.35f) { r = 195; g = 16; b = 20; keep = true; }
                                if (!keep)
                                {
                                    float v = (gray > rec.P1 && !isEdge) ? 246f : 14f;
                                    r = g = b = v;
                                }
                                else if (isEdge) { r *= 0.25f; g *= 0.25f; b *= 0.25f; }
                                break;

                            case 4: // Pixar / 3D CGI: directional 3D surface normals, specular highlights, ambient occlusion & subsurface glow
                                {
                                    // Compute 3D surface slope from original luminance (top-left studio key light)
                                    float nx = 0f, ny = 0f;
                                    if (x > 1 && x < w - 2 && y > 1 && y < h - 2)
                                    {
                                        nx = (lum[x - 2, y] - lum[x + 2, y]) / 255f;
                                        ny = (lum[x, y - 2] - lum[x, y + 2]) / 255f;
                                    }
                                    // Studio directional lighting dot-product (light from top-left-front)
                                    float dirLight = (nx * 0.65f + ny * 0.75f) * 85f;

                                    // Smooth 3D S-curve contrast + rich Pixar color saturation
                                    float nr = r / 255f;
                                    float ng = g / 255f;
                                    float nb = b / 255f;
                                    nr = nr * nr * (3f - 2f * nr);
                                    ng = ng * ng * (3f - 2f * ng);
                                    nb = nb * nb * (3f - 2f * nb);
                                    r = nr * 255f; g = ng * 255f; b = nb * 255f;

                                    BoostSaturation(ref r, ref g, ref b, rec.P1 * 1.18f);

                                    // Specular 3D plastic/skin gloss highlight + rim backlight
                                    float spec = 0f;
                                    if (gray > 180)
                                        spec = ((gray - 180f) / 75f) * (rec.P2 * 1.9f);
                                    float rimEdge = (float)Math.Min(42.0, edge * 0.22);

                                    // Ambient occlusion in deep crevices
                                    float ao = (gray < 75) ? (0.78f + 0.22f * (gray / 75f)) : 1.0f;

                                    r = Clamp255(r * ao + dirLight + spec + rimEdge * 0.85f);
                                    g = Clamp255(g * ao + dirLight + spec + rimEdge * 0.90f);
                                    b = Clamp255(b * ao + dirLight * 0.92f + spec + rimEdge * 1.05f);

                                    if (rec.P3 == 1) { r = Clamp255(r + 12f); g = Clamp255(g + 5f); } // Warm Pixar Subsurface
                                    else if (rec.P3 == 2) { r = Clamp255(r + 14f); b = Clamp255(b + 18f); } // Fairy / Glow
                                    else if (rec.P3 == 3) { r *= 0.84f; g *= 0.88f; b = Clamp255(b * 1.04f + 14f); } // Laika / Moody 3D

                                    // Claymation / tactile surface grain
                                    if (rec.P4 == 3)
                                    {
                                        r = Quantize(r, Math.Max(6, levels + 2));
                                        g = Quantize(g, Math.Max(6, levels + 2));
                                        b = Quantize(b, Math.Max(6, levels + 2));
                                        r = Clamp255(r + grain * 0.65f);
                                        g = Clamp255(g + grain * 0.65f);
                                        b = Clamp255(b + grain * 0.65f);
                                    }
                                }
                                break;

                            case 5: // AnimeCel: P1=sat, P2=highlightAdd, P3=edgeDark, P4=paletteTint
                                r = Quantize(r, Math.Max(4, levels));
                                g = Quantize(g, Math.Max(4, levels));
                                b = Quantize(b, Math.Max(4, levels));
                                BoostSaturation(ref r, ref g, ref b, rec.P1);
                                if (gray > 205) { r = Clamp255(r + rec.P2); g = Clamp255(g + rec.P2); b = Clamp255(b + rec.P2 + 4f); }
                                if (rec.P4 == 1 && y % 3 == 0) { r *= 0.91f; g *= 0.91f; b *= 0.93f; }
                                else if (rec.P4 == 2) { r = Clamp255(r + 14f); b = Clamp255(b + 18f); }
                                else if (rec.P4 == 3) { b = Clamp255(b + 16f); g = Clamp255(g + 8f); }
                                else if (rec.P4 == 4) { r = Clamp255(r + 12f); g = Clamp255(g + 10f); }
                                if (edge > edgeThresh * 1.15 && s.EdgeStrength > 0.05) { r = rec.P3; g = rec.P3 * 0.85f; b = rec.P3 * 1.1f; }
                                break;

                            case 6: // CyberpunkDuotone & Special Color Grading: P1=presetId
                                float n = gray / 255f;
                                int mode = (int)rec.P1;
                                if (mode == 1) // SoloLeveling dark + blue/violet glow
                                {
                                    r = Clamp255(r * 0.72f + (n > 0.72f ? 45f : 0f));
                                    g = Clamp255(g * 0.78f + (n > 0.72f ? 75f : 0f));
                                    b = Clamp255(b * 1.12f + 22f);
                                    if (isEdge) { r = 30; g = 140; b = 255; }
                                }
                                else if (mode == 2) // AdultSwimNight
                                {
                                    r *= 0.80f; g *= 0.85f; b = Clamp255(b * 0.96f + 16f);
                                    BoostSaturation(ref r, ref g, ref b, 1.55f);
                                    r = Quantize(r, 5); g = Quantize(g, 5); b = Quantize(b, 5);
                                    if (isEdge) { r = 14; g = 22; b = 18; }
                                }
                                else if (mode == 3) // Cyberpunk Magenta & Cyan
                                {
                                    if (n < 0.35f) { r = n * 65f; g = n * 40f; b = 45f + n * 140f; }
                                    else if (r >= b) { r = Clamp255(185f + n * 70f); g = Clamp255(25f + n * 55f); b = Clamp255(150f + n * 90f); }
                                    else { r = Clamp255(15f + n * 40f); g = Clamp255(175f + n * 80f); b = Clamp255(210f + n * 45f); }
                                    if (isEdge) { r = 255; g = 45; b = 185; }
                                }
                                else if (mode == 4) // Blade Runner 2049 Orange & Teal
                                {
                                    if (n < 0.48f) { r = n * 75f; g = 35f + n * 165f; b = 55f + n * 195f; }
                                    else { r = Clamp255(135f + n * 120f); g = Clamp255(65f + n * 115f); b = Clamp255(20f + n * 55f); }
                                    if (isEdge) { r = 18; g = 32; b = 42; }
                                }
                                else if (mode == 5) // Matrix Green
                                {
                                    r = n * 45f; g = Clamp255(25f + n * 230f); b = n * 55f;
                                    if (isEdge) { r = 140; g = 255; b = 150; }
                                }
                                else if (mode == 6) // Vaporwave 80s
                                {
                                    r = Clamp255(85f + n * 170f);
                                    g = Clamp255(30f + (1f - Math.Abs(n - 0.5f) * 2f) * 165f);
                                    b = Clamp255(145f + (1f - n) * 110f);
                                    if (isEdge) { r = 40; g = 255; b = 245; }
                                }
                                else if (mode == 7) // Outrun Sunset
                                {
                                    r = Clamp255(75f + n * 180f);
                                    g = Clamp255(15f + Math.Max(0f, n - 0.35f) * 210f);
                                    b = Clamp255(115f * (1f - n * 0.6f));
                                    if (isEdge) { r = 255; g = 190; b = 30; }
                                }
                                else if (mode == 8) // SciFi Chrome
                                {
                                    r = Clamp255(n * 155f + (n > 0.78f ? 85f : 0f));
                                    g = Clamp255(n * 205f + (n > 0.78f ? 45f : 15f));
                                    b = Clamp255(40f + n * 215f);
                                    if (isEdge) { r = 12; g = 28; b = 52; }
                                }
                                else if (mode == 9) // Thermal Predator
                                {
                                    if (n < 0.25f) { r = 15; g = 10; b = 90 + n * 450f; }
                                    else if (n < 0.55f) { r = (n - 0.25f) * 700f; g = 40; b = 180 - (n - 0.25f) * 400f; }
                                    else if (n < 0.82f) { r = 245; g = (n - 0.55f) * 850f; b = 20; }
                                    else { r = 255; g = 255; b = 210; }
                                }
                                else if (mode == 10) // X-Ray Negative
                                {
                                    float inv = 1f - n;
                                    r = inv * 130f; g = Clamp255(inv * 225f + 20f); b = Clamp255(inv * 255f + 35f);
                                }
                                else if (mode == 11) // Steampunk Brass
                                {
                                    r = Clamp255(gray * 1.12f + 22f); g = Clamp255(gray * 0.92f + 8f); b = Clamp255(gray * 0.65f);
                                    if (isEdge) { r = 42; g = 26; b = 14; }
                                }
                                else if (mode == 12) // Post-Apo Wasteland
                                {
                                    r = Clamp255(gray * 1.15f + 28f); g = Clamp255(gray * 0.95f + 14f); b = Clamp255(gray * 0.62f);
                                    BoostSaturation(ref r, ref g, ref b, 1.25f);
                                    if (isEdge) { r = 36; g = 22; b = 12; }
                                }
                                else if (mode == 13) // Risograph Navy + Coral
                                {
                                    if (gray < 95 || isEdge) { r = 24; g = 46; b = 118; }
                                    else if (gray < 185) { r = inDot ? 235 : 248; g = inDot ? 82 : 240; b = inDot ? 96 : 224; }
                                    else { r = 250; g = 244; b = 230; }
                                }
                                else // mode 14: Risograph Teal + Gold
                                {
                                    if (gray < 95 || isEdge) { r = 14; g = 98; b = 108; }
                                    else if (gray < 185) { r = inDot ? 242 : 250; g = inDot ? 185 : 245; b = inDot ? 45 : 228; }
                                    else { r = 252; g = 247; b = 232; }
                                }
                                break;

                            case 7: // WatercolorPastel: P1=whiteMix, P2=sat, P3=edgeKeep, P4=styleExtra
                                float wm = rec.P1;
                                r = Clamp255(r * (1f - wm) + 250f * wm);
                                g = Clamp255(g * (1f - wm) + 246f * wm);
                                b = Clamp255(b * (1f - wm) + 244f * wm);
                                BoostSaturation(ref r, ref g, ref b, rec.P2);
                                if (rec.P4 == 1) { r = Quantize(r, Math.Max(4, levels)); g = Quantize(g, Math.Max(4, levels)); b = Quantize(b, Math.Max(4, levels)); }
                                else if (rec.P4 == 2) { r = Clamp255(r + grain * 1.1f); g = Clamp255(g + grain * 1.1f); b = Clamp255(b + grain * 1.1f); }
                                if (isEdge)
                                {
                                    if (rec.P4 == 3) { r = 135; g = 62; b = 128; }
                                    else { r *= rec.P3; g *= rec.P3; b *= rec.P3; }
                                }
                                break;

                            case 8: // EngravingSketch: P1=paperVal, P2=inkVal, P3=mode
                                float eNorm = Math.Clamp((float)(edge * (1.15 + s.EdgeStrength)) / 255f, 0f, 1f);
                                int em = (int)rec.P3;
                                if (em == 3) // ColoringBook
                                {
                                    float line = (edge > edgeThresh * 0.85 && s.EdgeStrength > 0.05) ? 18f : 252f;
                                    r = g = b = line;
                                }
                                else if (em == 4) // TronGridNeon
                                {
                                    r = 10f + eNorm * 25f; g = 14f + eNorm * 210f; b = 28f + eNorm * 227f;
                                }
                                else if (em == 5) // Blue Ballpoint Pen
                                {
                                    float v = 248f - eNorm * 215f;
                                    if (gray < 105 && (x + y) % 5 == 0) v = Math.Min(v, 95f);
                                    r = v * 0.72f; g = v * 0.84f; b = Clamp255(v * 1.04f + 12f);
                                }
                                else if (em == 6) // BlueprintTech
                                {
                                    r = Clamp255(16f + eNorm * 235f); g = Clamp255(58f + eNorm * 195f); b = Clamp255(138f + eNorm * 115f);
                                }
                                else if (em == 7) // Chalkboard
                                {
                                    float cb = Math.Clamp(eNorm * 240f + grain * 0.7f, 0f, 255f);
                                    r = Clamp255(26f + cb * 0.88f); g = Clamp255(42f + cb * 0.84f); b = Clamp255(34f + cb * 0.84f);
                                }
                                else
                                {
                                    float v = rec.P1 - eNorm * (rec.P1 - rec.P2);
                                    if (em == 1 && gray < 100 && (x + y) % 5 == 0) v = Math.Min(v, 65f);
                                    if (em == 2) v = Clamp255(v + grain * 1.5f);
                                    r = v; g = v * 0.99f; b = v * 0.96f;
                                }
                                break;

                            case 9: // PixelRetro: P2=levels, P3=sat, P4=extra (1=scanlines, 2=gameboy)
                                if (rec.P4 == 2)
                                {
                                    if (gray < 64) { r = 15; g = 56; b = 15; }
                                    else if (gray < 128) { r = 48; g = 98; b = 48; }
                                    else if (gray < 192) { r = 139; g = 172; b = 15; }
                                    else { r = 155; g = 188; b = 15; }
                                }
                                else
                                {
                                    r = Quantize(r, Math.Max(3, (int)rec.P2));
                                    g = Quantize(g, Math.Max(3, (int)rec.P2));
                                    b = Quantize(b, Math.Max(3, (int)rec.P2));
                                    BoostSaturation(ref r, ref g, ref b, rec.P3);
                                    if (rec.P4 == 1 && y % 3 == 0) { r *= 0.88f; g *= 0.88f; b *= 0.90f; }
                                }
                                break;

                            case 10: // PopArtStencil: P1=sat, P2=levels, P3=halftone, P4=edgeMult
                                BoostSaturation(ref r, ref g, ref b, rec.P1);
                                int lv = Math.Max(3, (int)rec.P2);
                                r = Quantize(r, lv); g = Quantize(g, lv); b = Quantize(b, lv);
                                if (rec.P3 > 0.05 && gray < 190 && dotPattern < rec.P3 * 11.0) { r *= 0.74f; g *= 0.74f; b *= 0.74f; }
                                if (edge > edgeThresh * rec.P4 && s.EdgeStrength > 0.05) { r = 10; g = 10; b = 12; }
                                break;
                        }

                        if (levels == 0)
                        {
                            float bwFinal = 0.299f * r + 0.587f * g + 0.114f * b;
                            r = g = b = bwFinal;
                        }
                        row[x] = new Rgba32((byte)Clamp255(r), (byte)Clamp255(g), (byte)Clamp255(b), p.A);
                    }
                }
            });
        }

        private static float Quantize(float val, int levels)
        {
            if (levels >= 256) return val;
            if (levels <= 1) return val >= 128f ? 255f : 0f;
            float step = 255f / (levels - 1);
            return (float)(Math.Round(val / step) * step);
        }

        private static void BoostSaturation(ref float r, ref float g, ref float b, float factor)
        {
            float gray = 0.299f * r + 0.587f * g + 0.114f * b;
            r = Clamp255(gray + (r - gray) * factor);
            g = Clamp255(gray + (g - gray) * factor);
            b = Clamp255(gray + (b - gray) * factor);
        }

        private static float Clamp255(float v) => Math.Clamp(v, 0f, 255f);

        public static void SaveEpubArchive(List<byte[]> pngPages, string outPath, string title = "3xPik Comic")
        {
            if (pngPages.Count == 0) return;
            string safeTitle = System.Security.SecurityElement.Escape(string.IsNullOrWhiteSpace(title) ? "3xPik Comic" : title) ?? "3xPik Comic";
            string bookId = $"urn:uuid:{Guid.NewGuid()}";

            if (File.Exists(outPath)) File.Delete(outPath);
            using var zip = System.IO.Compression.ZipFile.Open(outPath, System.IO.Compression.ZipArchiveMode.Create);

            var mimeEntry = zip.CreateEntry("mimetype", System.IO.Compression.CompressionLevel.NoCompression);
            using (var sw = new StreamWriter(mimeEntry.Open(), new UTF8Encoding(false)))
                sw.Write("application/epub+zip");

            var contEntry = zip.CreateEntry("META-INF/container.xml", System.IO.Compression.CompressionLevel.Optimal);
            using (var sw = new StreamWriter(contEntry.Open(), new UTF8Encoding(false)))
            {
                sw.Write(@"<?xml version=""1.0"" encoding=""UTF-8""?>
<container version=""1.0"" xmlns=""urn:oasis:names:tc:opendocument:xmlns:container"">
  <rootfiles>
    <rootfile full-path=""OEBPS/content.opf"" media-type=""application/oebps-package+xml""/>
  </rootfiles>
</container>");
            }

            var manifestSb = new StringBuilder();
            var spineSb = new StringBuilder();
            var navSb = new StringBuilder();

            for (int i = 0; i < pngPages.Count; i++)
            {
                string imgName = $"images/page_{i + 1:D3}.png";
                string xhtmlName = $"page_{i + 1:D3}.xhtml";

                var imgEntry = zip.CreateEntry($"OEBPS/{imgName}", System.IO.Compression.CompressionLevel.Optimal);
                using (var es = imgEntry.Open())
                    es.Write(pngPages[i], 0, pngPages[i].Length);

                var pageEntry = zip.CreateEntry($"OEBPS/{xhtmlName}", System.IO.Compression.CompressionLevel.Optimal);
                using (var sw = new StreamWriter(pageEntry.Open(), new UTF8Encoding(false)))
                {
                    sw.Write($@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE html>
<html xmlns=""http://www.w3.org/1999/xhtml"">
<head><title>{safeTitle} - {i + 1}</title>
<style>html,body{{margin:0;padding:0;background:#111;height:100%;display:flex;align-items:center;justify-content:center;}} img{{max-width:100%;max-height:100%;object-fit:contain;}}</style>
</head>
<body><img src=""{imgName}"" alt=""Page {i + 1}""/></body>
</html>");
                }

                manifestSb.AppendLine($"    <item id=\"img_{i + 1:D3}\" href=\"{imgName}\" media-type=\"image/png\"/>");
                manifestSb.AppendLine($"    <item id=\"p_{i + 1:D3}\" href=\"{xhtmlName}\" media-type=\"application/xhtml+xml\"/>");
                spineSb.AppendLine($"    <itemref idref=\"p_{i + 1:D3}\"/>");
                navSb.AppendLine($"      <li><a href=\"{xhtmlName}\">Strona {i + 1}</a></li>");
            }

            var navEntry = zip.CreateEntry("OEBPS/nav.xhtml", System.IO.Compression.CompressionLevel.Optimal);
            using (var sw = new StreamWriter(navEntry.Open(), new UTF8Encoding(false)))
            {
                sw.Write($@"<?xml version=""1.0"" encoding=""UTF-8""?>
<!DOCTYPE html>
<html xmlns=""http://www.w3.org/1999/xhtml"" xmlns:epub=""http://www.idpf.org/2007/ops"">
<head><title>{safeTitle}</title></head>
<body><nav epub:type=""toc""><h1>{safeTitle}</h1><ol>
{navSb}</ol></nav></body>
</html>");
            }

            var opfEntry = zip.CreateEntry("OEBPS/content.opf", System.IO.Compression.CompressionLevel.Optimal);
            using (var sw = new StreamWriter(opfEntry.Open(), new UTF8Encoding(false)))
            {
                sw.Write($@"<?xml version=""1.0"" encoding=""UTF-8""?>
<package xmlns=""http://www.idpf.org/2007/opf"" version=""3.0"" unique-identifier=""BookId"">
  <metadata xmlns:dc=""http://purl.org/dc/elements/1.1/"">
    <dc:identifier id=""BookId"">{bookId}</dc:identifier>
    <dc:title>{safeTitle}</dc:title>
    <dc:creator>OGS 3xPik PRO</dc:creator>
    <dc:language>pl</dc:language>
    <meta property=""dcterms:modified"">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</meta>
  </metadata>
  <manifest>
    <item id=""nav"" href=""nav.xhtml"" media-type=""application/xhtml+xml"" properties=""nav""/>
{manifestSb}  </manifest>
  <spine>
{spineSb}  </spine>
</package>");
            }
        }

        public static (byte[] BgraPixels, int Width, int Height) AddPrintCropMarks(byte[] bgra, int w, int h, int marginPx = 42)
        {
            int nw = w + marginPx * 2;
            int nh = h + marginPx * 2;
            byte[] dst = new byte[nw * nh * 4];
            Array.Fill(dst, (byte)255);

            int srcStride = w * 4;
            int dstStride = nw * 4;
            for (int y = 0; y < h; y++)
            {
                Buffer.BlockCopy(bgra, y * srcStride, dst, (y + marginPx) * dstStride + marginPx * 4, srcStride);
            }

            void DrawLine(int x0, int y0, int x1, int y1)
            {
                int dx = Math.Sign(x1 - x0);
                int dy = Math.Sign(y1 - y0);
                int x = x0, y = y0;
                while (true)
                {
                    if (x >= 0 && x < nw && y >= 0 && y < nh)
                    {
                        int idx = y * dstStride + x * 4;
                        dst[idx] = 20; dst[idx + 1] = 20; dst[idx + 2] = 20; dst[idx + 3] = 255;
                    }
                    if (x == x1 && y == y1) break;
                    x += dx; y += dy;
                }
            }

            int m = marginPx;
            int len = Math.Max(14, marginPx - 12);
            DrawLine(m - len, m, m - 6, m); DrawLine(m, m - len, m, m - 6);
            DrawLine(m + w + 6, m, m + w + len, m); DrawLine(m + w, m - len, m + w, m - 6);
            DrawLine(m - len, m + h, m - 6, m + h); DrawLine(m, m + h + 6, m, m + h + len);
            DrawLine(m + w + 6, m + h, m + w + len, m + h); DrawLine(m + w, m + h + 6, m + w, m + h + len);

            return (dst, nw, nh);
        }
    }
}
