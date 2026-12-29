@echo off
setlocal
cd /d "%~dp0"
if not exist "..\messengur.exe" (
  echo Rozpakuj cale archiwum, zachowujac folder widget obok messengur.exe.
  goto fail
)
if not exist "package\AppxManifest.xml" goto fail
if not exist "package\MessengurWidget.exe" (
  dotnet publish MessengurWidget.csproj -c Release -o package
  if errorlevel 1 goto fail
)
:register
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; if(-not (Get-AppxPackage Microsoft.WindowsAppRuntime.1.6 | Where-Object Architecture -eq 'X64')){throw 'Zainstaluj Windows App Runtime 1.6 x64.'}; if(-not (dotnet --list-runtimes | Select-String 'Microsoft.NETCore.App 8\.')){throw 'Zainstaluj .NET 8 x64.'}; try {Add-AppxPackage -Register (Resolve-Path '.\package\AppxManifest.xml').Path -ErrorAction Stop} catch {if($_.Exception.HResult -eq -2147009281 -or $_.Exception.Message -match '80073CFF'){exit 42}; throw}; $pkg=Get-AppxPackage -Name AndreiAlCohole.MessengurWidget; if(-not $pkg -or $pkg.Status -ne 'Ok'){throw 'Nie potwierdzono rejestracji widzetu.'}; $pkg | Format-List Name,Version,Status"
if "%errorlevel%"=="42" goto devmode
if errorlevel 1 goto fail
echo Zarejestrowano widzet. Nacisnij Win+W i dodaj messengur.
pause
exit /b 0
:devmode
echo 0x80073CFF - Windows blokuje rejestracje niepodpisanego widzetu.
echo Ten dodatek wymaga trybu dewelopera. Sam komunikator dziala bez niego.
echo Na komputerze zarzadzanym przez organizacje skontaktuj sie z administratorem.
choice /C TN /M "Otworzyc ustawienia Windows bez zmiany konfiguracji?"
if errorlevel 2 exit /b 42
if not errorlevel 1 exit /b 42
start "" "ms-settings:developers"
echo Jesli chcesz korzystac z dodatku, wlacz Tryb dewelopera i wroc tutaj.
choice /C TN /M "Ponowic rejestracje?"
if errorlevel 2 exit /b 42
if errorlevel 1 goto register
exit /b 42
:fail
echo Nie zarejestrowano widzetu. Sprawdz komunikat powyzej oraz README.md.
pause
exit /b 1
