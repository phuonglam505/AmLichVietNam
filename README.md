# Âm lịch - Việt Nam (Vietnamese Lunar Calendar Desktop)

Ứng dụng **Lịch bloc Âm – Dương Việt Nam** đặt trực tiếp trên màn hình Desktop cho **Windows 10/11** và **Ubuntu Linux (22.04 / 24.04 / 26.04)** — tính toán thiên văn chuẩn Việt Nam (`UTC+7`), kết hợp mỹ thuật truyền thống Việt Nam với giao diện hiện đại, tối ưu siêu nhẹ CPU & RAM.

![Âm Lịch Việt Nam - Lịch Đầy Đủ](Store-Assets/Screenshots/01-Full-Calendar-VanNien.png)

---

## 1. Hướng dẫn cho Ubuntu Linux (64-bit: Ubuntu 22.04 / 24.04 / 26.04)

### Cài đặt mới (1 lệnh duy nhất)
Mở **Terminal** (`Ctrl + Alt + T`) và dán lệnh sau để tải trực tiếp gói `.deb` mới nhất (`v2.6.1`) từ GitHub và cài đặt:
```bash
curl -fSL -o /tmp/amlich.deb https://github.com/phuonglam505/AmLichVietNam/releases/download/v2.6.1/AmLichVietNam-2.6.1-Ubuntu-amd64.deb && sudo apt install -y /tmp/amlich.deb && rm -f /tmp/amlich.deb
```

