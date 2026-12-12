@echo off
setlocal
REM Build the embedded original WinForms application, then the native mirror.
REM Produces mirror.exe as a GUI app (no console window), with a custom file icon.
pushd "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File build-borderless.ps1
if errorlevel 1 exit /b 1
windres app.rc -O coff -o app.res
if errorlevel 1 exit /b 1
g++ -static -std=c++17 -O2 -municode -mwindows mirror.cpp config_gui.cpp borderless_host.cpp app.res -o mirror.exe -ld3d11 -ldxgi -ld3dcompiler -lgdi32 -ldwmapi -luuid -lole32 -lcomdlg32 -lwinmm -lcomctl32 -luxtheme -ladvapi32
set "mirror_build_status=%ERRORLEVEL%"
if "%mirror_build_status%"=="0" (echo BUILD OK -^> mirror.exe) else (echo BUILD FAILED)
popd
pause
exit /b %mirror_build_status%
