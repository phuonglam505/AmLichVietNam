using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using AmLichDesktop.Services;
using MediaColor = System.Windows.Media.Color;
using WpfPath = System.Windows.Shapes.Path;

namespace AmLichDesktop;

public enum DesktopCelebrationMode
{
    None,
    TetFireworks,
    Reunification30AprilFireworks,
    MidAutumnMoonLanterns,
    ChristmasSnowfall
}

/// <summary>
/// Full-screen click-through (WS_EX_TRANSPARENT) desktop celebration overlay with cinematic night-sky
/// dimming (zero startup flash: fades in cleanly from 0, brightens smoothly back up at end) + a prominent
/// top-center clickable "✕" button. Optimized for low CPU/RAM via 30 FPS pacing, frozen brushes/geometries,
/// and spark Ellipse object pooling:
/// - Tết Nguyên Đán: Dense multi-color double-ring fireworks + drifting golden Hoa Mai & Hoa Đào petals
/// - Ngày 30/4 & 2/9: Grand Red & Gold starburst fireworks
/// - Rằm Trung Thu: Glowing Full Moon + twinkling stars + floating Vietnamese sky lanterns
/// - Giáng Sinh (Noel): Twinkling Christmas fairy-light garland + 96 multi-depth crystalline snowflakes
/// </summary>
public partial class DesktopCelebrationOverlay : Window
{
    private static readonly Dictionary<MediaColor, SolidColorBrush> FrozenBrushCache = [];
    private static readonly Geometry SharedSnowCrystalGeo = CreateFrozenGeometry(
        "M 6,0 L 6,12 M 0.8,3 L 11.2,9 M 11.2,3 L 0.8,9 M 4.4,1.6 L 6,3.2 L 7.6,1.6 M 4.4,10.4 L 6,8.8 L 7.6,10.4");
    private static readonly Geometry SharedPetalGeo = CreateFrozenGeometry(
        "M 6,0 C 10,3 10,9 6,12 C 2,9 2,3 6,0 Z");
    private static readonly Geometry SharedCloseXGeo = CreateFrozenGeometry(
        "M 0,0 L 14,14 M 14,0 L 0,14");
    private static readonly DropShadowEffect SharedCloseGlowEffect = CreateFrozenGlow(
        MediaColor.FromRgb(250, 204, 21), 14, 0.82);

    private static Geometry CreateFrozenGeometry(string pathData)
    {
        var g = Geometry.Parse(pathData);
        g.Freeze();
        return g;
    }

    private static DropShadowEffect CreateFrozenGlow(MediaColor color, double blur, double opacity)
    {
        var fx = new DropShadowEffect { Color = color, BlurRadius = blur, ShadowDepth = 0, Opacity = opacity };
        fx.Freeze();
        return fx;
    }

    private static SolidColorBrush GetFrozenBrush(MediaColor color)
    {
        if (FrozenBrushCache.TryGetValue(color, out var cached)) return cached;
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        FrozenBrushCache[color] = brush;
        return brush;
    }

    private sealed class FireworkRocket
    {
        public required Ellipse Head;
        public required Line Trail;
        public double X, Y, Vx, Vy, TargetY;
        public MediaColor PrimaryColor;
        public MediaColor SecondaryColor;
    }

    private sealed class SparkParticle
    {
        public required Ellipse Dot;
        public double X, Y, Vx, Vy, Life, MaxLife;
        public double Gravity;
        public double HalfSize;
    }

    private sealed class SkyLantern
    {
        public required FrameworkElement Visual;
        public double X, Y, BaseX, Vy, Phase, SwayAmp, SwaySpeed;
    }

    private sealed class DriftingItem
    {
        public required FrameworkElement Visual;
        public RotateTransform? Rotator;
        public double X, Y, Vx, Vy, Angle, Spin, Phase, SwayAmp;
    }

    private readonly DesktopCelebrationMode _mode;
    private readonly double _durationSeconds;
    private readonly Random _rng = new();
    private readonly DispatcherTimer _timer;
    private readonly List<FireworkRocket> _rockets = [];
    private readonly List<SparkParticle> _sparks = [];
    private readonly Stack<Ellipse> _sparkPool = new(256);
    private readonly List<SkyLantern> _lanterns = [];
    private readonly List<DriftingItem> _drifters = [];
    private readonly List<Ellipse> _twinklers = [];

    private Window? _closeButtonWindow;
    private CelebrationAudioService? _audioService;
    private bool _soundEnabled;
    private double _soundVolume;
    private double _elapsed;
    private double _spawnCooldown;
    private double _targetDimOpacity;
    private bool _initialSalvoLaunched;
    private bool _isFadingOutEarly;
    private double _earlyFadeRemaining;
    private bool _isClosing;

