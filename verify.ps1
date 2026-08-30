$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
dotnet --info
dotnet restore CrossPlatformUkb.sln
dotnet build CrossPlatformUkb.sln -c Release --no-restore
dotnet test CrossPlatformUkb.sln -c Release --no-build
dotnet run --project src/Ukb.App/Ukb.App.csproj -c Release --no-build -- --smoke-test
foreach ($rid in @("win-x64", "win-arm64")) {
  dotnet publish src/Ukb.App/Ukb.App.csproj -c Release -r $rid --self-contained true -o "artifacts/$rid"
}
