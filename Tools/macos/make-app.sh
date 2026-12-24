#!/bin/sh
# Builds iTerminal.app and the disk image that carries it, from a self-contained publish of the app for one macOS architecture.
#
#   Tools/macos/make-app.sh <publish-dir> <version> <rid> <out-dir>
#
#   <publish-dir>  the output of `dotnet publish iTerminal/iTerminal.csproj -r osx-arm64 --self-contained` (or osx-x64)
#   <version>      the four-part version, such as 0.0.0.42
#   <rid>          osx-arm64 or osx-x64, for the file name
#   <out-dir>      where iTerminal.app and iTerminal-<version>-<rid>.dmg are written
#
# The bundle's executable is a launcher: a console program needs a terminal, and Finder starts a bundle without one, so the launcher
# opens Terminal.app and runs the real program there. The program itself is in Contents/Resources/app with the iTerminal.portable
# marker, which makes its updates the portable kind. The disk image is made only where hdiutil exists (macOS).
# The bundle is signed ad hoc when codesign is there. Developer ID signing and notarization are not done here: they need the
# maintainer's certificate (see Documentation/Distributions/macos.md).
set -eu

if [ "$#" -ne 4 ]; then
    echo "usage: $0 <publish-dir> <version> <rid> <out-dir>" >&2
    exit 2
fi

publish=$1
version=$2
rid=$3
out=$4

if [ ! -x "$publish/iTerminal" ]; then
    echo "$publish has no iTerminal executable" >&2
    exit 1
fi

script_dir=$(cd "$(dirname "$0")" && pwd -P)
repo_dir=$(cd "$script_dir/../.." && pwd -P)
short=$(printf '%s' "$version" | cut -d. -f1-3)
# The oldest macOS the bundle is started on: the oldest .NET supports (the self-contained runtime runs no older).
minimum=${ITERMINAL_MACOS_MINIMUM:-12.0}
work=$(mktemp -d "${TMPDIR:-/tmp}/iterminal-app.XXXXXX")
trap 'rm -rf "$work"' EXIT

app="$work/iTerminal.app"
contents="$app/Contents"
mkdir -p "$contents/MacOS" "$contents/Resources/app"

# The program, with the marker that makes it a portable copy.
cp -R "$publish/." "$contents/Resources/app/"
: > "$contents/Resources/app/iTerminal.portable"

# The launcher. The path to the program is quoted twice: for the shell that Terminal starts (single quotes, with each single quote
# written as '\'') and for the AppleScript string that carries that command (backslashes and double quotes escaped).
cat > "$contents/MacOS/iTerminal" <<'LAUNCHER'
#!/bin/sh
# Opens Terminal.app and runs iTerminal in it. Finder starts this file without a terminal, which a full-screen program needs.
here=$(cd "$(dirname "$0")" && pwd -P)
program="$here/../Resources/app/iTerminal"
single=$(printf '%s' "$program" | sed "s/'/'\\\\''/g")
command="exec '$single'"
escaped=$(printf '%s' "$command" | sed 's/\\/\\\\/g; s/"/\\"/g')
osascript -e 'tell application "Terminal" to activate' -e "tell application \"Terminal\" to do script \"$escaped\""
LAUNCHER
chmod 755 "$contents/MacOS/iTerminal"

cat > "$contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key>
    <string>en</string>
    <key>CFBundleDisplayName</key>
    <string>iTerminal</string>
    <key>CFBundleExecutable</key>
    <string>iTerminal</string>
    <key>CFBundleIconFile</key>
    <string>iTerminal</string>
    <key>CFBundleIdentifier</key>
    <string>app.tnagy.iterminal</string>
    <key>CFBundleInfoDictionaryVersion</key>
    <string>6.0</string>
    <key>CFBundleName</key>
    <string>iTerminal</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>$short</string>
    <key>CFBundleVersion</key>
    <string>$version</string>
    <key>LSMinimumSystemVersion</key>
    <string>$minimum</string>
    <key>LSApplicationCategoryType</key>
    <string>public.app-category.utilities</string>
    <key>NSAppleEventsUsageDescription</key>
    <string>iTerminal opens Terminal.app to run the program in it.</string>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
PLIST

# The icon. The master is the largest PNG the repository carries (Assets/iTerminal-1024.png when it is there, else the 256-pixel
# iTerminal.png); a master smaller than 1024 pixels is scaled up for the larger slots, which is sharper with a 1024-pixel master.
# Every slot iconutil reads is written, the 512-pixel ones included, so a Retina Dock and Finder have a size to pick.
master="$repo_dir/iTerminal/Assets/iTerminal-1024.png"
[ -f "$master" ] || master="$repo_dir/iTerminal/Assets/iTerminal.png"
if command -v sips >/dev/null 2>&1 && command -v iconutil >/dev/null 2>&1 && [ -f "$master" ]; then
    iconset="$work/iTerminal.iconset"
    mkdir -p "$iconset"
    for spec in 16:icon_16x16 32:icon_16x16@2x 32:icon_32x32 64:icon_32x32@2x 128:icon_128x128 256:icon_128x128@2x \
        256:icon_256x256 512:icon_256x256@2x 512:icon_512x512 1024:icon_512x512@2x; do
        size=${spec%%:*}
        name=${spec#*:}
        sips -z "$size" "$size" "$master" --out "$iconset/$name.png" >/dev/null
    done
    iconutil -c icns "$iconset" -o "$contents/Resources/iTerminal.icns"
fi

# Ad hoc signing: every Mach-O file of the bundle gets a signature, which Apple silicon needs to run it at all. It is not a
# Developer ID signature, so Gatekeeper still asks on first start.
if command -v codesign >/dev/null 2>&1; then
    codesign --force --deep --sign - "$app"
fi

mkdir -p "$out"
rm -rf "$out/iTerminal.app"
cp -R "$app" "$out/iTerminal.app"
echo "Built $out/iTerminal.app"

if command -v hdiutil >/dev/null 2>&1; then
    stage="$work/dmg"
    mkdir -p "$stage"
    cp -R "$app" "$stage/iTerminal.app"
    ln -s /Applications "$stage/Applications"
    dmg="$out/iTerminal-$version-$rid.dmg"
    rm -f "$dmg"
    # hdiutil sometimes fails on a busy runner (a volume still attached, Spotlight holding the staging folder), and that failure is
    # not the build's: it is retried a few times, and the last error is printed so a real one is seen.
    attempt=1
    until hdiutil create -volname "iTerminal $short" -srcfolder "$stage" -ov -format UDZO "$dmg"; do
        if [ "$attempt" -ge 3 ]; then
            echo "hdiutil could not make $dmg after $attempt attempts" >&2
            exit 1
        fi
        attempt=$((attempt + 1))
        rm -f "$dmg"
        sleep 5
    done
    echo "Built $dmg"
else
    echo "hdiutil is not here, so no disk image was made"
fi
