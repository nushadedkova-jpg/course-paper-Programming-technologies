#!/usr/bin/env bash
# Запуск Nexus Keeper (Linux / macOS / Git Bash)
cd "$(dirname "$0")" || exit 1
if [ ! -f NexusKeeper.sln ] && [ ! -f NexusKeeper.slnx ]; then
  dotnet new sln -n NexusKeeper --format sln >/dev/null 2>&1 || dotnet new sln -n NexusKeeper >/dev/null
  dotnet sln add NexusKeeper.Models/NexusKeeper.Models.csproj NexusKeeper.Data/NexusKeeper.Data.csproj \
    NexusKeeper.Core/NexusKeeper.Core.csproj NexusKeeper.ConsoleApp/NexusKeeper.ConsoleApp.csproj \
    NexusKeeper.Tests/NexusKeeper.Tests.csproj >/dev/null
fi
dotnet run --project NexusKeeper.ConsoleApp
