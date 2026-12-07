@echo off
chcp 65001 >nul
cd /d "%~dp0"
title Nexus Keeper

rem Если файла решения нет (например, архив только что распакован) - создаём его
if not exist NexusKeeper.sln if not exist NexusKeeper.slnx (
  dotnet new sln -n NexusKeeper --format sln >nul 2>nul
  if errorlevel 1 dotnet new sln -n NexusKeeper >nul
  dotnet sln add NexusKeeper.Models/NexusKeeper.Models.csproj NexusKeeper.Data/NexusKeeper.Data.csproj NexusKeeper.Core/NexusKeeper.Core.csproj NexusKeeper.ConsoleApp/NexusKeeper.ConsoleApp.csproj NexusKeeper.Tests/NexusKeeper.Tests.csproj >nul
)

dotnet run --project NexusKeeper.ConsoleApp
pause
