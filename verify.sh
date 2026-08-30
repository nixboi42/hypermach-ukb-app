#!/usr/bin/env bash
set -euo pipefail
root_dir="$(cd "$(dirname "$0")" && pwd)"
cd "$root_dir"
dotnet --info
dotnet restore CrossPlatformUkb.sln
dotnet build CrossPlatformUkb.sln -c Release --no-restore
dotnet test CrossPlatformUkb.sln -c Release --no-build
dotnet run --project src/Ukb.App/Ukb.App.csproj -c Release --no-build -- --smoke-test
for rid in osx-arm64 osx-x64 linux-arm64 linux-x64; do
  dotnet publish src/Ukb.App/Ukb.App.csproj -c Release -r "$rid" --self-contained true -o "artifacts/$rid"
done
