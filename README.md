# Âm lịch - Việt Nam (Vietnamese Lunar Calendar Desktop)

Ứng dụng **Lịch bloc Âm – Dương Việt Nam** đặt trực tiếp trên màn hình Desktop cho **Windows 10/11** và **Ubuntu Linux (24.04 / 26.04)** — tính toán thiên văn chuẩn Việt Nam (`UTC+7`), thiết kế hiện đại kết hợp mỹ thuật truyền thống Việt Nam, tối ưu siêu nhẹ CPU & RAM.

![Âm Lịch Việt Nam - Lịch Đầy Đủ](Store-Assets/Screenshots/01-Full-Calendar-VanNien.png)

---

## 1. Hướng dẫn cho Ubuntu Linux (64-bit: Ubuntu 22.04 / 24.04 / 26.04)

### Cài đặt mới (1 lệnh duy nhất)
Mở **Terminal** (`Ctrl + Alt + T`) và dán lệnh sau để tải trực tiếp gói `.deb` mới nhất từ GitHub và cài đặt:
```bash
curl -fSL -o /tmp/amlich.deb https://github.com/phuonglam505/AmLichVietNam/releases/download/v2.5.0/AmLichVietNam-2.5.0-Ubuntu-amd64.deb && sudo apt install -y /tmp/amlich.deb && rm -f /tmp/amlich.deb
```

