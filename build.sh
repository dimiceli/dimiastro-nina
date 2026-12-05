#!/bin/sh
# Build from WSL with the Windows .NET SDK (N.I.N.A. plugins are Windows/WPF). Debug builds are copied into
# %LOCALAPPDATA%\NINA\Plugins\3.0.0\dimiastro: close N.I.N.A. first (it locks the DLL), restart it after.
#   ./build.sh            Debug build + deploy
#   ./build.sh Release    Release build (no deploy)
#   ./build.sh test       unit tests
#   ./build.sh format     fix the formatting (CI checks it)
set -eu
run() { cmd.exe /c "set DOTNET_CLI_UI_LANGUAGE=en&& cd /d C:\\dev\\dimiastro-nina && $1" 2>&1 | grep -vE 'UNC|wsl.localhost|r.pertoire Windows|CMD.EXE|^\s*$'; }
case "${1:-Debug}" in
    test) run "dotnet test tests\\Dimiastro.Nina.Tests -nologo -v q" ;;
    format) run "dotnet format whitespace src\\Dimiastro.Nina\\Dimiastro.Nina.csproj && dotnet format whitespace tests\\Dimiastro.Nina.Tests\\Dimiastro.Nina.Tests.csproj" ;;
    *) run "dotnet build src\\Dimiastro.Nina\\Dimiastro.Nina.csproj -nologo -c ${1:-Debug} -v q" ;;
esac
