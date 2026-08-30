# Packaging

Publish commands use `dotnet publish src/Ukb.App/Ukb.App.csproj -c Release -r <RID> --self-contained true` for `osx-arm64`, `osx-x64`, `linux-arm64`, `linux-x64`, `win-x64`, and `win-arm64`.

The publish directory is not yet a distributable package. Before release:

* macOS: construct `.app`, set bundle identity/icon/entitlements, sign every executable/native library, notarize, then create DMG. Produce separate ARM64/x64 packages unless a tested universal merge process is adopted.
* Linux: validate on glibc/X11/XWayland, include dependency metadata (`libx11-6`, `libice6`, `libsm6`, `libfontconfig1`), then create AppImage/tarball and `.deb`; add RPM after Fedora validation.
* Windows: validate serial drivers and native assets, then produce signed ZIP/MSIX/installer.

Packaging must fail if RID-native Skia/Avalonia libraries are missing or have the wrong architecture. Signing credentials remain outside the repository.
# macOS bundles

Run `./package-macos.sh all` from the repository root to publish and construct separate Apple Silicon and Intel bundles:

- `artifacts/macos/Ukb.App.app`
- `artifacts/macos/Ukb.App-x64.app`

The script uses ad-hoc signing by default. Set `MACOS_SIGN_IDENTITY` to an installed signing identity to request a different signing mode. A valid Developer ID identity and notarization are required for normal external distribution without Gatekeeper warnings.
