@echo off
powershell.exe -NoProfile -Command "Get-AppxPackage -Name AndreiAlCohole.MessengurWidget | Remove-AppxPackage -ErrorAction Stop"
pause
