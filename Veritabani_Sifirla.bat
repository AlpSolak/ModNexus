@echo off
chcp 65001 >nul
title ModNexus - Veritabani Sifirlama
echo ============================================================
echo   ModNexus Veritabani Sifirlama ve Ornek Veri Yukleme
echo ============================================================
echo.
cd /d "%~dp0WebUygulamasi"
dotnet run -- --db-sifirla
echo.
if %errorlevel% neq 0 (
    echo [HATA] Islem basarisiz oldu. PostgreSQL servisini ve appsettings.json ayarlarini kontrol edin.
) else (
    echo [TAMAM] Veritabani basariyla sifirlandi!
)
pause
