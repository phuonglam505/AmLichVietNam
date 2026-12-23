using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using AmLichDesktop.Models;
using AmLichDesktop.Services;
using AmLichUbuntu.Services;
using AvPath = Avalonia.Controls.Shapes.Path;

namespace AmLichUbuntu;

public enum UbuntuCelebrationMode
{
    None,
    TetFireworks,
    Reunification30AprilFireworks,
    MidAutumnMoonLanterns,
    ChristmasSnowfall
}

/// <summary>
/// Full-screen desktop holiday celebration overlay for Ubuntu Linux (Avalonia 11.2.5):
/// - Smooth fade-in night-sky dimming (zero frame-0 flash) and smooth fade-out.
/// - Prominent top-center red "✕" + audio mute button placed safely below Ubuntu's top bar.
/// - Press Esc or click anywhere on the backdrop to dismiss smoothly at any time.
/// - Optimized at ~28 FPS with particle pooling for smooth Skia Software rendering.
/// </summary>
public partial class UbuntuCelebrationOverlay : Window
{
    private static readonly Geometry SnowCrystalGeo = Geometry.Parse(
        "M 6,0 L 6,12 M 0.8,3 L 11.2,9 M 11.2,3 L 0.8,9 M 4.4,1.6 L 6,3.2 L 7.6,1.6 M 4.4,10.4 L 6,8.8 L 7.6,10.4");
    private static readonly Geometry PetalGeo = Geometry.Parse(
        "M 6,0 C 10,3 10,9 6,12 C 2,9 2,3 6,0 Z");

    private sealed class FireworkRocket
    {
        public required Ellipse Head;
        public required Line Trail;
        public double X, Y, Vx, Vy, TargetY;
        public Color PrimaryColor;
        public Color SecondaryColor;
    }

    private sealed class SparkParticle
    {
        public required Ellipse Dot;
        public double X, Y, Vx, Vy, Life, MaxLife, Gravity, HalfSize;
    }

    private sealed class SkyLantern
    {
        public required Control Visual;
        public double X, Y, BaseX, Vy, Phase, SwayAmp, SwaySpeed;
    }

    private sealed class DriftingItem
    {
        public required Control Visual;
        public RotateTransform? Rotator;
        public double X, Y, Vx, Vy, Angle, Spin, Phase, SwayAmp;
    }

    private readonly UbuntuCelebrationMode _mode;
    private readonly double _durationSeconds;
    private readonly Random _rng = new();
    private readonly DispatcherTimer _timer;
    private readonly List<FireworkRocket> _rockets = [];
    private readonly List<SparkParticle> _sparks = [];
    private readonly Stack<Ellipse> _sparkPool = new(200);
    private readonly List<SkyLantern> _lanterns = [];
    private readonly List<DriftingItem> _drifters = [];
    private readonly List<Control> _twinklers = [];
    private readonly Dictionary<Color, SolidColorBrush> _brushCache = [];

    private UbuntuCelebrationAudioService? _audioService;
    private bool _soundEnabled;
    private double _soundVolume;
    private double _sceneW = 1280;
    private double _sceneH = 720;
    private double _elapsed;
    private double _spawnCooldown;
    private double _targetDimOpacity;
    private bool _initialSalvoLaunched;
    private bool _isFadingOutEarly;
    private double _earlyFadeRemaining;
    private bool _isClosing;

