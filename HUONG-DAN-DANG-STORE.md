# Hướng dẫn Đóng gói & Đưa Âm Lịch Việt Nam lên Microsoft Store và Ubuntu Store

Dự án đã được chuẩn hóa đầy đủ tương thích **Sandbox của cả 2 cửa hàng ứng dụng** (`WindowsApps` cho Microsoft Store MSIX và `$SNAP_USER_COMMON` cho Ubuntu Snap Store) để cài đặt, cập nhật và lưu lịch nhắc việc an toàn 100%.

---

## 1. Đưa lên Microsoft Store (Windows 10 / 11)

### File & Bộ công cụ đã tạo sẵn
- Script đóng gói tự động: `Store-Windows/build-msix.ps1`
- Manifest chuẩn MSIX (`runFullTrust` + `StartupTask`): `Store-Windows/AppxManifest.template.xml`
- Bộ 12 ảnh Logo & Tile chuẩn Store (`50x50`, `44x44`, `150x150`, `310x150`, `310x310`, `SplashScreen`): `Store-Windows/Assets/`
- Gói MSIX đóng gói sẵn (mẫu kiểm thử): `Publish-Store/AmLichVietNam-2.4.0.0-x64.msix`

### Các bước nộp lên Microsoft Store (Partner Center)
1. **Đăng ký & Đặt tên ứng dụng**:
   - Truy cập https://partner.microsoft.com/dashboard -> Đăng ký tài khoản Nhà phát triển Microsoft Store (cá nhân — hiện Microsoft đã hỗ trợ đăng ký cá nhân miễn phí/ưu đãi tùy khu vực).
   - Chọn **Create a new app** -> Đặt tên ứng dụng (ví dụ: `Âm Lịch Việt Nam`).
2. **Lấy thông tin Product Identity**:
   - Trong trang ứng dụng trên Partner Center, vào mục **Product management → Product Identity**, sao chép 3 dòng:
     - `Package/Identity/Name` (ví dụ: `12345HoPhuongLam.AmLichVietNam`)
     - `Package/Identity/Publisher` (ví dụ: `CN=XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX`)
     - `Package/Properties/PublisherDisplayName` (ví dụ: `Ho Phuong Lam`)
3. **Đóng gói file `.msix` chính thức bằng 1 lệnh PowerShell**:
   ```powershell
   .\Store-Windows\build-msix.ps1 `
     -PackageName "DAN_PACKAGE_NAME_TU_PARTNER_CENTER" `
     -Publisher "CN=DAN_PUBLISHER_TU_PARTNER_CENTER" `
     -PublisherDisplayName "Ho Phuong Lam" `
     -Version "2.4.0.0"
   ```
   > **Lưu ý:** Khi nộp lên Microsoft Store **KHÔNG cần tự ký** chứng chỉ — Microsoft Store sẽ tự ký gói `.msix` bằng chứng chỉ tin cậy của Microsoft!
   > Nếu bạn muốn cài thử file `.msix` ngay trên máy Windows cá nhân trước khi nộp, chạy thêm cờ `-SelfSign` (và cài file `Publish-Store\AmLichVietNam-TestCert.cer` vào *Trusted People*).
4. **Upload & Gửi duyệt**:
   - Vào bản Submission trên Partner Center -> mục **Packages** -> kéo thả file `Publish-Store\AmLichVietNam-2.4.0.0-x64.msix`.
   - Tại mục **Submission options / Notes for certification**, ghi ngắn gọn lý do dùng quyền `runFullTrust`: *"Desktop calendar widget displaying Vietnamese lunar calendar, system tray date icon, desktop Z-order pinning, local JSON reminders, and live weather."*
   - Bấm **Submit to the Store** (thường duyệt trong 24–72 giờ).

---

## 2. Đưa lên Ubuntu Store (Ubuntu App Center / Snap Store)

Ubuntu App Center phân phối ứng dụng dưới dạng gói **Snap (`.snap`)** thông qua **Snapcraft Store (`https://snapcraft.io`)**.

### File & Bộ công cụ đã tạo sẵn
- Cấu hình Snap chuẩn `core24` (`strict` confinement): `snap/snapcraft.yaml`
- Entry & Icon menu Ubuntu: `snap/gui/amlich-vietnam.desktop`, `snap/gui/amlich-vietnam.png`
- Script đóng gói 1 lệnh trên Ubuntu: `Store-Ubuntu/build-snap.sh`
- Workflow tự động build trên Cloud (GitHub Actions): `.github/workflows/build-store-packages.yml`

### Cách A: Đóng gói & Upload trực tiếp trên máy Ubuntu của bạn (Nhanh nhất)
1. Chép thư mục dự án `AmLich` sang máy Ubuntu (đã có sẵn file build trong `AmLichUbuntu/bin/deb-stage/` nên **thậm chí không bắt buộc phải cài .NET SDK trên Ubuntu!**).
2. Mở Terminal tại thư mục `AmLich` và chạy:
   ```bash
   sudo snap install snapcraft --classic
   chmod +x Store-Ubuntu/build-snap.sh
   ./Store-Ubuntu/build-snap.sh
   ```
   -> Tạo ra file **`Publish-Store/amlich-vietnam_2.4.0_amd64.snap`**.
3. **Cài thử kiểm tra ngay trên Ubuntu**:
   ```bash
   sudo snap install --dangerous Publish-Store/amlich-vietnam_2.4.0_amd64.snap
   amlich-vietnam
   ```
4. **Đăng lên Ubuntu App Center (Snap Store — Hoàn toàn miễn phí!)**:
   ```bash
   snapcraft login
   snapcraft register amlich-vietnam
   snapcraft upload --release=stable Publish-Store/amlich-vietnam_2.4.0_amd64.snap
   ```
   Sau khi upload, truy cập https://snapcraft.io/snaps để bổ sung ảnh chụp màn hình (screenshots) và mô tả hiển thị trên **Ubuntu App Center**!

### Cách B: Tự động build cả `.snap` và `.msix` bằng GitHub Actions (Không cần máy Linux)
- Đẩy mã nguồn lên GitHub -> mở tab **Actions** -> chọn **Build Store Packages (Microsoft Store MSIX & Ubuntu Snap)** -> bấm **Run workflow** -> tải trực tiếp 2 gói `ubuntu-snap-store-package` (`.snap`) và `windows-msix-store-package` (`.msix`) ở mục Artifacts!
