@echo off
setlocal
cd /d "%~dp0"
title messengur - diagnostyka Win+W
set "report=%TEMP%\messengur-widget.txt"
:check
echo messengur - Win+W > "%report%"
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $p=Get-AppxPackage -Name AndreiAlCohole.MessengurWidget; $hostPkg=Get-AppxPackage MicrosoftWindows.Client.WebExperience; $dev=Get-ItemPropertyValue 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' AllowDevelopmentWithoutDevLicense -ErrorAction SilentlyContinue; 'Windows build: '+[Environment]::OSVersion.Version.Build; 'Tryb dewelopera (rejestr): '+$(if($dev -eq 1){'wlaczony'}else{'wylaczony lub niepotwierdzony'}); 'Web Experience Pack: '+$(if($hostPkg){$hostPkg.Version.ToString()+' / '+$hostPkg.Status}else{'brak'}); 'Windows App Runtime 1.6 x64: '+[bool](Get-AppxPackage Microsoft.WindowsAppRuntime.1.6 | Where-Object Architecture -eq 'X64'); if(!$p){'BRAK PAKIETU - uruchom widget\install.cmd po wlaczeniu trybu dewelopera.';exit 2}; 'Pakiet: '+$p.Version+' / '+$p.Status; $dir=$p.InstallLocation; $xml=Get-AppxPackageManifest -Package $p.PackageFullName; $ext=$xml.SelectSingleNode('//*[local-name()=''AppExtension'' and @Name=''com.microsoft.windows.widgets'']'); if(!$ext){'BRAK ROZSZERZENIA com.microsoft.windows.widgets';exit 3}; 'Rozszerzenie: '+$ext.Id; $defs=@($ext.SelectNodes('.//*[local-name()=''Definition'']')); 'Definicje: '+($defs.Id -join ', '); $bad=($defs.Id -notcontains 'MessengurOpen' -or $defs.Id -notcontains 'MessengurChat'); $files=@('MessengurWidget.exe','MessengurWidget.dll','Microsoft.Windows.Widgets.Projection.dll','WinRT.Runtime.dll')+@($ext.SelectNodes('.//*[@Path]') | ForEach-Object {$_.GetAttribute('Path')}); foreach($file in $files){if(!(Test-Path -LiteralPath (Join-Path $dir $file) -PathType Leaf)){'BRAK PLIKU: '+$file;$bad=$true}}; if($bad){'Niepelna instalacja. Rozpakuj ponownie cala paczke.';exit 4}; 'Pliki i definicje: OK'; if($p.Status -ne 'Ok'){exit 5}; if($dev -ne 1){'Sprawdz ustawienie Tryb dewelopera w Windows.'}; exit 0" >> "%report%" 2>&1
set "state=%errorlevel%"
powershell.exe -NoProfile -Command "$p=Get-AppxPackage -Name AndreiAlCohole.MessengurWidget; if($p){$file=Join-Path $env:LOCALAPPDATA ('Packages\'+$p.PackageFamilyName+'\LocalState\widget.log'); if(Test-Path -LiteralPath $file){'Dziennik widzetu:';Get-Content -LiteralPath $file -Tail 12}else{'Brak dziennika 1.4.3. Sprawdz wersje pakietu i uruchom widzet.'}}" >> "%report%" 2>&1
powershell.exe -NoProfile -Command "$f=Join-Path $env:LOCALAPPDATA 'DeskChat\bridge.log'; if(Test-Path -LiteralPath $f){'Dziennik aplikacji:';Get-Content -LiteralPath $f -Tail 10}else{'Brak dziennika polaczenia. Uruchom messengur 1.4.3.'}" >> "%report%" 2>&1
type "%report%"
echo.
echo Raport: %%TEMP%%\messengur-widget.txt
if "%state%"=="2" goto missing
if not "%state%"=="0" goto end
echo.
choice /C TN /M "Ponowic rejestracje obecnego pakietu messengur dla tego konta?"
if errorlevel 2 goto refresh
if not errorlevel 1 goto end
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop';$p=Get-AppxPackage -Name AndreiAlCohole.MessengurWidget; if(!$p){exit 1}; try{Add-AppxPackage -Register (Join-Path $p.InstallLocation 'AppxManifest.xml') -ErrorAction Stop; 'Ponowna rejestracja: OK'}catch{'Blad rejestracji: '+$_.Exception.Message;exit 1}" >> "%report%" 2>&1
set "rc=%errorlevel%"
type "%report%"
if not "%rc%"=="0" goto end
:refresh
echo Zamknij panel Win+W. Odswiezenie zamknie proces Widzetow w tej sesji.
choice /C TN /M "Odswiezyc panel widzetow Windows?"
if errorlevel 2 goto end
if not errorlevel 1 goto end
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $w=Get-AppxPackage MicrosoftWindows.Client.WebExperience; if(!$w){'Brak Windows Web Experience Pack';exit 1}; $session=(Get-Process -Id $PID).SessionId; $list=@(Get-Process -Name Widgets,WidgetBoard -ErrorAction SilentlyContinue | Where-Object {$_.SessionId -eq $session -and $_.Path -and $_.Path.StartsWith(($w.InstallLocation+'\'),[StringComparison]::OrdinalIgnoreCase)}); if(!$list.Count){'Nie znaleziono aktywnego panelu. Wyloguj sie i zaloguj ponownie.'}else{$list | Stop-Process -ErrorAction Stop; 'Panel zamkniety. Nacisnij Win+W i wybierz Dodaj widzet.'}" 
goto end
:missing
if not exist "install.cmd" goto end
if not exist "package\AppxManifest.xml" goto end
choice /C TN /M "Uruchomic instalator z tego folderu?"
if errorlevel 2 goto end
if not errorlevel 1 goto end
call install.cmd
if not errorlevel 1 goto check
:end
echo.
echo Jesli widzetu nadal brak, przeslij zrzut tego okna lub raport.
pause
