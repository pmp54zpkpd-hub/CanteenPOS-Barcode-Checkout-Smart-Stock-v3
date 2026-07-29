@echo off
chcp 65001 >nul
title Kantin - Baslat
cd /d "%~dp0"
if not exist "%~dp0scripts\baslat.ps1" (
  echo HATA: scripts\baslat.ps1 bulunamadi.
  echo Klasor: %cd%
  pause
  exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\baslat.ps1"
if errorlevel 1 (
  echo.
  echo Baslatma hatasi. Yukaridaki mesaja bak.
  pause
)
