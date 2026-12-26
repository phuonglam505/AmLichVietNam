using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using AmLichDesktop.Models;

namespace AmLichUbuntu.Services;

public static class UbuntuThemeService
{
    public static void ApplyTheme(IResourceDictionary resources, WidgetTheme theme, bool hasWallpaper = false)
    {
        switch (theme)
        {
            case WidgetTheme.LightPaper:
                SetGradient(resources, "WidgetBgBrush", "#FAFFFFFF", "#F4EEF3F8");
                SetSolid(resources, "SubCardBgBrush", "#FCFFFFFF");
                SetSolid(resources, "SubCardBorderBrush", "#1A0F172A");
                SetSolid(resources, "WidgetCardBrush", "#F0F4F8FC");
                SetSolid(resources, "WidgetBorderBrush", "#280F172A");
                SetSolid(resources, "GridLineBrush", "#180F172A");
                SetSolid(resources, "HeaderBgBrush", "#0D0F172A");
                SetSolid(resources, "TextPrimaryBrush", "#FF0F172A");
                SetSolid(resources, "TextSecondaryBrush", "#FF475569");
                SetSolid(resources, "TextMutedBrush", "#FF64748B");
                SetSolid(resources, "BigSolarNumBrush", "#FF0F172A");
                SetSolid(resources, "BigLunarNumBrush", "#FFC81E1E");
                SetSolid(resources, "AccentBrush", "#FFC81E1E");
                SetSolid(resources, "AccentSoftBrush", "#18C81E1E");
                SetSolid(resources, "AccentGoldBrush", "#FFB45309");
                SetSolid(resources, "SundayBrush", "#FFDC2626");
                SetSolid(resources, "HoangDaoBrush", "#FF059669");
                SetSolid(resources, "HacDaoBrush", "#FF64748B");
                SetSolid(resources, "TodayBgBrush", "#FFC81E1E");
                SetSolid(resources, "TodayCellBgBrush", "#26F59E0B");
                SetSolid(resources, "CellSelectedBrush", "#22C81E1E");
                SetSolid(resources, "TodayTextBrush", "#FFFFFFFF");
                SetSolid(resources, "ReminderBrush", "#FF0284C7");
                SetSolid(resources, "InputBgBrush", "#FFFFFFFF");
                SetSolid(resources, "FrameMetallicBrush", "#FFB45309");
                SetSolid(resources, "FrameSubtleBrush", "#58B45309");
                break;

            case WidgetTheme.TraditionalRed:
                SetGradient(resources, "WidgetBgBrush", "#F5361117", "#F720090D");
                SetSolid(resources, "SubCardBgBrush", "#944A161F");
                SetSolid(resources, "SubCardBorderBrush", "#34F59E0B");
                SetSolid(resources, "WidgetCardBrush", "#B840141C");
                SetSolid(resources, "WidgetBorderBrush", "#50F59E0B");
                SetSolid(resources, "GridLineBrush", "#26F59E0B");
                SetSolid(resources, "HeaderBgBrush", "#28000000");
                SetSolid(resources, "TextPrimaryBrush", "#FFFEF3C7");
                SetSolid(resources, "TextSecondaryBrush", "#FFFDE68A");
                SetSolid(resources, "TextMutedBrush", "#FFC49788");
                SetSolid(resources, "BigSolarNumBrush", "#FFFFFBEB");
                SetSolid(resources, "BigLunarNumBrush", "#FFFBBF24");
                SetSolid(resources, "AccentBrush", "#FFF59E0B");
                SetSolid(resources, "AccentSoftBrush", "#24F59E0B");
                SetSolid(resources, "AccentGoldBrush", "#FFFBBF24");
                SetSolid(resources, "SundayBrush", "#FFFDA4AF");
                SetSolid(resources, "HoangDaoBrush", "#FF6EE7B7");
                SetSolid(resources, "HacDaoBrush", "#FFCBD5E1");
                SetSolid(resources, "TodayBgBrush", "#FFD97706");
                SetSolid(resources, "TodayCellBgBrush", "#40F59E0B");
                SetSolid(resources, "CellSelectedBrush", "#36F59E0B");
                SetSolid(resources, "TodayTextBrush", "#FFFFFBEB");
                SetSolid(resources, "ReminderBrush", "#FF38BDF8");
                SetSolid(resources, "InputBgBrush", "#36000000");
                SetSolid(resources, "FrameMetallicBrush", "#FFFBBF24");
                SetSolid(resources, "FrameSubtleBrush", "#78F59E0B");
                break;

            case WidgetTheme.JadeNight:
                SetGradient(resources, "WidgetBgBrush", "#F40D2A25", "#F6071916");
                SetSolid(resources, "SubCardBgBrush", "#8C133B34");
                SetSolid(resources, "SubCardBorderBrush", "#2E34D399");
                SetSolid(resources, "WidgetCardBrush", "#B810312C");
                SetSolid(resources, "WidgetBorderBrush", "#4234D399");
                SetSolid(resources, "GridLineBrush", "#2234D399");
                SetSolid(resources, "HeaderBgBrush", "#22000000");
                SetSolid(resources, "TextPrimaryBrush", "#FFECFDF5");
                SetSolid(resources, "TextSecondaryBrush", "#FFA7F3D0");
                SetSolid(resources, "TextMutedBrush", "#FF72A69B");
                SetSolid(resources, "BigSolarNumBrush", "#FFECFDF5");
                SetSolid(resources, "BigLunarNumBrush", "#FFFBBF24");
                SetSolid(resources, "AccentBrush", "#FF10B981");
                SetSolid(resources, "AccentSoftBrush", "#2210B981");
                SetSolid(resources, "AccentGoldBrush", "#FFFBBF24");
                SetSolid(resources, "SundayBrush", "#FFFB7185");
                SetSolid(resources, "HoangDaoBrush", "#FF34D399");
                SetSolid(resources, "HacDaoBrush", "#FFCBD5E1");
                SetSolid(resources, "TodayBgBrush", "#FF059669");
                SetSolid(resources, "TodayCellBgBrush", "#32FBBF24");
                SetSolid(resources, "CellSelectedBrush", "#3210B981");
                SetSolid(resources, "TodayTextBrush", "#FFFFFFFF");
                SetSolid(resources, "ReminderBrush", "#FF38BDF8");
                SetSolid(resources, "InputBgBrush", "#36000000");
                SetSolid(resources, "FrameMetallicBrush", "#FF34D399");
                SetSolid(resources, "FrameSubtleBrush", "#6834D399");
                break;

            case WidgetTheme.VanNienGreen:
                SetGradient(resources, "WidgetBgBrush", "#FAF7FBF8", "#F4EBF4ED");
                SetSolid(resources, "SubCardBgBrush", "#FDFFFFFF");
                SetSolid(resources, "SubCardBorderBrush", "#1E1F6F3D");
                SetSolid(resources, "WidgetCardBrush", "#F2F4F9F5");
                SetSolid(resources, "WidgetBorderBrush", "#322E7D32");
                SetSolid(resources, "GridLineBrush", "#181E293B");
                SetSolid(resources, "HeaderBgBrush", "#122E7D32");
                SetSolid(resources, "TextPrimaryBrush", "#FF182420");
                SetSolid(resources, "TextSecondaryBrush", "#FF4A5D54");
                SetSolid(resources, "TextMutedBrush", "#FF6E8278");
                SetSolid(resources, "BigSolarNumBrush", "#FF1B6E3A");
                SetSolid(resources, "BigLunarNumBrush", "#FFC62828");
                SetSolid(resources, "AccentBrush", "#FF2E7D32");
                SetSolid(resources, "AccentSoftBrush", "#1A2E7D32");
                SetSolid(resources, "AccentGoldBrush", "#FF1E6E3B");
                SetSolid(resources, "SundayBrush", "#FFC62828");
                SetSolid(resources, "HoangDaoBrush", "#FF15803D");
                SetSolid(resources, "HacDaoBrush", "#FF64748B");
                SetSolid(resources, "TodayBgBrush", "#FF1F7A3E");
                SetSolid(resources, "TodayCellBgBrush", "#FFFDEBD0");
                SetSolid(resources, "CellSelectedBrush", "#242E7D32");
                SetSolid(resources, "TodayTextBrush", "#FFFFFFFF");
                SetSolid(resources, "ReminderBrush", "#FF0D9488");
                SetSolid(resources, "InputBgBrush", "#FFFFFFFF");
                SetSolid(resources, "FrameMetallicBrush", "#FF1E6E3B");
                SetSolid(resources, "FrameSubtleBrush", "#621E6E3B");
                break;

            case WidgetTheme.LacquerGold:
                SetGradient(resources, "WidgetBgBrush", "#F71A120E", "#FA0C0806");
                SetSolid(resources, "SubCardBgBrush", "#98271B15");
                SetSolid(resources, "SubCardBorderBrush", "#3CF5C451");
                SetSolid(resources, "WidgetCardBrush", "#C2221712");
                SetSolid(resources, "WidgetBorderBrush", "#5AF5C451");
                SetSolid(resources, "GridLineBrush", "#28F5C451");
                SetSolid(resources, "HeaderBgBrush", "#30000000");
                SetSolid(resources, "TextPrimaryBrush", "#FFFFF8E7");
                SetSolid(resources, "TextSecondaryBrush", "#FFF3D99B");
                SetSolid(resources, "TextMutedBrush", "#FFC2A574");
                SetSolid(resources, "BigSolarNumBrush", "#FFFFFBEB");
                SetSolid(resources, "BigLunarNumBrush", "#FFF5C451");
                SetSolid(resources, "AccentBrush", "#FFE11D48");
                SetSolid(resources, "AccentSoftBrush", "#2AF5C451");
                SetSolid(resources, "AccentGoldBrush", "#FFF5C451");
                SetSolid(resources, "SundayBrush", "#FFFB7185");
                SetSolid(resources, "HoangDaoBrush", "#FF4ADE80");
                SetSolid(resources, "HacDaoBrush", "#FFD6C5A8");
                SetSolid(resources, "TodayBgBrush", "#FFD97706");
                SetSolid(resources, "TodayCellBgBrush", "#44F5C451");
                SetSolid(resources, "CellSelectedBrush", "#36F5C451");
                SetSolid(resources, "TodayTextBrush", "#FF140D08");
                SetSolid(resources, "ReminderBrush", "#FF38BDF8");
                SetSolid(resources, "InputBgBrush", "#40000000");
                SetSolid(resources, "FrameMetallicBrush", "#FFF5C451");
                SetSolid(resources, "FrameSubtleBrush", "#78F5C451");
                break;

            case WidgetTheme.MistySky:
                SetGradient(resources, "WidgetBgBrush", "#FAF9FCFE", "#F4EAEFF5");
                SetSolid(resources, "SubCardBgBrush", "#FEFFFFFF");
                SetSolid(resources, "SubCardBorderBrush", "#202C5268");
                SetSolid(resources, "WidgetCardBrush", "#F2F0F5F9");
                SetSolid(resources, "WidgetBorderBrush", "#3434627A");
                SetSolid(resources, "GridLineBrush", "#16244154");
                SetSolid(resources, "HeaderBgBrush", "#1034627A");
                SetSolid(resources, "TextPrimaryBrush", "#FF152534");
                SetSolid(resources, "TextSecondaryBrush", "#FF435B70");
                SetSolid(resources, "TextMutedBrush", "#FF6D8296");
                SetSolid(resources, "BigSolarNumBrush", "#FF1D3E58");
                SetSolid(resources, "BigLunarNumBrush", "#FFB83737");
                SetSolid(resources, "AccentBrush", "#FF2C6B82");
                SetSolid(resources, "AccentSoftBrush", "#182C6B82");
                SetSolid(resources, "AccentGoldBrush", "#FF245E73");
                SetSolid(resources, "SundayBrush", "#FFC03939");
                SetSolid(resources, "HoangDaoBrush", "#FF0F766E");
                SetSolid(resources, "HacDaoBrush", "#FF64748B");
                SetSolid(resources, "TodayBgBrush", "#FF28647A");
                SetSolid(resources, "TodayCellBgBrush", "#243B7C96");
                SetSolid(resources, "CellSelectedBrush", "#242C6B82");
                SetSolid(resources, "TodayTextBrush", "#FFFFFFFF");
                SetSolid(resources, "ReminderBrush", "#FF2B7A9B");
                SetSolid(resources, "InputBgBrush", "#FFFFFFFF");
                SetSolid(resources, "FrameMetallicBrush", "#FF35718B");
                SetSolid(resources, "FrameSubtleBrush", "#5835718B");
                break;

            case WidgetTheme.DarkGlass:
            default:
                SetGradient(resources, "WidgetBgBrush", "#F2171E2E", "#F50D111C");
                SetSolid(resources, "SubCardBgBrush", "#8C1E283D");
                SetSolid(resources, "SubCardBorderBrush", "#22FFFFFF");
                SetSolid(resources, "WidgetCardBrush", "#B81B2336");
                SetSolid(resources, "WidgetBorderBrush", "#34FFFFFF");
                SetSolid(resources, "GridLineBrush", "#1CFFFFFF");
                SetSolid(resources, "HeaderBgBrush", "#16FFFFFF");
                SetSolid(resources, "TextPrimaryBrush", "#FFF8FAFC");
                SetSolid(resources, "TextSecondaryBrush", "#FFCBD5E1");
                SetSolid(resources, "TextMutedBrush", "#FF94A3B8");
                SetSolid(resources, "BigSolarNumBrush", "#FFF8FAFC");
                SetSolid(resources, "BigLunarNumBrush", "#FFFBBF24");
                SetSolid(resources, "AccentBrush", "#FFEF4444");
                SetSolid(resources, "AccentSoftBrush", "#24FBBF24");
                SetSolid(resources, "AccentGoldBrush", "#FFFBBF24");
                SetSolid(resources, "SundayBrush", "#FFF87171");
                SetSolid(resources, "HoangDaoBrush", "#FF34D399");
                SetSolid(resources, "HacDaoBrush", "#FFCBD5E1");
                SetSolid(resources, "TodayBgBrush", "#FFDC2626");
                SetSolid(resources, "TodayCellBgBrush", "#34FBBF24");
                SetSolid(resources, "CellSelectedBrush", "#2AFBBF24");
                SetSolid(resources, "TodayTextBrush", "#FFFFFFFF");
                SetSolid(resources, "ReminderBrush", "#FF38BDF8");
                SetSolid(resources, "InputBgBrush", "#28FFFFFF");
                SetSolid(resources, "FrameMetallicBrush", "#FFFBBF24");
                SetSolid(resources, "FrameSubtleBrush", "#72FBBF24");
                break;
        }

        bool isLight = theme is WidgetTheme.LightPaper or WidgetTheme.VanNienGreen or WidgetTheme.MistySky;
        if (Application.Current is not null)
        {
            Application.Current.RequestedThemeVariant = isLight ? ThemeVariant.Light : ThemeVariant.Dark;
        }

        if (hasWallpaper)
        {
            if (isLight)
            {
                SetSolid(resources, "TextPrimaryBrush", "#FF090E1A");
                SetSolid(resources, "TextSecondaryBrush", "#FF1E293B");
                SetSolid(resources, "TextMutedBrush", "#FF334155");
                SetSolid(resources, "AccentGoldBrush", "#FF9A3412");
                SetSolid(resources, "SundayBrush", "#FFB91C1C");
                SetSolid(resources, "SubCardBgBrush", "#C2FFFFFF");
                SetSolid(resources, "SubCardBorderBrush", "#78FFFFFF");
                SetSolid(resources, "HeaderBgBrush", "#98FFFFFF");
            }
            else
            {
                SetSolid(resources, "TextPrimaryBrush", "#FFFFFFFF");
                SetSolid(resources, "TextSecondaryBrush", "#FFF1F5F9");
                SetSolid(resources, "TextMutedBrush", "#FFE2E8F0");
                SetSolid(resources, "AccentGoldBrush", "#FFFDE047");
                SetSolid(resources, "SundayBrush", "#FFFCA5A5");
                SetSolid(resources, "SubCardBgBrush", "#A60B101D");
                SetSolid(resources, "SubCardBorderBrush", "#30FFFFFF");
                SetSolid(resources, "HeaderBgBrush", "#AA0B101D");
            }
        }

        SyncFluentTextControlBrushes(resources);
    }

