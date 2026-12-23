$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

Add-Type -ReferencedAssemblies "System.Drawing" @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class SpriteClean {
    public static Bitmap RemoveOuterBlackAndTrim(string path) {
        Bitmap bmp;
        int w, h;
        using (Bitmap src = new Bitmap(path)) {
            w = src.Width; h = src.Height;
            bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp)) { g.DrawImage(src, 0, 0, w, h); }
        }

        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int bytes = Math.Abs(data.Stride) * h;
        byte[] buf = new byte[bytes];
        Marshal.Copy(data.Scan0, buf, 0, bytes);
        int stride = data.Stride;

        bool[] visited = new bool[w * h];
        var q = new Queue<int>();

        Action<int, int> enqueueIfDark = (x, y) => {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int idx = y * w + x;
            if (visited[idx]) return;
            int p = y * stride + x * 4;
            int b = buf[p], gr = buf[p + 1], r = buf[p + 2];
            if (r <= 14 && gr <= 14 && b <= 14) {
                visited[idx] = true;
                q.Enqueue(idx);
            }
        };

        for (int x = 0; x < w; x++) { enqueueIfDark(x, 0); enqueueIfDark(x, h - 1); }
        for (int y = 0; y < h; y++) { enqueueIfDark(0, y); enqueueIfDark(w - 1, y); }

        while (q.Count > 0) {
            int idx = q.Dequeue();
            int x = idx % w, y = idx / w;
            int p = y * stride + x * 4;
            buf[p + 3] = 0; // transparent!
            enqueueIfDark(x + 1, y);
            enqueueIfDark(x - 1, y);
            enqueueIfDark(x, y + 1);
            enqueueIfDark(x, y - 1);
        }

        // Anti-alias soften 1px outer fringe pixels touching transparent background
        int minX = w, minY = h, maxX = 0, maxY = 0;
        for (int y = 0; y < h; y++) {
            for (int x = 0; x < w; x++) {
                int p = y * stride + x * 4;
                if (buf[p + 3] > 0) {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }

        Marshal.Copy(buf, 0, data.Scan0, bytes);
        bmp.UnlockBits(data);

        if (maxX <= minX || maxY <= minY) return bmp;
        int pad = 4;
        int rx = Math.Max(0, minX - pad);
        int ry = Math.Max(0, minY - pad);
        int rw = Math.Min(w - rx, (maxX - minX) + pad * 2);
        int rh = Math.Min(h - ry, (maxY - minY) + pad * 2);
        var cropped = bmp.Clone(new Rectangle(rx, ry, rw, rh), PixelFormat.Format32bppArgb);
        bmp.Dispose();
        return cropped;
    }
}
"@

