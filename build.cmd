@echo off
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /platform:x64 /out:VaderLight.exe src\App.cs src\Game.cs src\Pad.cs || exit /b 1
"%CSC%" /nologo /platform:x64 /target:winexe /out:VaderLightWatch.exe src\Watch.cs || exit /b 1
echo Build OK