    private static void SyncFluentTextControlBrushes(IResourceDictionary resources)
    {
        IBrush inputBg = resources.TryGetValue("InputBgBrush", out var ib) && ib is IBrush b1 ? b1 : Brushes.White;
        IBrush fg = resources.TryGetValue("TextPrimaryBrush", out var tf) && tf is IBrush b2 ? b2 : Brushes.Black;
        IBrush muted = resources.TryGetValue("TextMutedBrush", out var tm) && tm is IBrush b3 ? b3 : Brushes.Gray;
        IBrush border = resources.TryGetValue("SubCardBorderBrush", out var sb) && sb is IBrush b4 ? b4 : Brushes.Gray;
        IBrush accent = resources.TryGetValue("AccentGoldBrush", out var ac) && ac is IBrush b5 ? b5 : Brushes.Goldenrod;

        resources["TextControlBackground"] = inputBg;
        resources["TextControlBackgroundPointerOver"] = inputBg;
        resources["TextControlBackgroundFocused"] = inputBg;

        resources["TextControlForeground"] = fg;
        resources["TextControlForegroundPointerOver"] = fg;
        resources["TextControlForegroundFocused"] = fg;

        resources["TextControlPlaceholderForeground"] = muted;
        resources["TextControlPlaceholderForegroundPointerOver"] = muted;
        resources["TextControlPlaceholderForegroundFocused"] = muted;

        resources["TextControlBorderBrush"] = border;
        resources["TextControlBorderBrushPointerOver"] = accent;
        resources["TextControlBorderBrushFocused"] = accent;

        resources["ComboBoxBackground"] = inputBg;
        resources["ComboBoxBackgroundPointerOver"] = inputBg;
        resources["ComboBoxBackgroundPressed"] = inputBg;
        resources["ComboBoxForeground"] = fg;
        resources["ComboBoxForegroundPointerOver"] = fg;
        resources["ComboBoxBorderBrush"] = border;
        resources["ComboBoxBorderBrushPointerOver"] = accent;
    }

