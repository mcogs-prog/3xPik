using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace Komiksownik
{
    public partial class MainWindow : Window
    {
        private class OverlayItemData
        {
            public bool IsSfx { get; set; }
            public bool IsSticker { get; set; }
            public string? StickerPath { get; set; }
            public string Type { get; set; } = "speech_left";
            public string Text { get; set; } = "";
            public string FontName { get; set; } = "Comic Sans MS";
            public double FontSize { get; set; } = 15.0;
            public double TailAngle { get; set; } = 125.0;
            public double OpacityPct { get; set; } = 100.0;
            public string? CustomBgHex { get; set; }
            public string? CustomFgHex { get; set; }
            public string FgHex { get; set; } = "#FFE600";
            public string BgHex { get; set; } = "#D92626";
            public double Angle { get; set; } = -7.0;
            public double Left { get; set; } = 60.0;
            public double Top { get; set; } = 60.0;
            public double Scale { get; set; } = 1.0;

            public OverlayItemData Clone() => (OverlayItemData)MemberwiseClone();
        }

        private class PanelQuad
        {
            public double X0 { get; set; }
            public double Y0 { get; set; }
            public double X1 { get; set; } = 1.0;
            public double Y1 { get; set; }
            public double X2 { get; set; } = 1.0;
            public double Y2 { get; set; } = 1.0;
            public double X3 { get; set; }
            public double Y3 { get; set; } = 1.0;
            public bool IsCustom { get; set; } = false;

            public PanelQuad Clone() => (PanelQuad)MemberwiseClone();

            public static PanelQuad FromRect(double l, double t, double r, double b, bool isCustom = false) => new()
            {
                X0 = l, Y0 = t,
                X1 = r, Y1 = t,
                X2 = r, Y2 = b,
                X3 = l, Y3 = b,
                IsCustom = isCustom
            };
        }

        private class SlotSnapshot
        {
            public PanelQuad? Quad { get; set; }
            public string? SourcePath { get; set; }
            public ComicSettings Settings { get; set; } = new();
            public double Zoom { get; set; } = 1.0;
            public double PanX { get; set; } = 0.0;
            public double PanY { get; set; } = 0.0;
            public double RotationAngle { get; set; } = 0.0;
            public bool FitContain { get; set; } = false;
            public bool FlipX { get; set; } = false;
            public bool HasSpeedLines { get; set; } = false;
            public bool HasVignette { get; set; } = false;

            public SlotSnapshot Clone() => new()
            {
                Quad = Quad?.Clone(),
                SourcePath = SourcePath,
                Settings = Settings.Clone(),
                Zoom = Zoom,
                PanX = PanX,
                PanY = PanY,
                RotationAngle = RotationAngle,
                FitContain = FitContain,
                FlipX = FlipX,
                HasSpeedLines = HasSpeedLines,
                HasVignette = HasVignette
            };
        }

        private class ComicPageData
        {
            public string LayoutTag { get; set; } = "V11_4Grid2x2";
            public double Gutter { get; set; } = 10.0;
            public string PageBgHex { get; set; } = "#FFFFFF";
            public double BorderThickness { get; set; } = 3.0;
            public string BorderColorHex { get; set; } = "#000000";
            public string BorderStyle { get; set; } = "solid";
            public string ScreentoneTag { get; set; } = "none";
            public string LutTag { get; set; } = "none";
            public bool ShowHeader { get; set; } = false;
            public string HeaderTitle { get; set; } = "ODCINEK 1 • NOWA PRZYGODA";
            public string? InkStrokesBase64 { get; set; }
            public List<SlotSnapshot> Slots { get; set; } = new();
            public List<OverlayItemData> Overlays { get; set; } = new();

            public ComicPageData Clone() => new()
            {
                LayoutTag = LayoutTag,
                Gutter = Gutter,
                PageBgHex = PageBgHex,
                BorderThickness = BorderThickness,
                BorderColorHex = BorderColorHex,
                BorderStyle = BorderStyle,
                ScreentoneTag = ScreentoneTag,
                LutTag = LutTag,
                ShowHeader = ShowHeader,
                HeaderTitle = HeaderTitle,
                InkStrokesBase64 = InkStrokesBase64,
                Slots = Slots.Select(s => s.Clone()).ToList(),
                Overlays = Overlays.Select(o => o.Clone()).ToList()
            };
        }

        private class ComicProjectFile
        {
            public string AppVersion { get; set; } = "3.1.0";
            public bool CoverMode { get; set; } = true;
            public int CurrentPageIndex { get; set; } = 0;
            public List<ComicPageData> Pages { get; set; } = new();
        }

        private class ComicPanelSlot
        {
            public PanelQuad Quad { get; set; } = new();
            public Grid HostGrid { get; set; } = null!;
            public Grid InnerGrid { get; set; } = null!;
            public Polygon BorderPolygon { get; set; } = null!;
            public Image ImageControl { get; set; } = null!;
            public Canvas FxCanvas { get; set; } = null!;
            public Border VignetteBorder { get; set; } = null!;
            public TextBlock Placeholder { get; set; } = null!;
            public Border SizeBadge { get; set; } = null!;
            public TextBlock SizeBadgeText { get; set; } = null!;
            public int ExportPixelW { get; set; }
            public int ExportPixelH { get; set; }
            public string AspectRatioLabel { get; set; } = "1:1";
            public ScaleTransform ScaleTr { get; set; } = new(1, 1);
            public RotateTransform RotateTr { get; set; } = new(0);
            public TranslateTransform TranslateTr { get; set; } = new(0, 0);

            public string? SourcePath { get; set; }
            public ComicSettings Settings { get; set; } = new();
            public double Zoom { get; set; } = 1.0;
            public double PanX { get; set; } = 0.0;
            public double PanY { get; set; } = 0.0;
            public double RotationAngle { get; set; } = 0.0;
            public bool FitContain { get; set; } = false;
            public bool FlipX { get; set; } = false;
            public bool HasSpeedLines { get; set; } = false;
            public bool HasVignette { get; set; } = false;

            public Stack<SlotSnapshot> UndoStack { get; } = new();

            public SlotSnapshot CreateSnapshot() => new()
            {
                Quad = Quad.Clone(),
                SourcePath = SourcePath,
                Settings = Settings.Clone(),
                Zoom = Zoom,
                PanX = PanX,
                PanY = PanY,
                RotationAngle = RotationAngle,
                FitContain = FitContain,
                FlipX = FlipX,
                HasSpeedLines = HasSpeedLines,
                HasVignette = HasVignette
            };

            public void UpdateTransform()
            {
                ScaleTr.ScaleX = FlipX ? -Zoom : Zoom;
                ScaleTr.ScaleY = Zoom;
                RotateTr.Angle = RotationAngle;
                TranslateTr.X = PanX;
                TranslateTr.Y = PanY;
                if (ImageControl != null)
                    ImageControl.Stretch = FitContain ? Stretch.Uniform : Stretch.UniformToFill;
            }

            public void RenderEffects()
            {
                VignetteBorder.Visibility = HasVignette ? Visibility.Visible : Visibility.Collapsed;
                FxCanvas.Children.Clear();
                if (!HasSpeedLines) return;

                double w = InnerGrid.ActualWidth > 10 ? InnerGrid.ActualWidth : 340;
                double h = InnerGrid.ActualHeight > 10 ? InnerGrid.ActualHeight : 440;
                double cx = w / 2.0;
                double cy = h / 2.0;
                double outerR = Math.Sqrt(cx * cx + cy * cy) + 20;
                double innerR = Math.Min(w, h) * 0.36;

                int rays = 48;
                for (int i = 0; i < rays; i++)
                {
                    double ang = (2.0 * Math.PI * i) / rays;
                    double r1 = innerR + (i % 3) * 18;
                    var line = new Line
                    {
                        X1 = cx + Math.Cos(ang) * r1,
                        Y1 = cy + Math.Sin(ang) * r1,
                        X2 = cx + Math.Cos(ang) * outerR,
                        Y2 = cy + Math.Sin(ang) * outerR,
                        Stroke = (i % 4 == 0) ? Brushes.White : Brushes.Black,
                        StrokeThickness = (i % 3 == 0) ? 2.6 : 1.4,
                        Opacity = 0.78
                    };
                    FxCanvas.Children.Add(line);
                }
            }
        }

        private readonly List<ComicPageData> _pages = new();
        private int _currentPageIndex = 0;
        private readonly List<ComicPanelSlot> _slots = new();
        private ComicPanelSlot? _selectedSlot;
        private bool _isDarkTheme = true;
        private bool _isEnglish = false;
        private string _langCode = "PL";
        private double _exportDpi = 192.0;
        private readonly Stack<ComicPageData> _pageUndoStack = new();
        private readonly Stack<ComicPageData> _pageRedoStack = new();

        private class UserAppSettings
        {
            public bool IsDarkTheme { get; set; } = true;
            public string LangCode { get; set; } = "PL";
            public double ExportDpi { get; set; } = 192.0;
            public bool CropMarks { get; set; } = false;
            public double WindowWidth { get; set; } = 1440;
            public double WindowHeight { get; set; } = 880;
        }
        private bool _isUiReady = false;
        private bool _suppressUiEvents = false;
        private readonly DispatcherTimer _sliderDebounceTimer = new() { Interval = TimeSpan.FromMilliseconds(180) };

        // Pan zdjęcia w kadrze oraz przesuwanie / edycja narożników pól kadrów
        private ComicPanelSlot? _panningSlot;
        private Point _panStartMouse;
        private double _panStartX;
        private double _panStartY;
        private bool _panDidMove;
        private bool _panSnapshotSaved;

        private ComicPanelSlot? _movingPanelSlot;
        private PanelQuad? _movingPanelStartQuad;
        private Point _movingPanelStartMouse;
        private readonly List<Ellipse> _cornerHandles = new();

        // Drag i edycja dymków, naklejek i SFX
        private FrameworkElement? _draggedElement;
        private FrameworkElement? _selectedOverlay;
        private Point _dragOffset;
        private string? _activeBubbleBgHex = null;
        private string? _activeBubbleFgHex = null;

        // Auto-Save timer (co 2 minuty)
        private readonly DispatcherTimer _autoSaveTimer = new() { Interval = TimeSpan.FromMinutes(2) };
        private static readonly string AppDataDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "3xPik");
        private static readonly string AutoSavePath = System.IO.Path.Combine(AppDataDir, "autosave.3xpik");
        private static readonly string SettingsPath = System.IO.Path.Combine(AppDataDir, "settings.json");
        private static readonly string StickersDir = System.IO.Path.Combine(AppDataDir, "Stickers");
        private static readonly string CapturedDir = System.IO.Path.Combine(AppDataDir, "Captured");

        public MainWindow()
        {
            InitializeComponent();
            var appIcon = ComicProcessor.LoadEmbeddedPngIcon("Komiksownik.icon.png");
            if (appIcon != null) Icon = appIcon;

            SecurityShield.Initialize();
            Directory.CreateDirectory(AppDataDir);
            Closing += (s, e) => SaveUserSettings();
            Directory.CreateDirectory(StickersDir);
            Directory.CreateDirectory(CapturedDir);

            PopulateFontList();
            PopulateStickersLibrary();
            PopulateSfxButtons();
            InitTabletStylus();

            _sliderDebounceTimer.Tick += (s, e) =>
            {
                _sliderDebounceTimer.Stop();
                if (ChkLivePreview.IsChecked == true)
                    ReprocessSelected(pushUndo: false);
            };

            _autoSaveTimer.Tick += (s, e) => PerformAutoSave();
            _autoSaveTimer.Start();

            _pages.Add(new ComicPageData { LayoutTag = "V11_4Grid2x2", Gutter = 10.0 });
            _currentPageIndex = 0;
            _isUiReady = true;
            LoadPageToEditor(0);

            LoadUserSettings();
            Dispatcher.BeginInvoke(new Action(CheckAutoSaveRecovery), DispatcherPriority.ApplicationIdle);
        }

        private void PopulateSfxButtons()
        {
            AddSfxPaletteButton("BAM!", "#FFE600", "#D92626");
            AddSfxPaletteButton("POW!", "#FFFFFF", "#E63900");
            AddSfxPaletteButton("WHAM!", "#FFE600", "#8E1616");
            AddSfxPaletteButton("SMASH!", "#FFFFFF", "#C81D25");
            AddSfxPaletteButton("CRASH!", "#00F5D4", "#5A189A");
            AddSfxPaletteButton("BANG!", "#FFD60A", "#141414");
            AddSfxPaletteButton("BOOM!", "#FFD400", "#B80C09");
            AddSfxPaletteButton("KAPOW!", "#FFE600", "#D00000");
            AddSfxPaletteButton("THWACK!", "#FFFFFF", "#FF5400");
            AddSfxPaletteButton("CRACK!", "#00F0FF", "#240046");
            AddSfxPaletteButton("PUNCH!", "#FFE600", "#9B2226");
            AddSfxPaletteButton("KICK!", "#FFFFFF", "#AE2012");
            AddSfxPaletteButton("SLAP!", "#FFE600", "#E85D04");
            AddSfxPaletteButton("BONK!", "#141414", "#FFD166");
            AddSfxPaletteButton("THUD!", "#FFFFFF", "#4A4E69");
            AddSfxPaletteButton("Biff!", "#FFE600", "#005F73");
            AddSfxPaletteButton("SOCK!", "#FFFFFF", "#BB3E03");
            AddSfxPaletteButton("WHACK!", "#FFE600", "#6A040F");
            AddSfxPaletteButton("CLASH!", "#00F5D4", "#3C096C");
            AddSfxPaletteButton("BASH!", "#FFFFFF", "#DC2F02");
            AddSfxPaletteButton("CRUNCH!", "#FFE600", "#7F4F24");
            AddSfxPaletteButton("SPLAT!", "#CCFF33", "#386641");
            AddSfxPaletteButton("SQUISH!", "#FFFFFF", "#6A994E");
            AddSfxPaletteButton("BOING!", "#141414", "#FFBE0B");
            AddSfxPaletteButton("OOF!", "#FFFFFF", "#3D5A80");
            AddSfxPaletteButton("ŁUP!", "#FFFFFF", "#E66400");
            AddSfxPaletteButton("TRACH!", "#00F0FF", "#7C2AE8");
            AddSfxPaletteButton("BUM!", "#FFD400", "#D90429");
            AddSfxPaletteButton("JEB!", "#FFE600", "#9D0208");
            AddSfxPaletteButton("PAC!", "#141414", "#FFD166");
            AddSfxPaletteButton("PLASK!", "#FFFFFF", "#0077B6");
            AddSfxPaletteButton("BACH!", "#FFE600", "#D62828");
            AddSfxPaletteButton("SZU!", "#FFFFFF", "#0096C7");
            AddSfxPaletteButton("ŚWIST!", "#00F5D4", "#1D3557");
            AddSfxPaletteButton("GRZMOT!", "#FFD60A", "#2B2D42");
            AddSfxPaletteButton("HUK!", "#FFE600", "#8D0801");
            AddSfxPaletteButton("BRZDĘK!", "#141414", "#F4A261");
            AddSfxPaletteButton("ZGRZYT!", "#FFCCD5", "#590D22");
            AddSfxPaletteButton("CHRUP!", "#FFE600", "#6F4E37");
            AddSfxPaletteButton("PLUSK!", "#FFFFFF", "#00B4D8");
            AddSfxPaletteButton("BULGOT!", "#CCFF33", "#006D77");
            AddSfxPaletteButton("SYK!", "#FFE600", "#2D6A4F");
            AddSfxPaletteButton("WRZASK!", "#FFFFFF", "#A4161A");
            AddSfxPaletteButton("CISZA...", "#E0E1DD", "#1B263B");
            AddSfxPaletteButton("TIK-TAK", "#141414", "#E9C46A");
            AddSfxPaletteButton("BZZZT!", "#141414", "#FFEE32");
            AddSfxPaletteButton("PYK!", "#FFFFFF", "#F72585");
            AddSfxPaletteButton("CIACH!", "#00F5D4", "#3A0CA3");
            AddSfxPaletteButton("DUP!", "#FFE600", "#7F5539");
            AddSfxPaletteButton("AUĆ!", "#FFFFFF", "#E63946");
            AddSfxPaletteButton("ZAP!", "#141414", "#FFE600");
            AddSfxPaletteButton("PEW!", "#FFFFFF", "#FF006E");
            AddSfxPaletteButton("PEW-PEW!", "#00F5D4", "#7209B7");
            AddSfxPaletteButton("BZZT!", "#FFE600", "#003566");
            AddSfxPaletteButton("VROOOM!", "#FFE600", "#D90429");
            AddSfxPaletteButton("WHOOSH!", "#FFFFFF", "#0077B6");
            AddSfxPaletteButton("ZOOM!", "#FFE600", "#3A0CA3");
            AddSfxPaletteButton("FLASH!", "#141414", "#FFF3B0");
            AddSfxPaletteButton("LASER!", "#FFCCD5", "#800F2F");
            AddSfxPaletteButton("HYPER!", "#00F5D4", "#240046");
            AddSfxPaletteButton("WARP!", "#FFE600", "#480CA8");
            AddSfxPaletteButton("GLITCH!", "#00FF9F", "#141414");
            AddSfxPaletteButton("ERROR!", "#FFFFFF", "#D00000");
            AddSfxPaletteButton("POWER!", "#FFE600", "#E85D04");
            AddSfxPaletteButton("MEGA!", "#FFFFFF", "#7209B7");
            AddSfxPaletteButton("ULTRA!", "#00F5D4", "#3F37C9");
            AddSfxPaletteButton("TURBO!", "#FFE600", "#F72585");
            AddSfxPaletteButton("NITRO!", "#FFFFFF", "#0096C7");
            AddSfxPaletteButton("BLAST!", "#FFE600", "#9D0208");
            AddSfxPaletteButton("KABOOM!", "#FFE600", "#D00000");
            AddSfxPaletteButton("FIZZ!", "#141414", "#9EF01A");
            AddSfxPaletteButton("SPARK!", "#141414", "#FFD60A");
            AddSfxPaletteButton("VOLT!", "#141414", "#00F5D4");
            AddSfxPaletteButton("SONIC!", "#FFFFFF", "#4361EE");
            AddSfxPaletteButton("BOOM-X!", "#FFD400", "#000000");
            AddSfxPaletteButton("WOW!", "#141414", "#FFD166");
            AddSfxPaletteButton("OMG!", "#FFFFFF", "#F72585");
            AddSfxPaletteButton("WTF?!", "#FFE600", "#7209B7");
            AddSfxPaletteButton("NOOO!", "#FFFFFF", "#6A040F");
            AddSfxPaletteButton("YES!", "#141414", "#80ED99");
            AddSfxPaletteButton("HAHA!", "#141414", "#FFBE0B");
            AddSfxPaletteButton("MUAHAHA!", "#FFCCD5", "#370617");
            AddSfxPaletteButton("GASP!", "#FFFFFF", "#4A4E69");
            AddSfxPaletteButton("GULP!", "#FFFFFF", "#277DA1");
            AddSfxPaletteButton("SIGH...", "#E0E1DD", "#415A77");
            AddSfxPaletteButton("ZZZ...", "#FFFFFF", "#3D405B");
            AddSfxPaletteButton("LOVE!", "#FFFFFF", "#FF4D6D");
            AddSfxPaletteButton("HEART!", "#FFE5EC", "#C9184A");
            AddSfxPaletteButton("KISS!", "#FFFFFF", "#FF758F");
            AddSfxPaletteButton("COOL!", "#00F5D4", "#1D3557");
            AddSfxPaletteButton("EPIC!", "#FFE600", "#5A189A");
            AddSfxPaletteButton("BOSS!", "#FFD400", "#141414");
            AddSfxPaletteButton("WIN!", "#141414", "#52B788");
            AddSfxPaletteButton("GAME OVER", "#FF4D6D", "#141414");
            AddSfxPaletteButton("LEVEL UP!", "#141414", "#00F5D4");
            AddSfxPaletteButton("CRITICAL!", "#FFE600", "#D90429");
            AddSfxPaletteButton("NANI?!", "#FFFFFF", "#E63946");
            AddSfxPaletteButton("SUGOI!", "#141414", "#FFBE0B");
            AddSfxPaletteButton("DOKI-DOKI", "#FFFFFF", "#FF4D6D");
            AddSfxPaletteButton("MENACING!", "#E0AAFF", "#240046");
        }

        private void AddSfxPaletteButton(string word, string fgHex, string bgHex)
        {
            var btn = new Button
            {
                Content = word,
                Width = 84,
                Height = 26,
                Padding = new Thickness(3, 1, 3, 1),
                Margin = new Thickness(2),
                FontSize = 10.5,
                FontWeight = FontWeights.Black,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgHex)),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(fgHex)),
                BorderBrush = Brushes.Black,
                Tag = $"{word}|{fgHex}|{bgHex}"
            };
            btn.Click += BtnAddSfx_Click;
            SfxWrapPanel.Children.Add(btn);
        }

        private ComicSettings GetCurrentUiSettings()
        {
            var tag = (CmbStyle.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "AmericanModern";
            Enum.TryParse<ComicStyle>(tag, out var style);
            return new ComicSettings
            {
                Style = style,
                EdgeStrength = SldEdge.Value,
                ColorLevels = (int)SldColors.Value,
                HalftoneAmount = SldHalftone.Value,
                Contrast = SldContrast.Value,
                Brightness = SldBrightness.Value
            };
        }

        private void SyncUiFromSlot(ComicPanelSlot slot)
        {
            _suppressUiEvents = true;
            try
            {
                SldZoom.Value = slot.Zoom;
                LblZoom.Text = $"Zoom zdjęcia w kadrze: {(int)(slot.Zoom * 100)}%";
                SldSlotRotate.Value = slot.RotationAngle;
                LblSlotRotate.Text = $"Obrót zdjęcia: {(int)Math.Round(slot.RotationAngle)}°";
                TglFitFill.IsChecked = !slot.FitContain;
                TglFitContain.IsChecked = slot.FitContain;
                TglFitFill.Background = new SolidColorBrush(!slot.FitContain ? Color.FromRgb(47, 111, 237) : Color.FromRgb(52, 56, 72));
                TglFitContain.Background = new SolidColorBrush(slot.FitContain ? Color.FromRgb(47, 111, 237) : Color.FromRgb(52, 56, 72));
                LblPanCoords.Text = $"Pozycja: X={(int)Math.Round(slot.PanX)}, Y={(int)Math.Round(slot.PanY)}";
                ChkSpeedLines.IsChecked = slot.HasSpeedLines;
                ChkVignette.IsChecked = slot.HasVignette;

                SldBrightness.Value = slot.Settings.Brightness;
                SldEdge.Value = slot.Settings.EdgeStrength;
                SldColors.Value = slot.Settings.ColorLevels;
                SldHalftone.Value = slot.Settings.HalftoneAmount;
                SldContrast.Value = slot.Settings.Contrast;

                int brPct = (int)Math.Round(SldBrightness.Value * 100);
                LblBrightness.Text = $"Jasność (Ściemnij / Rozjaśnij): {(brPct > 0 ? "+" : "")}{brPct}%";
                LblEdge.Text = $"Grubość konturu: {(int)(SldEdge.Value * 100)}%";
                LblColors.Text = FormatColorsLabel((int)SldColors.Value);
                LblHalftone.Text = $"Intensywność rastra: {(int)(SldHalftone.Value * 100)}%";
                LblContrast.Text = $"Kontrast: {(int)(SldContrast.Value * 100)}%";

                string targetTag = slot.Settings.Style.ToString();
                foreach (var item in CmbStyle.Items)
                {
                    if (item is ComboBoxItem cbi && cbi.Tag?.ToString() == targetTag)
                    {
                        CmbStyle.SelectedItem = cbi;
                        break;
                    }
                }
            }
            finally
            {
                _suppressUiEvents = false;
            }
        }

        private void BuildLayout(string layoutTag, bool preservePhotos = true)
        {
            var saved = preservePhotos
                ? _slots.Where(s => !string.IsNullOrEmpty(s.SourcePath)).Select(s => s.CreateSnapshot()).ToList()
                : new List<SlotSnapshot>();

            PanelsCanvas.Children.Clear();
            _cornerHandles.Clear();
            _slots.Clear();
            _selectedSlot = null;

            switch (layoutTag)
            {
                // === 12 UKŁADÓW UKOŚNYCH / DYNAMICZNYCH (C) ===
                case "D01_Top1Slanted3":
                    // Dokładnie układ ze zdjęcia: szeroki kadr na górze + 3 skośne kadry na dole!
                    ApplyQuadSpec(720, 960, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.49, X3=0.00, Y3=0.49 },
                        new PanelQuad { X0=0.00, Y0=0.49, X1=0.75, Y1=0.49, X2=0.63, Y2=0.71, X3=0.00, Y3=0.80 },
                        new PanelQuad { X0=0.00, Y0=0.80, X1=0.63, Y1=0.71, X2=0.54, Y2=1.00, X3=0.00, Y3=1.00 },
                        new PanelQuad { X0=0.75, Y0=0.49, X1=1.00, Y1=0.49, X2=1.00, Y2=1.00, X3=0.54, Y3=1.00 },
                    });
                    break;

                case "D02_Slant2V":
                    ApplyQuadSpec(720, 960, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=0.58, Y1=0.00, X2=0.42, Y2=1.00, X3=0.00, Y3=1.00 },
                        new PanelQuad { X0=0.58, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=1.00, X3=0.42, Y3=1.00 },
                    });
                    break;

                case "D03_Slant2H":
                    ApplyQuadSpec(720, 960, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.44, X3=0.00, Y3=0.56 },
                        new PanelQuad { X0=0.00, Y0=0.56, X1=1.00, Y1=0.44, X2=1.00, Y2=1.00, X3=0.00, Y3=1.00 },
                    });
                    break;

                case "D04_Wedge3":
                    ApplyQuadSpec(720, 960, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.36, X3=0.00, Y3=0.48 },
                        new PanelQuad { X0=0.00, Y0=0.48, X1=0.56, Y1=0.41, X2=0.44, Y2=1.00, X3=0.00, Y3=1.00 },
                        new PanelQuad { X0=0.56, Y0=0.41, X1=1.00, Y1=0.36, X2=1.00, Y2=1.00, X3=0.44, Y3=1.00 },
                    });
                    break;

                case "D05_MangaSlant4":
                    ApplyQuadSpec(720, 960, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.28, X3=0.00, Y3=0.35 },
                        new PanelQuad { X0=0.00, Y0=0.35, X1=0.55, Y1=0.31, X2=0.45, Y2=0.68, X3=0.00, Y3=0.64 },
                        new PanelQuad { X0=0.55, Y0=0.31, X1=1.00, Y1=0.28, X2=1.00, Y2=0.72, X3=0.45, Y3=0.68 },
                        new PanelQuad { X0=0.00, Y0=0.64, X1=1.00, Y1=0.72, X2=1.00, Y2=1.00, X3=0.00, Y3=1.00 },
                    });
                    break;

                case "D06_Left1Slant2":
                    ApplyQuadSpec(720, 960, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=0.56, Y1=0.00, X2=0.44, Y2=1.00, X3=0.00, Y3=1.00 },
                        new PanelQuad { X0=0.56, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.54, X3=0.495, Y3=0.46 },
                        new PanelQuad { X0=0.495, Y0=0.46, X1=1.00, Y1=0.54, X2=1.00, Y2=1.00, X3=0.44, Y3=1.00 },
                    });
                    break;

                case "D07_ActionSlant5":
                    ApplyQuadSpec(720, 960, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=0.62, Y1=0.00, X2=0.48, Y2=0.34, X3=0.00, Y3=0.38 },
                        new PanelQuad { X0=0.62, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.30, X3=0.48, Y3=0.34 },
                        new PanelQuad { X0=0.00, Y0=0.38, X1=1.00, Y1=0.30, X2=1.00, Y2=0.64, X3=0.00, Y3=0.70 },
                        new PanelQuad { X0=0.00, Y0=0.70, X1=0.46, Y1=0.67, X2=0.56, Y2=1.00, X3=0.00, Y3=1.00 },
                        new PanelQuad { X0=0.46, Y0=0.67, X1=1.00, Y1=0.64, X2=1.00, Y2=1.00, X3=0.56, Y3=1.00 },
                    });
                    break;

                case "D08_Wide2Top3Slant":
                    ApplyQuadSpec(960, 680, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=0.54, Y1=0.00, X2=0.46, Y2=0.48, X3=0.00, Y3=0.48 },
                        new PanelQuad { X0=0.54, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.48, X3=0.46, Y3=0.48 },
                        new PanelQuad { X0=0.00, Y0=0.48, X1=0.36, Y1=0.48, X2=0.28, Y2=1.00, X3=0.00, Y3=1.00 },
                        new PanelQuad { X0=0.36, Y0=0.48, X1=0.70, Y1=0.48, X2=0.64, Y2=1.00, X3=0.28, Y3=1.00 },
                        new PanelQuad { X0=0.70, Y0=0.48, X1=1.00, Y1=0.48, X2=1.00, Y2=1.00, X3=0.64, Y3=1.00 },
                    });
                    break;

                case "D09_DiamondCenter5":
                    ApplyQuadSpec(720, 960, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=0.50, Y1=0.00, X2=0.34, Y2=0.36, X3=0.00, Y3=0.50 },
                        new PanelQuad { X0=0.50, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.50, X3=0.66, Y3=0.36 },
                        new PanelQuad { X0=0.50, Y0=0.24, X1=0.78, Y1=0.50, X2=0.50, Y2=0.76, X3=0.22, Y3=0.50 },
                        new PanelQuad { X0=0.00, Y0=0.50, X1=0.34, Y1=0.64, X2=0.50, Y2=1.00, X3=0.00, Y3=1.00 },
                        new PanelQuad { X0=0.66, Y0=0.64, X1=1.00, Y1=0.50, X2=1.00, Y2=1.00, X3=0.50, Y3=1.00 },
                    });
                    break;

                case "D10_SlantGrid6":
                    ApplyQuadSpec(720, 980, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=0.55, Y1=0.00, X2=0.48, Y2=0.32, X3=0.00, Y3=0.35 },
                        new PanelQuad { X0=0.55, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.29, X3=0.48, Y3=0.32 },
                        new PanelQuad { X0=0.00, Y0=0.35, X1=0.48, Y1=0.32, X2=0.54, Y2=0.66, X3=0.00, Y3=0.63 },
                        new PanelQuad { X0=0.48, Y0=0.32, X1=1.00, Y1=0.29, X2=1.00, Y2=0.69, X3=0.54, Y3=0.66 },
                        new PanelQuad { X0=0.00, Y0=0.63, X1=0.54, Y1=0.66, X2=0.46, Y2=1.00, X3=0.00, Y3=1.00 },
                        new PanelQuad { X0=0.54, Y0=0.66, X1=1.00, Y1=0.69, X2=1.00, Y2=1.00, X3=0.46, Y3=1.00 },
                    });
                    break;

                case "D11_WebtoonSlant3":
                    ApplyQuadSpec(560, 1120, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.30, X3=0.00, Y3=0.37 },
                        new PanelQuad { X0=0.00, Y0=0.37, X1=1.00, Y1=0.30, X2=1.00, Y2=0.68, X3=0.00, Y3=0.61 },
                        new PanelQuad { X0=0.00, Y0=0.61, X1=1.00, Y1=0.68, X2=1.00, Y2=1.00, X3=0.00, Y3=1.00 },
                    });
                    break;

                case "D12_FinaleSlant7":
                    ApplyQuadSpec(720, 1020, new[]
                    {
                        new PanelQuad { X0=0.00, Y0=0.00, X1=1.00, Y1=0.00, X2=1.00, Y2=0.24, X3=0.00, Y3=0.28 },
                        new PanelQuad { X0=0.00, Y0=0.28, X1=0.54, Y1=0.26, X2=0.46, Y2=0.52, X3=0.00, Y3=0.50 },
                        new PanelQuad { X0=0.54, Y0=0.26, X1=1.00, Y1=0.24, X2=1.00, Y2=0.54, X3=0.46, Y3=0.52 },
                        new PanelQuad { X0=0.00, Y0=0.50, X1=0.46, Y1=0.52, X2=0.36, Y2=0.76, X3=0.00, Y3=0.78 },
                        new PanelQuad { X0=0.46, Y0=0.52, X1=1.00, Y1=0.54, X2=1.00, Y2=0.74, X3=0.36, Y3=0.76 },
                        new PanelQuad { X0=0.00, Y0=0.78, X1=0.60, Y1=0.75, X2=0.50, Y2=1.00, X3=0.00, Y3=1.00 },
                        new PanelQuad { X0=0.60, Y0=0.75, X1=1.00, Y1=0.74, X2=1.00, Y2=1.00, X3=0.50, Y3=1.00 },
                    });
                    break;

                // === 26 UKŁADÓW POZIOMYCH (A) ===
                case "H01_1Panel": ApplyGridSpec(960, 640, new[] { 1d }, new[] { 1d }, new[] { (0,0,1,1) }); break;
                case "H02_2SplitV": ApplyGridSpec(960, 600, new[] { 1d }, new[] { 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1) }); break;
                case "H03_2WideLeft": ApplyGridSpec(960, 600, new[] { 1d }, new[] { 1.85d, 1d }, new[] { (0,0,1,1), (0,1,1,1) }); break;
                case "H04_2WideRight": ApplyGridSpec(960, 600, new[] { 1d }, new[] { 1d, 1.85d }, new[] { (0,0,1,1), (0,1,1,1) }); break;
                case "H05_2TopBottom": ApplyGridSpec(960, 640, new[] { 1d, 1d }, new[] { 1d }, new[] { (0,0,1,1), (1,0,1,1) }); break;
                case "H06_3StripEqual": ApplyGridSpec(1020, 420, new[] { 1d }, new[] { 1d, 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (0,2,1,1) }); break;
                case "H07_3CenterHero": ApplyGridSpec(1020, 440, new[] { 1d }, new[] { 1d, 1.8d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (0,2,1,1) }); break;
                case "H08_3LeftBig2Right": ApplyGridSpec(960, 640, new[] { 1d, 1d }, new[] { 1.4d, 1d }, new[] { (0,0,2,1), (0,1,1,1), (1,1,1,1) }); break;
                case "H09_3RightBig2Left": ApplyGridSpec(960, 640, new[] { 1d, 1d }, new[] { 1d, 1.4d }, new[] { (0,0,1,1), (1,0,1,1), (0,1,2,1) }); break;
                case "H10_3TopWide2Bot": ApplyGridSpec(960, 660, new[] { 1.2d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,2), (1,0,1,1), (1,1,1,1) }); break;
                case "H11_3Top2BotWide": ApplyGridSpec(960, 660, new[] { 1d, 1.2d }, new[] { 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (1,0,1,2) }); break;
                case "H12_4Grid2x2": ApplyGridSpec(960, 680, new[] { 1d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (1,0,1,1), (1,1,1,1) }); break;
                case "H13_4Strip1x4": ApplyGridSpec(1080, 380, new[] { 1d }, new[] { 1d, 1d, 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (0,2,1,1), (0,3,1,1) }); break;
                case "H14_4Asym2x2": ApplyGridSpec(960, 680, new[] { 1.25d, 1d }, new[] { 1.35d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (1,0,1,1), (1,1,1,1) }); break;
                case "H15_4LeftBig3Right": ApplyGridSpec(960, 680, new[] { 1d, 1d, 1d }, new[] { 1.6d, 1d }, new[] { (0,0,3,1), (0,1,1,1), (1,1,1,1), (2,1,1,1) }); break;
                case "H16_4TopWide3Bot": ApplyGridSpec(960, 680, new[] { 1.25d, 1d }, new[] { 1d, 1d, 1d }, new[] { (0,0,1,3), (1,0,1,1), (1,1,1,1), (1,2,1,1) }); break;
                case "H17_5TwoTopThreeBot": ApplyGridSpec(960, 680, new[] { 1d, 1d }, new[] { 1d, 1d, 1d, 1d, 1d, 1d }, new[] { (0,0,1,3), (0,3,1,3), (1,0,1,2), (1,2,1,2), (1,4,1,2) }); break;
                case "H18_5ThreeTopTwoBot": ApplyGridSpec(960, 680, new[] { 1d, 1d }, new[] { 1d, 1d, 1d, 1d, 1d, 1d }, new[] { (0,0,1,2), (0,2,1,2), (0,4,1,2), (1,0,1,3), (1,3,1,3) }); break;
                case "H19_5CenterFocus": ApplyGridSpec(980, 680, new[] { 1d, 1d }, new[] { 1d, 1.6d, 1d }, new[] { (0,0,1,1), (1,0,1,1), (0,1,2,1), (0,2,1,1), (1,2,1,1) }); break;
                case "H20_5CrossMosaic": ApplyGridSpec(960, 680, new[] { 1d, 1d }, new[] { 1.2d, 1d, 1d }, new[] { (0,0,2,1), (0,1,1,1), (0,2,1,1), (1,1,1,1), (1,2,1,1) }); break;
                case "H21_6Grid3x2": ApplyGridSpec(980, 680, new[] { 1d, 1d }, new[] { 1d, 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (0,2,1,1), (1,0,1,1), (1,1,1,1), (1,2,1,1) }); break;
                case "H22_6CinemaWidescreen": ApplyGridSpec(1040, 585, new[] { 1d, 1d }, new[] { 1.3d, 1d, 1.3d }, new[] { (0,0,1,1), (0,1,1,1), (0,2,1,1), (1,0,1,1), (1,1,1,1), (1,2,1,1) }); break;
                case "H23_6TopPanorama5": ApplyGridSpec(980, 700, new[] { 1.15d, 1d, 1d }, new[] { 1d, 1d, 1d, 1d, 1d, 1d }, new[] { (0,0,1,6), (1,0,1,3), (1,3,1,3), (2,0,1,2), (2,2,1,2), (2,4,1,2) }); break;
                case "H24_7ActionSpread": ApplyGridSpec(1020, 680, new[] { 1d, 1d }, new[] { 1d, 1d, 1d, 1d }, new[] { (0,0,2,1), (0,1,1,1), (0,2,1,1), (0,3,1,1), (1,1,1,1), (1,2,1,1), (1,3,1,1) }); break;
                case "H25_8Grid4x2": ApplyGridSpec(1040, 660, new[] { 1d, 1d }, new[] { 1d, 1d, 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (0,2,1,1), (0,3,1,1), (1,0,1,1), (1,1,1,1), (1,2,1,1), (1,3,1,1) }); break;
                case "H26_9Grid3x3Wide": ApplyGridSpec(990, 720, new[] { 1d, 1d, 1d }, new[] { 1d, 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (0,2,1,1), (1,0,1,1), (1,1,1,1), (1,2,1,1), (2,0,1,1), (2,1,1,1), (2,2,1,1) }); break;

                // === 26 UKŁADÓW PIONOWYCH (B) ===
                case "V01_1Cover": ApplyGridSpec(700, 980, new[] { 1d }, new[] { 1d }, new[] { (0,0,1,1) }); break;
                case "V02_2TopBotEqual": ApplyGridSpec(700, 980, new[] { 1d, 1d }, new[] { 1d }, new[] { (0,0,1,1), (1,0,1,1) }); break;
                case "V03_2TopHeroBot": ApplyGridSpec(700, 980, new[] { 1.85d, 1d }, new[] { 1d }, new[] { (0,0,1,1), (1,0,1,1) }); break;
                case "V04_2TopBotHero": ApplyGridSpec(700, 980, new[] { 1d, 1.85d }, new[] { 1d }, new[] { (0,0,1,1), (1,0,1,1) }); break;
                case "V05_2VerticalSplit": ApplyGridSpec(700, 980, new[] { 1d }, new[] { 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1) }); break;
                case "V06_3WebtoonEqual": ApplyGridSpec(560, 1120, new[] { 1d, 1d, 1d }, new[] { 1d }, new[] { (0,0,1,1), (1,0,1,1), (2,0,1,1) }); break;
                case "V07_3TopBig2Bot": ApplyGridSpec(700, 980, new[] { 1.3d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,2), (1,0,1,1), (1,1,1,1) }); break;
                case "V08_3Top2BotBig": ApplyGridSpec(700, 980, new[] { 1d, 1.3d }, new[] { 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (1,0,1,2) }); break;
                case "V09_3LeftTall2Right": ApplyGridSpec(700, 980, new[] { 1d, 1d }, new[] { 1.15d, 1d }, new[] { (0,0,2,1), (0,1,1,1), (1,1,1,1) }); break;
                case "V10_3RightTall2Left": ApplyGridSpec(700, 980, new[] { 1d, 1d }, new[] { 1d, 1.15d }, new[] { (0,0,1,1), (1,0,1,1), (0,1,2,1) }); break;
                case "V11_4Grid2x2": ApplyGridSpec(720, 960, new[] { 1d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (1,0,1,1), (1,1,1,1) }); break;
                case "V12_4WebtoonStrip": ApplyGridSpec(540, 1200, new[] { 1d, 1d, 1d, 1d }, new[] { 1d }, new[] { (0,0,1,1), (1,0,1,1), (2,0,1,1), (3,0,1,1) }); break;
                case "V13_4Top1Mid2Bot1": ApplyGridSpec(700, 1000, new[] { 1d, 1.1d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,2), (1,0,1,1), (1,1,1,1), (2,0,1,2) }); break;
                case "V14_4TopWide3Bot": ApplyGridSpec(700, 980, new[] { 1.3d, 1d }, new[] { 1d, 1d, 1d }, new[] { (0,0,1,3), (1,0,1,1), (1,1,1,1), (1,2,1,1) }); break;
                case "V15_4AsymDynamic": ApplyGridSpec(720, 980, new[] { 1.35d, 1d }, new[] { 1.3d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (1,0,1,1), (1,1,1,1) }); break;
                case "V16_5TopBig4Grid": ApplyGridSpec(700, 1000, new[] { 1.25d, 1d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,2), (1,0,1,1), (1,1,1,1), (2,0,1,1), (2,1,1,1) }); break;
                case "V17_5FourGrid1Bot": ApplyGridSpec(700, 1000, new[] { 1d, 1d, 1.25d }, new[] { 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (1,0,1,1), (1,1,1,1), (2,0,1,2) }); break;
                case "V18_5MangaDynamic": ApplyGridSpec(700, 1000, new[] { 1d, 1.15d, 1d }, new[] { 1.2d, 1d }, new[] { (0,0,1,2), (1,0,1,1), (1,1,1,1), (2,0,1,1), (2,1,1,1) }); break;
                case "V19_5TwoTopThreeBot": ApplyGridSpec(700, 980, new[] { 1.1d, 1d }, new[] { 1d, 1d, 1d, 1d, 1d, 1d }, new[] { (0,0,1,3), (0,3,1,3), (1,0,1,2), (1,2,1,2), (1,4,1,2) }); break;
                case "V20_6Grid2x3": ApplyGridSpec(700, 1000, new[] { 1d, 1d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (1,0,1,1), (1,1,1,1), (2,0,1,1), (2,1,1,1) }); break;
                case "V21_6MangaSplit": ApplyGridSpec(700, 1020, new[] { 1d, 1d, 1d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,2), (1,0,1,1), (1,1,1,1), (2,0,1,2), (3,0,1,1), (3,1,1,1) }); break;
                case "V22_6CenterHero": ApplyGridSpec(700, 1020, new[] { 0.9d, 1.4d, 0.9d }, new[] { 1d, 1d, 1d, 1d, 1d, 1d }, new[] { (0,0,1,3), (0,3,1,3), (1,0,1,6), (2,0,1,2), (2,2,1,2), (2,4,1,2) }); break;
                case "V23_7ComicPage": ApplyGridSpec(700, 1020, new[] { 1d, 1d, 1d }, new[] { 1d, 1d, 1d, 1d, 1d, 1d }, new[] { (0,0,1,3), (0,3,1,3), (1,0,1,2), (1,2,1,2), (1,4,1,2), (2,0,1,3), (2,3,1,3) }); break;
                case "V24_8Grid2x4": ApplyGridSpec(680, 1060, new[] { 1d, 1d, 1d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (1,0,1,1), (1,1,1,1), (2,0,1,1), (2,1,1,1), (3,0,1,1), (3,1,1,1) }); break;
                case "V25_9Watchmen3x3": ApplyGridSpec(720, 1020, new[] { 1d, 1d, 1d }, new[] { 1d, 1d, 1d }, new[] { (0,0,1,1), (0,1,1,1), (0,2,1,1), (1,0,1,1), (1,1,1,1), (1,2,1,1), (2,0,1,1), (2,1,1,1), (2,2,1,1) }); break;
                case "V26_10ActionFinale": ApplyGridSpec(720, 1050, new[] { 1d, 1d, 1d, 1d }, new[] { 1d, 1d, 1d }, new[] { (0,0,1,3), (1,0,1,1), (1,1,1,1), (1,2,1,1), (2,0,1,1), (2,1,1,1), (2,2,1,1), (3,0,1,1), (3,1,1,1), (3,2,1,1) }); break;
                default:
                    ApplyGridSpec(720, 960, new[] { 1d, 1d }, new[] { 1d, 1d }, new[] { (0,0,1,1),(0,1,1,1),(1,0,1,1),(1,1,1,1) });
                    break;
            }

            int restoreCount = Math.Min(saved.Count, _slots.Count);
            for (int i = 0; i < restoreCount; i++)
            {
                var snap = saved[i];
                snap.Quad = _slots[i].Quad.Clone(); // Zachowujemy kształt kadru nowego układu!
                RestoreSnapshotToSlot(_slots[i], snap, pushUndo: false);
            }

            if (_slots.Count > 0) SelectSlot(_slots[0]);
            UpdateGutters();
        }

        private void ApplyQuadSpec(double width, double height, PanelQuad[] quads)
        {
            ExportSurface.Width = width;
            ExportSurface.Height = height;
            foreach (var q in quads)
                AddSlotWithQuad(q.Clone());
        }

        private void ApplyGridSpec(double width, double height, double[] rowWeights, double[] colWeights, (int r, int c, int rs, int cs)[] cells)
        {
            ExportSurface.Width = width;
            ExportSurface.Height = height;

            double totalR = rowWeights.Sum();
            double totalC = colWeights.Sum();

            double[] rStarts = new double[rowWeights.Length + 1];
            double accR = 0;
            for (int i = 0; i < rowWeights.Length; i++)
            {
                rStarts[i] = accR / totalR;
                accR += rowWeights[i];
            }
            rStarts[rowWeights.Length] = 1.0;

            double[] cStarts = new double[colWeights.Length + 1];
            double accC = 0;
            for (int i = 0; i < colWeights.Length; i++)
            {
                cStarts[i] = accC / totalC;
                accC += colWeights[i];
            }
            cStarts[colWeights.Length] = 1.0;

            foreach (var (r, c, rs, cs) in cells)
            {
                var q = PanelQuad.FromRect(cStarts[c], rStarts[r], cStarts[c + cs], rStarts[r + rs]);
                AddSlotWithQuad(q);
            }
        }

        private void PanelsCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateGutters();

        private void AddSlotWithQuad(PanelQuad quad)
        {
            var scaleTr = new ScaleTransform(1, 1);
            var rotTr = new RotateTransform(0);
            var transTr = new TranslateTransform(0, 0);
            var group = new TransformGroup();
            group.Children.Add(scaleTr);
            group.Children.Add(rotTr);
            group.Children.Add(transTr);

            var img = new Image
            {
                Stretch = Stretch.UniformToFill,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = group
            };

            var placeholder = new TextBlock
            {
                Text = $"KADR {_slots.Count + 1}\n(Kliknij lub upuść zdjęcie)",
                Foreground = new SolidColorBrush(Color.FromRgb(120, 125, 140)),
                FontWeight = FontWeights.SemiBold,
                FontSize = 12,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var fxCanvas = new Canvas { IsHitTestVisible = false };
            var vigBrush = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.5, 0.5),
                Center = new Point(0.5, 0.5),
                RadiusX = 0.55,
                RadiusY = 0.55
            };
            vigBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.55));
            vigBrush.GradientStops.Add(new GradientStop(Color.FromArgb(185, 0, 0, 0), 1.0));
            var vigBorder = new Border
            {
                Background = vigBrush,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };

            var innerGrid = new Grid
            {
                ClipToBounds = true,
                Background = new SolidColorBrush(Color.FromRgb(242, 243, 247)),
                AllowDrop = true,
                Cursor = Cursors.Hand
            };
            innerGrid.Children.Add(placeholder);
            innerGrid.Children.Add(img);
            innerGrid.Children.Add(fxCanvas);
            innerGrid.Children.Add(vigBorder);

            var borderPoly = new Polygon
            {
                Stroke = Brushes.Black,
                StrokeThickness = 3.0,
                StrokeLineJoin = PenLineJoin.Miter,
                Fill = Brushes.Transparent,
                IsHitTestVisible = false
            };

            var sizeBadgeText = new TextBlock
            {
                Text = "K1",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(124, 232, 255))
            };
            var sizeBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(215, 20, 21, 26)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(180, 124, 232, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 2, 5, 2),
                Margin = new Thickness(6),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false,
                Child = sizeBadgeText
            };

            var hostGrid = new Grid();
            hostGrid.Children.Add(innerGrid);
            hostGrid.Children.Add(borderPoly);
            hostGrid.Children.Add(sizeBadge);

            var slot = new ComicPanelSlot
            {
                Quad = quad,
                HostGrid = hostGrid,
                InnerGrid = innerGrid,
                BorderPolygon = borderPoly,
                ImageControl = img,
                FxCanvas = fxCanvas,
                VignetteBorder = vigBorder,
                Placeholder = placeholder,
                SizeBadge = sizeBadge,
                SizeBadgeText = sizeBadgeText,
                ScaleTr = scaleTr,
                RotateTr = rotTr,
                TranslateTr = transTr,
                Settings = GetCurrentUiSettings()
            };
            innerGrid.SizeChanged += (s, e) => slot.RenderEffects();

            // Obsługa myszy: w trybie Edycji Pól przesuwa całe pole kadru; w trybie normalnym przesuwa zdjęcie lub otwiera plik!
            innerGrid.MouseLeftButtonDown += (s, e) =>
            {
                _selectedOverlay = null;
                SelectSlot(slot);

                if (TglEditPanels.IsChecked == true)
                {
                    _movingPanelSlot = slot;
                    _movingPanelStartQuad = slot.Quad.Clone();
                    _movingPanelStartMouse = e.GetPosition(PanelsCanvas);
                    innerGrid.CaptureMouse();
                    e.Handled = true;
                    return;
                }

                if (e.ClickCount == 2)
                {
                    LoadPhotoIntoSlot(slot);
                    e.Handled = true;
                    return;
                }
                _panningSlot = slot;
                _panStartMouse = e.GetPosition(innerGrid);
                _panStartX = slot.PanX;
                _panStartY = slot.PanY;
                _panDidMove = false;
                _panSnapshotSaved = false;
                innerGrid.CaptureMouse();
                e.Handled = true;
            };

            innerGrid.MouseRightButtonDown += (s, e) =>
            {
                _selectedOverlay = null;
                SelectSlot(slot);
                if (!string.IsNullOrEmpty(slot.SourcePath))
                {
                    _panningSlot = slot;
                    _panStartMouse = e.GetPosition(innerGrid);
                    _panStartX = slot.PanX;
                    _panStartY = slot.PanY;
                    _panDidMove = false;
                    _panSnapshotSaved = false;
                    innerGrid.CaptureMouse();
                    e.Handled = true;
                }
            };

            innerGrid.MouseMove += (s, e) =>
            {
                if (_movingPanelSlot == slot && innerGrid.IsMouseCaptured && _movingPanelStartQuad != null)
                {
                    double cw = Math.Max(100, PanelsCanvas.ActualWidth > 10 ? PanelsCanvas.ActualWidth : ExportSurface.Width);
                    double ch = Math.Max(100, PanelsCanvas.ActualHeight > 10 ? PanelsCanvas.ActualHeight : ExportSurface.Height);
                    var pos = e.GetPosition(PanelsCanvas);
                    double dx = (pos.X - _movingPanelStartMouse.X) / cw;
                    double dy = (pos.Y - _movingPanelStartMouse.Y) / ch;

                    slot.Quad.X0 = _movingPanelStartQuad.X0 + dx;
                    slot.Quad.Y0 = _movingPanelStartQuad.Y0 + dy;
                    slot.Quad.X1 = _movingPanelStartQuad.X1 + dx;
                    slot.Quad.Y1 = _movingPanelStartQuad.Y1 + dy;
                    slot.Quad.X2 = _movingPanelStartQuad.X2 + dx;
                    slot.Quad.Y2 = _movingPanelStartQuad.Y2 + dy;
                    slot.Quad.X3 = _movingPanelStartQuad.X3 + dx;
                    slot.Quad.Y3 = _movingPanelStartQuad.Y3 + dy;
                    UpdateGutters();
                    return;
                }

                if (_panningSlot == slot && innerGrid.IsMouseCaptured && !string.IsNullOrEmpty(slot.SourcePath))
                {
                    var pos = e.GetPosition(innerGrid);
                    double dx = pos.X - _panStartMouse.X;
                    double dy = pos.Y - _panStartMouse.Y;
                    if (Math.Abs(dx) > 2 || Math.Abs(dy) > 2)
                    {
                        if (!_panSnapshotSaved)
                        {
                            slot.UndoStack.Push(slot.CreateSnapshot());
                            _panSnapshotSaved = true;
                        }
                        _panDidMove = true;
                        innerGrid.Cursor = Cursors.SizeAll;
                        slot.PanX = _panStartX + dx;
                        slot.PanY = _panStartY + dy;
                        slot.UpdateTransform();
                        LblPanCoords.Text = $"Pozycja: X={(int)Math.Round(slot.PanX)}, Y={(int)Math.Round(slot.PanY)}";
                    }
                }
            };

            innerGrid.MouseLeftButtonUp += (s, e) =>
            {
                if (_movingPanelSlot == slot)
                {
                    innerGrid.ReleaseMouseCapture();
                    _movingPanelSlot = null;
                    _movingPanelStartQuad = null;
                    return;
                }

                bool wasEmptyClick = (_panningSlot == slot && !_panDidMove && string.IsNullOrEmpty(slot.SourcePath));
                ReleasePan(innerGrid, slot);
                if (wasEmptyClick)
                {
                    LoadPhotoIntoSlot(slot);
                }
            };
            innerGrid.MouseRightButtonUp += (s, e) => ReleasePan(innerGrid, slot);

            innerGrid.MouseWheel += (s, e) =>
            {
                if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) return;
                if (string.IsNullOrEmpty(slot.SourcePath)) return;
                SelectSlot(slot);
                double delta = e.Delta > 0 ? 0.1 : -0.1;
                slot.Zoom = Math.Clamp(slot.Zoom + delta, 0.25, 3.5);
                slot.UpdateTransform();
                SyncUiFromSlot(slot);
                e.Handled = true;
            };

            innerGrid.Drop += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    if (files.Length > 0)
                    {
                        SelectSlot(slot);
                        ApplyPhotoToSlot(slot, files[0]);
                    }
                }
            };

            PanelsCanvas.Children.Add(hostGrid);
            _slots.Add(slot);
        }

        private void ReleasePan(Grid innerGrid, ComicPanelSlot slot)
        {
            if (_panningSlot == slot)
            {
                innerGrid.ReleaseMouseCapture();
                innerGrid.Cursor = (TglEditPanels.IsChecked == true) ? Cursors.SizeAll : Cursors.Hand;
                _panningSlot = null;
            }
        }

        private static string FormatAspectRatio(double w, double h)
        {
            if (w <= 1 || h <= 1) return "1:1";
            double ratio = w / h;

            (double val, string label)[] standards =
            {
                (1.0, "1:1"),
                (4.0 / 3.0, "4:3"), (3.0 / 4.0, "3:4"),
                (3.0 / 2.0, "3:2"), (2.0 / 3.0, "2:3"),
                (16.0 / 9.0, "16:9"), (9.0 / 16.0, "9:16"),
                (16.0 / 10.0, "16:10"), (10.0 / 16.0, "10:16"),
                (5.0 / 4.0, "5:4"), (4.0 / 5.0, "4:5"),
                (21.0 / 9.0, "21:9"), (9.0 / 21.0, "9:21"),
                (2.0, "2:1"), (0.5, "1:2"),
                (3.0, "3:1"), (1.0 / 3.0, "1:3"),
                (5.0 / 3.0, "5:3"), (3.0 / 5.0, "3:5"),
                (7.0 / 5.0, "7:5"), (5.0 / 7.0, "5:7")
            };

            string bestStd = "";
            double bestErr = double.MaxValue;
            foreach (var (val, lbl) in standards)
            {
                double err = Math.Abs(ratio - val) / val;
                if (err < bestErr)
                {
                    bestErr = err;
                    bestStd = lbl;
                }
            }
            if (bestErr <= 0.045)
                return bestStd;

            // Szukamy najbliższego prostego ułamka a:b (do 12)
            int bestA = 1, bestB = 1;
            double minFracErr = double.MaxValue;
            for (int b = 1; b <= 12; b++)
            {
                int a = Math.Max(1, (int)Math.Round(ratio * b));
                if (a > 24) continue;
                double err = Math.Abs(ratio - (double)a / b) / ratio;
                if (err < minFracErr)
                {
                    minFracErr = err;
                    bestA = a;
                    bestB = b;
                }
            }
            int g = Gcd(bestA, bestB);
            return $"{bestA / g}:{bestB / g}";
        }

        private static int Gcd(int a, int b)
        {
            while (b != 0)
            {
                int t = a % b;
                a = b;
                b = t;
            }
            return Math.Max(1, a);
        }

        private void ChkShowPanelSizes_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isUiReady) return;
            UpdatePanelSizeBadgesVisibility();
        }

        private void UpdatePanelSizeBadgesVisibility(bool forceHide = false)
        {
            bool show = !forceHide && (ChkShowPanelSizes?.IsChecked == true);
            foreach (var s in _slots)
            {
                if (s.SizeBadge != null)
                    s.SizeBadge.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void UpdateSelectedSlotSizeLabel()
        {
            if (_selectedSlot == null || LblSlotSize == null) return;
            int idx = _slots.IndexOf(_selectedSlot) + 1;
            string orient = _selectedSlot.ExportPixelW > _selectedSlot.ExportPixelH
                ? (_isEnglish ? "landscape" : "poziom")
                : (_selectedSlot.ExportPixelH > _selectedSlot.ExportPixelW
                    ? (_isEnglish ? "portrait" : "pion")
                    : (_isEnglish ? "square" : "kwadrat"));
            LblSlotSize.Text = _isEnglish
                ? $"Panel {idx}: {_selectedSlot.ExportPixelW} × {_selectedSlot.ExportPixelH} px  •  Ratio {_selectedSlot.AspectRatioLabel} ({orient})"
                : $"Kadr {idx}: {_selectedSlot.ExportPixelW} × {_selectedSlot.ExportPixelH} px  •  Proporcje {_selectedSlot.AspectRatioLabel} ({orient})";
        }

        private void SelectSlot(ComicPanelSlot slot)
        {
            _selectedSlot = slot;
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                bool isSel = (s == slot);

                Panel.SetZIndex(s.HostGrid, isSel ? 5 : 1);
                s.Placeholder.Text = s.ExportPixelW > 0
                    ? $"KADR {i + 1}\n{s.ExportPixelW} × {s.ExportPixelH} px  ({s.AspectRatioLabel})\n(Kliknij lub upuść zdjęcie)"
                    : $"KADR {i + 1}\n(Kliknij lub upuść zdjęcie)";
            }
            ApplyPanelBorderStyles(forExport: false);
            SyncUiFromSlot(slot);
            UpdateSelectedSlotSizeLabel();
            RefreshCornerHandles();
            TxtStatus.Text = $"Aktywny: KADR {_slots.IndexOf(slot) + 1} z {_slots.Count} ({slot.ExportPixelW}×{slot.ExportPixelH} px, proporcje {slot.AspectRatioLabel}) | Przeciągaj obraz myszką lub użyj krzyżaka / strzałek.";
        }

        private static Point[] ComputeInsetPolygon(Point[] pts, double inset)
        {
            if (inset <= 0.1 || pts.Length != 4) return pts;
            int n = 4;
            Point[] linePt = new Point[n];
            Vector[] lineDir = new Vector[n];

            for (int i = 0; i < n; i++)
            {
                Point a = pts[i];
                Point b = pts[(i + 1) % n];
                Vector e = b - a;
                double len = e.Length;
                if (len < 1e-4)
                {
                    linePt[i] = a;
                    lineDir[i] = new Vector(1, 0);
                    continue;
                }
                Vector d = e / len;
                // Inward normal for clockwise polygon in screen coords (+X right, +Y down)
                Vector norm = new(-d.Y, d.X);
                linePt[i] = a + norm * inset;
                lineDir[i] = d;
            }

            Point[] result = new Point[n];
            for (int i = 0; i < n; i++)
            {
                int prev = (i + n - 1) % n;
                Point p1 = linePt[prev];
                Vector d1 = lineDir[prev];
                Point p2 = linePt[i];
                Vector d2 = lineDir[i];

                double denom = d1.X * d2.Y - d1.Y * d2.X;
                if (Math.Abs(denom) > 1e-4)
                {
                    double t = ((p2.X - p1.X) * d2.Y - (p2.Y - p1.Y) * d2.X) / denom;
                    result[i] = p1 + d1 * t;
                }
                else
                {
                    result[i] = p2;
                }
            }
            return result;
        }

        private void UpdateGutters()
        {
            double cw = PanelsCanvas.ActualWidth > 10 ? PanelsCanvas.ActualWidth : ExportSurface.Width;
            double ch = PanelsCanvas.ActualHeight > 10
                ? PanelsCanvas.ActualHeight
                : Math.Max(200, ExportSurface.Height - (ComicHeaderBanner.Visibility == Visibility.Visible ? 52 : 0));

            double gutterHalf = SldGutter.Value / 2.0;

            foreach (var s in _slots)
            {
                Point[] raw =
                {
                    new(s.Quad.X0 * cw, s.Quad.Y0 * ch),
                    new(s.Quad.X1 * cw, s.Quad.Y1 * ch),
                    new(s.Quad.X2 * cw, s.Quad.Y2 * ch),
                    new(s.Quad.X3 * cw, s.Quad.Y3 * ch)
                };

                // Outer margin + half-gutter inset on every edge keeps diagonal edges 100% parallel!
                Point[] insetPts = ComputeInsetPolygon(raw, Math.Max(4.0, gutterHalf));

                double minX = insetPts.Min(p => p.X);
                double minY = insetPts.Min(p => p.Y);
                double maxX = insetPts.Max(p => p.X);
                double maxY = insetPts.Max(p => p.Y);

                double boxW = Math.Max(24, maxX - minX);
                double boxH = Math.Max(24, maxY - minY);

                Canvas.SetLeft(s.HostGrid, minX);
                Canvas.SetTop(s.HostGrid, minY);
                s.HostGrid.Width = boxW;
                s.HostGrid.Height = boxH;

                Point[] localPts = insetPts.Select(p => new Point(p.X - minX, p.Y - minY)).ToArray();

                var fig = new PathFigure { StartPoint = localPts[0], IsClosed = true, IsFilled = true };
                fig.Segments.Add(new PolyLineSegment(new[] { localPts[1], localPts[2], localPts[3] }, true));
                var geo = new PathGeometry();
                geo.Figures.Add(fig);
                s.InnerGrid.Clip = geo;

                s.BorderPolygon.Points = new PointCollection(localPts);

                // Obliczanie rozmiaru w pikselach eksportu (192 DPI = 2x WPF DIP) oraz proporcji kadru
                s.ExportPixelW = (int)Math.Round(boxW * 2.0);
                s.ExportPixelH = (int)Math.Round(boxH * 2.0);
                s.AspectRatioLabel = FormatAspectRatio(boxW, boxH);

                int slotNum = _slots.IndexOf(s) + 1;
                s.SizeBadgeText.Text = $"K{slotNum}: {s.ExportPixelW}×{s.ExportPixelH} ({s.AspectRatioLabel})";
                s.Placeholder.Text = $"KADR {slotNum}\n{s.ExportPixelW} × {s.ExportPixelH} px  ({s.AspectRatioLabel})\n(Kliknij lub upuść zdjęcie)";
            }

            UpdatePanelSizeBadgesVisibility();
            UpdateSelectedSlotSizeLabel();
            RefreshCornerHandles();
        }

        private void RefreshCornerHandles()
        {
            foreach (var h in _cornerHandles)
                PanelsCanvas.Children.Remove(h);
            _cornerHandles.Clear();

            if (TglEditPanels.IsChecked != true || _selectedSlot == null) return;

            double cw = PanelsCanvas.ActualWidth > 10 ? PanelsCanvas.ActualWidth : ExportSurface.Width;
            double ch = PanelsCanvas.ActualHeight > 10
                ? PanelsCanvas.ActualHeight
                : Math.Max(200, ExportSurface.Height - (ComicHeaderBanner.Visibility == Visibility.Visible ? 52 : 0));

            var q = _selectedSlot.Quad;
            Point[] corners =
            {
                new(q.X0 * cw, q.Y0 * ch),
                new(q.X1 * cw, q.Y1 * ch),
                new(q.X2 * cw, q.Y2 * ch),
                new(q.X3 * cw, q.Y3 * ch)
            };

            for (int cornerIdx = 0; cornerIdx < 4; cornerIdx++)
            {
                int idx = cornerIdx;
                var grip = new Ellipse
                {
                    Width = 14,
                    Height = 14,
                    Fill = new SolidColorBrush(Color.FromRgb(255, 212, 0)),
                    Stroke = Brushes.Black,
                    StrokeThickness = 2.2,
                    Cursor = Cursors.Cross,
                    ToolTip = "Przeciągnij narożnik, aby nadać dowolny skos lub kształt pola kadru"
                };
                Panel.SetZIndex(grip, 99);
                Canvas.SetLeft(grip, corners[idx].X - 7);
                Canvas.SetTop(grip, corners[idx].Y - 7);

                grip.MouseLeftButtonDown += (s, e) =>
                {
                    grip.CaptureMouse();
                    e.Handled = true;
                };
                grip.MouseMove += (s, e) =>
                {
                    if (!grip.IsMouseCaptured || _selectedSlot == null) return;
                    var p = e.GetPosition(PanelsCanvas);
                    double nx = Math.Clamp(p.X / cw, 0.0, 1.0);
                    double ny = Math.Clamp(p.Y / ch, 0.0, 1.0);
                    switch (idx)
                    {
                        case 0: _selectedSlot.Quad.X0 = nx; _selectedSlot.Quad.Y0 = ny; break;
                        case 1: _selectedSlot.Quad.X1 = nx; _selectedSlot.Quad.Y1 = ny; break;
                        case 2: _selectedSlot.Quad.X2 = nx; _selectedSlot.Quad.Y2 = ny; break;
                        case 3: _selectedSlot.Quad.X3 = nx; _selectedSlot.Quad.Y3 = ny; break;
                    }
                    UpdateGutters();
                };
                grip.MouseLeftButtonUp += (s, e) =>
                {
                    if (grip.IsMouseCaptured) grip.ReleaseMouseCapture();
                };

                PanelsCanvas.Children.Add(grip);
                _cornerHandles.Add(grip);
            }
        }

        // --- WSTAWIANIE NOWYCH PÓL KADRÓW I EDYCJA KSZTAŁTU ---
        private void InsertCustomPanelField(PanelQuad q, string label)
        {
            AddSlotWithQuad(q);
            var added = _slots[^1];
            SelectSlot(added);
            UpdateGutters();
            if (TglEditPanels.IsChecked != true)
                TglEditPanels.IsChecked = true;
            TxtStatus.Text = $"Wstawiono nowe pole ({label}) — przeciągnij je myszką lub złap żółte narożniki, aby ustawić skos.";
        }

        private void BtnAddRectPanel_Click(object sender, RoutedEventArgs e)
        {
            double off = (_slots.Count % 5) * 0.035;
            InsertCustomPanelField(PanelQuad.FromRect(0.22 + off, 0.25 + off, 0.72 + off, 0.62 + off, isCustom: true), "Prostokąt");
        }

        private void BtnAddSlantedPanel_Click(object sender, RoutedEventArgs e)
        {
            double off = (_slots.Count % 5) * 0.035;
            var q = new PanelQuad
            {
                X0 = 0.24 + off, Y0 = 0.24 + off,
                X1 = 0.78 + off, Y1 = 0.20 + off,
                X2 = 0.68 + off, Y2 = 0.62 + off,
                X3 = 0.14 + off, Y3 = 0.66 + off,
                IsCustom = true
            };
            InsertCustomPanelField(q, "Ukośne");
        }

        private void BtnAddTrapezoidPanel_Click(object sender, RoutedEventArgs e)
        {
            double off = (_slots.Count % 5) * 0.035;
            var q = new PanelQuad
            {
                X0 = 0.20 + off, Y0 = 0.26 + off,
                X1 = 0.76 + off, Y1 = 0.26 + off,
                X2 = 0.62 + off, Y2 = 0.64 + off,
                X3 = 0.20 + off, Y3 = 0.72 + off,
                IsCustom = true
            };
            InsertCustomPanelField(q, "Trapez / Klin");
        }

        private void BtnRemovePanelSlot_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            if (_slots.Count <= 1)
            {
                TxtStatus.Text = "Na planszy musi pozostać przynajmniej jedno pole kadru.";
                return;
            }
            int idx = _slots.IndexOf(_selectedSlot);
            PanelsCanvas.Children.Remove(_selectedSlot.HostGrid);
            _slots.RemoveAt(idx);
            SelectSlot(_slots[Math.Min(idx, _slots.Count - 1)]);
            UpdateGutters();
            TxtStatus.Text = "Usunięto pole kadru z planszy.";
        }

        private void TglEditPanels_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isUiReady) return;
            bool edit = TglEditPanels.IsChecked == true;
            TglEditPanels.Content = edit
                ? "✏️ Edycja kształtu pól (AKTYWNA)"
                : "✏️ Edytuj kształt i narożniki pól (WYŁ.)";
            TglEditPanels.Background = new SolidColorBrush(edit ? Color.FromRgb(30, 158, 90) : Color.FromRgb(43, 48, 66));

            foreach (var s in _slots)
                s.InnerGrid.Cursor = edit ? Cursors.SizeAll : Cursors.Hand;

            RefreshCornerHandles();
            if (edit)
                TxtStatus.Text = "Tryb edycji pól: przeciągnij dowolne pole lub jego żółte narożniki (ukosy), aby zmienić kształt.";
        }

        private void SldPanelSlant_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            double slantPct = SldPanelSlant.Value;
            LblPanelSlant.Text = $"Skos pola: {(int)slantPct}%";
            if (_selectedSlot == null) return;

            var q = _selectedSlot.Quad;
            double midTop = (q.X0 + q.X1) / 2.0;
            double halfTop = Math.Max(0.05, Math.Abs(q.X1 - q.X0) / 2.0);
            double midBot = (q.X3 + q.X2) / 2.0;
            double halfBot = Math.Max(0.05, Math.Abs(q.X2 - q.X3) / 2.0);
            double shift = (slantPct / 100.0) * 0.28;

            q.X0 = Math.Clamp(midTop - halfTop + shift, 0.0, 1.0);
            q.X1 = Math.Clamp(midTop + halfTop + shift, 0.0, 1.0);
            q.X3 = Math.Clamp(midBot - halfBot - shift, 0.0, 1.0);
            q.X2 = Math.Clamp(midBot + halfBot - shift, 0.0, 1.0);
            UpdateGutters();
        }

        private void LoadPhotoIntoSlot(ComicPanelSlot? slot)
        {
            if (slot == null) return;
            var dlg = new OpenFileDialog
            {
                Filter = "Obrazy|*.jpg;*.jpeg;*.png;*.bmp;*.webp|Wszystkie pliki|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                ApplyPhotoToSlot(slot, dlg.FileName);
            }
        }

        private void ApplyPhotoToSlot(ComicPanelSlot slot, string path, bool pushUndo = true)
        {
            if (!SecurityShield.ValidateImageFile(path, out string secErr))
            {
                MessageBox.Show($"🛡️ Tarcza Bezpieczeństwa zablokowała plik:\n{secErr}", "3xPik — Ochrona", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtStatus.Text = $"🛡️ Zablokowano plik: {secErr}";
                return;
            }
            if (pushUndo) PushPageUndoSnapshot();
            try
            {
                if (pushUndo) slot.UndoStack.Push(slot.CreateSnapshot());
                slot.SourcePath = path;
                slot.Settings = GetCurrentUiSettings();
                slot.Zoom = 1.0;
                slot.PanX = 0.0;
                slot.PanY = 0.0;
                slot.FlipX = false;
                slot.UpdateTransform();

                slot.ImageControl.Source = ComicProcessor.ProcessToBitmapImage(path, slot.Settings);
                slot.Placeholder.Visibility = Visibility.Collapsed;
                SyncUiFromSlot(slot);
                TxtStatus.Text = $"Wczytano: {System.IO.Path.GetFileName(path)} ({slot.Settings.Style})";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd wczytywania zdjęcia: {ex.Message}", "3xPik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RestoreSnapshotToSlot(ComicPanelSlot slot, SlotSnapshot snap, bool pushUndo = false)
        {
            if (pushUndo) slot.UndoStack.Push(slot.CreateSnapshot());
            slot.SourcePath = snap.SourcePath;
            slot.Settings = snap.Settings.Clone();
            slot.Zoom = snap.Zoom;
            slot.PanX = snap.PanX;
            slot.PanY = snap.PanY;
            slot.RotationAngle = snap.RotationAngle;
            slot.FitContain = snap.FitContain;
            slot.FlipX = snap.FlipX;
            slot.HasSpeedLines = snap.HasSpeedLines;
            slot.HasVignette = snap.HasVignette;
            slot.UpdateTransform();
            slot.RenderEffects();

            if (!string.IsNullOrEmpty(snap.SourcePath) && File.Exists(snap.SourcePath))
            {
                slot.ImageControl.Source = ComicProcessor.ProcessToBitmapImage(snap.SourcePath, slot.Settings);
                slot.Placeholder.Visibility = Visibility.Collapsed;
            }
            else
            {
                slot.ImageControl.Source = null;
                slot.Placeholder.Visibility = Visibility.Visible;
            }
        }

        // --- PRZYCISKI NAWIGACJI I EDYCJI KADRU ---
        private void BtnPrevSlot_Click(object sender, RoutedEventArgs e)
        {
            if (_slots.Count == 0) return;
            int idx = _selectedSlot != null ? _slots.IndexOf(_selectedSlot) : 0;
            int prev = (idx - 1 + _slots.Count) % _slots.Count;
            SelectSlot(_slots[prev]);
        }

        private void BtnNextSlot_Click(object sender, RoutedEventArgs e)
        {
            if (_slots.Count == 0) return;
            int idx = _selectedSlot != null ? _slots.IndexOf(_selectedSlot) : 0;
            int next = (idx + 1) % _slots.Count;
            SelectSlot(_slots[next]);
        }

        private void BtnUndoSlot_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null || _selectedSlot.UndoStack.Count == 0)
            {
                TxtStatus.Text = "Brak poprzedniego stanu do cofnięcia dla tego kadru.";
                return;
            }
            var prev = _selectedSlot.UndoStack.Pop();
            RestoreSnapshotToSlot(_selectedSlot, prev, pushUndo: false);
            SyncUiFromSlot(_selectedSlot);
            TxtStatus.Text = "Przywrócono poprzedni stan kadru.";
        }

        private void BtnFlipSlot_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null || string.IsNullOrEmpty(_selectedSlot.SourcePath)) return;
            _selectedSlot.UndoStack.Push(_selectedSlot.CreateSnapshot());
            _selectedSlot.FlipX = !_selectedSlot.FlipX;
            _selectedSlot.UpdateTransform();
            TxtStatus.Text = "Odbito zdjęcie w poziomie.";
        }

        private void NudgeSelectedSlotPan(double dx, double dy)
        {
            if (_selectedSlot == null || string.IsNullOrEmpty(_selectedSlot.SourcePath))
            {
                TxtStatus.Text = "Najpierw wczytaj lub wybierz kadr ze zdjęciem.";
                return;
            }
            _selectedSlot.UndoStack.Push(_selectedSlot.CreateSnapshot());
            _selectedSlot.PanX += dx;
            _selectedSlot.PanY += dy;
            _selectedSlot.UpdateTransform();
            LblPanCoords.Text = $"Pozycja: X={(int)Math.Round(_selectedSlot.PanX)}, Y={(int)Math.Round(_selectedSlot.PanY)}";
        }

        private void BtnPanLeft_Click(object sender, RoutedEventArgs e) => NudgeSelectedSlotPan(-15, 0);
        private void BtnPanRight_Click(object sender, RoutedEventArgs e) => NudgeSelectedSlotPan(15, 0);
        private void BtnPanUp_Click(object sender, RoutedEventArgs e) => NudgeSelectedSlotPan(0, -15);
        private void BtnPanDown_Click(object sender, RoutedEventArgs e) => NudgeSelectedSlotPan(0, 15);

        private void BtnPanCenter_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            _selectedSlot.UndoStack.Push(_selectedSlot.CreateSnapshot());
            _selectedSlot.PanX = 0.0;
            _selectedSlot.PanY = 0.0;
            _selectedSlot.UpdateTransform();
            LblPanCoords.Text = "Pozycja: X=0, Y=0";
            TxtStatus.Text = "Wyśrodkowano obraz w kadrze.";
        }

        private void BtnResetTransform_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            _selectedSlot.UndoStack.Push(_selectedSlot.CreateSnapshot());
            _selectedSlot.Zoom = 1.0;
            _selectedSlot.PanX = 0.0;
            _selectedSlot.PanY = 0.0;
            _selectedSlot.RotationAngle = 0.0;
            _selectedSlot.FitContain = false;
            _selectedSlot.FlipX = false;
            _selectedSlot.UpdateTransform();
            SyncUiFromSlot(_selectedSlot);
            TxtStatus.Text = "Zresetowano zbliżenie, obrót i pozycję w kadrze.";
        }

        // --- 2. OBRÓT ZDJĘCIA W KADRZE I TRYB DOPASOWANIA ---
        private void SldSlotRotate_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady || _suppressUiEvents || _selectedSlot == null) return;
            _selectedSlot.RotationAngle = SldSlotRotate.Value;
            LblSlotRotate.Text = $"Obrót zdjęcia: {(int)Math.Round(_selectedSlot.RotationAngle)}°";
            _selectedSlot.UpdateTransform();
        }

        private void BtnRotateLeft90_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            _selectedSlot.UndoStack.Push(_selectedSlot.CreateSnapshot());
            double next = _selectedSlot.RotationAngle - 90.0;
            if (next < -180.0) next += 360.0;
            _selectedSlot.RotationAngle = next;
            _selectedSlot.UpdateTransform();
            SyncUiFromSlot(_selectedSlot);
        }

        private void BtnRotateRight90_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            _selectedSlot.UndoStack.Push(_selectedSlot.CreateSnapshot());
            double next = _selectedSlot.RotationAngle + 90.0;
            if (next > 180.0) next -= 360.0;
            _selectedSlot.RotationAngle = next;
            _selectedSlot.UpdateTransform();
            SyncUiFromSlot(_selectedSlot);
        }

        private void BtnRotateReset_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            _selectedSlot.UndoStack.Push(_selectedSlot.CreateSnapshot());
            _selectedSlot.RotationAngle = 0.0;
            _selectedSlot.UpdateTransform();
            SyncUiFromSlot(_selectedSlot);
        }

        private void BtnFitFill_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            _selectedSlot.FitContain = false;
            _selectedSlot.UpdateTransform();
            SyncUiFromSlot(_selectedSlot);
        }

        private void BtnFitContain_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            _selectedSlot.FitContain = true;
            _selectedSlot.UpdateTransform();
            SyncUiFromSlot(_selectedSlot);
        }

        // --- 3. STYLE, GRUBOŚĆ I KOLOR RAMEK KADRÓW ---
        private void BorderStyle_Changed(object sender, EventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            if (_currentPageIndex >= 0 && _currentPageIndex < _pages.Count)
            {
                var pg = _pages[_currentPageIndex];
                pg.BorderThickness = SldBorderThick.Value;
                pg.BorderStyle = (CmbBorderStyle.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "solid";
                LblBorderThick.Text = $"Ramka: {(int)pg.BorderThickness} px";
            }
            ApplyPanelBorderStyles(forExport: false);
        }

        private void BtnBorderColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string hex) return;
            if (_currentPageIndex >= 0 && _currentPageIndex < _pages.Count)
                _pages[_currentPageIndex].BorderColorHex = hex;
            ApplyPanelBorderStyles(forExport: false);
        }

        private void ApplyPanelBorderStyles(bool forExport)
        {
            double thick = 3.0;
            string hex = "#000000";
            string style = "solid";
            if (_currentPageIndex >= 0 && _currentPageIndex < _pages.Count)
            {
                var pg = _pages[_currentPageIndex];
                thick = pg.BorderThickness;
                hex = pg.BorderColorHex;
                style = pg.BorderStyle;
            }
            var baseBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

            foreach (var s in _slots)
            {
                bool isSel = (!forExport && s == _selectedSlot);
                if (style == "none" || thick <= 0.1)
                {
                    s.BorderPolygon.Stroke = isSel ? new SolidColorBrush(Color.FromRgb(47, 111, 237)) : Brushes.Transparent;
                    s.BorderPolygon.StrokeThickness = isSel ? 2.0 : 0.0;
                    s.BorderPolygon.StrokeDashArray = null;
                }
                else
                {
                    s.BorderPolygon.Stroke = isSel ? new SolidColorBrush(Color.FromRgb(47, 111, 237)) : baseBrush;
                    s.BorderPolygon.StrokeThickness = isSel ? Math.Max(3.2, thick + 0.6) : (style == "double" ? thick + 1.8 : thick);
                    s.BorderPolygon.StrokeDashArray = style == "dashed"
                        ? new DoubleCollection { 4.5, 3.0 }
                        : (style == "double" ? new DoubleCollection { 8.0, 1.5 } : null);
                }
            }
        }

        private void BtnSwapNext_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null || _slots.Count < 2) return;
            int idx = _slots.IndexOf(_selectedSlot);
            int nextIdx = (idx + 1) % _slots.Count;
            var nextSlot = _slots[nextIdx];

            var snapA = _selectedSlot.CreateSnapshot();
            var snapB = nextSlot.CreateSnapshot();
            RestoreSnapshotToSlot(_selectedSlot, snapB, pushUndo: true);
            RestoreSnapshotToSlot(nextSlot, snapA, pushUndo: true);
            SelectSlot(nextSlot);
            TxtStatus.Text = $"Zamieniono miejscami Kadr {idx + 1} i Kadr {nextIdx + 1}.";
        }

        private void BtnClearSlot_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            _selectedSlot.UndoStack.Push(_selectedSlot.CreateSnapshot());
            _selectedSlot.SourcePath = null;
            _selectedSlot.ImageControl.Source = null;
            _selectedSlot.Placeholder.Visibility = Visibility.Visible;
            TxtStatus.Text = "Wyczyszczono wybrany kadr.";
        }

        private void SldZoom_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady || _suppressUiEvents || _selectedSlot == null) return;
            _selectedSlot.Zoom = SldZoom.Value;
            _selectedSlot.UpdateTransform();
            LblZoom.Text = $"Zoom zdjęcia w kadrze: {(int)(SldZoom.Value * 100)}%";
        }

        private void PanelFx_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents || _selectedSlot == null) return;
            _selectedSlot.HasSpeedLines = ChkSpeedLines.IsChecked == true;
            _selectedSlot.HasVignette = ChkVignette.IsChecked == true;
            _selectedSlot.RenderEffects();
        }

        private void SldPageZoom_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady || PageScaleTransform == null) return;
            double z = SldPageZoom.Value;
            PageScaleTransform.ScaleX = z;
            PageScaleTransform.ScaleY = z;
            LblPageZoom.Text = $"Widok planszy: {(int)Math.Round(z * 100)}%";
        }

        private void BtnFitPage_Click(object sender, RoutedEventArgs e)
        {
            FitPageToViewport();
        }

        private void FitPageToViewport()
        {
            if (BoardScrollViewer.ActualWidth <= 50 || BoardScrollViewer.ActualHeight <= 50) return;
            double availW = BoardScrollViewer.ActualWidth - 44;
            double availH = BoardScrollViewer.ActualHeight - 44;
            double scale = Math.Min(availW / ExportSurface.Width, availH / ExportSurface.Height);
            SldPageZoom.Value = Math.Clamp(scale, 0.25, 1.6);
        }

        private void BoardScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            // Ctrl + kółko myszy (lub kółko poza zdjęciem w kadrze) zmniejsza / powiększa CAŁĄ planszę!
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                double step = e.Delta > 0 ? 0.08 : -0.08;
                SldPageZoom.Value = Math.Clamp(SldPageZoom.Value + step, 0.25, 1.6);
                e.Handled = true;
            }
        }

        private void BtnPageBg_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string hex)
            {
                ExportSurface.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
                if (_currentPageIndex >= 0 && _currentPageIndex < _pages.Count)
                    _pages[_currentPageIndex].PageBgHex = hex;
            }
        }

        private void UpdateHeaderBannerDisplay(int pageIndex)
        {
            bool isCover = (pageIndex == 0) && (ChkCoverMode.IsChecked == true);
            bool hasBanner = ChkPageHeader.IsChecked == true;
            string pageLabel = _isEnglish ? $"PAGE {pageIndex + 1}" : $"STR. {pageIndex + 1}";

            LblComicHeaderTitle.Text = TxtPageTitle.Text.ToUpperInvariant();
            LblComicHeaderTitle.FontSize = isCover ? 27 : 21;

            if (isCover)
            {
                LblComicHeaderPage.Text = "";
                LblComicHeaderPage.Visibility = Visibility.Collapsed;
                CornerPageBadge.Visibility = Visibility.Collapsed;
            }
            else
            {
                LblComicHeaderPage.Text = pageLabel;
                LblComicHeaderPage.Visibility = Visibility.Visible;
                LblCornerPageNum.Text = pageLabel;
                // Jeśli górny pasek jest wyłączony, pokaż dyskretny numer strony w dolnym rogu od STR. 2!
                CornerPageBadge.Visibility = hasBanner ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private void ChkCoverMode_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            UpdateHeaderBannerDisplay(_currentPageIndex);
        }

        private void ChkPageHeader_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            bool show = ChkPageHeader.IsChecked == true;
            ComicHeaderBanner.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            UpdateHeaderBannerDisplay(_currentPageIndex);
            if (_currentPageIndex >= 0 && _currentPageIndex < _pages.Count)
                _pages[_currentPageIndex].ShowHeader = show;
        }

        private void TxtPageTitle_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            UpdateHeaderBannerDisplay(_currentPageIndex);
            if (_currentPageIndex >= 0 && _currentPageIndex < _pages.Count)
                _pages[_currentPageIndex].HeaderTitle = TxtPageTitle.Text;
        }

        private void BtnAutoComic_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Obrazy|*.jpg;*.jpeg;*.png;*.bmp;*.webp|Wszystkie pliki|*.*",
                Multiselect = true,
                Title = _isEnglish
                    ? "Select photos to auto-fill all panels on this page"
                    : "Wybierz kilka zdjęć — program automatycznie wypełni wszystkie kadry na stronie"
            };
            if (dlg.ShowDialog() != true || dlg.FileNames.Length == 0) return;

            int count = Math.Min(dlg.FileNames.Length, _slots.Count);
            for (int i = 0; i < count; i++)
            {
                ApplyPhotoToSlot(_slots[i], dlg.FileNames[i]);
            }
            SelectSlot(_slots[0]);
            TxtStatus.Text = _isEnglish
                ? $"Auto-Comic: loaded {count} photos into panels."
                : $"Auto-Komiks: automatycznie osadzono {count} zdjęć w kadrach strony!";
        }

        private void ApplyLanguageUi(string code)
        {
            _langCode = code;
            _isEnglish = (code == "EN");
            BtnLang.Content = code;
            ChkPageHeader.Content = code switch
            {
                "EN" => "Top episode title banner",
                "DE" => "Titelbalken oben anzeigen",
                "FR" => "Bandeau de titre en haut",
                _ => "Pasek tytułu na górze planszy"
            };
            ChkCoverMode.Content = code switch
            {
                "EN" => "📕 Cover mode (Page 1 unnumbered)",
                "DE" => "📕 Cover-Modus (Seite 1 ohne Nr.)",
                "FR" => "📕 Mode couverture (Page 1 sans n°)",
                _ => "📕 Tryb okładki (Str. 1 bez numeru)"
            };
            ChkLivePreview.Content = code switch
            {
                "EN" => "Live preview (style & sliders)",
                "DE" => "Live-Vorschau (Stil & Regler)",
                "FR" => "Aperçu en direct (style & curseurs)",
                _ => "Podgląd na żywo (styl i suwaki)"
            };
            TglTailLeft.Content = code switch { "EN" => "⬅ Left", "DE" => "⬅ Links", "FR" => "⬅ Gauche", _ => "⬅ Lewo" };
            TglTailRight.Content = code switch { "EN" => "Right ➡", "DE" => "Rechts ➡", "FR" => "Droite ➡", _ => "Prawo ➡" };
            ChkShowPanelSizes.Content = code switch
            {
                "EN" => "📐 Show panel sizes & aspect ratios",
                "DE" => "📐 Panelgrößen & Proportionen zeigen",
                "FR" => "📐 Afficher tailles et proportions",
                _ => "📐 Pokaż wymiary i proporcje na kadrach"
            };
            UpdateSelectedSlotSizeLabel();
            UpdateHeaderBannerDisplay(_currentPageIndex);
            UpdatePageLabel();
        }

        private void BtnLang_Click(object sender, RoutedEventArgs e)
        {
            string next = _langCode switch { "PL" => "EN", "EN" => "DE", "DE" => "FR", _ => "PL" };
            ApplyLanguageUi(next);
            TxtStatus.Text = next switch
            {
                "EN" => "Language switched to English.",
                "DE" => "Sprache auf Deutsch umgestellt.",
                "FR" => "Langue changée en Français.",
                _ => "Zmieniono język interfejsu na Polski."
            };
        }

        private void BtnRandomStyle_Click(object sender, RoutedEventArgs e)
        {
            var validItems = CmbStyle.Items.OfType<ComboBoxItem>().Where(i => i.IsEnabled && i.Tag?.ToString() != "Original").ToList();
            if (validItems.Count == 0) return;
            var pick = validItems[Random.Shared.Next(validItems.Count)];
            CmbStyle.SelectedItem = pick;
            if (ChkLivePreview.IsChecked != true)
                ReprocessSelected(pushUndo: true);
        }

        private void BtnLoadPhoto_Click(object sender, RoutedEventArgs e) => LoadPhotoIntoSlot(_selectedSlot);

        private void ReprocessSelected(bool pushUndo)
        {
            if (_selectedSlot == null) return;
            var newSettings = GetCurrentUiSettings();
            if (!string.IsNullOrEmpty(_selectedSlot.SourcePath))
            {
                if (pushUndo) _selectedSlot.UndoStack.Push(_selectedSlot.CreateSnapshot());
                _selectedSlot.Settings = newSettings;
                _selectedSlot.ImageControl.Source = ComicProcessor.ProcessToBitmapImage(_selectedSlot.SourcePath, newSettings);
                TxtStatus.Text = $"Zastosowano styl: {newSettings.Style}";
            }
            else
            {
                _selectedSlot.Settings = newSettings;
            }
        }

        private void BtnReprocessSelected_Click(object sender, RoutedEventArgs e) => ReprocessSelected(pushUndo: true);

        private void BtnApplyAll_Click(object sender, RoutedEventArgs e)
        {
            var settings = GetCurrentUiSettings();
            int count = 0;
            foreach (var slot in _slots)
            {
                if (!string.IsNullOrEmpty(slot.SourcePath))
                {
                    slot.UndoStack.Push(slot.CreateSnapshot());
                    slot.Settings = settings.Clone();
                    slot.ImageControl.Source = ComicProcessor.ProcessToBitmapImage(slot.SourcePath, settings);
                    count++;
                }
            }
            TxtStatus.Text = $"Zastosowano styl {settings.Style} do {count} kadrów.";
        }

        private void CmbLayout_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            var tag = (CmbLayout.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "V11_4Grid2x2";
            BuildLayout(tag, preservePhotos: true);
            Dispatcher.BeginInvoke(new Action(FitPageToViewport), DispatcherPriority.Loaded);
        }

        private void SldGutter_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady) return;
            UpdateGutters();
        }

        private void CmbStyle_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            if (ChkLivePreview.IsChecked == true)
            {
                ReprocessSelected(pushUndo: true);
            }
        }

        private static string FormatColorsLabel(int val)
        {
            if (val == 0) return "Liczba kolorów: 0 (Czarno-białe)";
            if (val >= 256) return "Liczba kolorów: 256 (Pełny kolor)";
            return $"Liczba kolorów: {val}";
        }

        private void BtnColorsZero_Click(object sender, RoutedEventArgs e) => SldColors.Value = 0;
        private void BtnColorsFull_Click(object sender, RoutedEventArgs e) => SldColors.Value = 256;

        private void BtnResetBrightness_Click(object sender, RoutedEventArgs e)
        {
            SldBrightness.Value = 0.0;
        }

        // --- OBSŁUGA TABLETU GRAFICZNEGO / PIÓRKA (STYLUS PRESSURE) ---
        private void InitTabletStylus()
        {
            TabletInkCanvas.DefaultDrawingAttributes = new DrawingAttributes
            {
                Color = Color.FromRgb(17, 17, 17),
                Width = 4.0,
                Height = 4.0,
                FitToCurve = true,
                IgnorePressure = false, // Reaguje na siłę nacisku piórka tabletu graficznego!
                StylusTip = StylusTip.Ellipse
            };
            TabletInkCanvas.EditingMode = InkCanvasEditingMode.None;
            TabletInkCanvas.IsHitTestVisible = false;
        }

        private void TglTabletDraw_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isUiReady) return;
            bool active = TglTabletDraw.IsChecked == true;
            if (active)
            {
                TabletInkCanvas.IsHitTestVisible = true;
                OverlayCanvas.IsHitTestVisible = false;
                TabletInkCanvas.EditingMode = (TglPenEraser.IsChecked == true)
                    ? InkCanvasEditingMode.EraseByStroke
                    : InkCanvasEditingMode.Ink;
                TglTabletDraw.Content = "🖊️ Rysowanie piórkiem (AKTYWNE)";
                TglTabletDraw.Background = new SolidColorBrush(Color.FromRgb(30, 158, 90));
                TxtStatus.Text = "Tryb tabletu graficznego aktywny: rysuj piórkiem po planszy (obsługa nacisku Stylus).";
            }
            else
            {
                TabletInkCanvas.EditingMode = InkCanvasEditingMode.None;
                TabletInkCanvas.IsHitTestVisible = false;
                OverlayCanvas.IsHitTestVisible = true;
                TglTabletDraw.Content = "🖊️ Tryb rysowania piórkiem (WYŁ.)";
                TglTabletDraw.Background = new SolidColorBrush(Color.FromRgb(43, 48, 66));
                TxtStatus.Text = "Wyłączono rysowanie piórkiem — możesz przesuwać kadry i dymki.";
            }
        }

        private void BtnPenColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string hex)
            {
                TabletInkCanvas.DefaultDrawingAttributes.Color = (Color)ColorConverter.ConvertFromString(hex);
                TglPenEraser.IsChecked = false;
                if (TglTabletDraw.IsChecked != true)
                    TglTabletDraw.IsChecked = true;
            }
        }

        private void SldPenSize_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady || TabletInkCanvas == null) return;
            double sz = SldPenSize.Value;
            TabletInkCanvas.DefaultDrawingAttributes.Width = sz;
            TabletInkCanvas.DefaultDrawingAttributes.Height = sz;
            LblPenSize.Text = $"Piórko: {(int)sz} px";
        }

        private void TglPenEraser_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isUiReady) return;
            if (TglTabletDraw.IsChecked == true)
            {
                TabletInkCanvas.EditingMode = (TglPenEraser.IsChecked == true)
                    ? InkCanvasEditingMode.EraseByStroke
                    : InkCanvasEditingMode.Ink;
            }
        }

        private void BtnUndoStroke_Click(object sender, RoutedEventArgs e)
        {
            if (TabletInkCanvas.Strokes.Count > 0)
                TabletInkCanvas.Strokes.RemoveAt(TabletInkCanvas.Strokes.Count - 1);
        }

        private void BtnClearInk_Click(object sender, RoutedEventArgs e)
        {
            TabletInkCanvas.Strokes.Clear();
        }

        private void StyleSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            int brPct = (int)Math.Round(SldBrightness.Value * 100);
            LblBrightness.Text = $"Jasność (Ściemnij / Rozjaśnij): {(brPct > 0 ? "+" : "")}{brPct}%";
            LblEdge.Text = $"Grubość konturu: {(int)(SldEdge.Value * 100)}%";
            LblColors.Text = FormatColorsLabel((int)SldColors.Value);
            LblHalftone.Text = $"Intensywność rastra: {(int)(SldHalftone.Value * 100)}%";
            LblContrast.Text = $"Kontrast: {(int)(SldContrast.Value * 100)}%";

            if (ChkLivePreview.IsChecked == true && _selectedSlot != null && !string.IsNullOrEmpty(_selectedSlot.SourcePath))
            {
                _sliderDebounceTimer.Stop();
                _sliderDebounceTimer.Start();
            }
        }

        // --- 2. CZCIONKI KOMIKSOWE, AUTO-FIT I OGONEK 360° ---
        private void PopulateFontList()
        {
            string[] preferred = { "Comic Sans MS", "Impact", "Segoe UI", "Trebuchet MS", "Arial Black", "Consolas", "Georgia" };
            var installed = Fonts.SystemFontFamilies.Select(f => f.Source).OrderBy(n => n).ToList();
            foreach (var p in preferred)
            {
                if (installed.Contains(p, StringComparer.OrdinalIgnoreCase))
                    CmbBubbleFont.Items.Add(p);
            }
            foreach (var name in installed)
            {
                if (!preferred.Contains(name, StringComparer.OrdinalIgnoreCase))
                    CmbBubbleFont.Items.Add(name);
            }
            if (CmbBubbleFont.Items.Count > 0)
                CmbBubbleFont.SelectedIndex = 0;
        }

        private void SetTailDirectionUi(bool isLeft, double customAngle)
        {
            _suppressUiEvents = true;
            TglTailLeft.IsChecked = isLeft;
            TglTailRight.IsChecked = !isLeft;
            TglTailLeft.Background = new SolidColorBrush(isLeft ? Color.FromRgb(47, 111, 237) : Color.FromRgb(52, 56, 72));
            TglTailRight.Background = new SolidColorBrush(!isLeft ? Color.FromRgb(47, 111, 237) : Color.FromRgb(52, 56, 72));
            SldTailAngle.Value = customAngle;
            LblTailAngle.Text = $"Ogonek 360°: {(int)customAngle}°";
            _suppressUiEvents = false;
        }

        private void BtnTailLeft_Click(object sender, RoutedEventArgs e)
        {
            SetTailDirectionUi(isLeft: true, customAngle: 125.0);
            if (_selectedOverlay is Grid bubbleGrid && bubbleGrid.Tag is OverlayItemData meta && !meta.IsSfx && !meta.IsSticker)
            {
                meta.TailAngle = 125.0;
                UpdateBubbleTailGeometry(bubbleGrid, 125.0);
            }
        }

        private void BtnTailRight_Click(object sender, RoutedEventArgs e)
        {
            SetTailDirectionUi(isLeft: false, customAngle: 55.0);
            if (_selectedOverlay is Grid bubbleGrid && bubbleGrid.Tag is OverlayItemData meta && !meta.IsSfx && !meta.IsSticker)
            {
                meta.TailAngle = 55.0;
                UpdateBubbleTailGeometry(bubbleGrid, 55.0);
            }
        }

        private void BubbleFormat_Changed(object sender, EventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            double sz = SldBubbleFontSize.Value;
            LblBubbleSize.Text = $"{(int)sz} pt";

            if (_selectedOverlay != null && _selectedOverlay.Tag is OverlayItemData meta && !meta.IsSfx && !meta.IsSticker)
            {
                string fontName = CmbBubbleFont.SelectedItem?.ToString() ?? "Comic Sans MS";
                meta.FontName = fontName;
                meta.FontSize = sz;
                if (FindTextBlock(_selectedOverlay) is TextBlock tb)
                {
                    tb.FontFamily = new FontFamily(fontName);
                    tb.FontSize = sz;
                }
            }
        }

        private void SldTailAngle_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            double ang = SldTailAngle.Value;
            LblTailAngle.Text = $"Ogonek 360°: {(int)ang}°";

            bool isLeft = ang > 90 && ang < 270;
            TglTailLeft.IsChecked = isLeft;
            TglTailRight.IsChecked = !isLeft;
            TglTailLeft.Background = new SolidColorBrush(isLeft ? Color.FromRgb(47, 111, 237) : Color.FromRgb(52, 56, 72));
            TglTailRight.Background = new SolidColorBrush(!isLeft ? Color.FromRgb(47, 111, 237) : Color.FromRgb(52, 56, 72));

            if (_selectedOverlay is Grid bubbleGrid && bubbleGrid.Tag is OverlayItemData meta && !meta.IsSfx && !meta.IsSticker)
            {
                meta.TailAngle = ang;
                UpdateBubbleTailGeometry(bubbleGrid, ang);
            }
        }

        private void SldBubbleOpacity_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            double pct = SldBubbleOpacity.Value;
            LblBubbleOpacity.Text = $"Krycie dymku: {(int)pct}%";

            if (_selectedOverlay != null && _selectedOverlay.Tag is OverlayItemData meta)
            {
                meta.OpacityPct = pct;
                ApplyElementOpacity(_selectedOverlay, pct);
            }
        }

        private static TransformGroup CreateOverlayTransformGroup(double scale, double angle)
        {
            var tg = new TransformGroup();
            tg.Children.Add(new ScaleTransform(scale, scale));
            tg.Children.Add(new RotateTransform(angle));
            return tg;
        }

        private static void ApplyElementOpacity(FrameworkElement el, double opacityPct)
        {
            el.Opacity = Math.Clamp(opacityPct / 100.0, 0.0, 1.0);
        }

        private void SldOverlayRotate_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            double ang = SldOverlayRotate.Value;
            LblOverlayRotate.Text = $"Obrót elementu: {(int)Math.Round(ang)}°";

            if (_selectedOverlay != null && _selectedOverlay.Tag is OverlayItemData meta)
            {
                meta.Angle = ang;
                if (_selectedOverlay.RenderTransform is TransformGroup tg)
                {
                    var rt = tg.Children.OfType<RotateTransform>().FirstOrDefault();
                    if (rt != null) rt.Angle = ang;
                }
            }
        }

        private void BtnBubbleColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string tag) return;
            var parts = tag.Split('|');
            _activeBubbleBgHex = parts[0];
            _activeBubbleFgHex = parts[1];

            if (_selectedOverlay is Grid bubbleGrid && bubbleGrid.Tag is OverlayItemData meta && !meta.IsSfx && !meta.IsSticker)
            {
                meta.CustomBgHex = parts[0];
                meta.CustomFgHex = parts[1];
                var bgBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(parts[0]));
                var fgBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(parts[1]));

                var border = bubbleGrid.Children.OfType<Border>().FirstOrDefault();
                if (border != null) border.Background = bgBrush;
                var poly = bubbleGrid.Children.OfType<Polygon>().FirstOrDefault();
                if (poly != null) poly.Fill = bgBrush;
                var tb = FindTextBlock(bubbleGrid);
                if (tb != null) tb.Foreground = fgBrush;
            }
        }

        private void BtnBringFront_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOverlay == null || !OverlayCanvas.Children.Contains(_selectedOverlay)) return;
            OverlayCanvas.Children.Remove(_selectedOverlay);
            OverlayCanvas.Children.Add(_selectedOverlay);
        }

        private void BtnSendBack_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOverlay == null || !OverlayCanvas.Children.Contains(_selectedOverlay)) return;
            OverlayCanvas.Children.Remove(_selectedOverlay);
            OverlayCanvas.Children.Insert(0, _selectedOverlay);
        }

        private void BtnCloneOverlay_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOverlay == null || _selectedOverlay.Tag is not OverlayItemData meta) return;
            var clone = meta.Clone();
            clone.Left = Canvas.GetLeft(_selectedOverlay) + 26;
            clone.Top = Canvas.GetTop(_selectedOverlay) + 26;

            ScaleTransform? st = _selectedOverlay.RenderTransform as ScaleTransform;
            if (st == null && _selectedOverlay.RenderTransform is TransformGroup tg)
                st = tg.Children.OfType<ScaleTransform>().FirstOrDefault();
            clone.Scale = st?.ScaleX ?? 1.0;

            SpawnOverlayFromData(clone);
            TxtStatus.Text = "Sklonowano zaznaczony element na planszy.";
        }

        private static TextBlock? FindTextBlock(DependencyObject parent)
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is TextBlock tb) return tb;
                var nested = FindTextBlock(child);
                if (nested != null) return nested;
            }
            return null;
        }

        private void BtnAddBubble_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string type) return;
            string fontName = CmbBubbleFont.SelectedItem?.ToString() ?? "Comic Sans MS";
            double angle = (TglTailRight.IsChecked == true && Math.Abs(SldTailAngle.Value - 125.0) < 0.5) ? 55.0 : SldTailAngle.Value;
            AddProBubble(TxtBubbleContent.Text, type, fontName, SldBubbleFontSize.Value, angle, SldBubbleOpacity.Value, _activeBubbleBgHex, _activeBubbleFgHex);
        }

        private void AddProBubble(string text, string type, string fontName = "Comic Sans MS", double fontSize = 15.0, double tailAngle = 125.0, double opacityPct = 100.0, string? customBgHex = null, string? customFgHex = null)
        {
            string content = string.IsNullOrWhiteSpace(text) ? "..." : text;
            if (type is "shout" or "banner_title") content = content.ToUpperInvariant();

            // Auto-Fit: automatyczne dopasowanie maksymalnej szerokości dymku do długości tekstu
            double autoMaxWidth = content.Length < 22 ? 190 : (content.Length < 65 ? 250 : 330);
            if (type == "banner_title") autoMaxWidth = 420;

            var tb = new TextBlock
            {
                Text = content,
                FontFamily = new FontFamily(type == "radio" ? "Consolas, Courier New" : fontName),
                FontSize = type == "banner_title" ? Math.Max(18, fontSize + 2) : fontSize,
                FontWeight = type is "shout" or "banner_title" ? FontWeights.Black : FontWeights.Bold,
                Foreground = type is "narrator_dark" ? Brushes.White : (type == "banner_title" ? new SolidColorBrush(Color.FromRgb(255, 212, 0)) : Brushes.Black),
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                MaxWidth = autoMaxWidth
            };

            var box = new Border
            {
                Child = tb,
                Padding = new Thickness(16, 11, 16, 11),
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(type == "shout" ? 3.5 : 2.5),
                Margin = new Thickness(22) // Miejsce dookoła na obracany o 360° ogonek!
            };

            var container = new Grid
            {
                Cursor = Cursors.SizeAll,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = CreateOverlayTransformGroup(1.0, 0.0),
                Effect = new DropShadowEffect { BlurRadius = 5, ShadowDepth = 2, Opacity = 0.28 }
            };

            bool hasRotatableTail = false;
            Brush fillBrush = Brushes.White;

            switch (type)
            {
                case "speech_left":
                case "speech_right":
                    fillBrush = Brushes.White;
                    box.Background = fillBrush;
                    box.CornerRadius = new CornerRadius(26);
                    hasRotatableTail = true;
                    break;

                case "thought":
                    fillBrush = Brushes.White;
                    box.Background = fillBrush;
                    box.CornerRadius = new CornerRadius(32);
                    hasRotatableTail = true;
                    break;

                case "shout":
                    fillBrush = new SolidColorBrush(Color.FromRgb(255, 240, 95));
                    box.Background = fillBrush;
                    box.CornerRadius = new CornerRadius(6);
                    hasRotatableTail = true;
                    break;

                case "radio":
                    box.Background = new SolidColorBrush(Color.FromRgb(226, 246, 255));
                    box.CornerRadius = new CornerRadius(2);
                    break;

                case "narrator_yellow":
                    box.Background = new SolidColorBrush(Color.FromRgb(255, 224, 102));
                    box.CornerRadius = new CornerRadius(0);
                    break;

                case "narrator_dark":
                    box.Background = new SolidColorBrush(Color.FromRgb(22, 24, 30));
                    box.BorderBrush = new SolidColorBrush(Color.FromRgb(255, 212, 0));
                    box.CornerRadius = new CornerRadius(0);
                    break;

                case "banner_title":
                    box.Background = new SolidColorBrush(Color.FromRgb(155, 22, 28));
                    box.CornerRadius = new CornerRadius(4);
                    break;

                case "floating_title":
                    box.Background = Brushes.Transparent;
                    box.BorderThickness = new Thickness(0);
                    tb.FontSize = Math.Max(24, fontSize + 8);
                    tb.FontWeight = FontWeights.Black;
                    tb.Foreground = new SolidColorBrush(Color.FromRgb(255, 212, 0));
                    tb.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 3, ShadowDepth = 3, Opacity = 0.95 };
                    break;
            }

            if (hasRotatableTail)
            {
                var tailPoly = new Polygon
                {
                    Name = "BubbleTail",
                    Fill = fillBrush,
                    Stroke = Brushes.Black,
                    StrokeThickness = 2.3,
                    IsHitTestVisible = false
                };
                container.Children.Add(tailPoly);
                container.Children.Add(box);
                container.SizeChanged += (s, e) =>
                {
                    if (container.Tag is OverlayItemData md)
                        UpdateBubbleTailGeometry(container, md.TailAngle);
                };
            }
            else
            {
                container.Children.Add(box);
            }

            if (!string.IsNullOrEmpty(customBgHex))
            {
                var bgB = new SolidColorBrush((Color)ColorConverter.ConvertFromString(customBgHex));
                box.Background = bgB;
                var poly = container.Children.OfType<Polygon>().FirstOrDefault();
                if (poly != null) poly.Fill = bgB;
            }
            if (!string.IsNullOrEmpty(customFgHex))
            {
                tb.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(customFgHex));
            }

            ApplyElementOpacity(container, opacityPct);

            var meta = new OverlayItemData
            {
                IsSfx = false,
                IsSticker = false,
                Type = type,
                Text = content,
                FontName = fontName,
                FontSize = fontSize,
                TailAngle = tailAngle,
                OpacityPct = opacityPct,
                CustomBgHex = customBgHex,
                CustomFgHex = customFgHex,
                Left = 45 + (OverlayCanvas.Children.Count % 8) * 24,
                Top = 45 + (OverlayCanvas.Children.Count % 8) * 24,
                Scale = 1.0
            };
            container.Tag = meta;
            AttachInteractiveOverlay(container, tb, meta.Left, meta.Top);
            _selectedOverlay = container;
        }

        private static void UpdateBubbleTailGeometry(Grid container, double angleDeg)
        {
            var poly = container.Children.OfType<Polygon>().FirstOrDefault();
            if (poly == null) return;

            double w = container.ActualWidth;
            double h = container.ActualHeight;
            if (w < 40 || h < 40) return;

            double cx = w / 2.0;
            double cy = h / 2.0;
            double rx = Math.Max(20, (w - 44) / 2.0);
            double ry = Math.Max(16, (h - 44) / 2.0);

            double rad = angleDeg * Math.PI / 180.0;
            double perp = rad + Math.PI / 2.0;

            // Dwa punkty zakotwiczone wewnątrz obrysu dymku oraz grot wystający na 24 px w kierunku kąta 0..360°
            double baseOffset = 9.0;
            Point p1 = new(cx + Math.Cos(rad) * (rx * 0.72) + Math.Cos(perp) * baseOffset,
                           cy + Math.Sin(rad) * (ry * 0.72) + Math.Sin(perp) * baseOffset);
            Point p2 = new(cx + Math.Cos(rad) * (rx * 0.72) - Math.Cos(perp) * baseOffset,
                           cy + Math.Sin(rad) * (ry * 0.72) - Math.Sin(perp) * baseOffset);
            Point tip = new(cx + Math.Cos(rad) * (rx + 22.0),
                            cy + Math.Sin(rad) * (ry + 22.0));

            poly.Points = new PointCollection { p1, tip, p2 };
        }

        // --- 3. BIBLIOTEKA POSTACI I REKWIZYTÓW (NAKLEJKI PNG Z PRZEZROCZYSTOŚCIĄ) ---
        private void PopulateStickersLibrary()
        {
            StickersLibraryPanel.Children.Clear();

            // Wbudowane ikony/rekwizyty komiksowe (generowane jako PNG z przezroczystością)
            string[] builtInIcons = { "⭐", "💥", "❤️", "👑", "⚡", "🔥", "💀", "💬", "💢", "💧" };
            foreach (var sym in builtInIcons)
            {
                var btn = new Button
                {
                    Content = sym,
                    Width = 42,
                    Height = 42,
                    FontSize = 20,
                    Padding = new Thickness(0),
                    Margin = new Thickness(2),
                    Background = new SolidColorBrush(Color.FromRgb(38, 42, 56)),
                    Foreground = Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(75, 82, 105)),
                    ToolTip = $"Wstaw naklejkę: {sym}"
                };
                btn.Click += (s, e) => AddSymbolSticker(sym);
                StickersLibraryPanel.Children.Add(btn);
            }

            // Zapisane przez użytkownika przezroczyste PNG postaci/rekwizytów z folderu Stickers
            if (Directory.Exists(StickersDir))
            {
                foreach (var file in Directory.GetFiles(StickersDir, "*.png").OrderBy(f => f))
                {
                    AddStickerThumbnailButton(file);
                }
            }
        }

        private void AddStickerThumbnailButton(string pngPath)
        {
            try
            {
                var bmp = ComicProcessor.ProcessToBitmapImage(pngPath, new ComicSettings { Style = ComicStyle.Original }, maxDim: 120);
                var img = new Image { Source = bmp, Width = 36, Height = 36, Stretch = Stretch.Uniform };
                var btn = new Button
                {
                    Content = img,
                    Width = 42,
                    Height = 42,
                    Padding = new Thickness(2),
                    Margin = new Thickness(2),
                    Background = new SolidColorBrush(Color.FromRgb(38, 42, 56)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(45, 212, 191)),
                    ToolTip = $"Wstaw postać/rekwizyt: {System.IO.Path.GetFileNameWithoutExtension(pngPath)}"
                };
                btn.Click += (s, e) => AddImageSticker(pngPath);
                StickersLibraryPanel.Children.Add(btn);
            }
            catch { }
        }

        private void BtnImportSticker_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Obrazy PNG z przezroczystością|*.png;*.webp|Wszystkie obrazy|*.*",
                Multiselect = true
            };
            if (dlg.ShowDialog() == true)
            {
                foreach (var src in dlg.FileNames)
                {
                    string dest = System.IO.Path.Combine(StickersDir, System.IO.Path.GetFileNameWithoutExtension(src) + ".png");
                    File.Copy(src, dest, overwrite: true);
                    AddImageSticker(dest);
                }
                PopulateStickersLibrary();
                TxtStatus.Text = "Dodano postać/rekwizyt PNG do biblioteki i planszy.";
            }
        }

        private void BtnEmbedFreeImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Obrazy|*.png;*.jpg;*.jpeg;*.bmp;*.webp|Wszystkie pliki|*.*",
                Title = "Wybierz obraz do swobodnego osadzenia na planszy"
            };
            if (dlg.ShowDialog() == true)
            {
                string dest = System.IO.Path.Combine(CapturedDir, $"Warstwa_{DateTime.Now:yyyyMMdd_HHmmss_fff}_{System.IO.Path.GetFileName(dlg.FileName)}");
                File.Copy(dlg.FileName, dest, overwrite: true);
                AddImageSticker(dest);
                TxtStatus.Text = "Osadzono obraz na planszy — przeciągaj go myszką lub strzałkami, skaluj kółkiem myszy.";
            }
        }

        private void AddSymbolSticker(string symbol)
        {
            var tb = new TextBlock
            {
                Text = symbol,
                FontSize = 54,
                Foreground = Brushes.White,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 2 }
            };
            var border = new Border
            {
                Child = tb,
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeAll,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = CreateOverlayTransformGroup(1.0, 0.0)
            };
            var meta = new OverlayItemData
            {
                IsSticker = true,
                Text = symbol,
                Left = 110 + (OverlayCanvas.Children.Count % 6) * 26,
                Top = 110 + (OverlayCanvas.Children.Count % 6) * 26,
                Scale = 1.0
            };
            border.Tag = meta;
            AttachInteractiveOverlay(border, tb, meta.Left, meta.Top);
            _selectedOverlay = border;
        }

        private void AddImageSticker(string pngPath)
        {
            if (!File.Exists(pngPath)) return;
            var bmp = ComicProcessor.ProcessToBitmapImage(pngPath, new ComicSettings { Style = ComicStyle.Original }, maxDim: 700);
            var img = new Image
            {
                Source = bmp,
                Width = 180,
                Stretch = Stretch.Uniform
            };
            var border = new Border
            {
                Child = img,
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeAll,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = CreateOverlayTransformGroup(1.0, 0.0),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 6, ShadowDepth = 3, Opacity = 0.35 }
            };
            var meta = new OverlayItemData
            {
                IsSticker = true,
                StickerPath = pngPath,
                Left = 90 + (OverlayCanvas.Children.Count % 6) * 26,
                Top = 90 + (OverlayCanvas.Children.Count % 6) * 26,
                Scale = 1.0
            };
            border.Tag = meta;
            AttachInteractiveOverlay(border, null, meta.Left, meta.Top);
            _selectedOverlay = border;
        }

        // --- 100 EFEKTÓW SFX ---
        private void BtnAddSfx_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string tag) return;
            var parts = tag.Split('|');
            CreateSfxSticker(parts[0], parts[1], parts[2], -7);
        }

        private void BtnAddCustomSfx_Click(object sender, RoutedEventArgs e)
        {
            string custom = PromptInput("Wpisz własny efekt dźwiękowy (np. KRAKS!, ŁUBUDU!, BZZZT!):", "KRAKS!");
            if (!string.IsNullOrWhiteSpace(custom))
            {
                CreateSfxSticker(custom.Trim().ToUpperInvariant(), "#FFE600", "#D92626", -8);
            }
        }

        private void CreateSfxSticker(string word, string fgHex, string bgHex, double angle)
        {
            var fg = (Color)ColorConverter.ConvertFromString(fgHex);
            var bg = (Color)ColorConverter.ConvertFromString(bgHex);

            var tb = new TextBlock
            {
                Text = word,
                FontFamily = new FontFamily("Impact, Arial Black"),
                FontSize = 32,
                Foreground = new SolidColorBrush(fg),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 2, ShadowDepth = 3 }
            };

            var tg = new TransformGroup();
            tg.Children.Add(new ScaleTransform(1, 1));
            tg.Children.Add(new RotateTransform(angle));

            var border = new Border
            {
                Background = new SolidColorBrush(bg),
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(3),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 3, 12, 3),
                Cursor = Cursors.SizeAll,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = tg,
                Child = tb
            };

            var meta = new OverlayItemData
            {
                IsSfx = true,
                Text = word,
                FgHex = fgHex,
                BgHex = bgHex,
                Angle = angle,
                Left = 100 + (OverlayCanvas.Children.Count % 6) * 28,
                Top = 100 + (OverlayCanvas.Children.Count % 6) * 28,
                Scale = 1.0
            };
            border.Tag = meta;
            AttachInteractiveOverlay(border, tb, meta.Left, meta.Top);
            _selectedOverlay = border;
        }

        private void AttachInteractiveOverlay(FrameworkElement el, TextBlock? editableText, double left, double top)
        {
            Canvas.SetLeft(el, left);
            Canvas.SetTop(el, top);

            el.MouseLeftButtonDown += (s, e) =>
            {
                _selectedOverlay = el;
                if (el.Tag is OverlayItemData md)
                {
                    _suppressUiEvents = true;
                    SldBubbleOpacity.Value = md.OpacityPct;
                    LblBubbleOpacity.Text = $"Krycie elementu: {(int)md.OpacityPct}%";
                    SldOverlayRotate.Value = md.Angle;
                    LblOverlayRotate.Text = $"Obrót elementu: {(int)Math.Round(md.Angle)}°";
                    if (!md.IsSfx && !md.IsSticker)
                    {
                        bool isLeft = md.TailAngle > 90 && md.TailAngle < 270;
                        TglTailLeft.IsChecked = isLeft;
                        TglTailRight.IsChecked = !isLeft;
                        TglTailLeft.Background = new SolidColorBrush(isLeft ? Color.FromRgb(47, 111, 237) : Color.FromRgb(52, 56, 72));
                        TglTailRight.Background = new SolidColorBrush(!isLeft ? Color.FromRgb(47, 111, 237) : Color.FromRgb(52, 56, 72));
                        SldTailAngle.Value = md.TailAngle;
                        LblTailAngle.Text = $"Ogonek 360°: {(int)md.TailAngle}°";
                        SldBubbleFontSize.Value = md.FontSize;
                        LblBubbleSize.Text = $"{(int)md.FontSize} pt";
                    }
                    _suppressUiEvents = false;
                }

                if (e.ClickCount == 2 && editableText != null)
                {
                    string edited = PromptInput("Edytuj tekst:", editableText.Text);
                    if (!string.IsNullOrWhiteSpace(edited))
                    {
                        editableText.Text = edited;
                        if (el.Tag is OverlayItemData metaEdit) metaEdit.Text = edited;
                    }
                    e.Handled = true;
                    return;
                }
                _draggedElement = el;
                _dragOffset = e.GetPosition(el);
                el.CaptureMouse();
                e.Handled = true;
            };

            el.MouseMove += (s, e) =>
            {
                if (_draggedElement == el && el.IsMouseCaptured)
                {
                    var pos = e.GetPosition(OverlayCanvas);
                    Canvas.SetLeft(el, pos.X - _dragOffset.X);
                    Canvas.SetTop(el, pos.Y - _dragOffset.Y);
                }
            };

            el.MouseLeftButtonUp += (s, e) =>
            {
                if (_draggedElement == el)
                {
                    el.ReleaseMouseCapture();
                    _draggedElement = null;
                }
            };

            el.MouseWheel += (s, e) =>
            {
                ScaleTransform? st = el.RenderTransform as ScaleTransform;
                if (st == null && el.RenderTransform is TransformGroup tg)
                    st = tg.Children.OfType<ScaleTransform>().FirstOrDefault();

                if (st != null)
                {
                    double step = e.Delta > 0 ? 0.1 : -0.1;
                    double next = Math.Clamp(st.ScaleX + step, 0.35, 3.2);
                    st.ScaleX = next;
                    st.ScaleY = next;
                    e.Handled = true;
                }
            };

            el.MouseRightButtonDown += (s, e) =>
            {
                OverlayCanvas.Children.Remove(el);
                if (_selectedOverlay == el) _selectedOverlay = null;
                e.Handled = true;
            };

            OverlayCanvas.Children.Add(el);
        }

        private string PromptInput(string title, string defaultText)
        {
            var win = new Window
            {
                Title = "3xPik",
                Width = 400,
                Height = 165,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(Color.FromRgb(30, 32, 41)),
                Foreground = Brushes.White
            };
            var sp = new StackPanel { Margin = new Thickness(14) };
            sp.Children.Add(new TextBlock { Text = title, Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap });
            var tb = new TextBox { Text = defaultText, Padding = new Thickness(6), Background = new SolidColorBrush(Color.FromRgb(42, 45, 58)), Foreground = Brushes.White };
            tb.SelectAll();
            sp.Children.Add(tb);
            var okBtn = new Button { Content = "OK", Width = 90, Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, Background = new SolidColorBrush(Color.FromRgb(47, 111, 237)), Foreground = Brushes.White, IsDefault = true };
            okBtn.Click += (s, e) => { win.DialogResult = true; win.Close(); };
            sp.Children.Add(okBtn);
            win.Content = sp;
            tb.Focus();
            return win.ShowDialog() == true ? tb.Text : "";
        }

        private void BtnClearBubbles_Click(object sender, RoutedEventArgs e)
        {
            OverlayCanvas.Children.Clear();
            _selectedOverlay = null;
        }

        // --- 4. WKLEJANIE ZE SCHOWKA (CTRL+V) ORAZ SKANOWANIE BEZPOŚREDNIE (WIA) ---
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.FocusedElement is TextBox) return; // Nie przechwytuj gdy użytkownik pisze w polu tekstowym

            if (e.Key == Key.Z && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                BtnGlobalUndo_Click(sender, e);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.Y && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                BtnGlobalRedo_Click(sender, e);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.V && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                BtnPasteClipboard_Click(sender, e);
                e.Handled = true;
                return;
            }

            if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
            {
                double step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 25.0 : 8.0;
                double dx = e.Key == Key.Left ? -step : (e.Key == Key.Right ? step : 0);
                double dy = e.Key == Key.Up ? -step : (e.Key == Key.Down ? step : 0);

                if (_selectedOverlay != null && OverlayCanvas.Children.Contains(_selectedOverlay))
                {
                    Canvas.SetLeft(_selectedOverlay, Canvas.GetLeft(_selectedOverlay) + dx);
                    Canvas.SetTop(_selectedOverlay, Canvas.GetTop(_selectedOverlay) + dy);
                    e.Handled = true;
                }
                else if (_selectedSlot != null && !string.IsNullOrEmpty(_selectedSlot.SourcePath))
                {
                    NudgeSelectedSlotPan(dx, dy);
                    e.Handled = true;
                }
            }
        }

        private void BtnPasteClipboard_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            try
            {
                if (Clipboard.ContainsImage())
                {
                    var bmpSrc = Clipboard.GetImage();
                    if (bmpSrc != null)
                    {
                        int pw = bmpSrc.PixelWidth;
                        int ph = bmpSrc.PixelHeight;
                        var conv = new FormatConvertedBitmap(bmpSrc, PixelFormats.Bgra32, null, 0);
                        int stride = pw * 4;
                        byte[] pixels = new byte[ph * stride];
                        conv.CopyPixels(pixels, stride, 0);

                        string filePath = System.IO.Path.Combine(CapturedDir, $"Schowek_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
                        byte[] pngBytes = ComicProcessor.EncodeBgraToPngBytes(pixels, pw, ph, preserveAlpha: false);
                        File.WriteAllBytes(filePath, pngBytes);

                        ApplyPhotoToSlot(_selectedSlot, filePath);
                        TxtStatus.Text = "Wklejono obraz ze schowka (Ctrl+V) do aktywnego kadru!";
                        return;
                    }
                }
                else if (Clipboard.ContainsFileDropList())
                {
                    var files = Clipboard.GetFileDropList();
                    if (files.Count > 0 && !string.IsNullOrEmpty(files[0]))
                    {
                        ApplyPhotoToSlot(_selectedSlot, files[0]!);
                        return;
                    }
                }
                TxtStatus.Text = "Schowek Windows nie zawiera obrazu ani pliku graficznego.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd wklejania ze schowka: {ex.Message}", "3xPik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnScanImage_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null) return;
            try
            {
                Type? wiaType = Type.GetTypeFromProgID("WIA.CommonDialog");
                if (wiaType == null)
                {
                    MessageBox.Show("Systemowa usługa skanowania WIA nie jest dostępna na tym komputerze.", "3xPik", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                dynamic dialog = Activator.CreateInstance(wiaType)!;
                // ShowAcquireImage(DeviceType=1 Scanner, Intent=1 Color, Bias=1 MaximizeQuality, FormatID="{B96B3CAF-0728-11D3-9D7B-0000F81EF32E}" PNG, AlwaysSelectDevice=false, UseCommonUI=true, CancelError=false)
                dynamic? imageFile = dialog.ShowAcquireImage(1, 1, 1, "{B96B3CAF-0728-11D3-9D7B-0000F81EF32E}", false, true, false);
                if (imageFile != null)
                {
                    string scanPath = System.IO.Path.Combine(CapturedDir, $"Skan_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                    imageFile.SaveFile(scanPath);
                    ApplyPhotoToSlot(_selectedSlot, scanPath);
                    TxtStatus.Text = $"Zeskanowano obraz prosto ze skanera: {System.IO.Path.GetFileName(scanPath)}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Nie udało się pobrać obrazu ze skanera (sprawdź czy skaner jest włączony i podłączony):\n{ex.Message}", "3xPik - Skaner", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // --- ZARZĄDZANIE WIELOMA STRONAMI ---
        private void SaveCurrentEditorToPage(int pageIndex)
        {
            if (pageIndex < 0 || pageIndex >= _pages.Count) return;
            var page = _pages[pageIndex];
            page.LayoutTag = (CmbLayout.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "V11_4Grid2x2";
            page.Gutter = SldGutter.Value;
            page.ShowHeader = ChkPageHeader.IsChecked == true;
            page.HeaderTitle = TxtPageTitle.Text;
            page.Slots = _slots.Select(s => s.CreateSnapshot()).ToList();

            var overlays = new List<OverlayItemData>();
            foreach (UIElement child in OverlayCanvas.Children)
            {
                if (child is FrameworkElement fe && fe.Tag is OverlayItemData meta)
                {
                    var clone = meta.Clone();
                    clone.Left = Canvas.GetLeft(fe);
                    clone.Top = Canvas.GetTop(fe);
                    ScaleTransform? st = fe.RenderTransform as ScaleTransform;
                    if (st == null && fe.RenderTransform is TransformGroup tg)
                        st = tg.Children.OfType<ScaleTransform>().FirstOrDefault();
                    clone.Scale = st?.ScaleX ?? 1.0;
                    overlays.Add(clone);
                }
            }
            page.Overlays = overlays;

            if (TabletInkCanvas.Strokes.Count > 0)
            {
                using var ms = new MemoryStream();
                TabletInkCanvas.Strokes.Save(ms);
                page.InkStrokesBase64 = Convert.ToBase64String(ms.ToArray());
            }
            else
            {
                page.InkStrokesBase64 = null;
            }
        }

        private void LoadPageToEditor(int pageIndex)
        {
            if (pageIndex < 0 || pageIndex >= _pages.Count) return;
            _currentPageIndex = pageIndex;
            var page = _pages[pageIndex];

            _suppressUiEvents = true;
            try
            {
                foreach (var item in CmbLayout.Items)
                {
                    if (item is ComboBoxItem cbi && cbi.Tag?.ToString() == page.LayoutTag)
                    {
                        CmbLayout.SelectedItem = cbi;
                        break;
                    }
                }
                SldGutter.Value = page.Gutter;
                SldBorderThick.Value = page.BorderThickness;
                LblBorderThick.Text = $"Ramka: {(int)page.BorderThickness} px";
                foreach (var item in CmbBorderStyle.Items)
                {
                    if (item is ComboBoxItem cbi && cbi.Tag?.ToString() == page.BorderStyle)
                    {
                        CmbBorderStyle.SelectedItem = cbi;
                        break;
                    }
                }
                ExportSurface.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(page.PageBgHex));
                foreach (var item in CmbScreentone.Items)
                    if (item is ComboBoxItem cbi && cbi.Tag?.ToString() == page.ScreentoneTag) { CmbScreentone.SelectedItem = cbi; break; }
                foreach (var item in CmbGlobalLut.Items)
                    if (item is ComboBoxItem cbi && cbi.Tag?.ToString() == page.LutTag) { CmbGlobalLut.SelectedItem = cbi; break; }
                ApplyPageOverlayFx(page.ScreentoneTag, page.LutTag);
                ChkPageHeader.IsChecked = page.ShowHeader;
                TxtPageTitle.Text = page.HeaderTitle;
                ComicHeaderBanner.Visibility = page.ShowHeader ? Visibility.Visible : Visibility.Collapsed;
                UpdateHeaderBannerDisplay(pageIndex);
            }
            finally
            {
                _suppressUiEvents = false;
            }

            BuildLayout(page.LayoutTag, preservePhotos: false);
            if (page.Slots.Count > 0 && page.Slots.All(s => s.Quad != null))
            {
                PanelsCanvas.Children.Clear();
                _cornerHandles.Clear();
                _slots.Clear();
                _selectedSlot = null;
                foreach (var snap in page.Slots)
                {
                    AddSlotWithQuad(snap.Quad!.Clone());
                    RestoreSnapshotToSlot(_slots[^1], snap, pushUndo: false);
                }
                UpdateGutters();
            }
            else
            {
                int count = Math.Min(page.Slots.Count, _slots.Count);
                for (int i = 0; i < count; i++)
                {
                    RestoreSnapshotToSlot(_slots[i], page.Slots[i], pushUndo: false);
                }
            }

            OverlayCanvas.Children.Clear();
            _selectedOverlay = null;
            foreach (var ov in page.Overlays)
            {
                SpawnOverlayFromData(ov);
            }

            TabletInkCanvas.Strokes.Clear();
            if (!string.IsNullOrEmpty(page.InkStrokesBase64))
            {
                try
                {
                    byte[] isfBytes = Convert.FromBase64String(page.InkStrokesBase64);
                    using var ms = new MemoryStream(isfBytes);
                    TabletInkCanvas.Strokes = new StrokeCollection(ms);
                }
                catch { }
            }

            if (_slots.Count > 0) SelectSlot(_slots[0]);
            UpdatePageLabel();
        }

        private void SpawnOverlayFromData(OverlayItemData ov)
        {
            if (ov.IsSfx)
            {
                CreateSfxSticker(ov.Text, ov.FgHex, ov.BgHex, ov.Angle);
            }
            else if (ov.IsSticker)
            {
                if (!string.IsNullOrEmpty(ov.StickerPath))
                    AddImageSticker(ov.StickerPath);
                else
                    AddSymbolSticker(ov.Text);
            }
            else
            {
                AddProBubble(ov.Text, ov.Type, ov.FontName, ov.FontSize, ov.TailAngle, ov.OpacityPct, ov.CustomBgHex, ov.CustomFgHex);
            }

            if (OverlayCanvas.Children.Count > 0 && OverlayCanvas.Children[^1] is FrameworkElement added)
            {
                Canvas.SetLeft(added, ov.Left);
                Canvas.SetTop(added, ov.Top);
                ApplyElementOpacity(added, ov.OpacityPct);
                if (added.Tag is OverlayItemData md)
                    md.OpacityPct = ov.OpacityPct;

                ScaleTransform? st = added.RenderTransform as ScaleTransform;
                if (st == null && added.RenderTransform is TransformGroup tg)
                    st = tg.Children.OfType<ScaleTransform>().FirstOrDefault();
                if (st != null)
                {
                    st.ScaleX = ov.Scale;
                    st.ScaleY = ov.Scale;
                }
                if (added.RenderTransform is TransformGroup tgRot)
                {
                    var rt = tgRot.Children.OfType<RotateTransform>().FirstOrDefault();
                    if (rt != null) rt.Angle = ov.Angle;
                }
            }
        }

        private void UpdatePageLabel()
        {
            LblPageInfo.Text = _isEnglish
                ? $"Page {_currentPageIndex + 1} / {_pages.Count}"
                : $"Strona {_currentPageIndex + 1} z {_pages.Count}";

            if (CmbPageJump != null)
            {
                _suppressUiEvents = true;
                CmbPageJump.Items.Clear();
                for (int i = 0; i < _pages.Count; i++)
                {
                    string lbl = (i == 0 && ChkCoverMode.IsChecked == true)
                        ? (_isEnglish ? "Page 1 (Cover)" : "Str. 1 (Okładka)")
                        : (_isEnglish ? $"Page {i + 1}" : $"Strona {i + 1}");
                    CmbPageJump.Items.Add(lbl);
                }
                if (_currentPageIndex >= 0 && _currentPageIndex < CmbPageJump.Items.Count)
                    CmbPageJump.SelectedIndex = _currentPageIndex;
                _suppressUiEvents = false;
            }
        }

        private void CmbPageJump_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            int idx = CmbPageJump.SelectedIndex;
            if (idx >= 0 && idx < _pages.Count && idx != _currentPageIndex)
            {
                SaveCurrentEditorToPage(_currentPageIndex);
                LoadPageToEditor(idx);
            }
        }

        private void BtnMovePageLeft_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPageIndex <= 0) return;
            SaveCurrentEditorToPage(_currentPageIndex);
            var pg = _pages[_currentPageIndex];
            _pages.RemoveAt(_currentPageIndex);
            _pages.Insert(_currentPageIndex - 1, pg);
            LoadPageToEditor(_currentPageIndex - 1);
            TxtStatus.Text = $"Przesunięto stronę na pozycję {_currentPageIndex + 1}.";
        }

        private void BtnMovePageRight_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPageIndex >= _pages.Count - 1) return;
            SaveCurrentEditorToPage(_currentPageIndex);
            var pg = _pages[_currentPageIndex];
            _pages.RemoveAt(_currentPageIndex);
            _pages.Insert(_currentPageIndex + 1, pg);
            LoadPageToEditor(_currentPageIndex + 1);
            TxtStatus.Text = $"Przesunięto stronę na pozycję {_currentPageIndex + 1}.";
        }

        private void BtnPrevPage_Click(object sender, RoutedEventArgs e)
        {
            if (_pages.Count <= 1) return;
            SaveCurrentEditorToPage(_currentPageIndex);
            LoadPageToEditor((_currentPageIndex - 1 + _pages.Count) % _pages.Count);
        }

        private void BtnNextPage_Click(object sender, RoutedEventArgs e)
        {
            if (_pages.Count <= 1) return;
            SaveCurrentEditorToPage(_currentPageIndex);
            LoadPageToEditor((_currentPageIndex + 1) % _pages.Count);
        }

        private void BtnAddPage_Click(object sender, RoutedEventArgs e)
        {
            SaveCurrentEditorToPage(_currentPageIndex);
            string currentLayout = (CmbLayout.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "V11_4Grid2x2";
            _pages.Add(new ComicPageData { LayoutTag = currentLayout, Gutter = SldGutter.Value });
            LoadPageToEditor(_pages.Count - 1);
            TxtStatus.Text = $"Dodano nową stronę ({_pages.Count}).";
        }

        private void BtnDuplicatePage_Click(object sender, RoutedEventArgs e)
        {
            SaveCurrentEditorToPage(_currentPageIndex);
            _pages.Insert(_currentPageIndex + 1, _pages[_currentPageIndex].Clone());
            LoadPageToEditor(_currentPageIndex + 1);
            TxtStatus.Text = $"Zduplikowano stronę jako Strona {_currentPageIndex + 1}.";
        }

        private void BtnDeletePage_Click(object sender, RoutedEventArgs e)
        {
            if (_pages.Count <= 1)
            {
                TxtStatus.Text = "Nie można usunąć jedynej strony w projekcie.";
                return;
            }
            _pages.RemoveAt(_currentPageIndex);
            LoadPageToEditor(Math.Min(_currentPageIndex, _pages.Count - 1));
            TxtStatus.Text = $"Usunięto stronę. Pozostało stron: {_pages.Count}.";
        }

        // --- 6. ZAPIS / ODCZYT PROJEKTU (.KOMIKS) + AUTO-SAVE ---
        private void PerformAutoSave()
        {
            try
            {
                SaveCurrentEditorToPage(_currentPageIndex);
                // Zapisujemy kopię roboczą tylko jeśli użytkownik wczytał jakiekolwiek zdjęcie, dymek lub rysunek
                bool hasContent = _pages.Any(p => p.Slots.Any(s => !string.IsNullOrEmpty(s.SourcePath)) || p.Overlays.Count > 0 || !string.IsNullOrEmpty(p.InkStrokesBase64));
                if (!hasContent) return;

                var proj = new ComicProjectFile
                {
                    AppVersion = "2.0.0", CoverMode = ChkCoverMode.IsChecked == true,
                    CurrentPageIndex = _currentPageIndex,
                    Pages = _pages
                };
                File.WriteAllText(AutoSavePath, JsonSerializer.Serialize(proj, new JsonSerializerOptions { WriteIndented = true }));
                TxtStatus.Text = $"Auto-zapis kopii zapasowej ({DateTime.Now:HH:mm}) • Gotowy.";
            }
            catch { }
        }

        private void CheckAutoSaveRecovery()
        {
            try
            {
                if (!File.Exists(AutoSavePath)) return;
                var info = new FileInfo(AutoSavePath);
                if ((DateTime.Now - info.LastWriteTime).TotalHours > 48) return;

                var res = MessageBox.Show(
                    $"Znaleziono automatyczną kopię zapasową projektu z {info.LastWriteTime:dd.MM.yyyy HH:mm}.\nCzy przywrócić ostatnią sesję?",
                    "3xPik - Odzyskiwanie Auto-Save",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (res == MessageBoxResult.Yes)
                {
                    LoadProjectFromPath(AutoSavePath);
                }
            }
            catch { }
        }

        private void BtnSaveProject_Click(object sender, RoutedEventArgs e)
        {
            SaveCurrentEditorToPage(_currentPageIndex);
            var dlg = new SaveFileDialog
            {
                Filter = "Projekt 3xPik|*.3xpik|Projekt Komiksownik|*.komiks|Wszystkie pliki|*.*",
                FileName = $"Projekt_3xPik_{DateTime.Now:yyyyMMdd_HHmm}.3xpik"
            };
            if (dlg.ShowDialog() == true)
            {
                var proj = new ComicProjectFile
                {
                    AppVersion = "2.0.0", CoverMode = ChkCoverMode.IsChecked == true,
                    CurrentPageIndex = _currentPageIndex,
                    Pages = _pages
                };
                File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(proj, new JsonSerializerOptions { WriteIndented = true }));
                TxtStatus.Text = $"Zapisano projekt ({_pages.Count} str.): {dlg.FileName}";
            }
        }

        private void BtnLoadProject_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Projekty 3xPik / Komiksownik|*.3xpik;*.komiks|Wszystkie pliki|*.*" };
            if (dlg.ShowDialog() == true)
                LoadProjectFromPath(dlg.FileName);
        }

        private void LoadProjectFromPath(string path)
        {
            try
            {
                if (!SecurityShield.ValidateProjectFile(path, out string json, out string secErr))
                {
                    MessageBox.Show($"🛡️ Tarcza Bezpieczeństwa zablokowała projekt:\n{secErr}", "3xPik — Ochrona", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var proj = JsonSerializer.Deserialize<ComicProjectFile>(json, SecurityShield.SafeJsonOptions);
                if (proj == null || proj.Pages == null || proj.Pages.Count == 0)
                    throw new InvalidDataException("Plik projektu jest pusty lub nieprawidłowy.");

                _suppressUiEvents = true;
                ChkCoverMode.IsChecked = proj.CoverMode;
                _suppressUiEvents = false;
                _pages.Clear();
                _pages.AddRange(proj.Pages);
                LoadPageToEditor(Math.Clamp(proj.CurrentPageIndex, 0, _pages.Count - 1));
                TxtStatus.Text = $"Wczytano projekt ({_pages.Count} str.): {System.IO.Path.GetFileName(path)}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd wczytywania projektu: {ex.Message}", "3xPik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- 1 & 5. EKSPORT: PDF, CBZ (CZYTNIKI KOMIKSÓW), HURTOWY PNG, POJEDYNCZY PNG/JPG ---
        private List<(byte[] BgraPixels, int Width, int Height)> RenderAllPagesRaw(double dpi = 192)
        {
            SaveCurrentEditorToPage(_currentPageIndex);
            int originalPage = _currentPageIndex;
            double savedScale = PageScaleTransform.ScaleX;
            var results = new List<(byte[] BgraPixels, int Width, int Height)>();

            try
            {
                PageScaleTransform.ScaleX = 1.0;
                PageScaleTransform.ScaleY = 1.0;
                for (int i = 0; i < _pages.Count; i++)
                {
                    LoadPageToEditor(i);
                    ApplyPanelBorderStyles(forExport: true);
                    UpdatePanelSizeBadgesVisibility(forceHide: true);
                    foreach (var h in _cornerHandles) h.Visibility = Visibility.Collapsed;
                    ExportSurface.UpdateLayout();

                    int pw = (int)(ExportSurface.ActualWidth * dpi / 96.0);
                    int ph = (int)(ExportSurface.ActualHeight * dpi / 96.0);
                    var rtb = new RenderTargetBitmap(pw, ph, dpi, dpi, PixelFormats.Pbgra32);
                    rtb.Render(ExportSurface);

                    int stride = pw * 4;
                    byte[] pixels = new byte[ph * stride];
                    rtb.CopyPixels(pixels, stride, 0);
                    results.Add((pixels, pw, ph));
                }
            }
            finally
            {
                PageScaleTransform.ScaleX = savedScale;
                PageScaleTransform.ScaleY = savedScale;
                LoadPageToEditor(originalPage);
            }
            return results;
        }

        private void BtnExportPdf_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Dokument PDF|*.pdf",
                FileName = $"Komiks_Calosc_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var rawPages = RenderAllPagesRaw(_exportDpi);
                if (ChkCropMarks.IsChecked == true)
                {
                    rawPages = rawPages.Select(p => ComicProcessor.AddPrintCropMarks(p.BgraPixels, p.Width, p.Height)).ToList();
                }
                var jpegPages = rawPages
                    .Select(p => (ComicProcessor.EncodeBgraToJpegBytes(p.BgraPixels, p.Width, p.Height, 94), p.Width, p.Height))
                    .ToList();
                ComicProcessor.SaveMultiPagePdf(jpegPages, dlg.FileName);
                TxtStatus.Text = $"Wyeksportowano wielostronicowy PDF ({jpegPages.Count} str.): {dlg.FileName}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd eksportu PDF: {ex.Message}", "3xPik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExportCbz_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Archiwum Komiksowe CBZ|*.cbz",
                FileName = $"Komiks_{DateTime.Now:yyyyMMdd_HHmm}.cbz"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var rawPages = RenderAllPagesRaw(_exportDpi);
                var pngPages = rawPages
                    .Select(p => ComicProcessor.EncodeBgraToPngBytes(p.BgraPixels, p.Width, p.Height))
                    .ToList();
                ComicProcessor.SaveCbzArchive(pngPages, dlg.FileName, TxtPageTitle.Text);
                TxtStatus.Text = $"Wyeksportowano komiks CBZ ({pngPages.Count} str.): {dlg.FileName}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd eksportu CBZ: {ex.Message}", "3xPik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExportWebtoon_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Pasek Webtoon PNG|*.png",
                FileName = $"3xPik_Webtoon_{DateTime.Now:yyyyMMdd_HHmm}.png"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var rawPages = RenderAllPagesRaw(_exportDpi);
                ComicProcessor.SaveWebtoonStripPng(rawPages, dlg.FileName, gapPx: 14);
                TxtStatus.Text = $"Wyeksportowano ciągły pasek Webtoon ({rawPages.Count} str.): {dlg.FileName}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd eksportu Webtoon: {ex.Message}", "3xPik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExportBatchPng_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Seria obrazów PNG|*.png",
                FileName = "Strona.png",
                Title = "Wybierz folder i nazwę bazową dla serii stron PNG"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                string dir = System.IO.Path.GetDirectoryName(dlg.FileName)!;
                string baseName = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
                var rawPages = RenderAllPagesRaw(_exportDpi);
                for (int i = 0; i < rawPages.Count; i++)
                {
                    var p = rawPages[i];
                    string outFile = System.IO.Path.Combine(dir, $"{baseName}_{i + 1:D3}.png");
                    ComicProcessor.SaveBgraPixels(p.BgraPixels, p.Width, p.Height, outFile, isJpg: false);
                }
                TxtStatus.Text = $"Wyeksportowano hurtowo {rawPages.Count} plików PNG do folderu: {dir}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd eksportu hurtowego PNG: {ex.Message}", "3xPik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportPage(bool isJpg)
        {
            ApplyPanelBorderStyles(forExport: true);
            UpdatePanelSizeBadgesVisibility(forceHide: true);
            foreach (var h in _cornerHandles) h.Visibility = Visibility.Collapsed;

            var dlg = new SaveFileDialog
            {
                Filter = isJpg ? "Obraz JPEG|*.jpg" : "Obraz PNG|*.png",
                FileName = $"Komiks_{DateTime.Now:yyyyMMdd_HHmm}"
            };

            if (dlg.ShowDialog() == true)
            {
                double savedScale = PageScaleTransform.ScaleX;
                PageScaleTransform.ScaleX = 1.0;
                PageScaleTransform.ScaleY = 1.0;
                ExportSurface.UpdateLayout();
                double dpi = _exportDpi;
                int pw = (int)(ExportSurface.ActualWidth * dpi / 96.0);
                int ph = (int)(ExportSurface.ActualHeight * dpi / 96.0);
                var rtb = new RenderTargetBitmap(pw, ph, dpi, dpi, PixelFormats.Pbgra32);
                rtb.Render(ExportSurface);

                int stride = pw * 4;
                byte[] pixels = new byte[ph * stride];
                rtb.CopyPixels(pixels, stride, 0);
                ComicProcessor.SaveBgraPixels(pixels, pw, ph, dlg.FileName, isJpg);
                PageScaleTransform.ScaleX = savedScale;
                PageScaleTransform.ScaleY = savedScale;
                TxtStatus.Text = $"Zapisano planszę: {dlg.FileName}";
            }

            UpdatePanelSizeBadgesVisibility(forceHide: false);
            foreach (var h in _cornerHandles) h.Visibility = Visibility.Visible;
            if (_selectedSlot != null) SelectSlot(_selectedSlot);
        }

        private void BtnExportPng_Click(object sender, RoutedEventArgs e) => ExportPage(false);
        private void BtnExportJpg_Click(object sender, RoutedEventArgs e) => ExportPage(true);

        private void BtnTheme_Click(object sender, RoutedEventArgs e)
        {
            _isDarkTheme = !_isDarkTheme;
            if (_isDarkTheme)
            {
                Background = new SolidColorBrush(Color.FromRgb(24, 25, 31));
                Foreground = new SolidColorBrush(Color.FromRgb(240, 242, 245));
                TopBar.Background = StatusBar.Background = new SolidColorBrush(Color.FromRgb(34, 36, 46));
                LeftPanel.Background = RightPanel.Background = PageBar.Background = new SolidColorBrush(Color.FromRgb(30, 32, 41));
                WorkspaceBg.Background = new SolidColorBrush(Color.FromRgb(18, 19, 24));
                BtnTheme.Content = "☀️";
            }
            else
            {
                Background = new SolidColorBrush(Color.FromRgb(242, 244, 248));
                Foreground = new SolidColorBrush(Color.FromRgb(25, 28, 36));
                TopBar.Background = StatusBar.Background = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                LeftPanel.Background = RightPanel.Background = PageBar.Background = new SolidColorBrush(Color.FromRgb(248, 249, 252));
                WorkspaceBg.Background = new SolidColorBrush(Color.FromRgb(224, 228, 236));
                BtnTheme.Content = "🌙";
            }
        }

        // =========================================================================
        // 3xPik v2.0.0 PRO: USTAWIENIA, GLOBALNE UNDO/REDO, STORYBOARD, LUT/RASTER,
        //                   EPUB, POJEDYNCZY KADR, DPI I TARCZA BEZPIECZEŃSTWA
        // =========================================================================
        private void LoadUserSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;
                string json = File.ReadAllText(SettingsPath);
                var st = JsonSerializer.Deserialize<UserAppSettings>(json, SecurityShield.SafeJsonOptions);
                if (st == null) return;

                _suppressUiEvents = true;
                _exportDpi = st.ExportDpi is 150 or 192 or 300 ? st.ExportDpi : 192.0;
                foreach (var item in CmbExportDpi.Items)
                    if (item is ComboBoxItem cbi && cbi.Tag?.ToString() == ((int)_exportDpi).ToString()) { CmbExportDpi.SelectedItem = cbi; break; }
                ChkCropMarks.IsChecked = st.CropMarks;
                if (st.WindowWidth >= 900 && st.WindowHeight >= 600)
                {
                    Width = st.WindowWidth;
                    Height = st.WindowHeight;
                }
                _suppressUiEvents = false;

                ApplyLanguageUi(st.LangCode ?? "PL");
                if (!st.IsDarkTheme && _isDarkTheme) BtnTheme_Click(this, new RoutedEventArgs());
            }
            catch { }
        }

        private void SaveUserSettings()
        {
            try
            {
                var st = new UserAppSettings
                {
                    IsDarkTheme = _isDarkTheme,
                    LangCode = _langCode,
                    ExportDpi = _exportDpi,
                    CropMarks = ChkCropMarks.IsChecked == true,
                    WindowWidth = Width,
                    WindowHeight = Height
                };
                File.WriteAllText(SettingsPath, JsonSerializer.Serialize(st, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        private void PushPageUndoSnapshot()
        {
            if (_currentPageIndex < 0 || _currentPageIndex >= _pages.Count) return;
            SaveCurrentEditorToPage(_currentPageIndex);
            _pageUndoStack.Push(_pages[_currentPageIndex].Clone());
            _pageRedoStack.Clear();
            while (_pageUndoStack.Count > 25)
            {
                var list = _pageUndoStack.ToList();
                list.RemoveAt(list.Count - 1);
                _pageUndoStack.Clear();
                for (int i = list.Count - 1; i >= 0; i--) _pageUndoStack.Push(list[i]);
            }
        }

        private void BtnGlobalUndo_Click(object sender, RoutedEventArgs e)
        {
            if (_pageUndoStack.Count == 0)
            {
                TxtStatus.Text = "Brak kroków do cofnięcia na bieżącej stronie.";
                return;
            }
            SaveCurrentEditorToPage(_currentPageIndex);
            _pageRedoStack.Push(_pages[_currentPageIndex].Clone());
            _pages[_currentPageIndex] = _pageUndoStack.Pop();
            LoadPageToEditor(_currentPageIndex);
            TxtStatus.Text = "Cofnięto ostatnią zmianę na stronie (Ctrl+Z).";
        }

        private void BtnGlobalRedo_Click(object sender, RoutedEventArgs e)
        {
            if (_pageRedoStack.Count == 0)
            {
                TxtStatus.Text = "Brak kroków do ponowienia.";
                return;
            }
            SaveCurrentEditorToPage(_currentPageIndex);
            _pageUndoStack.Push(_pages[_currentPageIndex].Clone());
            _pages[_currentPageIndex] = _pageRedoStack.Pop();
            LoadPageToEditor(_currentPageIndex);
            TxtStatus.Text = "Ponowiono zmianę na stronie (Ctrl+Y).";
        }

        private void CmbExportDpi_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            if (CmbExportDpi.SelectedItem is ComboBoxItem cbi && double.TryParse(cbi.Tag?.ToString(), out double dpi))
            {
                _exportDpi = dpi;
                TxtStatus.Text = $"Ustawiono rozdzielczość eksportu: {(int)dpi} DPI.";
            }
        }

        private void ChkCropMarks_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            TxtStatus.Text = ChkCropMarks.IsChecked == true
                ? "Włączono spady i znaczniki cięcia dla eksportu PDF (Druk)."
                : "Wyłączono znaczniki cięcia dla PDF.";
        }

        private void PageOverlayFx_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUiReady || _suppressUiEvents) return;
            string stTag = (CmbScreentone.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "none";
            string lutTag = (CmbGlobalLut.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "none";
            if (_currentPageIndex >= 0 && _currentPageIndex < _pages.Count)
            {
                _pages[_currentPageIndex].ScreentoneTag = stTag;
                _pages[_currentPageIndex].LutTag = lutTag;
            }
            ApplyPageOverlayFx(stTag, lutTag);
        }

        private void ApplyPageOverlayFx(string screentoneTag, string lutTag)
        {
            if (ScreentoneOverlay == null || GlobalLutOverlay == null) return;

            if (screentoneTag == "none")
            {
                ScreentoneOverlay.Visibility = Visibility.Collapsed;
            }
            else
            {
                var dg = new DrawingGroup();
                if (screentoneTag == "dots")
                {
                    dg.Children.Add(new GeometryDrawing(Brushes.Black, null, new EllipseGeometry(new Point(4, 4), 1.6, 1.6)));
                    var db = new DrawingBrush(dg) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 8, 8), ViewportUnits = BrushMappingMode.Absolute };
                    ScreentoneOverlay.Fill = db;
                }
                else if (screentoneTag == "diagonal")
                {
                    dg.Children.Add(new GeometryDrawing(null, new Pen(Brushes.Black, 1.2), new LineGeometry(new Point(0, 8), new Point(8, 0))));
                    var db = new DrawingBrush(dg) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 8, 8), ViewportUnits = BrushMappingMode.Absolute };
                    ScreentoneOverlay.Fill = db;
                }
                else if (screentoneTag == "grid")
                {
                    var pen = new Pen(Brushes.Black, 0.9);
                    dg.Children.Add(new GeometryDrawing(null, pen, new LineGeometry(new Point(0, 0), new Point(10, 0))));
                    dg.Children.Add(new GeometryDrawing(null, pen, new LineGeometry(new Point(0, 0), new Point(0, 10))));
                    var db = new DrawingBrush(dg) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 10, 10), ViewportUnits = BrushMappingMode.Absolute };
                    ScreentoneOverlay.Fill = db;
                }
                else
                {
                    ScreentoneOverlay.Fill = new SolidColorBrush(Color.FromRgb(210, 180, 130));
                }
                ScreentoneOverlay.Visibility = Visibility.Visible;
            }

            GlobalLutOverlay.Visibility = lutTag == "none" ? Visibility.Collapsed : Visibility.Visible;
            GlobalLutOverlay.Fill = lutTag switch
            {
                "warm" => new SolidColorBrush(Color.FromRgb(255, 168, 60)),
                "noir" => new SolidColorBrush(Color.FromRgb(30, 58, 110)),
                "cinema" => new LinearGradientBrush(Color.FromRgb(0, 128, 145), Color.FromRgb(235, 120, 40), 45),
                "sepia" => new SolidColorBrush(Color.FromRgb(145, 95, 45)),
                _ => Brushes.Transparent
            };
        }

        private void BtnExportEpub_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "E-book Komiksowy EPUB|*.epub",
                FileName = $"3xPik_Komiks_{DateTime.Now:yyyyMMdd_HHmm}.epub"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var rawPages = RenderAllPagesRaw(_exportDpi);
                var pngPages = rawPages
                    .Select(p => ComicProcessor.EncodeBgraToPngBytes(p.BgraPixels, p.Width, p.Height))
                    .ToList();
                ComicProcessor.SaveEpubArchive(pngPages, dlg.FileName, TxtPageTitle.Text);
                TxtStatus.Text = $"Wyeksportowano e-book EPUB ({pngPages.Count} str., {(int)_exportDpi} DPI): {dlg.FileName}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Błąd eksportu EPUB: {ex.Message}", "3xPik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExportSinglePanel_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSlot == null)
            {
                MessageBox.Show("Najpierw zaznacz kadr do zapisania.", "3xPik", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dlg = new SaveFileDialog
            {
                Filter = "Obraz PNG|*.png",
                FileName = $"3xPik_Kadr_{_slots.IndexOf(_selectedSlot) + 1}_{DateTime.Now:yyyyMMdd_HHmm}.png"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                UpdatePanelSizeBadgesVisibility(forceHide: true);
                ApplyPanelBorderStyles(forExport: true);
                _selectedSlot.HostGrid.UpdateLayout();

                double dpi = _exportDpi;
                int pw = Math.Max(16, (int)(_selectedSlot.HostGrid.ActualWidth * dpi / 96.0));
                int ph = Math.Max(16, (int)(_selectedSlot.HostGrid.ActualHeight * dpi / 96.0));
                var rtb = new RenderTargetBitmap(pw, ph, dpi, dpi, PixelFormats.Pbgra32);
                rtb.Render(_selectedSlot.HostGrid);

                int stride = pw * 4;
                byte[] pixels = new byte[ph * stride];
                rtb.CopyPixels(pixels, stride, 0);
                ComicProcessor.SaveBgraPixels(pixels, pw, ph, dlg.FileName, isJpg: false);
                TxtStatus.Text = $"Zapisano pojedynczy kadr ({pw}×{ph} px): {dlg.FileName}";
            }
            finally
            {
                UpdatePanelSizeBadgesVisibility(forceHide: false);
                ApplyPanelBorderStyles(forExport: false);
            }
        }

        private void BtnStoryboard_Click(object sender, RoutedEventArgs e)
        {
            SaveCurrentEditorToPage(_currentPageIndex);
            var rawThumbs = RenderAllPagesRaw(72);

            var win = new Window
            {
                Title = $"3xPik Storyboard — Podgląd całego zeszytu ({_pages.Count} str.)",
                Width = 920,
                Height = 640,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                Background = new SolidColorBrush(Color.FromRgb(22, 24, 32))
            };

            var wrap = new WrapPanel { Margin = new Thickness(14) };
            for (int i = 0; i < rawThumbs.Count; i++)
            {
                int pageIdx = i;
                var (px, w, h) = rawThumbs[i];
                var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
                var img = new Image { Source = bmp, Width = 175, Height = 230, Stretch = Stretch.Uniform };

                var lbl = new TextBlock
                {
                    Text = (i == 0 && ChkCoverMode.IsChecked == true) ? "STR. 1 (OKŁADKA)" : $"STRONA {i + 1}",
                    Foreground = (i == _currentPageIndex) ? new SolidColorBrush(Color.FromRgb(255, 212, 0)) : Brushes.White,
                    FontWeight = FontWeights.Bold,
                    FontSize = 11,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 6, 0, 0)
                };

                var sp = new StackPanel();
                sp.Children.Add(img);
                sp.Children.Add(lbl);

                var card = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(32, 35, 48)),
                    BorderBrush = (i == _currentPageIndex) ? new SolidColorBrush(Color.FromRgb(255, 212, 0)) : new SolidColorBrush(Color.FromRgb(65, 70, 92)),
                    BorderThickness = new Thickness(i == _currentPageIndex ? 2.5 : 1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8),
                    Margin = new Thickness(8),
                    Cursor = Cursors.Hand,
                    Child = sp
                };
                card.MouseLeftButtonUp += (s2, e2) =>
                {
                    LoadPageToEditor(pageIdx);
                    win.Close();
                };
                wrap.Children.Add(card);
            }

            win.Content = new ScrollViewer { Content = wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            win.ShowDialog();
        }

        private void BtnShieldAudit_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(SecurityShield.BuildAuditReport(), "3xPik v2.0.0 PRO — Tarcza Bezpieczeństwa", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
