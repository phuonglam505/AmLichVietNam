using System.Windows;
using System.Windows.Media;
using AmLichDesktop.Models;
using MediaColor = System.Windows.Media.Color;
using MediaColorConverter = System.Windows.Media.ColorConverter;

namespace AmLichDesktop.Services;

public static class ThemeService
{
    public static void ApplyTheme(ResourceDictionary resources, WidgetTheme theme, bool hasWallpaper = false)
    {
        switch (theme)
        {
            case WidgetTheme.LightPaper:
                SetGradientBrush(resources, "WidgetBgBrush", "#FAFFFFFF", "#F4EEF3F8");
                SetBrush(resources, "SubCardBgBrush", "#FCFFFFFF");
                SetBrush(resources, "SubCardBorderBrush", "#160F172A");
                SetBrush(resources, "InnerGlowBrush", "#80FFFFFF");
                SetBrush(resources, "WidgetCardBrush", "#F0F4F8FC");
                SetBrush(resources, "WidgetBorderBrush", "#280F172A");
                SetBrush(resources, "GridLineBrush", "#180F172A");
                SetBrush(resources, "HeaderBgBrush", "#0A0F172A");
                SetBrush(resources, "TextPrimaryBrush", "#FF0F172A");
                SetBrush(resources, "TextSecondaryBrush", "#FF475569");
                SetBrush(resources, "TextMutedBrush", "#FF64748B");
                SetBrush(resources, "BigSolarNumBrush", "#FF0F172A");
                SetBrush(resources, "BigLunarNumBrush", "#FFC81E1E");
                SetBrush(resources, "AccentBrush", "#FFC81E1E");
                SetBrush(resources, "AccentSoftBrush", "#16C81E1E");
                SetBrush(resources, "AccentGoldBrush", "#FFB45309");
                SetBrush(resources, "SundayBrush", "#FFDC2626");
                SetBrush(resources, "HoangDaoBrush", "#FF059669");
                SetBrush(resources, "HacDaoBrush", "#FF64748B");
                SetBrush(resources, "CellHoverBrush", "#120F172A");
                SetBrush(resources, "CellSelectedBrush", "#22C81E1E");
                SetBrush(resources, "TodayBgBrush", "#FFC81E1E");
                SetBrush(resources, "TodayCellBgBrush", "#26F59E0B");
                SetBrush(resources, "TodayTextBrush", "#FFFFFFFF");
                SetBrush(resources, "ReminderBrush", "#FF0284C7");
                SetBrush(resources, "InputBgBrush", "#FFFFFFFF");
                SetMetallicFramePalette(resources, "#FF991B1B", "#FFD97706", "#FFB91C1C", "#52B91C1C", "#66F59E0B");
                break;

            case WidgetTheme.TraditionalRed:
                SetGradientBrush(resources, "WidgetBgBrush", "#F5361117", "#F720090D");
                SetBrush(resources, "SubCardBgBrush", "#944A161F");
                SetBrush(resources, "SubCardBorderBrush", "#34F59E0B");
                SetBrush(resources, "InnerGlowBrush", "#2AFBBF24");
                SetBrush(resources, "WidgetCardBrush", "#B840141C");
                SetBrush(resources, "WidgetBorderBrush", "#50F59E0B");
                SetBrush(resources, "GridLineBrush", "#26F59E0B");
                SetBrush(resources, "HeaderBgBrush", "#28000000");
                SetBrush(resources, "TextPrimaryBrush", "#FFFEF3C7");
                SetBrush(resources, "TextSecondaryBrush", "#FFFDE68A");
                SetBrush(resources, "TextMutedBrush", "#FFC49788");
                SetBrush(resources, "BigSolarNumBrush", "#FFFFFBEB");
                SetBrush(resources, "BigLunarNumBrush", "#FFFBBF24");
                SetBrush(resources, "AccentBrush", "#FFF59E0B");
                SetBrush(resources, "AccentSoftBrush", "#24F59E0B");
                SetBrush(resources, "AccentGoldBrush", "#FFFBBF24");
                SetBrush(resources, "SundayBrush", "#FFFDA4AF");
                SetBrush(resources, "HoangDaoBrush", "#FF6EE7B7");
                SetBrush(resources, "HacDaoBrush", "#FFCBD5E1");
                SetBrush(resources, "CellHoverBrush", "#22F59E0B");
                SetBrush(resources, "CellSelectedBrush", "#36F59E0B");
                SetBrush(resources, "TodayBgBrush", "#FFD97706");
                SetBrush(resources, "TodayCellBgBrush", "#40F59E0B");
                SetBrush(resources, "TodayTextBrush", "#FFFFFBEB");
                SetBrush(resources, "ReminderBrush", "#FF38BDF8");
                SetBrush(resources, "InputBgBrush", "#36000000");
                SetMetallicFramePalette(resources, "#FFC48318", "#FFFFF1A8", "#FFB45309", "#68F59E0B", "#66FEF08A");
                break;

            case WidgetTheme.JadeNight:
                SetGradientBrush(resources, "WidgetBgBrush", "#F40D2A25", "#F6071916");
                SetBrush(resources, "SubCardBgBrush", "#8C133B34");
                SetBrush(resources, "SubCardBorderBrush", "#2E34D399");
                SetBrush(resources, "InnerGlowBrush", "#246EE7B7");
                SetBrush(resources, "WidgetCardBrush", "#B810312C");
                SetBrush(resources, "WidgetBorderBrush", "#4234D399");
                SetBrush(resources, "GridLineBrush", "#2234D399");
                SetBrush(resources, "HeaderBgBrush", "#22000000");
                SetBrush(resources, "TextPrimaryBrush", "#FFECFDF5");
                SetBrush(resources, "TextSecondaryBrush", "#FFA7F3D0");
                SetBrush(resources, "TextMutedBrush", "#FF72A69B");
                SetBrush(resources, "BigSolarNumBrush", "#FFECFDF5");
                SetBrush(resources, "BigLunarNumBrush", "#FFFBBF24");
                SetBrush(resources, "AccentBrush", "#FF10B981");
                SetBrush(resources, "AccentSoftBrush", "#2210B981");
                SetBrush(resources, "AccentGoldBrush", "#FFFBBF24");
                SetBrush(resources, "SundayBrush", "#FFFB7185");
                SetBrush(resources, "HoangDaoBrush", "#FF34D399");
                SetBrush(resources, "HacDaoBrush", "#FFCBD5E1");
                SetBrush(resources, "CellHoverBrush", "#1E34D399");
                SetBrush(resources, "CellSelectedBrush", "#3210B981");
                SetBrush(resources, "TodayBgBrush", "#FF059669");
                SetBrush(resources, "TodayCellBgBrush", "#32FBBF24");
                SetBrush(resources, "TodayTextBrush", "#FFFFFFFF");
                SetBrush(resources, "ReminderBrush", "#FF38BDF8");
                SetBrush(resources, "InputBgBrush", "#36000000");
                SetMetallicFramePalette(resources, "#FF059669", "#FF6EE7B7", "#FF10B981", "#5834D399", "#60A7F3D0");
                break;

            case WidgetTheme.VanNienGreen:
                SetGradientBrush(resources, "WidgetBgBrush", "#FAF7FBF8", "#F4EBF4ED");
                SetBrush(resources, "SubCardBgBrush", "#FDFFFFFF");
                SetBrush(resources, "SubCardBorderBrush", "#1E1F6F3D");
                SetBrush(resources, "InnerGlowBrush", "#90FFFFFF");
                SetBrush(resources, "WidgetCardBrush", "#F2F4F9F5");
                SetBrush(resources, "WidgetBorderBrush", "#322E7D32");
                SetBrush(resources, "GridLineBrush", "#181E293B");
                SetBrush(resources, "HeaderBgBrush", "#122E7D32");
                SetBrush(resources, "TextPrimaryBrush", "#FF182420");
                SetBrush(resources, "TextSecondaryBrush", "#FF4A5D54");
                SetBrush(resources, "TextMutedBrush", "#FF6E8278");
                SetBrush(resources, "BigSolarNumBrush", "#FF1B6E3A");
                SetBrush(resources, "BigLunarNumBrush", "#FFC62828");
                SetBrush(resources, "AccentBrush", "#FF2E7D32");
                SetBrush(resources, "AccentSoftBrush", "#1A2E7D32");
                SetBrush(resources, "AccentGoldBrush", "#FF1E6E3B");
                SetBrush(resources, "SundayBrush", "#FFC62828");
                SetBrush(resources, "HoangDaoBrush", "#FF15803D");
                SetBrush(resources, "HacDaoBrush", "#FF64748B");
                SetBrush(resources, "CellHoverBrush", "#142E7D32");
                SetBrush(resources, "CellSelectedBrush", "#242E7D32");
                SetBrush(resources, "TodayBgBrush", "#FF1F7A3E");
                SetBrush(resources, "TodayCellBgBrush", "#FFFDEBD0");
                SetBrush(resources, "TodayTextBrush", "#FFFFFFFF");
                SetBrush(resources, "ReminderBrush", "#FF0D9488");
                SetBrush(resources, "InputBgBrush", "#FFFFFFFF");
                SetMetallicFramePalette(resources, "#FF14532D", "#FF2E7D32", "#FF166534", "#482E7D32", "#5534D399");
                break;

            case WidgetTheme.LacquerGold:
                // Sơn Mài Vàng: Obsidian-mahogany lacquer with burnished 24K antique gold & cinnabar accents
                SetGradientBrush(resources, "WidgetBgBrush", "#F71A120E", "#FA0C0806");
                SetBrush(resources, "SubCardBgBrush", "#98271B15");
                SetBrush(resources, "SubCardBorderBrush", "#3CF5C451");
                SetBrush(resources, "InnerGlowBrush", "#30F5C451");
                SetBrush(resources, "WidgetCardBrush", "#C2221712");
                SetBrush(resources, "WidgetBorderBrush", "#5AF5C451");
                SetBrush(resources, "GridLineBrush", "#28F5C451");
                SetBrush(resources, "HeaderBgBrush", "#30000000");
                SetBrush(resources, "TextPrimaryBrush", "#FFFFF8E7");
                SetBrush(resources, "TextSecondaryBrush", "#FFF3D99B");
                SetBrush(resources, "TextMutedBrush", "#FFC2A574");
                SetBrush(resources, "BigSolarNumBrush", "#FFFFFBEB");
                SetBrush(resources, "BigLunarNumBrush", "#FFF5C451");
                SetBrush(resources, "AccentBrush", "#FFE11D48");
                SetBrush(resources, "AccentSoftBrush", "#2AF5C451");
                SetBrush(resources, "AccentGoldBrush", "#FFF5C451");
                SetBrush(resources, "SundayBrush", "#FFFB7185");
                SetBrush(resources, "HoangDaoBrush", "#FF4ADE80");
                SetBrush(resources, "HacDaoBrush", "#FFD6C5A8");
                SetBrush(resources, "CellHoverBrush", "#22F5C451");
                SetBrush(resources, "CellSelectedBrush", "#36F5C451");
                SetBrush(resources, "TodayBgBrush", "#FFD97706");
                SetBrush(resources, "TodayCellBgBrush", "#44F5C451");
                SetBrush(resources, "TodayTextBrush", "#FF140D08");
                SetBrush(resources, "ReminderBrush", "#FF38BDF8");
                SetBrush(resources, "InputBgBrush", "#40000000");
                SetMetallicFramePalette(resources, "#FFA16207", "#FFFFF5B8", "#FFD4AF37", "#6CF5C451", "#6CFDE68A");
                break;

            case WidgetTheme.MistySky:
                // Sương Mai: Refined porcelain morning mist with classic slate-teal & warm vermilion accents
                SetGradientBrush(resources, "WidgetBgBrush", "#FAF9FCFE", "#F4EAEFF5");
                SetBrush(resources, "SubCardBgBrush", "#FEFFFFFF");
                SetBrush(resources, "SubCardBorderBrush", "#202C5268");
                SetBrush(resources, "InnerGlowBrush", "#9CFFFFFF");
                SetBrush(resources, "WidgetCardBrush", "#F2F0F5F9");
                SetBrush(resources, "WidgetBorderBrush", "#3434627A");
                SetBrush(resources, "GridLineBrush", "#16244154");
                SetBrush(resources, "HeaderBgBrush", "#1034627A");
                SetBrush(resources, "TextPrimaryBrush", "#FF152534");
                SetBrush(resources, "TextSecondaryBrush", "#FF435B70");
                SetBrush(resources, "TextMutedBrush", "#FF6D8296");
                SetBrush(resources, "BigSolarNumBrush", "#FF1D3E58");
                SetBrush(resources, "BigLunarNumBrush", "#FFB83737");
                SetBrush(resources, "AccentBrush", "#FF2C6B82");
                SetBrush(resources, "AccentSoftBrush", "#182C6B82");
                SetBrush(resources, "AccentGoldBrush", "#FF245E73");
                SetBrush(resources, "SundayBrush", "#FFC03939");
                SetBrush(resources, "HoangDaoBrush", "#FF0F766E");
                SetBrush(resources, "HacDaoBrush", "#FF64748B");
                SetBrush(resources, "CellHoverBrush", "#142C6B82");
                SetBrush(resources, "CellSelectedBrush", "#242C6B82");
                SetBrush(resources, "TodayBgBrush", "#FF28647A");
                SetBrush(resources, "TodayCellBgBrush", "#243B7C96");
                SetBrush(resources, "TodayTextBrush", "#FFFFFFFF");
                SetBrush(resources, "ReminderBrush", "#FF2B7A9B");
                SetBrush(resources, "InputBgBrush", "#FFFFFFFF");
                SetMetallicFramePalette(resources, "#FF23526A", "#FF8AB8CC", "#FF35718B", "#4E35718B", "#5E8AB8CC");
                break;

            case WidgetTheme.DarkGlass:
            default:
                SetGradientBrush(resources, "WidgetBgBrush", "#F2171E2E", "#F50D111C");
                SetBrush(resources, "SubCardBgBrush", "#8C1E283D");
                SetBrush(resources, "SubCardBorderBrush", "#22FFFFFF");
                SetBrush(resources, "InnerGlowBrush", "#20FFFFFF");
                SetBrush(resources, "WidgetCardBrush", "#B81B2336");
                SetBrush(resources, "WidgetBorderBrush", "#34FFFFFF");
                SetBrush(resources, "GridLineBrush", "#1CFFFFFF");
                SetBrush(resources, "HeaderBgBrush", "#16FFFFFF");
                SetBrush(resources, "TextPrimaryBrush", "#FFF8FAFC");
                SetBrush(resources, "TextSecondaryBrush", "#FFCBD5E1");
                SetBrush(resources, "TextMutedBrush", "#FF94A3B8");
                SetBrush(resources, "BigSolarNumBrush", "#FFF8FAFC");
                SetBrush(resources, "BigLunarNumBrush", "#FFFBBF24");
                SetBrush(resources, "AccentBrush", "#FFEF4444");
                SetBrush(resources, "AccentSoftBrush", "#24FBBF24");
                SetBrush(resources, "AccentGoldBrush", "#FFFBBF24");
                SetBrush(resources, "SundayBrush", "#FFF87171");
                SetBrush(resources, "HoangDaoBrush", "#FF34D399");
                SetBrush(resources, "HacDaoBrush", "#FFCBD5E1");
                SetBrush(resources, "CellHoverBrush", "#18FFFFFF");
                SetBrush(resources, "CellSelectedBrush", "#2AFBBF24");
                SetBrush(resources, "TodayBgBrush", "#FFDC2626");
                SetBrush(resources, "TodayCellBgBrush", "#34FBBF24");
                SetBrush(resources, "TodayTextBrush", "#FFFFFFFF");
                SetBrush(resources, "ReminderBrush", "#FF38BDF8");
                SetBrush(resources, "InputBgBrush", "#28FFFFFF");
                SetMetallicFramePalette(resources, "#FFB45309", "#FFFEF08A", "#FFD97706", "#5CFBBF24", "#5CFEF08A");
                break;
        }

        // Automatically boost frosted-glass clarity & text contrast when a Vietnamese heritage wallpaper is active
        if (hasWallpaper)
        {
            bool isLightTheme = theme is WidgetTheme.LightPaper or WidgetTheme.VanNienGreen or WidgetTheme.MistySky;
            if (isLightTheme)
            {
                SetBrush(resources, "TextPrimaryBrush", "#FF090E1A");
                SetBrush(resources, "TextSecondaryBrush", "#FF1E293B");
                SetBrush(resources, "TextMutedBrush", "#FF334155");
                SetBrush(resources, "AccentGoldBrush", "#FF9A3412");
                SetBrush(resources, "SundayBrush", "#FFB91C1C");
                SetBrush(resources, "SubCardBgBrush", "#B8FFFFFF");
                SetBrush(resources, "SubCardBorderBrush", "#78FFFFFF");
                SetBrush(resources, "WallpaperBandBrush", "#B8FFFFFF");
                SetBrush(resources, "HeaderBgBrush", "#96FFFFFF");
            }
            else
            {
                SetBrush(resources, "TextPrimaryBrush", "#FFFFFFFF");
                SetBrush(resources, "TextSecondaryBrush", "#FFF1F5F9");
                SetBrush(resources, "TextMutedBrush", "#FFE2E8F0");
                SetBrush(resources, "AccentGoldBrush", "#FFFDE047");
                SetBrush(resources, "SundayBrush", "#FFFCA5A5");
                SetBrush(resources, "SubCardBgBrush", "#9E0B101D");
                SetBrush(resources, "SubCardBorderBrush", "#30FFFFFF");
                SetBrush(resources, "WallpaperBandBrush", "#9E0B101D");
                SetBrush(resources, "HeaderBgBrush", "#A60B101D");
            }
        }
        else
        {
            SetBrush(resources, "WallpaperBandBrush", "#00000000");
        }

        // Dedicated 100%-opaque theme-matched popup & menu surface brushes (never faded by widget background opacity!)
        switch (theme)
        {
            case WidgetTheme.LightPaper:
                SetBrush(resources, "PopupBgBrush", "#FFFDFBF7");
                SetBrush(resources, "PopupBorderBrush", "#FFD6CFC2");
                SetBrush(resources, "PopupTextBrush", "#FF1E293B");
                SetBrush(resources, "PopupHoverBrush", "#FFFEE2E2");
                break;
            case WidgetTheme.VanNienGreen:
                SetBrush(resources, "PopupBgBrush", "#FFF4FAF5");
                SetBrush(resources, "PopupBorderBrush", "#FFA7D7B4");
                SetBrush(resources, "PopupTextBrush", "#FF143620");
                SetBrush(resources, "PopupHoverBrush", "#FFDDF2E2");
                break;
            case WidgetTheme.MistySky:
                SetBrush(resources, "PopupBgBrush", "#FFF4F8FE");
                SetBrush(resources, "PopupBorderBrush", "#FFBFDBFE");
                SetBrush(resources, "PopupTextBrush", "#FF0F172A");
                SetBrush(resources, "PopupHoverBrush", "#FFDBEAFE");
                break;
            case WidgetTheme.TraditionalRed:
                SetBrush(resources, "PopupBgBrush", "#FF3B0E11");
                SetBrush(resources, "PopupBorderBrush", "#FFD97706");
                SetBrush(resources, "PopupTextBrush", "#FFFEF3C7");
                SetBrush(resources, "PopupHoverBrush", "#FF5C181C");
                break;
            case WidgetTheme.JadeNight:
                SetBrush(resources, "PopupBgBrush", "#FF0C2624");
                SetBrush(resources, "PopupBorderBrush", "#FF10B981");
                SetBrush(resources, "PopupTextBrush", "#FFECFDF5");
                SetBrush(resources, "PopupHoverBrush", "#FF13403B");
                break;
            case WidgetTheme.LacquerGold:
                SetBrush(resources, "PopupBgBrush", "#FF211610");
                SetBrush(resources, "PopupBorderBrush", "#FFD99B26");
                SetBrush(resources, "PopupTextBrush", "#FFFEF9E7");
                SetBrush(resources, "PopupHoverBrush", "#FF38261B");
                break;
            case WidgetTheme.DarkGlass:
            default:
                SetBrush(resources, "PopupBgBrush", "#FF161C2B");
                SetBrush(resources, "PopupBorderBrush", "#FF3B4861");
                SetBrush(resources, "PopupTextBrush", "#FFF8FAFC");
                SetBrush(resources, "PopupHoverBrush", "#FF243047");
                break;
        }
    }

