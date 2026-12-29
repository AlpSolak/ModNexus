@echo off
chcp 65001 >nul
title ModNexus Web Uygulamasi
echo ============================================================
echo   ModNexus baslatiliyor... (http://localhost:5000)
echo   Kapatmak icin Ctrl+C tuslarina basin.
echo ============================================================
echo.
cd /d "%~dp0WebUygulamasi"
dotnet run
pause