    public DesktopCelebrationOverlay(
        DesktopCelebrationMode mode,
        double durationSeconds = 18.0,
        bool enableSound = true,
        double soundVolume = 0.65)
    {
        InitializeComponent();
        _mode = mode;
        _durationSeconds = Math.Max(6.0, durationSeconds);
        _soundEnabled = enableSound;
        _soundVolume = Math.Clamp(soundVolume, 0.05, 1.0);

        // Start completely invisible to guarantee ZERO frame-0 icon flash before smooth fade-in!
        ScreenDimLayer.Opacity = 0;
        EffectCanvas.Opacity = 0;

        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth > 0 ? SystemParameters.VirtualScreenWidth : SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.VirtualScreenHeight > 0 ? SystemParameters.VirtualScreenHeight : SystemParameters.PrimaryScreenHeight;

        switch (_mode)
        {
            case DesktopCelebrationMode.MidAutumnMoonLanterns:
                ScreenDimLayer.Fill = GetFrozenBrush(MediaColor.FromRgb(8, 13, 34));
                _targetDimOpacity = 0.62;
                break;
            case DesktopCelebrationMode.ChristmasSnowfall:
                ScreenDimLayer.Fill = GetFrozenBrush(MediaColor.FromRgb(7, 16, 36));
                _targetDimOpacity = 0.56;
                break;
            default:
                ScreenDimLayer.Fill = GetFrozenBrush(MediaColor.FromRgb(4, 6, 15));
                _targetDimOpacity = 0.65;
                break;
        }

        SourceInitialized += (_, _) => Win32Helper.MakeClickThroughOverlay(this);
        Loaded += (_, _) =>
        {
            ShowQuickCloseButton();
            InitializeScene();
            if (_soundEnabled)
            {
                _audioService = new CelebrationAudioService();
                _audioService.StartAsync(_mode, _soundVolume);
            }
        };
        Closed += (_, _) => StopAndCleanup();

        // 30 FPS pacing: silky smooth motion with ~33% lower CPU than 45-60 FPS
        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _timer.Tick += AnimationTick;
    }

    public static DesktopCelebrationMode DetectCelebrationMode(DateTime solarDate, Models.LunarDate lunar)
    {
        // Tết Nguyên Đán: Giao Thừa (29/30 Chạp) + Mùng 1..5 tháng Giêng Âm lịch
        if ((lunar.Month == 1 && lunar.Day is >= 1 and <= 5 && !lunar.IsLeapMonth) ||
            (lunar.Month == 12 && lunar.Day >= 29 && !lunar.IsLeapMonth &&
             LunarCalendarEngine.GetLunarDate(solarDate.AddDays(1)).Month == 1))
        {
            return DesktopCelebrationMode.TetFireworks;
        }

        // Ngày Giải phóng miền Nam 30/4 & Quốc khánh 2/9
        if ((solarDate.Month == 4 && solarDate.Day == 30) ||
            (solarDate.Month == 9 && solarDate.Day == 2))
        {
            return DesktopCelebrationMode.Reunification30AprilFireworks;
        }

        // Rằm Trung Thu (14–15 tháng 8 Âm lịch)
        if (lunar.Month == 8 && lunar.Day is 14 or 15 && !lunar.IsLeapMonth)
        {
            return DesktopCelebrationMode.MidAutumnMoonLanterns;
        }

        // Lễ Giáng Sinh (Đêm Noel 24/12 & Ngày Giáng sinh 25/12)
        if (solarDate.Month == 12 && solarDate.Day is 24 or 25)
        {
            return DesktopCelebrationMode.ChristmasSnowfall;
        }

        return DesktopCelebrationMode.None;
    }

    /// <summary>
    /// Determines whether the current wall-clock time is culturally appropriate for automatic
    /// full-screen holiday playback (returns a unique slot key so each slot triggers at most once).
    /// Manual launches from Right-Click / Tray / Settings bypass this check and always play immediately.
    /// </summary>
    public static string? GetAutoCelebrationSlotKey(DateTime now, Models.LunarDate lunar, out DesktopCelebrationMode mode)
    {
        mode = DetectCelebrationMode(now.Date, lunar);
        if (mode == DesktopCelebrationMode.None) return null;

        int h = now.Hour;
        int m = now.Minute;
        string dayKey = now.ToString("yyyy-MM-dd");

        switch (mode)
        {
            case DesktopCelebrationMode.TetFireworks:
                if (lunar.Month == 12)
                    return h >= 23 ? $"{dayKey}-tet-eve" : null;
                if (lunar.Day == 1)
                {
                    if (h == 0 && m <= 45) return $"{dayKey}-tet-midnight";
                    if (h is >= 7 and <= 9) return $"{dayKey}-tet-morning";
                    if (h is >= 19 and <= 22) return $"{dayKey}-tet-evening";
                    return null;
                }
                if (h is >= 8 and <= 9) return $"{dayKey}-tet-morning";
                if ((h == 19 && m >= 30) || h == 20 || (h == 21 && m <= 30)) return $"{dayKey}-tet-evening";
                return null;

            case DesktopCelebrationMode.Reunification30AprilFireworks:
                if (h == 8 || (h == 9 && m <= 30)) return $"{dayKey}-nat-morning";
                if (h is >= 20 and <= 21 || (h == 22 && m <= 30)) return $"{dayKey}-nat-fireworks";
                return null;

            case DesktopCelebrationMode.MidAutumnMoonLanterns:
                if ((h == 18 && m >= 30) || h is >= 19 and <= 21 || (h == 22 && m <= 30))
                    return $"{dayKey}-midautumn-night";
                return null;

            case DesktopCelebrationMode.ChristmasSnowfall:
                if (now.Day == 24)
                    return (h == 18 && m >= 30) || h >= 19 ? $"{dayKey}-xmas-eve" : null;
                if ((h == 7 && m >= 30) || h is >= 8 and <= 9) return $"{dayKey}-xmas-morning";
                if ((h == 18 && m >= 30) || h is >= 19 and <= 21 || (h == 22 && m <= 30)) return $"{dayKey}-xmas-evening";
                return null;

            default:
                return null;
        }
    }

