@echo off
setlocal
set SLN=%~dp0SampSharp.UI.slnx
if "%~1"=="build" (dotnet build "%SLN%" -c Release & exit /b)
if "%~1"=="test" (dotnet test "%SLN%" -c Release & exit /b)
if "%~1"=="publish" (dotnet pack "%SLN%" -c Release & exit /b)
if "%~1"=="clean" (if exist "%~dp0build" rmdir /s /q "%~dp0build" & exit /b 0)
echo Usage: build.cmd build^|test^|publish^|clean
exit /b 1
