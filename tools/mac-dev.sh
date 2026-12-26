#!/bin/bash
# For local development. The private SDK, when present, also supplies the app's .NET runtime.
set -eo pipefail
cd "$(dirname "$0")/.."
source tools/env.sh
probe=false
name="悄悄来"
if [ "${1:-}" = "--probe" ]; then probe=true; name=NuomiProbe; fi
app="artifacts/$name.app"
stage="artifacts/.build-$name.app"
out="$stage/Contents/MacOS"
if [ -e "$stage" ]; then echo "上次构建目录仍在，请先检查 $stage"; exit 1; fi
mkdir -p "$out" "$stage/Contents/Resources"
rid="osx-$(uname -m)"
if [ "$rid" = "osx-x86_64" ]; then rid=osx-x64; fi
runtime=()
if [ -x .dotnet/dotnet ]; then
    runtime=(-p:AppHostDotNetSearch=AppRelative -p:AppHostRelativeDotNet=dotnet)
    mkdir -p "$out/dotnet/shared"
    cp -R .dotnet/host "$out/dotnet/"
    cp -R .dotnet/shared/Microsoft.NETCore.App "$out/dotnet/shared/"
    cp .dotnet/LICENSE.txt .dotnet/ThirdPartyNotices.txt "$out/dotnet/"
fi
flags=(-p:RuntimeIdentifier="$rid" -p:SelfContained=false -p:NuomiProbe="$probe"
       -p:MSBuildProjectExtensionsPath="$PWD/.cache/obj-$rid/" -p:NuGetLockFilePath="$PWD/.cache/$rid.lock.json")
dotnet restore src/Nuomi.Desktop "${feed[@]}" --locked-mode
dotnet restore src/Nuomi.Desktop "${feed[@]}" "${flags[@]}" --force-evaluate
dotnet publish src/Nuomi.Desktop -c Release --no-restore -o "$out" -p:UseSharedCompilation=false \
    "${flags[@]}" "${runtime[@]}"
cp tools/Info.plist "$stage/Contents/"
cp tools/Peach.icns "$stage/Contents/Resources/"
if [ "$probe" = true ]; then
    plutil -replace CFBundleIdentifier -string local.nuomi.calico.probe "$stage/Contents/Info.plist"
    plutil -replace CFBundleName -string NuomiProbe "$stage/Contents/Info.plist"
fi
if [ -d "$app" ]; then
    bundle_id=$(plutil -extract CFBundleIdentifier raw "$app/Contents/Info.plist")
    case "$bundle_id" in local.nuomi.calico.desktop|local.nuomi.calico.probe) ;; *) echo "未知应用，拒绝覆盖"; exit 1;; esac
    mv "$app" ".cache/$name.$(date +%s).app"
fi
mv "$stage" "$app"
echo "$PWD/$app"