    private void ShowQuickCloseButton()
    {
        // Compact circular Mute/Unmute button beside the prominent Close "✕" button at top-center
        var muteBtn = new System.Windows.Controls.Button
        {
            Width = 38,
            Height = 38,
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = _soundEnabled ? "Tắt âm thanh hiệu ứng" : "Bật âm thanh hiệu ứng",
            Background = GetFrozenBrush(MediaColor.FromArgb(220, 30, 41, 59)),
            BorderBrush = GetFrozenBrush(MediaColor.FromArgb(220, 254, 240, 138)),
            BorderThickness = new Thickness(1.6),
            Foreground = System.Windows.Media.Brushes.White,
            FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets, Segoe Fluent Icons"),
            Content = _soundEnabled ? "\uE767" : "\uE74F",
            FontSize = 14.5,
            FocusVisualStyle = null,
            Margin = new Thickness(0, 0, 8, 0)
        };
        muteBtn.Template = CreateRoundButtonTemplate(19);
        muteBtn.Click += (_, _) =>
        {
            _soundEnabled = !_soundEnabled;
            muteBtn.Content = _soundEnabled ? "\uE767" : "\uE74F";
            muteBtn.ToolTip = _soundEnabled ? "Tắt âm thanh hiệu ứng" : "Bật âm thanh hiệu ứng";
            if (_soundEnabled)
            {
                _audioService ??= new CelebrationAudioService();
                _audioService.StartAsync(_mode, _soundVolume);
            }
            else
            {
                _audioService?.Stop();
            }
        };

        var closeBtn = new System.Windows.Controls.Button
        {
            Width = 42,
            Height = 42,
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = "Tắt nhanh hiệu ứng (sáng màn hình lại)",
            Background = GetFrozenBrush(MediaColor.FromArgb(238, 220, 38, 38)),
            BorderBrush = GetFrozenBrush(MediaColor.FromArgb(248, 254, 240, 138)),
            BorderThickness = new Thickness(2.2),
            FocusVisualStyle = null
        };

        var xGlyph = new WpfPath
        {
            Data = SharedCloseXGeo,
            Stroke = System.Windows.Media.Brushes.White,
            StrokeThickness = 2.6,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        closeBtn.Template = CreateRoundButtonTemplate(21);
        closeBtn.Content = xGlyph;
        closeBtn.Effect = SharedCloseGlowEffect;
        closeBtn.Click += (_, _) => BeginSmoothStop();

        var pillContent = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        pillContent.Children.Add(muteBtn);
        pillContent.Children.Add(closeBtn);

        var hostGrid = new Grid { Margin = new Thickness(8) };
        hostGrid.Children.Add(pillContent);

        // Top-center of the primary screen for instant visibility & effortless clicking
        var wa = SystemParameters.WorkArea;
        const double barWidth = 114.0;
        const double barHeight = 62.0;
        _closeButtonWindow = new Window
        {
            Width = barWidth,
            Height = barHeight,
            Left = wa.Left + (wa.Width - barWidth) / 2.0,
            Top = wa.Top + 10,
            Opacity = 0, // Fades in smoothly with ScreenDimLayer (no abrupt pop!)
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = System.Windows.Media.Brushes.Transparent,
            Topmost = true,
            ShowInTaskbar = false,
            ShowActivated = false,
            ResizeMode = ResizeMode.NoResize,
            Content = hostGrid
        };
        _closeButtonWindow.SourceInitialized += (_, _) => Win32Helper.HideFromAltTab(_closeButtonWindow);
        _closeButtonWindow.Show();
    }

    private static ControlTemplate CreateRoundButtonTemplate(double radius)
    {
        var template = new ControlTemplate(typeof(System.Windows.Controls.Button));
        var bdFactory = new FrameworkElementFactory(typeof(Border));
        bdFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
        bdFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BackgroundProperty));
        bdFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BorderBrushProperty));
        bdFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BorderThicknessProperty));
        var cpFactory = new FrameworkElementFactory(typeof(ContentPresenter));
        cpFactory.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
        cpFactory.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        bdFactory.AppendChild(cpFactory);
        template.VisualTree = bdFactory;
        return template;
    }

    private void InitializeScene()
    {
        if (_mode == DesktopCelebrationMode.MidAutumnMoonLanterns)
        {
            BuildMidAutumnSky();
        }
        else if (_mode == DesktopCelebrationMode.ChristmasSnowfall)
        {
            BuildChristmasScene();
        }
        else if (_mode == DesktopCelebrationMode.TetFireworks)
        {
            SpawnInitialTetPetals();
            _spawnCooldown = 0.25;
        }
        else if (_mode == DesktopCelebrationMode.Reunification30AprilFireworks)
        {
            _spawnCooldown = 0.22;
        }

        _timer.Start();
    }

    private void BuildChristmasScene()
    {
        double w = ActualWidth > 0 ? ActualWidth : Width;
        double h = ActualHeight > 0 ? ActualHeight : Height;

        // Festive draped fairy-light wire along top of screen
        int bulbCount = Math.Max(16, (int)(w / 82));
        var wire = new Polyline
        {
            Stroke = GetFrozenBrush(MediaColor.FromArgb(145, 22, 101, 52)),
            StrokeThickness = 2.0
        };
        var bulbColors = new[]
        {
            MediaColor.FromRgb(253, 224, 71), // Warm Gold
            MediaColor.FromRgb(239, 68, 68),  // Noel Red
            MediaColor.FromRgb(34, 197, 94),  // Pine Green
            MediaColor.FromRgb(56, 189, 248)  // Winter Ice Blue
        };
        var bulbStroke = GetFrozenBrush(MediaColor.FromArgb(200, 255, 255, 255));

        // Pre-freeze the 4 radial glow brushes (reused across all bulbs!)
        var haloBrushes = new RadialGradientBrush[bulbColors.Length];
        for (int b = 0; b < bulbColors.Length; b++)
        {
            MediaColor c = bulbColors[b];
            var rb = new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop(MediaColor.FromArgb(150, c.R, c.G, c.B), 0.0),
                    new GradientStop(MediaColor.FromArgb(0, c.R, c.G, c.B), 1.0)
                }
            };
            rb.Freeze();
            haloBrushes[b] = rb;
        }

        for (int i = 0; i <= bulbCount; i++)
        {
            double x = (w / bulbCount) * i;
            double sag = Math.Sin((i % 4) * Math.PI / 4.0) * 26.0 + 10.0;
            wire.Points.Add(new System.Windows.Point(x, sag));

            if (i > 0 && i < bulbCount)
            {
                int colorIdx = i % bulbColors.Length;
                var halo = new Ellipse
                {
                    Width = 26,
                    Height = 26,
                    Fill = haloBrushes[colorIdx]
                };
                Canvas.SetLeft(halo, x - 13);
                Canvas.SetTop(halo, sag - 6);
                EffectCanvas.Children.Add(halo);
                _twinklers.Add(halo);

                var bulb = new Ellipse
                {
                    Width = 8,
                    Height = 10,
                    Fill = GetFrozenBrush(bulbColors[colorIdx]),
                    Stroke = bulbStroke,
                    StrokeThickness = 0.6
                };
                Canvas.SetLeft(bulb, x - 4);
                Canvas.SetTop(bulb, sag + 1);
                EffectCanvas.Children.Add(bulb);
            }
        }
        EffectCanvas.Children.Insert(0, wire);

        // 96 multi-depth snowflakes (abundant distant flurries + mid orbs + crisp rotating crystals!)
        var crystalStroke = GetFrozenBrush(MediaColor.FromArgb(232, 224, 242, 254));
        var orbBright = GetFrozenBrush(MediaColor.FromArgb(225, 255, 255, 255));
        var orbSoft = GetFrozenBrush(MediaColor.FromArgb(165, 219, 234, 254));

        for (int i = 0; i < 96; i++)
        {
            int tier = i % 3; // 0 = crisp crystal, 1 = mid soft flake, 2 = fine distant snowfall
            double size;
            FrameworkElement flake;
            RotateTransform? rot = null;

            if (tier == 0)
            {
                size = 10.5 + _rng.NextDouble() * 11.5;
                rot = new RotateTransform(_rng.NextDouble() * 360);
                flake = new WpfPath
                {
                    Data = SharedSnowCrystalGeo,
                    Width = size,
                    Height = size,
                    Stretch = Stretch.Uniform,
                    Stroke = crystalStroke,
                    StrokeThickness = 1.25,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Opacity = 0.72 + _rng.NextDouble() * 0.28,
                    RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                    RenderTransform = rot
                };
            }
            else if (tier == 1)
            {
                size = 5.0 + _rng.NextDouble() * 5.0;
                flake = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = orbBright,
                    Opacity = 0.55 + _rng.NextDouble() * 0.42
                };
            }
            else
            {
                size = 2.6 + _rng.NextDouble() * 3.0;
                flake = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = orbSoft,
                    Opacity = 0.40 + _rng.NextDouble() * 0.45
                };
            }

            double x = _rng.NextDouble() * w;
            // Scatter naturally across upper sky and above viewport so snow looks rich immediately as sky fades in
            double y = -h * 0.35 + _rng.NextDouble() * (h * 1.15);
            Canvas.SetLeft(flake, x);
            Canvas.SetTop(flake, y);
            EffectCanvas.Children.Add(flake);

            double speedScale = tier == 0 ? 1.12 : (tier == 1 ? 0.92 : 0.68);
            _drifters.Add(new DriftingItem
            {
                Visual = flake,
                Rotator = rot,
                X = x,
                Y = y,
                Vx = (-16 + _rng.NextDouble() * 32) * speedScale,
                Vy = (38 + _rng.NextDouble() * 58) * speedScale,
                Angle = rot?.Angle ?? 0,
                Spin = rot is not null ? (-68 + _rng.NextDouble() * 136) : 0,
                Phase = _rng.NextDouble() * Math.PI * 2,
                SwayAmp = (12 + _rng.NextDouble() * 24) * speedScale
            });
        }
    }

    private void BuildMidAutumnSky()
    {
        double w = ActualWidth > 0 ? ActualWidth : Width;
        double h = ActualHeight > 0 ? ActualHeight : Height;

        double moonSize = 112;
        double moonX = Math.Max(80, w - moonSize - 115);
        double moonY = 58;

        var haloBrush = new RadialGradientBrush
        {
            GradientStops =
            {
                new GradientStop(MediaColor.FromArgb(105, 254, 240, 138), 0.0),
                new GradientStop(MediaColor.FromArgb(44, 251, 191, 36), 0.48),
                new GradientStop(MediaColor.FromArgb(0, 251, 191, 36), 1.0)
            }
        };
        haloBrush.Freeze();

        var outerHalo = new Ellipse
        {
            Width = moonSize * 2.6,
            Height = moonSize * 2.6,
            Fill = haloBrush
        };
        Canvas.SetLeft(outerHalo, moonX - moonSize * 0.8);
        Canvas.SetTop(outerHalo, moonY - moonSize * 0.8);
        EffectCanvas.Children.Add(outerHalo);

        var moonBrush = new RadialGradientBrush
        {
            GradientOrigin = new System.Windows.Point(0.35, 0.35),
            Center = new System.Windows.Point(0.5, 0.5),
            GradientStops =
            {
                new GradientStop(MediaColor.FromRgb(255, 253, 232), 0.0),
                new GradientStop(MediaColor.FromRgb(254, 240, 138), 0.65),
                new GradientStop(MediaColor.FromRgb(245, 196, 81), 1.0)
            }
        };
        moonBrush.Freeze();

        // Zero DropShadowEffect on moon (outerHalo already gives rich GPU-free atmospheric glow!)
        var moon = new Ellipse
        {
            Width = moonSize,
            Height = moonSize,
            Fill = moonBrush
        };
        Canvas.SetLeft(moon, moonX);
        Canvas.SetTop(moon, moonY);
        EffectCanvas.Children.Add(moon);

        var starBrush = GetFrozenBrush(MediaColor.FromRgb(254, 249, 195));
        for (int i = 0; i < 32; i++)
        {
            double s = 2.0 + _rng.NextDouble() * 3.0;
            var star = new Ellipse
            {
                Width = s,
                Height = s,
                Fill = starBrush,
                Opacity = 0.3 + _rng.NextDouble() * 0.7
            };
            Canvas.SetLeft(star, 40 + _rng.NextDouble() * Math.Max(200, w - 80));
            Canvas.SetTop(star, 20 + _rng.NextDouble() * Math.Max(140, h * 0.40));
            EffectCanvas.Children.Add(star);
            _twinklers.Add(star);
        }

        // Pre-freeze lantern glow & 3 lantern body brushes (reused across all 20 lanterns!)
        var lanternGlow = new RadialGradientBrush
        {
            GradientStops =
            {
                new GradientStop(MediaColor.FromArgb(95, 251, 191, 36), 0.0),
                new GradientStop(MediaColor.FromArgb(0, 251, 191, 36), 1.0)
            }
        };
        lanternGlow.Freeze();

        var lanternBodyBrushes = new[]
        {
            CreateFrozenLanternBrush(MediaColor.FromRgb(255, 235, 150), MediaColor.FromRgb(245, 130, 32)),
            CreateFrozenLanternBrush(MediaColor.FromRgb(254, 215, 130), MediaColor.FromRgb(220, 38, 38)),
            CreateFrozenLanternBrush(MediaColor.FromRgb(255, 243, 176), MediaColor.FromRgb(217, 119, 6))
        };

        for (int i = 0; i < 20; i++)
        {
            SpawnSkyLantern(initialScatter: true, lanternGlow, lanternBodyBrushes[i % lanternBodyBrushes.Length]);
        }
    }

    private static RadialGradientBrush CreateFrozenLanternBrush(MediaColor core, MediaColor rim)
    {
        var rb = new RadialGradientBrush
        {
            Center = new System.Windows.Point(0.5, 0.75),
            GradientOrigin = new System.Windows.Point(0.5, 0.8),
            GradientStops =
            {
                new GradientStop(core, 0.0),
                new GradientStop(rim, 0.85)
            }
        };
        rb.Freeze();
        return rb;
    }

    private void SpawnSkyLantern(bool initialScatter, RadialGradientBrush lanternGlow, RadialGradientBrush bodyBrush)
    {
        double w = ActualWidth > 0 ? ActualWidth : Width;
        double h = ActualHeight > 0 ? ActualHeight : Height;
        double scale = 0.68 + _rng.NextDouble() * 0.72;
        double lw = 34 * scale;
        double lh = 44 * scale;

        var container = new Grid { Width = lw + 22, Height = lh + 26 };
        container.Children.Add(new Ellipse
        {
            Width = lw + 22,
            Height = lh + 18,
            Fill = lanternGlow
        });

        container.Children.Add(new Border
        {
            Width = lw,
            Height = lh,
            CornerRadius = new CornerRadius(lw * 0.45, lw * 0.45, lw * 0.22, lw * 0.22),
            BorderBrush = GetFrozenBrush(MediaColor.FromArgb(190, 254, 240, 138)),
            BorderThickness = new Thickness(1.0),
            Background = bodyBrush,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        container.Children.Add(new Ellipse
        {
            Width = 6 * scale,
            Height = 7 * scale,
            Fill = GetFrozenBrush(MediaColor.FromRgb(255, 252, 220)),
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 9)
        });

        double startX = 40 + _rng.NextDouble() * Math.Max(200, w - 120);
        double startY = initialScatter
            ? h * 0.26 + _rng.NextDouble() * (h * 0.76)
            : h + 20 + _rng.NextDouble() * 80;

        Canvas.SetLeft(container, startX);
        Canvas.SetTop(container, startY);
        EffectCanvas.Children.Add(container);

        _lanterns.Add(new SkyLantern
        {
            Visual = container,
            X = startX,
            BaseX = startX,
            Y = startY,
            Vy = -(28 + _rng.NextDouble() * 34) * scale,
            Phase = _rng.NextDouble() * Math.PI * 2,
            SwayAmp = 14 + _rng.NextDouble() * 24,
            SwaySpeed = 0.8 + _rng.NextDouble() * 0.9
        });
    }

    private void SpawnInitialTetPetals()
    {
        double w = ActualWidth > 0 ? ActualWidth : Width;
        double h = ActualHeight > 0 ? ActualHeight : Height;
        var petalBrushes = new[]
        {
            GetFrozenBrush(MediaColor.FromRgb(253, 224, 71)),
            GetFrozenBrush(MediaColor.FromRgb(251, 191, 36)),
            GetFrozenBrush(MediaColor.FromRgb(251, 113, 133))
        };

        for (int i = 0; i < 36; i++)
        {
            double size = 7.5 + _rng.NextDouble() * 7.5;
            var rot = new RotateTransform(_rng.NextDouble() * 360);
            var petal = new WpfPath
            {
                Data = SharedPetalGeo,
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                Fill = petalBrushes[i % petalBrushes.Length],
                Opacity = 0.84,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                RenderTransform = rot
            };
            double x = _rng.NextDouble() * w;
            double y = -20 - _rng.NextDouble() * (h * 0.75);
            Canvas.SetLeft(petal, x);
            Canvas.SetTop(petal, y);
            EffectCanvas.Children.Add(petal);

            _drifters.Add(new DriftingItem
            {
                Visual = petal,
                Rotator = rot,
                X = x,
                Y = y,
                Vx = -18 + _rng.NextDouble() * 44,
                Vy = 40 + _rng.NextDouble() * 48,
                Angle = rot.Angle,
                Spin = -95 + _rng.NextDouble() * 190,
                Phase = i,
                SwayAmp = 22
            });
        }
    }

    private void LaunchFireworkRocket()
    {
        double w = ActualWidth > 0 ? ActualWidth : Width;
        double h = ActualHeight > 0 ? ActualHeight : Height;

        (MediaColor c1, MediaColor c2) = _mode == DesktopCelebrationMode.Reunification30AprilFireworks
            ? _rng.Next(4) switch
            {
                0 => (MediaColor.FromRgb(239, 68, 68), MediaColor.FromRgb(250, 204, 21)),
                1 => (MediaColor.FromRgb(250, 204, 21), MediaColor.FromRgb(255, 255, 255)),
                2 => (MediaColor.FromRgb(249, 115, 22), MediaColor.FromRgb(253, 224, 71)),
                _ => (MediaColor.FromRgb(220, 38, 38), MediaColor.FromRgb(254, 240, 138))
            }
            : _rng.Next(6) switch
            {
                0 => (MediaColor.FromRgb(253, 224, 71), MediaColor.FromRgb(239, 68, 68)),
                1 => (MediaColor.FromRgb(251, 113, 133), MediaColor.FromRgb(254, 240, 138)),
                2 => (MediaColor.FromRgb(52, 211, 153), MediaColor.FromRgb(253, 224, 71)),
                3 => (MediaColor.FromRgb(56, 189, 248), MediaColor.FromRgb(255, 255, 255)),
                4 => (MediaColor.FromRgb(245, 158, 11), MediaColor.FromRgb(255, 247, 204)),
                _ => (MediaColor.FromRgb(192, 132, 252), MediaColor.FromRgb(254, 240, 138))
            };

        double startX = w * (0.08 + _rng.NextDouble() * 0.84);
        double startY = h - 8;
        double targetY = h * (0.10 + _rng.NextDouble() * 0.38);

        var head = new Ellipse { Width = 6, Height = 6, Fill = GetFrozenBrush(c1) };
        var trail = new Line
        {
            X1 = startX,
            Y1 = startY,
            X2 = startX,
            Y2 = startY + 26,
            Stroke = GetFrozenBrush(MediaColor.FromArgb(195, c1.R, c1.G, c1.B)),
            StrokeThickness = 2.2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };

        Canvas.SetLeft(head, startX - 3);
        Canvas.SetTop(head, startY - 3);
        EffectCanvas.Children.Add(trail);
        EffectCanvas.Children.Add(head);

        _rockets.Add(new FireworkRocket
        {
            Head = head,
            Trail = trail,
            X = startX,
            Y = startY,
            Vx = -55 + _rng.NextDouble() * 110,
            Vy = -(580 + _rng.NextDouble() * 240),
            TargetY = targetY,
            PrimaryColor = c1,
            SecondaryColor = c2
        });
    }

    private void ExplodeRocket(FireworkRocket rocket)
    {
        EffectCanvas.Children.Remove(rocket.Head);
        EffectCanvas.Children.Remove(rocket.Trail);

        // Rich multi-ring firework burst (outer chrysanthemum + inner golden core)
        int outerCount = _mode == DesktopCelebrationMode.Reunification30AprilFireworks ? 40 : 36;
        int innerCount = 16;

        for (int i = 0; i < outerCount; i++)
        {
            double angle = (i / (double)outerCount) * Math.PI * 2 + (_rng.NextDouble() - 0.5) * 0.14;
            double speed = 135 + _rng.NextDouble() * 165;
            MediaColor color = i % 3 == 0 ? rocket.SecondaryColor : rocket.PrimaryColor;
            AddSpark(rocket.X, rocket.Y, Math.Cos(angle) * speed, Math.Sin(angle) * speed, color, 4.2 + _rng.NextDouble() * 2.5, 1.15 + _rng.NextDouble() * 0.60);
        }

        for (int i = 0; i < innerCount; i++)
        {
            double angle = (i / (double)innerCount) * Math.PI * 2;
            double speed = 55 + _rng.NextDouble() * 62;
            AddSpark(rocket.X, rocket.Y, Math.Cos(angle) * speed, Math.Sin(angle) * speed, rocket.SecondaryColor, 3.4, 0.85 + _rng.NextDouble() * 0.35);
        }
    }

    private void AddSpark(double x, double y, double vx, double vy, MediaColor color, double size, double maxLife)
    {
        Ellipse dot;
        if (_sparkPool.Count > 0)
        {
            dot = _sparkPool.Pop();
            dot.Width = size;
            dot.Height = size;
            dot.Fill = GetFrozenBrush(color);
            dot.Opacity = 1.0;
            dot.Visibility = Visibility.Visible;
        }
        else
        {
            dot = new Ellipse { Width = size, Height = size, Fill = GetFrozenBrush(color) };
            EffectCanvas.Children.Add(dot);
        }

        double half = size * 0.5;
        Canvas.SetLeft(dot, x - half);
        Canvas.SetTop(dot, y - half);

        _sparks.Add(new SparkParticle
        {
            Dot = dot,
            X = x,
            Y = y,
            Vx = vx,
            Vy = vy,
            Life = 0,
            MaxLife = maxLife,
            Gravity = 165,
            HalfSize = half
        });
    }

    public void UpdateSoundVolume(double volume)
    {
        _soundVolume = Math.Clamp(volume, 0.05, 1.0);
        _audioService?.SetVolume(_soundVolume);
    }

    public void BeginSmoothStop()
    {
        if (_isFadingOutEarly || _isClosing) return;
        _isFadingOutEarly = true;
        _earlyFadeRemaining = 0.60;
        _audioService?.Stop();
        CloseQuickCloseButton();
    }

    private void AnimationTick(object? sender, EventArgs e)
    {
        const double dt = 0.033;
        _elapsed += dt;

        if (_isFadingOutEarly)
        {
            _earlyFadeRemaining -= dt;
            double ratio = Math.Clamp(_earlyFadeRemaining / 0.60, 0.0, 1.0);
            ScreenDimLayer.Opacity = _targetDimOpacity * ratio;
            EffectCanvas.Opacity = ratio;
            if (_earlyFadeRemaining <= 0)
            {
                StopAndCleanup();
                if (!_isClosing)
                {
                    _isClosing = true;
                    Close();
                }
            }
            return;
        }

        double remaining = _durationSeconds - _elapsed;
        if (remaining <= 0)
        {
            ScreenDimLayer.Opacity = 0;
            EffectCanvas.Opacity = 0;
            StopAndCleanup();
            if (!_isClosing)
            {
                _isClosing = true;
                Close();
            }
            return;
        }

        // Smooth monotonic fade-in (0 -> 1, zero initial icon flash!) and gentle brighten fade-out
        const double fadeInSec = 1.05;
        const double fadeOutSec = 2.2;
        if (_elapsed < fadeInSec)
        {
            double t = Math.Clamp(_elapsed / fadeInSec, 0.0, 1.0);
            double ease = t * t * (3 - 2 * t);
            ScreenDimLayer.Opacity = _targetDimOpacity * ease;
            EffectCanvas.Opacity = ease;
            if (_closeButtonWindow is not null) _closeButtonWindow.Opacity = ease;
        }
        else if (remaining < fadeOutSec)
        {
            double t = Math.Clamp(remaining / fadeOutSec, 0.0, 1.0);
            double ease = t * t * (3 - 2 * t);
            ScreenDimLayer.Opacity = _targetDimOpacity * ease;
            EffectCanvas.Opacity = ease;
            if (_closeButtonWindow is not null) _closeButtonWindow.Opacity = ease;
        }
        else
        {
            ScreenDimLayer.Opacity = _targetDimOpacity;
            EffectCanvas.Opacity = 1.0;
            if (_closeButtonWindow is not null && _closeButtonWindow.Opacity < 0.99)
                _closeButtonWindow.Opacity = 1.0;
        }

        // Dense, lively fireworks salvos for Tết & 30/4 (launched once screen begins dimming!)
        if (_mode is DesktopCelebrationMode.TetFireworks or DesktopCelebrationMode.Reunification30AprilFireworks
            && remaining > 2.4)
        {
            if (!_initialSalvoLaunched && _elapsed >= 0.22)
            {
                _initialSalvoLaunched = true;
                LaunchFireworkRocket();
                LaunchFireworkRocket();
                LaunchFireworkRocket();
                _spawnCooldown = 0.42;
            }
            else if (_initialSalvoLaunched)
            {
                _spawnCooldown -= dt;
                if (_spawnCooldown <= 0 && _rockets.Count < 7)
                {
                    LaunchFireworkRocket();
                    double roll = _rng.NextDouble();
                    if (roll < 0.55 && _rockets.Count < 7) LaunchFireworkRocket();
                    if (roll < 0.22 && _rockets.Count < 7) LaunchFireworkRocket();
                    _spawnCooldown = 0.34 + _rng.NextDouble() * 0.36;
                }
            }
        }

        for (int i = _rockets.Count - 1; i >= 0; i--)
        {
            var r = _rockets[i];
            r.X += r.Vx * dt;
            r.Y += r.Vy * dt;
            r.Vy += 260 * dt;

            Canvas.SetLeft(r.Head, r.X - 3);
            Canvas.SetTop(r.Head, r.Y - 3);
            r.Trail.X1 = r.X;
            r.Trail.Y1 = r.Y;
            r.Trail.X2 = r.X - r.Vx * 0.05;
            r.Trail.Y2 = r.Y - r.Vy * 0.05;

            if (r.Y <= r.TargetY || r.Vy >= -40)
            {
                ExplodeRocket(r);
                _rockets.RemoveAt(i);
            }
        }

        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.Life += dt;
            if (s.Life >= s.MaxLife)
            {
                // Return spark Ellipse to pool instead of mutating visual tree!
                s.Dot.Visibility = Visibility.Collapsed;
                _sparkPool.Push(s.Dot);
                _sparks.RemoveAt(i);
                continue;
            }

            s.Vx *= 0.963;
            s.Vy = s.Vy * 0.963 + s.Gravity * dt;
            s.X += s.Vx * dt;
            s.Y += s.Vy * dt;

            double progress = s.Life / s.MaxLife;
            s.Dot.Opacity = Math.Max(0, 1.0 - progress * progress);
            Canvas.SetLeft(s.Dot, s.X - s.HalfSize);
            Canvas.SetTop(s.Dot, s.Y - s.HalfSize);
        }

        double h = ActualHeight > 0 ? ActualHeight : Height;
        double w = ActualWidth > 0 ? ActualWidth : Width;
        for (int i = 0; i < _lanterns.Count; i++)
        {
            var l = _lanterns[i];
            l.Y += l.Vy * dt;
            l.X = l.BaseX + Math.Sin(_elapsed * l.SwaySpeed + l.Phase) * l.SwayAmp;

            if (l.Y < -90 && remaining > 2.5)
            {
                l.Y = h + 20;
                l.BaseX = 40 + _rng.NextDouble() * Math.Max(200, w - 120);
            }

            Canvas.SetLeft(l.Visual, l.X);
            Canvas.SetTop(l.Visual, l.Y);
        }

        for (int i = 0; i < _twinklers.Count; i++)
        {
            _twinklers[i].Opacity = 0.25 + 0.72 * (0.5 + 0.5 * Math.Sin(_elapsed * (2.2 + (i % 4)) + i));
        }

        for (int i = 0; i < _drifters.Count; i++)
        {
            var p = _drifters[i];
            p.X += (p.Vx + Math.Sin(_elapsed * 1.8 + p.Phase) * p.SwayAmp) * dt;
            p.Y += p.Vy * dt;

            if (p.Y > h + 20 && remaining > 2.5)
            {
                p.Y = -18;
                p.X = _rng.NextDouble() * w;
            }
            if (p.X < -24) p.X = w + 10;
            if (p.X > w + 24) p.X = -10;

            Canvas.SetLeft(p.Visual, p.X);
            Canvas.SetTop(p.Visual, p.Y);
            if (p.Rotator is not null)
            {
                p.Angle += p.Spin * dt;
                p.Rotator.Angle = p.Angle;
            }
        }
    }

    private void CloseQuickCloseButton()
    {
        if (_closeButtonWindow is not null)
        {
            var w = _closeButtonWindow;
            _closeButtonWindow = null;
            try { w.Close(); } catch { }
        }
    }

    public void StopAndCleanup()
    {
        _timer.Stop();
        _audioService?.Dispose();
        _audioService = null;
        CloseQuickCloseButton();
        EffectCanvas.Children.Clear();
        _rockets.Clear();
        _sparks.Clear();
        _sparkPool.Clear();
        _lanterns.Clear();
        _drifters.Clear();
        _twinklers.Clear();
    }
}
