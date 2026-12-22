#!/bin/zsh
# Baut die fertigen Programme für Mac und Windows in den Ordner "dist" (auf einem Mac ausführen).
set -e
cd "${0:A:h}"
mkdir -p dist
arbeit=$(mktemp -d)
trap 'rm -rf "$arbeit"' EXIT

optionen=(-c Release --self-contained --no-restore -p:PublishSingleFile=true
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none)

dotnet restore -p:PublishSingleFile=true -p:SelfContained=true -p:EnableCompressionInSingleFile=true

mac() {  # $1 = Laufzeitkennung, $2 = Name der ZIP-Datei
  local app="$arbeit/$1/Teilnehmerliste.app"
  mkdir -p "$app/Contents/MacOS"
  dotnet publish Teilnehmerliste.csproj -r $1 $optionen -o "$app/Contents/MacOS"
  cat > "$app/Contents/Info.plist" <<'P'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleName</key><string>Teilnehmerliste</string>
  <key>CFBundleIdentifier</key><string>local.teilnehmerliste</string>
  <key>CFBundleExecutable</key><string>Teilnehmerliste</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>1.1.0</string>
  <key>CFBundleVersion</key><string>4</string>
  <key>CFBundleDevelopmentRegion</key><string>de</string>
  <key>LSMinimumSystemVersion</key><string>14.0</string>
  <key>NSDownloadsFolderUsageDescription</key><string>Damit erkennt das Programm die bei click-TT gesicherte Teilnehmerdatei.</string>
  <key>NSHighResolutionCapable</key><true/>
</dict></plist>
P
  codesign --force --sign - "$app"
  rm -f "dist/$2"
  ditto -c -k --keepParent "$app" "dist/$2"
}
windows() {
  dotnet publish Teilnehmerliste.csproj -r win-x64 $optionen -o "$arbeit/win"
  cp "$arbeit/win/Teilnehmerliste.exe" "dist/Teilnehmerliste-Windows.exe"
}

mac osx-arm64 Teilnehmerliste-Mac-AppleChip.zip & a=$!
mac osx-x64 Teilnehmerliste-Mac-Intel.zip & b=$!
windows & c=$!
wait $a; wait $b; wait $c
ls -lh dist
