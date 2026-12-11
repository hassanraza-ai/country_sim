#!/usr/bin/env bash
set -euo pipefail

cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.."
dotnet test tests/Sovereign.Core.Tests.csproj -c Release -m:1 --disable-build-servers
dotnet build tools/mod-check/Sovereign.ModCheck.csproj -c Release -m:1 --disable-build-servers
dotnet tools/mod-check/bin/Release/net8.0/Sovereign.ModCheck.dll data/mods/example-port-repairs.json
dotnet build game/Sovereign.Game.sln -c Debug -m:1 --disable-build-servers