*(Hoặc nếu bạn đã tải sẵn file `.deb` từ mục [Releases](https://github.com/phuonglam505/AmLichVietNam/releases/latest) về thư mục `Downloads`:)*
```bash
sudo apt install ~/Downloads/AmLichVietNam-2.5.0-Ubuntu-amd64.deb
```

Sau khi cài đặt xong, mở **Âm Lịch Việt Nam** trong Menu ứng dụng (*Show Apps*) hoặc khởi chạy từ Terminal:
```bash
amlich-vietnam &
```

> **Gợi ý âm thanh lễ hội (Tết, Trung Thu, Noel):** Âm thanh pháo hoa (`.wav`) chạy sẵn trên Ubuntu qua `pw-play`/`paplay`. Để phát đầy đủ nhạc nền MP3 cho Trung Thu và Giáng Sinh, cài thêm `ffmpeg` (tuỳ chọn):
> ```bash
> sudo apt install -y ffmpeg
> ```

---

### Cập nhật lên phiên bản mới
Lệnh dưới đây sẽ tự động đóng bản đang chạy (nếu có), tải bản mới nhất về và cài đè lên bản cũ — **giữ nguyên 100% cài đặt giao diện, vị trí lịch và dữ liệu nhắc việc của bạn**:
```bash
pkill -f AmLichUbuntu 2>/dev/null || true
curl -fSL -o /tmp/amlich.deb https://github.com/phuonglam505/AmLichVietNam/releases/download/v2.5.0/AmLichVietNam-2.5.0-Ubuntu-amd64.deb && sudo apt install -y --reinstall /tmp/amlich.deb && rm -f /tmp/amlich.deb
```
*(Nếu đã tải sẵn file `.deb` vào `Downloads`, chỉ cần chạy:)*
```bash
pkill -f AmLichUbuntu 2>/dev/null || true
sudo apt install --reinstall ~/Downloads/AmLichVietNam-2.5.0-Ubuntu-amd64.deb
```
Sau khi cập nhật xong, mở lại **Âm Lịch Việt Nam** từ Menu ứng dụng hoặc gõ `amlich-vietnam &`.

---

### Gỡ bỏ ứng dụng trên Ubuntu

**Cách 1 — Gỡ ứng dụng nhưng giữ lại lịch nhắc việc & cài đặt** *(phòng khi cài lại sau này)*:
```bash
pkill -f AmLichUbuntu 2>/dev/null || true
sudo apt remove -y amlich-vietnam
```

**Cách 2 — Gỡ bỏ hoàn toàn 100%** *(xóa luôn ứng dụng, cấu hình, nhắc việc, shortcut tự khởi động và bộ nhớ đệm)*:
```bash
pkill -f AmLichUbuntu 2>/dev/null || true
sudo apt purge -y amlich-vietnam
rm -rf ~/.config/AmLichDesktop ~/.cache/AmLichDesktop
rm -f ~/.config/autostart/amlich-desktop.desktop ~/.local/share/applications/amlich-desktop.desktop ~/Desktop/AmLichDesktop.desktop
```

---

## 2. Hướng dẫn cho Windows 10 / 11 (64-bit)

1. Tải file `AmLichVietNam-2.5.0-Windows-x64.exe` tại trang [Releases](https://github.com/phuonglam505/AmLichVietNam/releases/latest) *(yêu cầu .NET 9 Desktop Runtime)* hoặc cài đặt qua **Microsoft Store** (tìm **`Âm lịch - Việt Nam`**).
2. Nhấp đúp để chạy trực tiếp — bấm biểu tượng **Bánh răng (Cài đặt)** trên lịch để chọn hình dáng, chủ đề màu, khung viền, hình nền và bật **Tự động khởi động cùng Windows**.
3. Để cập nhật bản rời `.exe`: chọn **Thoát** ở khay hệ thống (System Tray), sau đó chép đè file `.exe` mới (dữ liệu `settings.json` và `reminders.json` được giữ nguyên).

---

## 3. Tính năng nổi bật (v2.5.0)

- **Tự động kiểm tra & cập nhật phiên bản mới (Windows + Ubuntu):** Tự kiểm tra bản mới qua GitHub Releases sau khi mở ứng dụng, hiển thị ghi chú phát hành, thanh tiến trình tải và tự động cài đặt/khởi động lại trong 1 chạm (hỗ trợ cả mở Microsoft Store cho bản MSIX và cài `.deb` tự động trên Ubuntu).

- **4 hình dáng lịch:** Chữ nhật Đứng, Bát giác 8 cạnh, Ngang 2 cột cân đối, và **Hình Tròn tích hợp đồng hồ kim giờ/phút & số La Mã mờ**.
- **4 chế độ hiển thị:** Gọn, Hoàng đạo (Mệnh ngày, Giờ tốt, Tuổi xung), Thời tiết, và Đầy đủ (kèm lịch tháng mở rộng).
- **7 chủ đề màu sắc & 15 kiểu khung viền:** Gồm 11 khung hoa văn cổ điển Việt Nam (*Hồi văn, Chữ Thọ, Hoa Sen, Trống Đồng Đông Sơn, Trúc Lâm, Cung Đình Huế, Mây Trời, Kim Tiền, Hoa Mai, Cuốn Thư, Sơn Mài*).
- **30 ảnh nền di sản Việt Nam:** Đổi ngẫu nhiên mỗi ngày hoặc chọn cố định, chỉnh riêng độ mờ nền và độ rõ chữ, hỗ trợ Kính nhám mờ (Frosted Glass) và 3 kích cỡ Nhỏ (88%) / Vừa (100%) / Lớn (112%).
- **Lịch Âm Dương chuẩn Việt Nam (UTC+7):** Đầy đủ Can Chi, 24 Tiết khí, Ngày/Giờ Hoàng đạo, Tuổi xung, các ngày lễ Tết Việt Nam.
- **Hiệu ứng lễ hội toàn màn hình & âm thanh (Windows + Ubuntu):** Pháo hoa Tết Nguyên Đán (+ hoa Mai/Đào), Pháo hoa 30/4 & 2/9, Rằm Trung Thu (Trăng rằm & Đèn lồng bay), Giáng Sinh (Dây đèn & Tuyết rơi đa tầng) kèm thanh chỉnh âm lượng và nút tắt nhanh `✕` / `Esc`.
- **Tra cứu đổi ngày Âm ↔ Dương:** Hỗ trợ cả tháng nhuận, kèm đếm ngược đến Tết Nguyên Đán & ngày Rằm sắp tới.
- **Nhắc việc thông minh:** Hỗ trợ cả lịch Dương và Âm (một lần, hằng tháng, hằng năm), chọn riêng giờ/phút, sửa trực tiếp, nhãn đếm ngược, **Hoãn 5p / 15p**, chế độ **Không làm phiền**, mở nhanh Google Calendar.
- **Thời tiết trực tiếp & dự báo 5 ngày:** Tự động định vị vị trí hiện tại kèm xác suất mưa (nguồn Open-Meteo).
- **Sao lưu & khôi phục 1 file `.json`** dùng chung giữa Windows và Ubuntu.

<p align="center">
  <img src="Store-Assets/Screenshots/02-Circular-Roman-Clock.png" width="49%" />
  <img src="Store-Assets/Screenshots/03-Horizontal-Wide-Weather.png" width="49%" />
</p>

<p align="center">
  <img src="Store-Assets/Screenshots/04-Octagon-Auspicious.png" width="70%" />
</p>

---

## 4. Cấu trúc mã nguồn & Tự đóng gói

- `AmLichDesktop/` — Phiên bản Windows 10/11 (.NET 9 WPF).
- `AmLichUbuntu/` — Phiên bản Ubuntu Linux 64-bit (.NET 9 + Avalonia UI 11.2.5) + script đóng gói `.deb`.
- `AmLichDesktop.Tests/` — Bộ 94 bài kiểm thử đơn vị (lịch Âm Dương 2020–2030, ngày lễ, nhắc việc, thời tiết, sao lưu).
- `Store-Windows/` — Bộ đóng gói `.msix` chuẩn Microsoft Store.
- `snap/` & `Store-Ubuntu/` — Bộ đóng gói `.snap` chuẩn Ubuntu App Center (Snap Store).
- `.github/workflows/build-store-packages.yml` — GitHub Actions tự động đóng gói cả `.msix` và `.snap`.

```powershell
# Kiểm thử đơn vị (Windows)
dotnet run --project AmLichDesktop.Tests -c Release

# Đóng gói MSIX cho Microsoft Store
.\Store-Windows\build-msix.ps1
```

```bash
# Đóng gói Snap cho Ubuntu App Center (trên Ubuntu)
chmod +x Store-Ubuntu/build-snap.sh
./Store-Ubuntu/build-snap.sh
```

## Tác giả
- **Hồ Phương Lâm** — `hophuonglam@outlook.com`