*(Hoặc nếu bạn đã tải sẵn file `.deb` từ mục [Releases](https://github.com/phuonglam505/AmLichVietNam/releases/latest) về thư mục `Downloads`:)*
```bash
sudo apt install ~/Downloads/AmLichVietNam-2.6.1-Ubuntu-amd64.deb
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

### Cập nhật lên phiên bản mới (`v2.6.1`)
> Từ bản `v2.5.0` trở lên, ứng dụng có tính năng **tự động kiểm tra và cập nhật 1 chạm** ngay trong giao diện! Bạn cũng có thể cập nhật thủ công bằng 1 lệnh dưới đây — **giữ nguyên 100% cài đặt giao diện, vị trí lịch và dữ liệu nhắc việc**:
```bash
pkill -f AmLichUbuntu 2>/dev/null || true
curl -fSL -o /tmp/amlich.deb https://github.com/phuonglam505/AmLichVietNam/releases/download/v2.6.1/AmLichVietNam-2.6.1-Ubuntu-amd64.deb && sudo apt install -y --reinstall /tmp/amlich.deb && rm -f /tmp/amlich.deb
```
*(Nếu đã tải sẵn file `.deb` vào `Downloads`, chỉ cần chạy:)*
```bash
pkill -f AmLichUbuntu 2>/dev/null || true
sudo apt install --reinstall ~/Downloads/AmLichVietNam-2.6.1-Ubuntu-amd64.deb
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

1. Tại trang [Releases](https://github.com/phuonglam505/AmLichVietNam/releases/latest), chọn 1 trong 2 bản rời:
   - **Bản gọn (`AmLichVietNam-2.6.1-Windows-x64.exe`, ~4.9 MB):** Siêu nhẹ, yêu cầu [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/9.0).
   - **Bản độc lập (`AmLichVietNam-2.6.1-Windows-Standalone-x64.exe`, ~75.6 MB):** Tích hợp sẵn runtime, tải về nhấp đúp chạy ngay không cần cài thêm gì.
   - Hoặc cài đặt trực tiếp từ **Microsoft Store** (tìm **`Âm lịch - Việt Nam`**).
2. Bấm biểu tượng **Bánh răng (Cài đặt)** trên lịch để chọn 1 trong 7 hình dáng, 7 chủ đề màu, 15 khung viền, 30 ảnh nền di sản và bật **Tự động khởi động cùng Windows** (tự phục hồi khi chuyển máy/đổi thư mục).
3. Từ bản `v2.5.0` trở đi, ứng dụng **tự động thông báo & cập nhật 1 chạm** khi có phiên bản mới (giữ nguyên toàn bộ `settings.json` và `reminders.json`).

---

## 3. Tính năng nổi bật (v2.6.1)

- **7 hình dáng lịch Đậm chất Việt Nam & Hiện đại (mới thêm 3 kiểu trong v2.6.0!):**
  1. **Đứng (Lịch Bloc chuẩn)** · 2. **Bát giác 8 cạnh cổ điển** · 3. **Ngang 2 cột cân đối** · 4. **Hình Tròn đồng hồ kim giờ/phút & số La Mã mờ**
  5. **Lịch Xé Bloc Truyền Thống:** Gáy lịch đồng bộ màu khung kèm 2 đinh nổi, đường răng cưa xé giấy, **dải Lịch Tuần (T2 – CN)** bấm chọn ngày ở đáy lịch và **hiệu ứng lật tờ mượt mà** khi chuyển ngày.
  6. **Cuốn Thư Dọc:** Trục tranh thư pháp mảnh gọn kèm 2 thanh trục cuốn trên/dưới đồng bộ màu khung, đặt sát mép màn hình không che cửa sổ làm việc.
  7. **Tuần Trăng Âm Lịch:** Vẽ vector **pha Mặt Trăng thiên văn thực tế** theo từng ngày Âm (từ Mùng 1 Trăng non đến Rằm 15 Trăng tròn rực sáng), phần trăm sáng, nhãn Tiết khí/Hoàng đạo và đếm ngược đến ngày Rằm / Mùng 1.
- **Thư viện 441+ câu Ca dao – Tục ngữ Việt Nam + 21 câu riêng cho ngày lễ:** Đổi theo từng ngày không trùng lặp trong năm, nhấn vào khung để xem thêm câu khác; bật/tắt linh hoạt trong Cài đặt (tự ẩn ở Hình Tròn & Cuốn Thư, tự đặt trên Thời tiết ở Đứng/Bát giác/Tuần Trăng và trên Nhắc việc ở Ngang).
- **Cài đặt 4 Tab khoa học (Windows + Ubuntu):** Chia rõ **Bố cục · Giao diện · Nhắc việc & Lễ · Hệ thống**, gọn thấp không tràn màn hình nhỏ, xem trước trực tiếp mượt mà.
- **7 chủ đề màu sắc & 15 kiểu khung viền:** Gồm bảng màu **Sương Mai mới** dịu mắt (ngọc trai ánh sương & lam mực cổ điển) cùng 11 khung hoa văn truyền thống Việt Nam (*Hồi văn, Chữ Thọ, Hoa Sen, Trống Đồng Đông Sơn, Trúc Lâm, Cung Đình Huế, Mây Trời, Kim Tiền, Hoa Mai, Cuốn Thư, Sơn Mài*).
- **Nút điều khiển mờ dịu & nổi rõ khi rê chuột:** Các nút tìm kiếm, ổ khóa, cài đặt, thu nhỏ ẩn dịu giữ mặt lịch sạch đẹp và đậm rõ ngay khi rê chuột vào; chuyển ngày `‹` / `›` mượt tuyệt đối không chớp ẩn/hiện trên Windows 10/11.
- **30 ảnh nền di sản Việt Nam:** Đổi ngẫu nhiên mỗi ngày hoặc chọn cố định, chỉnh riêng độ mờ nền & độ rõ chữ, hỗ trợ Kính nhám mờ (Frosted Glass) và 3 kích cỡ Nhỏ (88%) / Vừa (100%) / Lớn (112%).
- **Lịch Âm Dương chuẩn Việt Nam (UTC+7):** Đầy đủ Can Chi, 24 Tiết khí, Ngày/Giờ Hoàng đạo, Tuổi xung, các ngày lễ Tết Việt Nam.
- **Hiệu ứng lễ hội toàn màn hình & âm thanh (Windows + Ubuntu):** Pháo hoa Tết Nguyên Đán (+ hoa Mai/Đào), Pháo hoa 30/4 & 2/9, Rằm Trung Thu (Trăng rằm & Đèn lồng bay), Giáng Sinh (Dây đèn & Tuyết rơi đa tầng) kèm chỉnh âm lượng và tắt nhanh `✕` / `Esc`.
- **Tra cứu đổi ngày Âm ↔ Dương:** Hỗ trợ cả tháng nhuận, kèm đếm ngược Tết Nguyên Đán & ngày Rằm sắp tới.
- **Nhắc việc thông minh & Tự động cập nhật 1 chạm:** Hỗ trợ lịch Dương/Âm (một lần, hằng tháng, hằng năm), chọn riêng giờ/phút, sửa trực tiếp, **Hoãn 5p / 15p**, chế độ **Không làm phiền**, đồng bộ thư mục Google Drive / OneDrive, mở nhanh Google Calendar và sao lưu 1 file `.json` dùng chung Windows ↔ Ubuntu.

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
- `AmLichDesktop.Tests/` — Bộ **126 bài kiểm thử đơn vị** (lịch Âm Dương 2020–2030, ngày lễ, nhắc việc, thời tiết, sao lưu, tự động cập nhật, 441+ ca dao tục ngữ, tuần trăng thiên văn).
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
- Trang giới thiệu: https://phuonglam.io.vn/am-lich.html
