# Hypermach UKB App

Hypermach UKB App is a cross-platform desktop application for SIT and SUT ground testing. It provides serial-device control, live telemetry and pyrotechnic measurement views, scenario playback, team management, and result export.

## Status

Current version: **0.0.1-alpha.1 (ALPHA)**.

This repository is the source candidate for `0.0.1-alpha.1`. The alpha label is intentional: the software has automated coverage and build verification, but end-to-end validation with representative UKB hardware is still required before operational use.

## Features

- SIT and SUT test workflows
- Live telemetry, status, and measurement visualization
- Scenario playback and result management
- Team management and workbook import/export
- Persistent settings and localized UI text
- Serial communication with compatible UKB hardware

## Platforms

The Avalonia application targets .NET 10. This candidate was restored, built, tested, smoke-tested, and self-contained-published on macOS ARM64. Source and CI are configured for macOS, Linux, and Windows; self-contained publish targets exist for x64 and ARM64. Those additional platform/architecture combinations are build-supported but have not all been physically tested with hardware.

## Prerequisites

- .NET 10 SDK
- A supported serial port and compatible UKB hardware for live tests
- macOS 12 or later when building the supplied macOS bundle

## Building

```sh
dotnet restore CrossPlatformUkb.sln
dotnet build CrossPlatformUkb.sln --configuration Release --no-restore
dotnet test CrossPlatformUkb.sln --configuration Release --no-build
dotnet run --project src/Ukb.App/Ukb.App.csproj --configuration Release --no-build -- --smoke-test
```

## Running

To launch the app during development:

```sh
dotnet run --project src/Ukb.App/Ukb.App.csproj
```

Select the compatible serial port in Settings before starting a live workflow.

## Testing

```sh
dotnet test CrossPlatformUkb.sln --configuration Release
dotnet run --project src/Ukb.App/Ukb.App.csproj --configuration Release -- --smoke-test
```

On macOS or Linux, `./verify.sh` runs the full verification flow and creates self-contained publish outputs. On Windows, use `./verify.ps1` from PowerShell.

## Packaging

Self-contained builds can be created with:

```sh
dotnet publish src/Ukb.App/Ukb.App.csproj --configuration Release --runtime <RID> --self-contained true
```

Supported RID targets are `osx-arm64`, `osx-x64`, `linux-arm64`, `linux-x64`, `win-arm64`, and `win-x64`. The macOS helper can construct separate Apple Silicon and Intel `.app` bundles:

```sh
./package-macos.sh all
```

The resulting bundles are ad-hoc signed unless `MACOS_SIGN_IDENTITY` is set. Public macOS distribution still requires Developer ID signing and notarization. Windows and Linux publish folders are not installers and require platform-specific packaging and validation.

## Firmware compatibility

Compatible device firmware is maintained in a separate repository. Its public URL must be inserted here after the repository owner confirms it; no URL is guessed in this candidate. The required desktop-side wire contract is in [docs/PROTOCOL.md](docs/PROTOCOL.md).

## Hardware validation

Application data is stored below the operating system's per-user application-data directory; the repository does not include user data, test runs, credentials, firmware, or hardware dumps. Serial framing details needed for interoperability are documented in [docs/PROTOCOL.md](docs/PROTOCOL.md).

Do not rely on this alpha build for safety-critical decisions. Confirm the selected serial port, test without energetic devices first, and validate all state transitions and outputs against the intended hardware revision.

## Documentation

- [Serial protocol](docs/PROTOCOL.md)
- [Release notes](docs/releases/v0.0.1-alpha.1.md)

## Contributing

Bug reports should include the operating system, CPU architecture, .NET version, application version, hardware revision, and sanitized reproduction steps. Never attach credentials, personal data, full machine paths, private firmware, or unredacted test exports.

Run the Release build, tests, and smoke test before submitting a change. Protocol changes should include deterministic framing or session tests.

## License

This project is licensed under the [MIT License](LICENSE).