    private static void SetBrush(ResourceDictionary resources, string key, string hex)
    {
        var color = (MediaColor)MediaColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        resources[key] = brush;
    }

    private static void SetGradientBrush(ResourceDictionary resources, string key, string topHex, string bottomHex)
    {
        var topColor = (MediaColor)MediaColorConverter.ConvertFromString(topHex);
        var bottomColor = (MediaColor)MediaColorConverter.ConvertFromString(bottomHex);
        var brush = new LinearGradientBrush(topColor, bottomColor, new System.Windows.Point(0, 0), new System.Windows.Point(0, 1));
        brush.Freeze();
        resources[key] = brush;
    }

    private static void SetMetallicFramePalette(
        ResourceDictionary resources,
        string startHex,
        string highlightHex,
        string endHex,
        string subtleHex,
        string innerGlowHex)
    {
        var c1 = (MediaColor)MediaColorConverter.ConvertFromString(startHex);
        var c2 = (MediaColor)MediaColorConverter.ConvertFromString(highlightHex);
        var c3 = (MediaColor)MediaColorConverter.ConvertFromString(endHex);

        var metallic = new LinearGradientBrush
        {
            StartPoint = new System.Windows.Point(0, 0),
            EndPoint = new System.Windows.Point(1, 1),
            GradientStops =
            {
                new GradientStop(c1, 0.0),
                new GradientStop(c2, 0.30),
                new GradientStop(c3, 0.58),
                new GradientStop(c2, 0.82),
                new GradientStop(c1, 1.0)
            }
        };
        metallic.Freeze();
        resources["FrameMetallicBrush"] = metallic;
        SetBrush(resources, "FrameSubtleBrush", subtleHex);
        SetBrush(resources, "FrameInnerGlowBrush", innerGlowHex);
    }