    public UbuntuCelebrationOverlay()
    {
        InitializeComponent();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(36) };
    }

    public UbuntuCelebrationOverlay(
        UbuntuCelebrationMode mode,
        double durationSeconds = 18.0,
        bool enableSound = true,
        double soundVolume = 0.65)
    {
        InitializeComponent();
        _mode = mode;
        _durationSeconds = Math.Max(6.0, durationSeconds);
        _soundEnabled = enableSound;
        _soundVolume = Math.Clamp(soundVolume, 0.05, 1.0);

        ScreenDimLayer.Opacity = 0;
        EffectCanvas.Opacity = 0;
        TopControlBar.Opacity = 0;

        switch (_mode)
        {
            case UbuntuCelebrationMode.MidAutumnMoonLanterns:
                ScreenDimLayer.Fill = GetBrush(Color.FromRgb(8, 13, 34));
                _targetDimOpacity = 0.62;
                break;
            case UbuntuCelebrationMode.ChristmasSnowfall:
                ScreenDimLayer.Fill = GetBrush(Color.FromRgb(7, 16, 36));
                _targetDimOpacity = 0.56;
                break;
            default:
                ScreenDimLayer.Fill = GetBrush(Color.FromRgb(4, 6, 15));
                _targetDimOpacity = 0.65;
                break;
        }

        UpdateMuteButtonIcon();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(36) };
        _timer.Tick += AnimationTick;

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                BeginSmoothStop();
            }
        };

        Opened += (_, _) =>
        {
            FitToPrimaryScreen();
            InitializeScene();
            if (_soundEnabled)
            {
                _audioService = new UbuntuCelebrationAudioService();
                _audioService.Start(_mode, _soundVolume);
            }
            Activate();
        };

        Closed += (_, _) => StopAndCleanup();
    }

    private SolidColorBrush GetBrush(Color c)
    {
        if (_brushCache.TryGetValue(c, out var b)) return b;
        b = new SolidColorBrush(c);
        _brushCache[c] = b;
        return b;
    }

    private void FitToPrimaryScreen()
    {
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen is null)
        {
            Width = 1280;
            Height = 720;
            Position = new PixelPoint(0, 0);
            _sceneW = 1280;
            _sceneH = 720;
            return;
        }

        double scale = screen.Scaling > 0 ? screen.Scaling : 1.0;
        var b = screen.Bounds;
        Position = new PixelPoint(b.X, b.Y);
        _sceneW = Math.Max(640, b.Width / scale);
        _sceneH = Math.Max(480, b.Height / scale);
        Width = _sceneW;
        Height = _sceneH;

        // Place controls safely below GNOME top bar
        var wa = screen.WorkingArea;
        double topOffset = wa.Y > b.Y ? (wa.Y - b.Y) / scale + 12 : 44;
        TopControlBar.Margin = new Thickness(0, topOffset, 0, 0);
    }

    public static UbuntuCelebrationMode DetectCelebrationMode(DateTime solarDate, LunarDate lunar)
    {
        if ((lunar.Month == 1 && lunar.Day is >= 1 and <= 5 && !lunar.IsLeapMonth) ||
            (lunar.Month == 12 && lunar.Day >= 29 && !lunar.IsLeapMonth &&
             LunarCalendarEngine.GetLunarDate(solarDate.AddDays(1)).Month == 1))
        {
            return UbuntuCelebrationMode.TetFireworks;
        }

        if ((solarDate.Month == 4 && solarDate.Day == 30) ||
            (solarDate.Month == 9 && solarDate.Day == 2))
        {
            return UbuntuCelebrationMode.Reunification30AprilFireworks;
        }

        if (lunar.Month == 8 && lunar.Day is 14 or 15 && !lunar.IsLeapMonth)
        {
            return UbuntuCelebrationMode.MidAutumnMoonLanterns;
        }

        if (solarDate.Month == 12 && solarDate.Day is 24 or 25)
        {
            return UbuntuCelebrationMode.ChristmasSnowfall;
        }

        return UbuntuCelebrationMode.None;
    }

    public static string? GetAutoCelebrationSlotKey(DateTime now, LunarDate lunar, out UbuntuCelebrationMode mode)
    {
        mode = DetectCelebrationMode(now.Date, lunar);
        if (mode == UbuntuCelebrationMode.None) return null;

        int h = now.Hour;
        int m = now.Minute;
        string dayKey = now.ToString("yyyy-MM-dd");

        switch (mode)
        {
            case UbuntuCelebrationMode.TetFireworks:
                if (lunar.Month == 12) return h >= 23 ? $"{dayKey}-tet-eve" : null;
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

            case UbuntuCelebrationMode.Reunification30AprilFireworks:
                if (h == 8 || (h == 9 && m <= 30)) return $"{dayKey}-nat-morning";
                if (h is >= 20 and <= 21 || (h == 22 && m <= 30)) return $"{dayKey}-nat-fireworks";
                return null;

            case UbuntuCelebrationMode.MidAutumnMoonLanterns:
                if ((h == 18 && m >= 30) || h is >= 19 and <= 21 || (h == 22 && m <= 30))
                    return $"{dayKey}-midautumn-night";
                return null;

            case UbuntuCelebrationMode.ChristmasSnowfall:
                if (now.Day == 24) return (h == 18 && m >= 30) || h >= 19 ? $"{dayKey}-xmas-eve" : null;
                if ((h == 7 && m >= 30) || h is >= 8 and <= 9) return $"{dayKey}-xmas-morning";
                if ((h == 18 && m >= 30) || h is >= 19 and <= 21 || (h == 22 && m <= 30)) return $"{dayKey}-xmas-evening";
                return null;

            default:
                return null;
        }
    }

    public void UpdateSoundVolume(double newVolume)
    {
        _soundVolume = Math.Clamp(newVolume, 0.05, 1.0);
    }

    public void BeginSmoothStop()
    {
        if (_isClosing || _isFadingOutEarly) return;
        _isFadingOutEarly = true;
        _earlyFadeRemaining = 0.75;
        _audioService?.Stop();
    }

    private void UpdateMuteButtonIcon()
    {
        MuteToggleBtn.Content = UbuntuIconFactory.Create(
            _soundEnabled ? UbuntuIconKind.VolumeOn : UbuntuIconKind.VolumeOff,
            16, Brushes.White);
    }

    private void MuteToggle_Click(object? s, RoutedEventArgs e)
    {
        _soundEnabled = !_soundEnabled;
        UpdateMuteButtonIcon();
        if (_soundEnabled)
        {
            _audioService ??= new UbuntuCelebrationAudioService();
            _audioService.Start(_mode, _soundVolume);
        }
        else
        {
            _audioService?.Stop();
        }
    }

    private void Close_Click(object? s, RoutedEventArgs e) => BeginSmoothStop();

    private void Background_PointerPressed(object? s, PointerPressedEventArgs e)
    {
        if (_elapsed > 0.6) BeginSmoothStop();
    }

    // =========================================================================
    // SCENE BUILDERS (TẾT, 30/4, TRUNG THU, GIÁNG SINH)
    // =========================================================================

    private void InitializeScene()
    {
        if (_mode == UbuntuCelebrationMode.MidAutumnMoonLanterns) BuildMidAutumnSky();
        else if (_mode == UbuntuCelebrationMode.ChristmasSnowfall) BuildChristmasScene();
        else if (_mode == UbuntuCelebrationMode.TetFireworks)
        {
            SpawnInitialTetPetals();
            _spawnCooldown = 0.25;
        }
        else if (_mode == UbuntuCelebrationMode.Reunification30AprilFireworks)
        {
            _spawnCooldown = 0.22;
        }

        _timer.Start();
    }

    private void BuildChristmasScene()
    {
        int bulbCount = Math.Max(14, (int)(_sceneW / 90));
        var wirePoints = new Points();
        Color[] bulbColors =
        [
            Color.FromRgb(253, 224, 71),
            Color.FromRgb(239, 68, 68),
            Color.FromRgb(34, 197, 94),
            Color.FromRgb(56, 189, 248)
        ];

        for (int i = 0; i <= bulbCount; i++)
        {
            double x = (_sceneW / bulbCount) * i;
            double sag = Math.Sin((i % 4) * Math.PI / 4.0) * 24.0 + 12.0;
            wirePoints.Add(new Point(x, sag));

            if (i > 0 && i < bulbCount)
            {
                Color c = bulbColors[i % bulbColors.Length];
                var halo = new Ellipse
                {
                    Width = 24,
                    Height = 24,
                    Fill = GetBrush(Color.FromArgb(95, c.R, c.G, c.B))
                };
                Canvas.SetLeft(halo, x - 12);
                Canvas.SetTop(halo, sag - 5);
                EffectCanvas.Children.Add(halo);
                _twinklers.Add(halo);

                var bulb = new Ellipse
                {
                    Width = 8,
                    Height = 10,
                    Fill = GetBrush(c),
                    Stroke = GetBrush(Color.FromArgb(200, 255, 255, 255)),
                    StrokeThickness = 0.6
                };
                Canvas.SetLeft(bulb, x - 4);
                Canvas.SetTop(bulb, sag + 1);
                EffectCanvas.Children.Add(bulb);
            }
        }

        var wire = new Polyline
        {
            Points = wirePoints,
            Stroke = GetBrush(Color.FromArgb(145, 22, 101, 52)),
            StrokeThickness = 2.0
        };
        EffectCanvas.Children.Insert(0, wire);

        // 72 multi-depth snowflakes (crystalline + mid orbs + distant flurries)
        var crystalStroke = GetBrush(Color.FromArgb(232, 224, 242, 254));
        var orbBright = GetBrush(Color.FromArgb(225, 255, 255, 255));
        var orbSoft = GetBrush(Color.FromArgb(160, 219, 234, 254));

        for (int i = 0; i < 72; i++)
        {
            int tier = i % 3;
            double size;
            Control flake;
            RotateTransform? rot = null;

            if (tier == 0)
            {
                size = 11.0 + _rng.NextDouble() * 11.0;
                rot = new RotateTransform(_rng.NextDouble() * 360);
                flake = new AvPath
                {
                    Data = SnowCrystalGeo,
                    Width = size,
                    Height = size,
                    Stretch = Stretch.Uniform,
                    Stroke = crystalStroke,
                    StrokeThickness = 1.25,
                    StrokeLineCap = PenLineCap.Round,
                    Opacity = 0.72 + _rng.NextDouble() * 0.28,
                    RenderTransformOrigin = RelativePoint.Center,
                    RenderTransform = rot
                };
            }
            else if (tier == 1)
            {
                size = 5.0 + _rng.NextDouble() * 4.5;
                flake = new Ellipse { Width = size, Height = size, Fill = orbBright, Opacity = 0.58 + _rng.NextDouble() * 0.40 };
            }
            else
            {
                size = 2.8 + _rng.NextDouble() * 2.8;
                flake = new Ellipse { Width = size, Height = size, Fill = orbSoft, Opacity = 0.42 + _rng.NextDouble() * 0.40 };
            }

            double x = _rng.NextDouble() * _sceneW;
            double y = _rng.NextDouble() * _sceneH;
            Canvas.SetLeft(flake, x);
            Canvas.SetTop(flake, y);
            EffectCanvas.Children.Add(flake);

            _drifters.Add(new DriftingItem
            {
                Visual = flake,
                Rotator = rot,
                X = x,
                Y = y,
                Vx = (_rng.NextDouble() - 0.5) * 18,
                Vy = tier == 0 ? 54 + _rng.NextDouble() * 38 : (tier == 1 ? 38 + _rng.NextDouble() * 26 : 24 + _rng.NextDouble() * 20),
                Angle = _rng.NextDouble() * 360,
                Spin = (tier == 0 ? (_rng.NextDouble() - 0.5) * 65 : 0),
                Phase = _rng.NextDouble() * Math.PI * 2,
                SwayAmp = 14 + _rng.NextDouble() * 24
            });
        }
    }

    private void BuildMidAutumnSky()
    {
        // Glowing Full Moon in top-right sky
        double moonX = _sceneW * 0.78;
        double moonY = _sceneH * 0.14;

        var outerHalo = new Ellipse
        {
            Width = 230,
            Height = 230,
            Fill = new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(105, 253, 224, 71), 0.0),
                    new GradientStop(Color.FromArgb(40, 251, 191, 36), 0.55),
                    new GradientStop(Color.FromArgb(0, 251, 191, 36), 1.0)
                }
            }
        };
        Canvas.SetLeft(outerHalo, moonX - 115);
        Canvas.SetTop(outerHalo, moonY - 115);
        EffectCanvas.Children.Add(outerHalo);

        var moonDisc = new Ellipse
        {
            Width = 96,
            Height = 96,
            Fill = new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop(Color.FromRgb(255, 253, 230), 0.0),
                    new GradientStop(Color.FromRgb(254, 240, 138), 0.72),
                    new GradientStop(Color.FromRgb(250, 204, 21), 1.0)
                }
            }
        };
        Canvas.SetLeft(moonDisc, moonX - 48);
        Canvas.SetTop(moonDisc, moonY - 48);
        EffectCanvas.Children.Add(moonDisc);

        // 36 twinkling night stars
        var starBrush = GetBrush(Color.FromRgb(254, 249, 195));
        for (int i = 0; i < 36; i++)
        {
            double s = 2.0 + _rng.NextDouble() * 3.0;
            var star = new Ellipse { Width = s, Height = s, Fill = starBrush, Opacity = 0.4 + _rng.NextDouble() * 0.6 };
            Canvas.SetLeft(star, _rng.NextDouble() * _sceneW);
            Canvas.SetTop(star, _rng.NextDouble() * (_sceneH * 0.58));
            EffectCanvas.Children.Add(star);
            _twinklers.Add(star);
        }

        // 14 floating Vietnamese Mid-Autumn sky lanterns
        Color[] lanternColors =
        [
            Color.FromRgb(239, 68, 68),
            Color.FromRgb(245, 158, 11),
            Color.FromRgb(249, 115, 22),
            Color.FromRgb(220, 38, 38)
        ];

        for (int i = 0; i < 14; i++)
        {
            double scale = 0.72 + _rng.NextDouble() * 0.62;
            Color c = lanternColors[i % lanternColors.Length];
            var lantern = CreateLanternVisual(c, scale);

            double x = 80 + _rng.NextDouble() * Math.Max(200, _sceneW - 160);
            double y = _sceneH * 0.25 + _rng.NextDouble() * (_sceneH * 0.85);
            Canvas.SetLeft(lantern, x);
            Canvas.SetTop(lantern, y);
            EffectCanvas.Children.Add(lantern);

            _lanterns.Add(new SkyLantern
            {
                Visual = lantern,
                X = x,
                BaseX = x,
                Y = y,
                Vy = -(26 + _rng.NextDouble() * 24) * scale,
                Phase = _rng.NextDouble() * Math.PI * 2,
                SwayAmp = 14 + _rng.NextDouble() * 18,
                SwaySpeed = 0.9 + _rng.NextDouble() * 0.8
            });
        }
    }

    private Control CreateLanternVisual(Color bodyColor, double scale)
    {
        double w = 36 * scale;
        double h = 46 * scale;
        var g = new Grid { Width = w + 16, Height = h + 18 };

        // Soft warm lantern glow
        g.Children.Add(new Ellipse
        {
            Width = w + 16,
            Height = h + 10,
            Fill = GetBrush(Color.FromArgb(72, 251, 191, 36)),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top
        });

        var body = new Border
        {
            Width = w,
            Height = h,
            CornerRadius = new CornerRadius(w * 0.42, w * 0.42, w * 0.28, w * 0.28),
            BorderBrush = GetBrush(Color.FromArgb(220, 254, 240, 138)),
            BorderThickness = new Thickness(1.2),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            Margin = new Thickness(0, 4, 0, 0),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0.5, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0.5, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(bodyColor, 0.0),
                    new GradientStop(Color.FromRgb(251, 191, 36), 0.78),
                    new GradientStop(Color.FromRgb(254, 249, 195), 1.0)
                }
            }
        };
        g.Children.Add(body);

        // Tassel
        g.Children.Add(new Rectangle
        {
            Width = 2.2 * scale,
            Height = 11 * scale,
            Fill = GetBrush(Color.FromRgb(251, 191, 36)),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom
        });

        return g;
    }

    private void SpawnInitialTetPetals()
    {
        Color[] petalColors = [Color.FromRgb(250, 204, 21), Color.FromRgb(251, 146, 175), Color.FromRgb(253, 224, 71)];
        for (int i = 0; i < 24; i++)
        {
            double size = 9 + _rng.NextDouble() * 7;
            var rot = new RotateTransform(_rng.NextDouble() * 360);
            var petal = new AvPath
            {
                Data = PetalGeo,
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                Fill = GetBrush(petalColors[i % petalColors.Length]),
                Opacity = 0.78,
                RenderTransformOrigin = RelativePoint.Center,
                RenderTransform = rot
            };
            double x = _rng.NextDouble() * _sceneW;
            double y = _rng.NextDouble() * _sceneH;
            Canvas.SetLeft(petal, x);
            Canvas.SetTop(petal, y);
            EffectCanvas.Children.Add(petal);
            _drifters.Add(new DriftingItem
            {
                Visual = petal,
                Rotator = rot,
                X = x,
                Y = y,
                Vx = 12 + _rng.NextDouble() * 20,
                Vy = 28 + _rng.NextDouble() * 26,
                Angle = _rng.NextDouble() * 360,
                Spin = (_rng.NextDouble() - 0.5) * 90,
                Phase = _rng.NextDouble() * Math.PI * 2,
                SwayAmp = 22 + _rng.NextDouble() * 20
            });
        }
    }

    private void LaunchFireworkRocket()
    {
        Color primary, secondary;
        if (_mode == UbuntuCelebrationMode.Reunification30AprilFireworks)
        {
            primary = _rng.Next(2) == 0 ? Color.FromRgb(239, 68, 68) : Color.FromRgb(250, 204, 21);
            secondary = primary == Color.FromRgb(239, 68, 68) ? Color.FromRgb(254, 240, 138) : Color.FromRgb(248, 113, 113);
        }
        else
        {
            Color[] palette =
            [
                Color.FromRgb(250, 204, 21),
                Color.FromRgb(239, 68, 68),
                Color.FromRgb(56, 189, 248),
                Color.FromRgb(52, 211, 153),
                Color.FromRgb(244, 114, 182),
                Color.FromRgb(251, 146, 60)
            ];
            primary = palette[_rng.Next(palette.Length)];
            secondary = palette[_rng.Next(palette.Length)];
        }

        double x = _sceneW * (0.14 + _rng.NextDouble() * 0.72);
        double y = _sceneH + 10;
        double targetY = _sceneH * (0.14 + _rng.NextDouble() * 0.34);

        var head = new Ellipse { Width = 5, Height = 5, Fill = GetBrush(Color.FromRgb(254, 249, 195)) };
        var trail = new Line
        {
            StartPoint = new Point(x, y),
            EndPoint = new Point(x, y + 18),
            Stroke = GetBrush(Color.FromArgb(180, primary.R, primary.G, primary.B)),
            StrokeThickness = 2.0,
            StrokeLineCap = PenLineCap.Round
        };
        Canvas.SetLeft(head, x - 2.5);
        Canvas.SetTop(head, y - 2.5);
        EffectCanvas.Children.Add(trail);
        EffectCanvas.Children.Add(head);

        _rockets.Add(new FireworkRocket
        {
            Head = head,
            Trail = trail,
            X = x,
            Y = y,
            Vx = (_rng.NextDouble() - 0.5) * 65,
            Vy = -(560 + _rng.NextDouble() * 210),
            TargetY = targetY,
            PrimaryColor = primary,
            SecondaryColor = secondary
        });
    }

    private void ExplodeRocket(FireworkRocket r)
    {
        EffectCanvas.Children.Remove(r.Head);
        EffectCanvas.Children.Remove(r.Trail);

        // Outer ring (26 sparks) + Inner ring (14 sparks)
        SpawnSparkRing(r.X, r.Y, 26, 165, 285, r.PrimaryColor, 4.4);
        SpawnSparkRing(r.X, r.Y, 14, 70, 140, r.SecondaryColor, 3.4);
    }

    private void SpawnSparkRing(double cx, double cy, int count, double minSpd, double maxSpd, Color color, double size)
    {
        var brush = GetBrush(color);
        for (int i = 0; i < count; i++)
        {
            double angle = (Math.PI * 2.0 * i / count) + (_rng.NextDouble() - 0.5) * 0.18;
            double speed = minSpd + _rng.NextDouble() * (maxSpd - minSpd);
            double half = size / 2.0;

            Ellipse dot = _sparkPool.Count > 0 ? _sparkPool.Pop() : new Ellipse();
            dot.Width = size;
            dot.Height = size;
            dot.Fill = brush;
            dot.Opacity = 1.0;
            Canvas.SetLeft(dot, cx - half);
            Canvas.SetTop(dot, cy - half);
            if (dot.Parent is null) EffectCanvas.Children.Add(dot);

            _sparks.Add(new SparkParticle
            {
                Dot = dot,
                X = cx,
                Y = cy,
                Vx = Math.Cos(angle) * speed,
                Vy = Math.Sin(angle) * speed,
                Life = 0,
                MaxLife = 0.95 + _rng.NextDouble() * 0.55,
                Gravity = 165 + _rng.NextDouble() * 55,
                HalfSize = half
            });
        }
    }

    // =========================================================================
    // 28 FPS ANIMATION TICK
    // =========================================================================

    private void AnimationTick(object? sender, EventArgs e)
    {
        if (_isClosing) return;
        const double dt = 0.036;
        _elapsed += dt;

        // Smooth fade-in (0.8s) and smooth fade-out (1.3s at end, or 0.75s early stop)
        double fadeFactor;
        if (_isFadingOutEarly)
        {
            _earlyFadeRemaining -= dt;
            if (_earlyFadeRemaining <= 0) { Close(); return; }
            fadeFactor = Math.Clamp(_earlyFadeRemaining / 0.75, 0, 1);
        }
        else if (_elapsed >= _durationSeconds)
        {
            Close();
            return;
        }
        else if (_elapsed < 0.85)
        {
            fadeFactor = _elapsed / 0.85;
        }
        else if (_elapsed > _durationSeconds - 1.4)
        {
            fadeFactor = Math.Clamp((_durationSeconds - _elapsed) / 1.4, 0, 1);
        }
        else
        {
            fadeFactor = 1.0;
        }

        ScreenDimLayer.Opacity = _targetDimOpacity * fadeFactor;
        EffectCanvas.Opacity = fadeFactor;
        TopControlBar.Opacity = fadeFactor;

        // Fireworks spawning
        if (_mode is UbuntuCelebrationMode.TetFireworks or UbuntuCelebrationMode.Reunification30AprilFireworks)
        {
            bool canSpawn = !_isFadingOutEarly && _elapsed < _durationSeconds - 2.4;
            if (canSpawn && !_initialSalvoLaunched && _elapsed > 0.25)
            {
                _initialSalvoLaunched = true;
                LaunchFireworkRocket();
                LaunchFireworkRocket();
            }
            if (canSpawn)
            {
                _spawnCooldown -= dt;
                if (_spawnCooldown <= 0)
                {
                    LaunchFireworkRocket();
                    if (_rng.NextDouble() < 0.35) LaunchFireworkRocket();
                    _spawnCooldown = 0.52 + _rng.NextDouble() * 0.45;
                }
            }
        }

        // Update rockets
        for (int i = _rockets.Count - 1; i >= 0; i--)
        {
            var r = _rockets[i];
            r.X += r.Vx * dt;
            r.Y += r.Vy * dt;
            r.Vy += 260 * dt;
            Canvas.SetLeft(r.Head, r.X - 2.5);
            Canvas.SetTop(r.Head, r.Y - 2.5);
            r.Trail.StartPoint = new Point(r.X, r.Y);
            r.Trail.EndPoint = new Point(r.X - r.Vx * 0.04, r.Y - r.Vy * 0.04);

            if (r.Y <= r.TargetY || r.Vy >= -40)
            {
                ExplodeRocket(r);
                _rockets.RemoveAt(i);
            }
        }

        // Update sparks (pooled)
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var sp = _sparks[i];
            sp.Life += dt;
            if (sp.Life >= sp.MaxLife)
            {
                EffectCanvas.Children.Remove(sp.Dot);
                if (_sparkPool.Count < 200) _sparkPool.Push(sp.Dot);
                _sparks.RemoveAt(i);
                continue;
            }
            sp.Vx *= 0.972;
            sp.Vy = sp.Vy * 0.972 + sp.Gravity * dt;
            sp.X += sp.Vx * dt;
            sp.Y += sp.Vy * dt;
            Canvas.SetLeft(sp.Dot, sp.X - sp.HalfSize);
            Canvas.SetTop(sp.Dot, sp.Y - sp.HalfSize);
            double remain = 1.0 - (sp.Life / sp.MaxLife);
            sp.Dot.Opacity = remain * remain;
        }

        // Update Mid-Autumn lanterns
        foreach (var l in _lanterns)
        {
            l.Y += l.Vy * dt;
            if (l.Y < -90)
            {
                l.Y = _sceneH + 40;
                l.BaseX = 80 + _rng.NextDouble() * Math.Max(200, _sceneW - 160);
            }
            l.X = l.BaseX + Math.Sin(_elapsed * l.SwaySpeed + l.Phase) * l.SwayAmp;
            Canvas.SetLeft(l.Visual, l.X);
            Canvas.SetTop(l.Visual, l.Y);
        }

        // Update Snowflakes / Tet Petals
        foreach (var d in _drifters)
        {
            d.Y += d.Vy * dt;
            d.X += (d.Vx + Math.Sin(_elapsed * 1.4 + d.Phase) * d.SwayAmp) * dt;
            if (d.Y > _sceneH + 24)
            {
                d.Y = -20;
                d.X = _rng.NextDouble() * _sceneW;
            }
            if (d.X < -24) d.X = _sceneW + 20;
            else if (d.X > _sceneW + 24) d.X = -20;

            Canvas.SetLeft(d.Visual, d.X);
            Canvas.SetTop(d.Visual, d.Y);
            if (d.Rotator is not null)
            {
                d.Angle += d.Spin * dt;
                d.Rotator.Angle = d.Angle;
            }
        }

        // Subtle twinkle on stars & Christmas lights
        for (int i = 0; i < _twinklers.Count; i++)
        {
            _twinklers[i].Opacity = 0.38 + 0.60 * (0.5 + 0.5 * Math.Sin(_elapsed * 3.1 + i * 1.3));
        }
    }

    private void StopAndCleanup()
    {
        _isClosing = true;
        _timer.Stop();
        _audioService?.Dispose();
        _audioService = null;
        _rockets.Clear();
        _sparks.Clear();
        _sparkPool.Clear();
        _lanterns.Clear();
        _drifters.Clear();
        _twinklers.Clear();
        EffectCanvas.Children.Clear();
    }
}
