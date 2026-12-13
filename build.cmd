@echo off
rem Builds dist\MyCursor.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
rem No SDK, no Visual Studio, no downloads.
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Cannot find csc.exe. This needs the .NET Framework 4.x that comes with Windows 10 and 11.
  exit /b 1
)
cd /d "%~dp0"
if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /warn:4 /warnaserror- ^
  /win32manifest:src\app.manifest ^
  /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll ^
  /out:dist\MyCursor.exe src\*.cs
if errorlevel 1 exit /b 1
echo Built dist\MyCursor.exe