    public static MediaColor GetFrameAuraColor(WidgetTheme theme) => theme switch
    {
        WidgetTheme.VanNienGreen => MediaColor.FromRgb(34, 139, 76),
        WidgetTheme.LightPaper => MediaColor.FromRgb(185, 28, 28),
        WidgetTheme.MistySky => MediaColor.FromRgb(53, 113, 139),
        WidgetTheme.JadeNight => MediaColor.FromRgb(16, 185, 129),
        WidgetTheme.LacquerGold => MediaColor.FromRgb(245, 196, 81),
        WidgetTheme.TraditionalRed => MediaColor.FromRgb(245, 158, 11),
        _ => MediaColor.FromRgb(245, 158, 11)
    };

    private static readonly string[] SurfaceBrushKeys =
    [
        "WidgetBgBrush",
        "SubCardBgBrush",
        "SubCardBorderBrush",
        "InnerGlowBrush",
        "WidgetCardBrush",
        "WidgetBorderBrush",
        "GridLineBrush",
        "HeaderBgBrush",
        "AccentSoftBrush",
        "TodayCellBgBrush",
        "CellSelectedBrush",
        "WallpaperBandBrush",
        "InputBgBrush",
        "FrameMetallicBrush",
        "FrameSubtleBrush",
        "FrameInnerGlowBrush"
    ];

