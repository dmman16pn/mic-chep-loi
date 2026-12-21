#!/bin/bash
# Cài Mic Chép Lời: build từ mã nguồn rồi chép vào ~/Applications và mở lên.
# Cần: macOS 13+, Xcode Command Line Tools (lệnh swiftc). Chạy: bash cai-dat.sh
set -euo pipefail
cd "$(dirname "$0")"
if ! command -v swiftc >/dev/null; then
  echo "Thiếu công cụ build của Apple. Đang mở hộp cài Command Line Tools — cài xong chạy lại: bash cai-dat.sh"
  xcode-select --install || true; exit 1
fi
APP="$HOME/Applications/Mic Chep Loi.app"; B=build/app.app
rm -rf build && mkdir -p "$B/Contents/MacOS" "$B/Contents/Resources" build/icon.iconset
echo "→ Build app…"
swiftc -O -o "$B/Contents/MacOS/MicChepLoi" app/Loi.swift app/main.swift
swiftc -o build/mkicon app/icon.swift && build/mkicon build/icon-1024.png
for z in 16 32 128 256 512; do
  sips -z $z $z build/icon-1024.png --out build/icon.iconset/icon_${z}x${z}.png >/dev/null
  sips -z $((z*2)) $((z*2)) build/icon-1024.png --out build/icon.iconset/icon_${z}x${z}@2x.png >/dev/null
done
iconutil -c icns build/icon.iconset -o "$B/Contents/Resources/AppIcon.icns"
cat > "$B/Contents/Info.plist" <<PL
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>com.shinsu.mic-chep-loi</string>
<key>CFBundleName</key><string>Mic Chép Lời</string>
<key>CFBundleDisplayName</key><string>Mic Chép Lời</string>
<key>CFBundleExecutable</key><string>MicChepLoi</string>
<key>CFBundleIconFile</key><string>AppIcon</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>2.0</string>
<key>CFBundleVersion</key><string>2</string>
<key>LSMinimumSystemVersion</key><string>13.0</string>
<key>LSUIElement</key><true/>
<key>NSMicrophoneUsageDescription</key><string>Ghi giọng nói của bạn để chép thành chữ và điền vào chỗ con trỏ.</string>
</dict></plist>
PL
# Ký bằng chứng chỉ Apple Development nếu máy có (giữ quyền Micro/Trợ năng qua các lần build), không thì ký tạm.
ID=$(security find-identity -v -p codesigning 2>/dev/null | awk '/Apple Development/ {print $2; exit}' || true)
codesign --force --sign "${ID:--}" "$B" && codesign --verify "$B"
osascript -e 'quit app id "com.shinsu.mic-chep-loi"' 2>/dev/null || true
sleep 1
mkdir -p "$HOME/Applications" && rm -rf "$APP" && cp -R "$B" "$APP"
echo "✅ Đã cài: $APP"
[ "${KHONG_MO:-}" = 1 ] || open "$APP"
