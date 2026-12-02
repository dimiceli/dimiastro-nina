#!/bin/sh
# Build from WSL with the Windows .NET SDK (N.I.N.A. plugins are Windows/WPF). Debug builds are copied into
# %LOCALAPPDATA%\NINA\Plugins\3.0.0\dimiastro: close N.I.N.A. first (it locks the DLL), restart it after.
#   ./build.sh            Debug build + deploy
#   ./build.sh Release    Release build (no deploy)
set -eu
config=${1:-Debug}
cmd.exe /c "set DOTNET_CLI_UI_LANGUAGE=en&& cd /d C:\\dev\\dimiastro-nina && dotnet build src\\Dimiastro.Nina\\Dimiastro.Nina.csproj -nologo -c $config -v q" 2>&1 \
    | grep -vE 'UNC|wsl.localhost|r.pertoire Windows|CMD.EXE|^\s*$'
