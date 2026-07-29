@echo off
chcp 65001 >nul
title Kantin - Durdur
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\durdur.ps1"
echo.
echo Bitti. Sistem kapali.
timeout /t 3 /nobreak >nul