    private static readonly string[] TextBrushKeys =
    [
        "TextPrimaryBrush",
        "TextSecondaryBrush",
        "TextMutedBrush",
        "BigSolarNumBrush",
        "BigLunarNumBrush",
        "AccentBrush",
        "AccentGoldBrush",
        "SundayBrush",
        "HoangDaoBrush",
        "HacDaoBrush",
        "ReminderBrush",
        "TodayTextBrush"
    ];

    /// <summary>
    /// Returns the subtle frosted-glass ABGR tint color used by Windows 11 Acrylic blur for each theme.
    /// </summary>
    public static MediaColor GetAcrylicTintColor(WidgetTheme theme, double surfaceOpacity)
    {
        byte alpha = (byte)Math.Clamp(Math.Round(18 + surfaceOpacity * 46), 14, 72);
        return theme switch
        {
            WidgetTheme.LightPaper => MediaColor.FromArgb(alpha, 245, 248, 252),
            WidgetTheme.VanNienGreen => MediaColor.FromArgb(alpha, 238, 248, 241),
            WidgetTheme.MistySky => MediaColor.FromArgb(alpha, 236, 245, 255),
            WidgetTheme.TraditionalRed => MediaColor.FromArgb(alpha, 56, 16, 22),
            WidgetTheme.JadeNight => MediaColor.FromArgb(alpha, 12, 42, 37),
            WidgetTheme.LacquerGold => MediaColor.FromArgb(alpha, 28, 18, 12),
            _ => MediaColor.FromArgb(alpha, 18, 25, 40)
        };
    }

