@echo off
chcp 65001 >nul
title Kantin - Durdur
cd /d "%~dp0"

echo.
echo  Kantin durduruluyor...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\durdur.ps1"

echo.
echo  Bitti. Pencereler kapandiysa sistem kapali.
pause
