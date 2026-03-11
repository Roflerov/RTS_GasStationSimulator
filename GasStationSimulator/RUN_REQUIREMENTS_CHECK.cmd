@echo off
setlocal

set SCRIPT_DIR=%~dp0
powershell -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT_DIR%CHECK_REQUIREMENTS.ps1"

echo.
if %ERRORLEVEL% NEQ 0 (
    echo Обнаружены критичные проблемы. Смотрите отчет requirements_report_*.txt
) else (
    echo Проверка завершена. Критичных проблем не найдено.
)

echo Нажмите любую клавишу для выхода...
pause >nul
