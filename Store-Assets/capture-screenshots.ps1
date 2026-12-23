$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class WinCapture {
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);
}
"@

$root = "c:\Users\Admin\Desktop\AmLich"
$exe = Join-Path $root "Publish\AmLichDesktop.exe"
$outDir = Join-Path $root "Store-Assets\Screenshots"
$rawDir = Join-Path $root "Store-Assets\RawCaptures"
New-Item -ItemType Directory -Force -Path $outDir, $rawDir | Out-Null

$cfgDir = Join-Path $env:APPDATA "AmLichDesktop"
$cfgPath = Join-Path $cfgDir "settings.json"
$bakPath = Join-Path $cfgDir "settings.json.bak-capture"
$hadCfg = Test-Path $cfgPath
if ($hadCfg) { Copy-Item $cfgPath $bakPath -Force }

function Stop-App {
    Get-Process -Name "AmLichDesktop" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 450
}

function Capture-Widget([hashtable]$cfg, [string]$rawFile) {
    Stop-App
    New-Item -ItemType Directory -Force -Path $cfgDir | Out-Null
    $json = $cfg | ConvertTo-Json -Depth 5
    [System.IO.File]::WriteAllText($cfgPath, $json, (New-Object System.Text.UTF8Encoding($false)))

    $proc = Start-Process -FilePath $exe -PassThru
    $hwnd = [IntPtr]::Zero
    for ($i = 0; $i -lt 40; $i++) {
        Start-Sleep -Milliseconds 250
        $proc.Refresh()
        if ($proc.MainWindowHandle -ne [IntPtr]::Zero -and [WinCapture]::IsWindowVisible($proc.MainWindowHandle)) {
            $hwnd = $proc.MainWindowHandle
            break
        }
    }
    if ($hwnd -eq [IntPtr]::Zero) { throw "Cannot find AmLichDesktop window handle for $rawFile" }

    # Wait for weather/rendering/fonts to fully settle
    Start-Sleep -Milliseconds 2400

    $rect = New-Object WinCapture+RECT
    [WinCapture]::GetWindowRect($hwnd, [ref]$rect) | Out-Null
    $w = [Math]::Max(10, $rect.Right - $rect.Left)
    $h = [Math]::Max(10, $rect.Bottom - $rect.Top)

    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [WinCapture]::PrintWindow($hwnd, $hdc, 2) | Out-Null
    $g.ReleaseHdc($hdc)
    $g.Dispose()
    $bmp.Save($rawFile, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()

    Stop-App
}

function Trim-TransparentBorder([System.Drawing.Bitmap]$src) {
    $minX = $src.Width; $minY = $src.Height; $maxX = 0; $maxY = 0
    for ($y = 0; $y -lt $src.Height; $y += 2) {
        for ($x = 0; $x -lt $src.Width; $x += 2) {
            if ($src.GetPixel($x, $y).A -gt 12) {
                if ($x -lt $minX) { $minX = $x }
                if ($y -lt $minY) { $minY = $y }
                if ($x -gt $maxX) { $maxX = $x }
                if ($y -gt $maxY) { $maxY = $y }
            }
        }
    }
    if ($maxX -le $minX -or $maxY -le $minY) { return $src.Clone() }
    $pad = 8
    $rx = [Math]::Max(0, $minX - $pad)
    $ry = [Math]::Max(0, $minY - $pad)
    $rw = [Math]::Min($src.Width - $rx, ($maxX - $minX) + $pad * 2)
    $rh = [Math]::Min($src.Height - $ry, ($maxY - $minY) + $pad * 2)
    $rect = New-Object System.Drawing.Rectangle($rx, $ry, $rw, $rh)
    return $src.Clone($rect, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
}

function Compose-Showcase(
    [string]$rawFile,
    [string]$bgFile,
    [string]$outFile,
    [string]$badge,
    [string]$title,
    [string]$subtitle,
    [string[]]$bullets,
    [string]$cTop,
    [string]$cBot,
    [string]$accentHex) {

    $W = 1920; $H = 1080
    $canvas = New-Object System.Drawing.Bitmap($W, $H, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($canvas)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

    # 1. Gradient backdrop
    $gradBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point($W, $H)),
        [System.Drawing.ColorTranslator]::FromHtml($cTop),
        [System.Drawing.ColorTranslator]::FromHtml($cBot))
    $g.FillRectangle($gradBrush, 0, 0, $W, $H)
    $gradBrush.Dispose()

    # 2. Subtle Vietnamese heritage wallpaper overlay (low opacity)
    if (Test-Path $bgFile) {
        $bgImg = [System.Drawing.Image]::FromFile($bgFile)
        $cm = New-Object System.Drawing.Imaging.ColorMatrix
        $cm.Matrix33 = 0.22
        $ia = New-Object System.Drawing.Imaging.ImageAttributes
        $ia.SetColorMatrix($cm)
        $destRect = New-Object System.Drawing.Rectangle(0, 0, $W, $H)
        $g.DrawImage($bgImg, $destRect, 0, 0, $bgImg.Width, $bgImg.Height, [System.Drawing.GraphicsUnit]::Pixel, $ia)
        $ia.Dispose(); $bgImg.Dispose()
    }

    # Soft vignette left side for razor-sharp typography
    $vigBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point(1100, 0)),
        [System.Drawing.Color]::FromArgb(195, 8, 12, 20),
        [System.Drawing.Color]::FromArgb(20, 8, 12, 20))
    $g.FillRectangle($vigBrush, 0, 0, 1100, $H)
    $vigBrush.Dispose()

    # 3. Left Showcase Typography + App Logo
    $accentColor = [System.Drawing.ColorTranslator]::FromHtml($accentHex)
    $accentBrush = New-Object System.Drawing.SolidBrush($accentColor)
    $whiteBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(248, 250, 252))
    $subBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(215, 224, 236))

    $logoPath = Join-Path $root "AmLichDesktop\Assets\app-logo.png"
    if (Test-Path $logoPath) {
        $logo = [System.Drawing.Image]::FromFile($logoPath)
        $g.DrawImage($logo, 110, 145, 76, 76)
        $logo.Dispose()
    }

    $fBrand = New-Object System.Drawing.Font("Segoe UI", 22, [System.Drawing.FontStyle]::Bold)
    $g.DrawString("ÂM LỊCH VIỆT NAM", $fBrand, $accentBrush, 204, 152)
    $fVer = New-Object System.Drawing.Font("Segoe UI", 14, [System.Drawing.FontStyle]::Regular)
    $g.DrawString("Vietnamese Lunar Calendar · Desktop Widget", $fVer, $subBrush, 206, 192)

    # Pill badge
    $badgeBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(46, $accentColor.R, $accentColor.G, $accentColor.B))
    $badgePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(170, $accentColor.R, $accentColor.G, $accentColor.B), 1.5)
    $g.FillRectangle($badgeBg, 110, 268, 390, 42)
    $g.DrawRectangle($badgePen, 110, 268, 390, 42)
    $fBadge = New-Object System.Drawing.Font("Segoe UI", 14, [System.Drawing.FontStyle]::Bold)
    $g.DrawString($badge, $fBadge, $accentBrush, 128, 276)
    $badgeBg.Dispose(); $badgePen.Dispose()

    # Main Title
    $fTitle = New-Object System.Drawing.Font("Segoe UI", 42, [System.Drawing.FontStyle]::Bold)
    $titleRect = New-Object System.Drawing.RectangleF(108, 336, 760, 190)
    $g.DrawString($title, $fTitle, $whiteBrush, $titleRect)

    # Subtitle
    $fSub = New-Object System.Drawing.Font("Segoe UI", 19, [System.Drawing.FontStyle]::Regular)
    $subRect = New-Object System.Drawing.RectangleF(110, 520, 740, 105)
    $g.DrawString($subtitle, $fSub, $subBrush, $subRect)

    # Feature bullets
    $fBullet = New-Object System.Drawing.Font("Segoe UI Semibold", 17, [System.Drawing.FontStyle]::Regular)
    $by = 655
    foreach ($b in $bullets) {
        $g.FillEllipse($accentBrush, 114, $by + 11, 10, 10)
        $g.DrawString($b, $fBullet, $whiteBrush, 138, $by)
        $by += 54
    }

    # 4. Right Real App Capture (centered cleanly in right zone 920..1830)
    $rawBmp = [System.Drawing.Bitmap]::FromFile($rawFile)
    $trimmed = Trim-TransparentBorder $rawBmp
    $rawBmp.Dispose()

    $maxW = 860.0; $maxH = 920.0
    $scale = [Math]::Min($maxW / $trimmed.Width, $maxH / $trimmed.Height)
    $scale = [Math]::Min($scale, 1.38)
    $dw = [int]([Math]::Round($trimmed.Width * $scale))
    $dh = [int]([Math]::Round($trimmed.Height * $scale))
    $dx = [int]([Math]::Round(910 + (920 - $dw) / 2.0))
    $dy = [int]([Math]::Round(($H - $dh) / 2.0))

    $g.DrawImage($trimmed, $dx, $dy, $dw, $dh)
    $trimmed.Dispose()

    $fBrand.Dispose(); $fVer.Dispose(); $fBadge.Dispose(); $fTitle.Dispose(); $fSub.Dispose(); $fBullet.Dispose()
    $accentBrush.Dispose(); $whiteBrush.Dispose(); $subBrush.Dispose()
    $g.Dispose()

    $canvas.Save($outFile, [System.Drawing.Imaging.ImageFormat]::Png)
    $canvas.Dispose()
}

