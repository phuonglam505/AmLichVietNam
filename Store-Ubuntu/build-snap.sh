#!/usr/bin/env bash
# Đóng gói Âm Lịch Việt Nam thành file .snap chuẩn Ubuntu App Center (Snap Store)
# Chạy trên máy Ubuntu 22.04/24.04/26.04 (hoặc GitHub Actions ubuntu-latest):
#   chmod +x Store-Ubuntu/build-snap.sh
#   ./Store-Ubuntu/build-snap.sh
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

echo "[1/3] Xuất bản AmLichUbuntu (linux-x64 self-contained) vào snap/stage-bin..."
rm -rf snap/stage-bin
if command -v dotnet >/dev/null 2>&1; then
  dotnet publish AmLichUbuntu/AmLichUbuntu.csproj \
    -c Release -r linux-x64 --self-contained true \
    -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false \
    -o snap/stage-bin
elif [ -d "AmLichUbuntu/bin/deb-stage" ] && [ -f "AmLichUbuntu/bin/deb-stage/AmLichUbuntu" ]; then
  echo "Không thấy dotnet SDK — dùng bản đã publish sẵn từ AmLichUbuntu/bin/deb-stage..."
  mkdir -p snap/stage-bin
  cp -a AmLichUbuntu/bin/deb-stage/. snap/stage-bin/
else
  echo "LỖI: Cần cài .NET 9 SDK (hoặc chép sẵn thư mục AmLichUbuntu/bin/deb-stage từ Windows)." >&2
  exit 1
fi
chmod 0755 snap/stage-bin/AmLichUbuntu

echo "[2/3] Đóng gói file .snap bằng Snapcraft..."
if ! command -v snapcraft >/dev/null 2>&1; then
  echo "Chưa cài snapcraft. Cài nhanh bằng lệnh:" >&2
  echo "  sudo snap install snapcraft --classic" >&2
  exit 1
fi

snapcraft pack --destructive-mode

echo "[3/3] Chuyển file .snap sang thư mục Publish-Store/..."
mkdir -p Publish-Store
mv -f amlich-vietnam_*.snap Publish-Store/
ls -lh Publish-Store/amlich-vietnam_*.snap

echo ""
echo "HOÀN TẤT! Cài thử cục bộ trên Ubuntu:"
echo "  sudo snap install --dangerous Publish-Store/amlich-vietnam_2.4.0_amd64.snap"
echo ""
echo "Đăng lên Ubuntu App Center (Snap Store):"
echo "  snapcraft login"
echo "  snapcraft register amlich-vietnam"
echo "  snapcraft upload --release=stable Publish-Store/amlich-vietnam_2.4.0_amd64.snap"
