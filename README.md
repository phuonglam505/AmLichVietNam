# Âm lịch - Việt Nam (Vietnamese Lunar Calendar Desktop)

Ứng dụng **Lịch bloc Âm – Dương Việt Nam** đặt trực tiếp trên màn hình Desktop cho **Windows 10/11** và **Ubuntu Linux (24.04 / 26.04)** — tính toán thiên văn chuẩn Việt Nam (`UTC+7`), thiết kế hiện đại kết hợp mỹ thuật truyền thống Việt Nam, siêu nhẹ CPU & RAM.

![Âm Lịch Việt Nam - Lịch Đầy Đủ](Store-Assets/Screenshots/01-Full-Calendar-VanNien.png)

## Tính năng nổi bật (v2.4.0)

- **4 hình dáng lịch:** Chữ nhật Đứng, Bát giác 8 cạnh, Ngang 2 cột cân đối, và **Hình Tròn tích hợp đồng hồ kim giờ/phút & số La Mã mờ**.
- **4 chế độ hiển thị:** Gọn, Hoàng đạo (Mệnh ngày, Giờ tốt, Tuổi xung), Thời tiết, và Đầy đủ (kèm lịch tháng mở rộng).
- **7 chủ đề màu sắc & 15 kiểu khung viền:** Gồm 11 khung hoa văn cổ điển Việt Nam (*Hồi văn, Chữ Thọ, Hoa Sen, Trống Đồng Đông Sơn, Trúc Lâm, Cung Đình Huế, Mây Trời, Kim Tiền, Hoa Mai, Cuốn Thư, Sơn Mài*).
- **30 ảnh nền di sản Việt Nam:** Đổi ngẫu nhiên mỗi ngày hoặc chọn cố định, chỉnh riêng độ mờ nền và độ rõ chữ, hỗ trợ Kính nhám mờ (Frosted Glass) và 3 kích cỡ Nhỏ (88%) / Vừa (100%) / Lớn (112%).
- **Lịch Âm Dương chuẩn Việt Nam (UTC+7):** Đầy đủ Can Chi, 24 Tiết khí, Ngày/Giờ Hoàng đạo, Tuổi xung, các ngày lễ Tết Việt Nam, hiệu ứng lễ hội (Tết, 30/4, Trung Thu, Giáng Sinh) có âm thanh chân thực.
- **Tra cứu đổi ngày Âm ↔ Dương:** Hỗ trợ cả tháng nhuận, kèm đếm ngược đến Tết Nguyên Đán & ngày Rằm sắp tới.
- **Nhắc việc thông minh:** Hỗ trợ cả lịch Dương và Âm (một lần, hằng tháng, hằng năm), chọn nhanh giờ/phút, nhãn đếm ngược, **Hoãn 5p / 15p**, chế độ **Không làm phiền**, mở nhanh Google Calendar.
- **Thời tiết trực tiếp & dự báo 5 ngày:** Tự động định vị vị trí hiện tại kèm xác suất mưa (nguồn Open-Meteo).
- **Sao lưu & khôi phục 1 file `.json`** tương thích giữa Windows và Ubuntu.

<p align="center">
  <img src="Store-Assets/Screenshots/02-Circular-Roman-Clock.png" width="49%" />
  <img src="Store-Assets/Screenshots/03-Horizontal-Wide-Weather.png" width="49%" />
</p>

## Cấu trúc mã nguồn

- `AmLichDesktop/` — Phiên bản Windows 10/11 (.NET 9 WPF).
- `AmLichUbuntu/` — Phiên bản Ubuntu Linux 64-bit (.NET 9 + Avalonia UI 11.2.5) + script đóng gói `.deb`.
- `AmLichDesktop.Tests/` — Bộ 94 bài kiểm thử đơn vị (lịch Âm Dương 2020–2030, ngày lễ, nhắc việc, thời tiết, sao lưu).
- `Store-Windows/` — Bộ đóng gói `.msix` chuẩn Microsoft Store.
- `snap/` & `Store-Ubuntu/` — Bộ đóng gói `.snap` chuẩn Ubuntu App Center (Snap Store).
- `.github/workflows/build-store-packages.yml` — GitHub Actions tự động đóng gói cả `.msix` và `.snap`.

## Tự đóng gói từ mã nguồn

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
