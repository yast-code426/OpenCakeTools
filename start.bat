@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion
cd /d "%~dp0"

set "PY="
where py >nul 2>nul && set "PY=py -3"
if not defined PY (
    where python >nul 2>nul && set "PY=python"
)
if not defined PY (
    echo.
    echo 没有找到 Python。请先安装 Python 3.9 或更高版本：
    echo   https://www.python.org/downloads/
    echo 安装时记得勾选 "Add python.exe to PATH"。
    echo.
    pause
    exit /b 1
)

echo 正在启动 OpenCakeTools（Python 后端）...
%PY% "backend\app.py" %*
if errorlevel 1 (
    echo.
    echo 启动失败，请把上面的错误信息发出来。
    pause
)
endlocal
