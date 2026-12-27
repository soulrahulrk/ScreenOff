@echo off
setlocal
pushd "%~dp0"
if not exist "Screen Off.exe" call build.cmd
if errorlevel 1 goto failed
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /warnaserror+ /codepage:65001 /target:exe /main:ScreenOff.Checks /out:Checks.exe /win32manifest:ScreenOff.manifest /win32icon:ScreenOff.ico App.cs Windows.cs Panel.cs Artwork.cs Checks.cs || goto failed
Checks.exe || goto failed
Checks.exe swatch || goto failed
popd
exit /b 0
:failed
popd
exit /b 1