try {
    # Shot 1: Classic Vertical Full Calendar (VanNienGreen + ClassicBamboo)
    $raw1 = Join-Path $rawDir "raw1.png"
    Capture-Widget @{
        Left = 100; Top = 40; Opacity = 0.96; TextOpacity = 1.0;
        FrameStyle = "ClassicBamboo"; ShapeStyle = "Rectangle"; FontStyle = "Modern"; SizeScale = "Medium";
        EnableAcrylicBlur = $false; Win11WidgetOnlyMode = $false; LayerMode = "AlwaysOnTop";
        DisplayMode = "FullCalendar"; IsBlocMonthExpanded = $true; IsRemindersCollapsed = $false;
        Theme = "VanNienGreen"; BackgroundMode = "None"; WeatherCity = "Ho Chi Minh"
    } $raw1

    # Shot 2: Circular Medallion with Roman Analog Clock (LacquerGold + ClassicDongSon)
    $raw2 = Join-Path $rawDir "raw2.png"
    Capture-Widget @{
        Left = 120; Top = 100; Opacity = 0.96; TextOpacity = 1.0;
        FrameStyle = "ClassicDongSon"; ShapeStyle = "CircularMedallion"; FontStyle = "ClassicSerif"; SizeScale = "Large";
        EnableAcrylicBlur = $false; Win11WidgetOnlyMode = $false; LayerMode = "AlwaysOnTop";
        DisplayMode = "ClockRemindersAndWeather"; IsBlocMonthExpanded = $false; IsRemindersCollapsed = $false;
        Theme = "LacquerGold"; BackgroundMode = "None"; WeatherCity = "Ha Noi"
    } $raw2

    # Shot 3: Horizontal Wide 2-Column Layout (TraditionalRed + ClassicImperial + Heritage BG)
    $raw3 = Join-Path $rawDir "raw3.png"
    Capture-Widget @{
        Left = 100; Top = 100; Opacity = 0.94; TextOpacity = 1.0;
        FrameStyle = "ClassicImperial"; ShapeStyle = "HorizontalWide"; FontStyle = "Modern"; SizeScale = "Medium";
        EnableAcrylicBlur = $false; Win11WidgetOnlyMode = $false; LayerMode = "AlwaysOnTop";
        DisplayMode = "ClockRemindersAndWeather"; IsBlocMonthExpanded = $false; IsRemindersCollapsed = $false;
        Theme = "TraditionalRed"; BackgroundMode = "Fixed"; FixedBackgroundIndex = 5; BackgroundOpacity = 0.40; WeatherCity = "Da Nang"
    } $raw3

    # Shot 4: Octagon Chamfer + Auspicious Mode (JadeNight + ClassicLotus)
    $raw4 = Join-Path $rawDir "raw4.png"
    Capture-Widget @{
        Left = 100; Top = 80; Opacity = 0.96; TextOpacity = 1.0;
        FrameStyle = "ClassicLotus"; ShapeStyle = "OctagonChamfer"; FontStyle = "Modern"; SizeScale = "Medium";
        EnableAcrylicBlur = $false; Win11WidgetOnlyMode = $false; LayerMode = "AlwaysOnTop";
        DisplayMode = "AuspiciousInfo"; IsBlocMonthExpanded = $false; IsRemindersCollapsed = $false;
        Theme = "JadeNight"; BackgroundMode = "None"
    } $raw4

    # Compose 4 crisp 1920x1080 Store Showcase PNGs
    Compose-Showcase $raw1 (Join-Path $root "AmLichDesktop\Assets\Backgrounds\bg_01.jpg") `
        (Join-Path $outDir "01-Full-Calendar-VanNien.png") `
        "LỊCH BLOC ĐẦY ĐỦ · FULL CALENDAR" `
        "Âm Dương chuẩn xác`nngay trên Desktop" `
        "Xem ngày Dương - Âm, Can Chi, Giờ Hoàng đạo, Lịch tháng mở rộng, Thời tiết 5 ngày & Nhắc việc." `
        @("Thuật toán thiên văn Việt Nam (UTC+7)", "15 kiểu khung viền cổ điển & 7 chủ đề màu", "Dự báo thời tiết 5 ngày kèm xác suất mưa", "Ghim mượt trên Desktop kể cả khi bấm Win+D") `
        "#0E2A1E" "#071410" "#4ADE80"

    Compose-Showcase $raw2 (Join-Path $root "AmLichDesktop\Assets\Backgrounds\bg_12.jpg") `
        (Join-Path $outDir "02-Circular-Roman-Clock.png") `
        "HÌNH TRÒN · ĐỒNG HỒ LA MÃ" `
        "Thiết kế Hình Tròn`nSơn Mài & Trống Đồng" `
        "Kim đồng hồ giờ & phút ẩn mờ sau mặt lịch, kèm nhắc việc & lịch chọn ngày ngay trong vòng tròn." `
        @("Đồng hồ kim giờ/phút cập nhật theo từng phút", "Chữ số La Mã mờ tinh tế, dễ đọc tuyệt đối", "Đặt & sửa lịch nhắc ngay trong vòng tròn", "Co giãn 3 cỡ Nhỏ / Vừa / Lớn đồng tâm sắc nét") `
        "#24150B" "#0D0805" "#F5C451"

    Compose-Showcase $raw3 (Join-Path $root "AmLichDesktop\Assets\Backgrounds\bg_05.jpg") `
        (Join-Path $outDir "03-Horizontal-Wide-Weather.png") `
        "BỐ CỤC NGANG · 30 ẢNH NỀN DI SẢN" `
        "Gọn gàng màn hình rộng`nĐậm bản sắc Việt Nam" `
        "Hiển thị 2 cột cân đối với 30 tấm nền di sản 3 miền, dải chúc mừng ngày lễ Tết & nhắc việc thông minh." `
        @("30 hình nền phong cảnh & văn hóa Việt Nam", "Hiệu ứng lễ hội Tết, 30/4, Trung Thu & Giáng Sinh", "Chọn giờ/phút nhắc việc nhanh, hoãn 5p / 15p", "Chế độ Không làm phiền khi họp & trình chiếu") `
        "#381016" "#160609" "#FBBF24"

    Compose-Showcase $raw4 (Join-Path $root "AmLichDesktop\Assets\Backgrounds\bg_18.jpg") `
        (Join-Path $outDir "04-Octagon-Auspicious.png") `
        "HÌNH BÁT GIÁC · HOÀNG ĐẠO & TRA CỨU" `
        "Mệnh ngày, Tuổi xung`n& Đổi ngày Âm ↔ Dương" `
        "Khung bát giác vát cạnh tinh xảo, tra cứu ngày tốt xấu, đếm ngược Tết Nguyên Đán & sao lưu 1 file JSON." `
        @("Chế độ Hoàng đạo: Mệnh ngày, Giờ tốt, Tuổi xung", "Tra cứu đổi ngày Âm ↔ Dương hỗ trợ tháng nhuận", "Sao lưu & khôi phục 1 file dùng chung Win & Ubuntu", "Siêu nhẹ CPU & RAM, tối ưu chạy nền cả ngày") `
        "#0A2B24" "#051412" "#34D399"

    Get-ChildItem $outDir | Select-Object Name, @{Name='SizeKB';Expression={[math]::Round($_.Length/1KB,1)}}
}
finally {
    Stop-App
    if ($hadCfg -and (Test-Path $bakPath)) {
        Move-Item $bakPath $cfgPath -Force
    }
}
