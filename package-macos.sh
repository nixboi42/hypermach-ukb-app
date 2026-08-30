#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "$0")" && pwd)"
target="${1:-all}"
signing_identity="${MACOS_SIGN_IDENTITY:--}"
export AVALONIA_TELEMETRY_OPTOUT=1

case "$target" in
  arm64) targets=("osx-arm64:Ukb.App.app") ;;
  x64) targets=("osx-x64:Ukb.App-x64.app") ;;
  all) targets=("osx-arm64:Ukb.App.app" "osx-x64:Ukb.App-x64.app") ;;
  *) echo "Usage: $0 [arm64|x64|all]" >&2; exit 2 ;;
esac

cd "$root_dir"
icon_source="$root_dir/packaging/macos/UkbApp.png"
icon_compiled="$root_dir/packaging/macos/UkbApp.icns"
plist_source="$root_dir/packaging/macos/Info.plist"
test -f "$icon_source"
plutil -lint "$plist_source"

icon_work="$(mktemp -d)"
trap 'rm -rf "$icon_work"' EXIT
if [[ -f "$icon_compiled" ]]; then
  cp "$icon_compiled" "$icon_work/UkbApp.icns"
else
  iconset="$icon_work/UkbApp.iconset"
  mkdir -p "$iconset"
  for size in 16 32 128 256 512; do
    double_size=$((size * 2))
    sips -z "$size" "$size" "$icon_source" --out "$iconset/icon_${size}x${size}.png" >/dev/null
    sips -z "$double_size" "$double_size" "$icon_source" --out "$iconset/icon_${size}x${size}@2x.png" >/dev/null
  done
  iconutil -c icns "$iconset" -o "$icon_work/UkbApp.icns"
fi

for item in "${targets[@]}"; do
  rid="${item%%:*}"
  bundle_name="${item#*:}"
  publish_dir="$root_dir/artifacts/$rid"
  bundle="$root_dir/artifacts/macos/$bundle_name"
  case "$rid" in
    osx-arm64) expected_arch="arm64" ;;
    osx-x64) expected_arch="x86_64" ;;
  esac

  dotnet publish src/Ukb.App/Ukb.App.csproj -c Release -r "$rid" --self-contained true --disable-build-servers -m:1 -o "$publish_dir"
  test -x "$publish_dir/Ukb.App"

  rm -rf "$bundle"
  mkdir -p "$bundle/Contents/MacOS" "$bundle/Contents/Resources"
  ditto "$publish_dir" "$bundle/Contents/MacOS"
  cp "$plist_source" "$bundle/Contents/Info.plist"
  cp "$icon_work/UkbApp.icns" "$bundle/Contents/Resources/UkbApp.icns"
  rm -f "$bundle/Contents/MacOS/libHarfBuzzSharp.pdb" "$bundle/Contents/MacOS/libSkiaSharp.pdb"
  chmod +x "$bundle/Contents/MacOS/Ukb.App"

  plutil -lint "$bundle/Contents/Info.plist"
  if ! file "$bundle/Contents/MacOS/Ukb.App" | grep -q "$expected_arch"; then
    echo "Unexpected executable architecture for $bundle" >&2
    file "$bundle/Contents/MacOS/Ukb.App" >&2
    exit 1
  fi
  if grep -R -l -E '/Users/|/home/|[A-Za-z]:\\Users\\|bin/Debug' "$bundle/Contents" --include='*.json' --include='*.config' | grep -q .; then
    echo "Development path found in $bundle" >&2
    exit 1
  fi

  codesign --force --deep --sign "$signing_identity" "$bundle"
  codesign --verify --deep --strict --verbose=2 "$bundle"
  echo "Created $bundle"
  file "$bundle/Contents/MacOS/Ukb.App"
  codesign -dv --verbose=2 "$bundle" 2>&1 | grep -E 'Identifier=|Signature=|TeamIdentifier=' || true
done
