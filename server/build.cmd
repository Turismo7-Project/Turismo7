@echo off
rem Builds Turismo7Server.exe with the C# compiler that ships with Windows' .NET Framework 4.x.
rem Usage: build.cmd [output folder]
setlocal
set OUT=%~1
if "%OUT%"=="" set OUT=%~dp0
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /target:exe /platform:x64 /optimize+ /win32icon:"%~dp0..\assets\turismo7\turismo7.ico" /out:"%OUT%\Turismo7Server.exe" ^
    /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll ^
    "%~dp0Turismo7Server.cs" "%~dp0LanHost.cs" "%~dp0..\LanWire.cs" "%~dp0Gt7.cs"