    /// <summary>
    /// Applies independent background-surface opacity (0..1) and text/content opacity (0.25..1)
    /// solely onto MainWindow.Resources so SettingsWindow &amp; ReminderAlertWindow stay 100% solid.
    /// When Windows 11 Acrylic blur is active, surface fills are softened into a translucent frosted
    /// glass range so the real blurred desktop wallpaper glows cleanly through the widget.
    /// </summary>
    public static void ApplyWidgetOpacityOverrides(
        ResourceDictionary target,
        ResourceDictionary source,
        WidgetTheme theme,
        double surfaceOpacity,
        double textOpacity,
        bool acrylicBlurActive = false)
    {
        double clampedSurface = Math.Clamp(surfaceOpacity, 0.0, 1.0);
        // Keep enough frosted tint body when Acrylic is ON so bright/dark desktop patches never wash out text
        double bgFactor = acrylicBlurActive ? clampedSurface * 0.64 : clampedSurface;
        double subCardFactor = acrylicBlurActive ? clampedSurface * 0.60 : clampedSurface;
        double fgFactor = Math.Clamp(textOpacity, 0.25, 1.0);

        foreach (string key in SurfaceBrushKeys)
        {
            if (source[key] is System.Windows.Media.Brush brush)
            {
                bool isBorderOrLine = key is "WidgetBorderBrush" or "SubCardBorderBrush" or "InnerGlowBrush" or "GridLineBrush"
                    or "FrameMetallicBrush" or "FrameSubtleBrush" or "FrameInnerGlowBrush";
                double factor = isBorderOrLine
                    ? (acrylicBlurActive ? Math.Max(0.55, clampedSurface) : clampedSurface)
                    : (key is "SubCardBgBrush" or "WidgetCardBrush" ? subCardFactor : bgFactor);
                target[key] = ScaleBrushAlpha(brush, factor);
            }
        }

        foreach (string key in TextBrushKeys)
        {
            if (source[key] is System.Windows.Media.Brush brush)
            {
                target[key] = ScaleBrushAlpha(brush, fgFactor);
            }
        }

        // Boost text & secondary label contrast specifically on frosted glass so text is effortless to read
        if (acrylicBlurActive)
        {
            bool isLightTheme = theme is WidgetTheme.LightPaper or WidgetTheme.VanNienGreen or WidgetTheme.MistySky;
            if (isLightTheme)
            {
                target["TextPrimaryBrush"] = ScaleBrushAlpha(MakeSolid("#FF070C16"), fgFactor);
                target["TextSecondaryBrush"] = ScaleBrushAlpha(MakeSolid("#FF182436"), fgFactor);
                target["TextMutedBrush"] = ScaleBrushAlpha(MakeSolid("#FF29384D"), fgFactor);
            }
            else
            {
                target["TextPrimaryBrush"] = ScaleBrushAlpha(MakeSolid("#FFFFFFFF"), fgFactor);
                target["TextSecondaryBrush"] = ScaleBrushAlpha(MakeSolid("#FFF1F5F9"), fgFactor);
                target["TextMutedBrush"] = ScaleBrushAlpha(MakeSolid("#FFDCE6F2"), fgFactor);
                target["AccentGoldBrush"] = ScaleBrushAlpha(MakeSolid("#FFFDE047"), fgFactor);
            }
        }
    }

    private static SolidColorBrush MakeSolid(string hex)
    {
        var brush = new SolidColorBrush((MediaColor)MediaColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private static System.Windows.Media.Brush ScaleBrushAlpha(System.Windows.Media.Brush sourceBrush, double factor)
    {
        if (sourceBrush is SolidColorBrush scb)
        {
            MediaColor c = scb.Color;
            byte a = (byte)Math.Clamp(Math.Round(c.A * factor), 0, 255);
            var copy = new SolidColorBrush(MediaColor.FromArgb(a, c.R, c.G, c.B));
            copy.Freeze();
            return copy;
        }

        if (sourceBrush is LinearGradientBrush lgb)
        {
            var stops = new GradientStopCollection();
            foreach (GradientStop stop in lgb.GradientStops)
            {
                MediaColor c = stop.Color;
                byte a = (byte)Math.Clamp(Math.Round(c.A * factor), 0, 255);
                stops.Add(new GradientStop(MediaColor.FromArgb(a, c.R, c.G, c.B), stop.Offset));
            }
            var copy = new LinearGradientBrush(stops, lgb.StartPoint, lgb.EndPoint);
            copy.Freeze();
            return copy;
        }

        return sourceBrush;
    }
}