$root = "c:\Users\Admin\Desktop\AmLich"
$outDir = Join-Path $root "Store-Assets\Screenshots"
$rawDir = Join-Path $root "Store-Assets\RawCaptures"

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

    # 1. Smooth full-canvas gradient backdrop
    $gradBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point($W, $H)),
        [System.Drawing.ColorTranslator]::FromHtml($cTop),
        [System.Drawing.ColorTranslator]::FromHtml($cBot))
    $g.FillRectangle($gradBrush, 0, 0, $W, $H)
    $gradBrush.Dispose()

    # 2. Subtle Vietnamese heritage wallpaper overlay
    if (Test-Path $bgFile) {
        $bgImg = [System.Drawing.Image]::FromFile($bgFile)
        $cm = New-Object System.Drawing.Imaging.ColorMatrix
        $cm.Matrix33 = 0.24
        $ia = New-Object System.Drawing.Imaging.ImageAttributes
        $ia.SetColorMatrix($cm)
        $destRect = New-Object System.Drawing.Rectangle(0, 0, $W, $H)
        $g.DrawImage($bgImg, $destRect, 0, 0, $bgImg.Width, $bgImg.Height, [System.Drawing.GraphicsUnit]::Pixel, $ia)
        $ia.Dispose(); $bgImg.Dispose()
    }

    # Seamless left vignette ending cleanly at Alpha=0 (fill 1px shy of end to avoid GDI+ wrap seam)
    $vigBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point(1450, 0)),
        [System.Drawing.Color]::FromArgb(200, 8, 12, 20),
        [System.Drawing.Color]::FromArgb(0, 8, 12, 20))
    $vigBrush.WrapMode = [System.Drawing.Drawing2D.WrapMode]::TileFlipX
    $g.FillRectangle($vigBrush, 0, 0, 1448, $H)
    $vigBrush.Dispose()

    # 3. Left Typography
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

    # Auto-sized pill badge (never overflows!)
    $fBadge = New-Object System.Drawing.Font("Segoe UI", 13.5, [System.Drawing.FontStyle]::Bold)
    $badgeSize = $g.MeasureString($badge, $fBadge)
    $badgeW = [int]([Math]::Ceiling($badgeSize.Width) + 38)
    $badgeBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(46, $accentColor.R, $accentColor.G, $accentColor.B))
    $badgePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(175, $accentColor.R, $accentColor.G, $accentColor.B), 1.5)
    $g.FillRectangle($badgeBg, 110, 268, $badgeW, 42)
    $g.DrawRectangle($badgePen, 110, 268, $badgeW, 42)
    $g.DrawString($badge, $fBadge, $accentBrush, 128, 276)
    $badgeBg.Dispose(); $badgePen.Dispose()

    $fTitle = New-Object System.Drawing.Font("Segoe UI", 42, [System.Drawing.FontStyle]::Bold)
    $titleRect = New-Object System.Drawing.RectangleF(108, 336, 760, 190)
    $g.DrawString($title, $fTitle, $whiteBrush, $titleRect)

    $fSub = New-Object System.Drawing.Font("Segoe UI", 19, [System.Drawing.FontStyle]::Regular)
    $subRect = New-Object System.Drawing.RectangleF(110, 520, 740, 105)
    $g.DrawString($subtitle, $fSub, $subBrush, $subRect)

    $fBullet = New-Object System.Drawing.Font("Segoe UI Semibold", 17, [System.Drawing.FontStyle]::Regular)
    $by = 655
    foreach ($b in $bullets) {
        $g.FillEllipse($accentBrush, 114, $by + 11, 10, 10)
        $g.DrawString($b, $fBullet, $whiteBrush, 138, $by)
        $by += 54
    }

    # 4. Clean transparent-cutout real app screenshot
    $trimmed = [SpriteClean]::RemoveOuterBlackAndTrim($rawFile)
    $maxW = 870.0; $maxH = 940.0
    $scale = [Math]::Min($maxW / $trimmed.Width, $maxH / $trimmed.Height)
    $scale = [Math]::Min($scale, 1.42)
    $dw = [int]([Math]::Round($trimmed.Width * $scale))
    $dh = [int]([Math]::Round($trimmed.Height * $scale))
    $dx = [int]([Math]::Round(905 + (925 - $dw) / 2.0))
    $dy = [int]([Math]::Round(($H - $dh) / 2.0))

    $g.DrawImage($trimmed, $dx, $dy, $dw, $dh)
    $trimmed.Dispose()

    $fBrand.Dispose(); $fVer.Dispose(); $fBadge.Dispose(); $fTitle.Dispose(); $fSub.Dispose(); $fBullet.Dispose()
    $accentBrush.Dispose(); $whiteBrush.Dispose(); $subBrush.Dispose()
    $g.Dispose()

    $canvas.Save($outFile, [System.Drawing.Imaging.ImageFormat]::Png)
    $canvas.Dispose()
}

