@echo off
setlocal
cd /d "%~dp0"
if not exist "..\messengur.exe" goto fail
if not exist "package\MessengurWidget.exe" (
  dotnet publish MessengurWidget.csproj -c Release -o package
  if errorlevel 1 goto fail
)
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; if(-not (Get-AppxPackage Microsoft.WindowsAppRuntime.1.6 | Where-Object Architecture -eq 'X64')){throw 'Install Windows App Runtime 1.6 x64 first.'}; if(-not (dotnet --list-runtimes | Select-String 'Microsoft.NETCore.App 8\.')){throw 'Install .NET 8 x64 first.'}; Add-AppxPackage -Register (Resolve-Path '.\package\AppxManifest.xml').Path; Get-AppxPackage AndreiAlCohole.MessengurWidget | Format-List Name,Status"
if errorlevel 1 goto fail
echo Win+W - select Add widgets - messengur
pause
exit /b 0
:fail
echo Registration failed. See README.md for requirements.
pause
exit /b 1
