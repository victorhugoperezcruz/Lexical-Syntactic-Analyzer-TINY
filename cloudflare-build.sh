#!/usr/bin/env bash
set -euo pipefail

curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet"

export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"

dotnet --info
dotnet publish TinyAnalyzer.Web/TinyAnalyzer.Web.csproj -c Release -o output