    private static readonly string[] SurfaceKeys =
    [
        "WidgetBgBrush", "SubCardBgBrush", "SubCardBorderBrush", "WidgetCardBrush",
        "WidgetBorderBrush", "GridLineBrush", "HeaderBgBrush", "AccentSoftBrush",
        "TodayCellBgBrush", "CellSelectedBrush"
    ];

    private static readonly string[] TextKeys =
    [
        "TextPrimaryBrush", "TextSecondaryBrush", "TextMutedBrush", "BigSolarNumBrush",
        "BigLunarNumBrush", "AccentBrush", "AccentGoldBrush", "SundayBrush",
        "HoangDaoBrush", "HacDaoBrush", "ReminderBrush", "TodayTextBrush",
        "FrameMetallicBrush", "FrameSubtleBrush"
    ];

    public static void ApplyWidgetOpacityOverrides(
        IResourceDictionary target,
        IResourceDictionary source,
        double surfaceOpacity,
        double textOpacity)
    {
        double bgFactor = Math.Clamp(surfaceOpacity, 0.0, 1.0);
        double fgFactor = Math.Clamp(textOpacity, 0.25, 1.0);

        foreach (string key in SurfaceKeys)
        {
            if (source.TryGetValue(key, out object? val) && val is IBrush brush)
                target[key] = ScaleAlpha(brush, bgFactor);
        }

        foreach (string key in TextKeys)
        {
            if (source.TryGetValue(key, out object? val) && val is IBrush brush)
                target[key] = ScaleAlpha(brush, fgFactor);
        }
    }

    private static IBrush ScaleAlpha(IBrush brush, double factor)
    {
        if (brush is ISolidColorBrush scb)
        {
            var c = scb.Color;
            byte a = (byte)Math.Clamp(Math.Round(c.A * factor), 0, 255);
            return new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
        }

        if (brush is LinearGradientBrush lgb)
        {
            var stops = new GradientStops();
            foreach (var s in lgb.GradientStops)
            {
                var c = s.Color;
                byte a = (byte)Math.Clamp(Math.Round(c.A * factor), 0, 255);
                stops.Add(new GradientStop(Color.FromArgb(a, c.R, c.G, c.B), s.Offset));
            }
            return new LinearGradientBrush
            {
                StartPoint = lgb.StartPoint,
                EndPoint = lgb.EndPoint,
                GradientStops = stops
            };
        }

        return brush;
    }

    private static void SetSolid(IResourceDictionary dict, string key, string hex) =>
        dict[key] = new SolidColorBrush(Color.Parse(hex));

    private static void SetGradient(IResourceDictionary dict, string key, string topHex, string bottomHex) =>
        dict[key] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse(topHex), 0),
                new GradientStop(Color.Parse(bottomHex), 1)
            }
        };
}