Compose-Showcase (Join-Path $rawDir "raw1.png") (Join-Path $root "AmLichDesktop\Assets\Backgrounds\bg_01.jpg") `
    (Join-Path $outDir "01-Full-Calendar-VanNien.png") `
    "LỊCH BLOC ĐẦY ĐỦ · FULL CALENDAR" `
    "Âm Dương chuẩn xác`nngay trên Desktop" `
    "Xem ngày Dương - Âm, Can Chi, Giờ Hoàng đạo, Lịch tháng mở rộng, Thời tiết 5 ngày & Nhắc việc." `
    @("Thuật toán thiên văn Việt Nam (UTC+7)", "15 kiểu khung viền cổ điển & 7 chủ đề màu", "Dự báo thời tiết 5 ngày kèm xác suất mưa", "Ghim mượt trên Desktop kể cả khi bấm Win+D") `
    "#0E2A1E" "#071410" "#4ADE80"

Compose-Showcase (Join-Path $rawDir "raw2.png") (Join-Path $root "AmLichDesktop\Assets\Backgrounds\bg_12.jpg") `
    (Join-Path $outDir "02-Circular-Roman-Clock.png") `
    "HÌNH TRÒN · ĐỒNG HỒ LA MÃ" `
    "Thiết kế Hình Tròn`nSơn Mài & Trống Đồng" `
    "Kim đồng hồ giờ & phút ẩn mờ sau mặt lịch, kèm nhắc việc & lịch chọn ngày ngay trong vòng tròn." `
    @("Đồng hồ kim giờ/phút cập nhật theo từng phút", "Chữ số La Mã mờ tinh tế, dễ đọc tuyệt đối", "Đặt & sửa lịch nhắc ngay trong vòng tròn", "Co giãn 3 cỡ Nhỏ / Vừa / Lớn đồng tâm sắc nét") `
    "#24150B" "#0D0805" "#F5C451"

Compose-Showcase (Join-Path $rawDir "raw3.png") (Join-Path $root "AmLichDesktop\Assets\Backgrounds\bg_05.jpg") `
    (Join-Path $outDir "03-Horizontal-Wide-Weather.png") `
    "BỐ CỤC NGANG · 30 ẢNH NỀN DI SẢN" `
    "Gọn gàng màn hình rộng`nĐậm bản sắc Việt Nam" `
    "Hiển thị 2 cột cân đối với 30 tấm nền di sản 3 miền, dải chúc mừng ngày lễ Tết & nhắc việc thông minh." `
    @("30 hình nền phong cảnh & văn hóa Việt Nam", "Hiệu ứng lễ hội Tết, 30/4, Trung Thu & Giáng Sinh", "Chọn giờ/phút nhắc việc nhanh, hoãn 5p / 15p", "Chế độ Không làm phiền khi họp & trình chiếu") `
    "#381016" "#160609" "#FBBF24"

Compose-Showcase (Join-Path $rawDir "raw4.png") (Join-Path $root "AmLichDesktop\Assets\Backgrounds\bg_18.jpg") `
    (Join-Path $outDir "04-Octagon-Auspicious.png") `
    "HÌNH BÁT GIÁC · HOÀNG ĐẠO & TRA CỨU" `
    "Mệnh ngày, Tuổi xung`n& Đổi ngày Âm ↔ Dương" `
    "Khung bát giác vát cạnh tinh xảo, tra cứu ngày tốt xấu, đếm ngược Tết Nguyên Đán & sao lưu 1 file JSON." `
    @("Chế độ Hoàng đạo: Mệnh ngày, Giờ tốt, Tuổi xung", "Tra cứu đổi ngày Âm ↔ Dương hỗ trợ tháng nhuận", "Sao lưu & khôi phục 1 file dùng chung Win & Ubuntu", "Siêu nhẹ CPU & RAM, tối ưu chạy nền cả ngày") `
    "#0A2B24" "#051412" "#34D399"

Get-ChildItem $outDir | Select-Object Name, @{Name='SizeKB';Expression={[math]::Round($_.Length/1KB,1)}}
