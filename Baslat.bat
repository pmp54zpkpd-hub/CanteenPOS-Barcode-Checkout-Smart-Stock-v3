@echo off
chcp 65001 >nul
title Kantin - Baslat
cd /d "%~dp0"

echo.
echo  Kantin sistemi baslatiliyor...
echo  Iki siyah pencereyi KAPATMA - sistem orada calisir.
echo  Cursor acik olmak ZORUNDA DEGIL.
echo.

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\durdur.ps1" >nul 2>&1

start "Kantin API" cmd /k "cd /d %~dp0src\KantinOtomasyon.API && echo === KANTIN API (5027) === && dotnet run --launch-profile http"

timeout /t 4 /nobreak >nul

start "Kantin Web" cmd /k "cd /d %~dp0src\KantinOtomasyon.Web && set ASPNETCORE_ENVIRONMENT=Development&& echo === KANTIN WEB (5011 / 7159) === && dotnet run --no-launch-profile"

echo.
echo  12 sn bekleniyor...
timeout /t 12 /nobreak >nul

start "" "http://localhost:5011/Pos"

echo.
echo  Hazir.
echo  PC:      http://localhost:5011/Pos
echo  Durdurmak icin: Durdur.bat  (cift tikla)
echo.
pause
