@echo off
setlocal
pushd "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (echo .NET Framework 4 compiler missing. & popd & exit /b 1)
set "OPTIONS=/nologo /optimize+ /warn:4 /warnaserror+ /codepage:65001 /r:System.Drawing.dll /r:System.Windows.Forms.dll"
"%CSC%" %OPTIONS% /out:MakeIcon.exe MakeIcon.cs Artwork.cs || goto failed
MakeIcon.exe || goto failed
"%CSC%" %OPTIONS% /target:winexe /platform:anycpu /out:"Screen Off.exe" /win32icon:ScreenOff.ico /win32manifest:ScreenOff.manifest /resource:LICENSE,ScreenOff.MIT.txt App.cs Windows.cs Panel.cs Artwork.cs || goto failed
echo Built Screen Off.exe
popd
exit /b 0
:failed
popd
exit /b 1
