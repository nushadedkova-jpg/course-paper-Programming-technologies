@echo off
chcp 65001 >nul
cd /d "%~dp0"
rem Собирает один автономный файл publish\NexusKeeper.exe (установленный .NET не нужен)
dotnet publish NexusKeeper.ConsoleApp -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
echo.
echo Готово: publish\NexusKeeper.exe
pause
