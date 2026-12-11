@echo off
set "UVX="
for /f "delims=" %%i in ('where uvx 2^>nul') do if not defined UVX set "UVX=%%i"
if not defined UVX if exist "%LOCALAPPDATA%\Microsoft\WinGet\Links\uvx.exe" set "UVX=%LOCALAPPDATA%\Microsoft\WinGet\Links\uvx.exe"
if not defined UVX for /d %%d in ("%LOCALAPPDATA%\Microsoft\WinGet\Packages\astral-sh.uv*") do if exist "%%d\uvx.exe" set "UVX=%%d\uvx.exe"
if not defined UVX if exist "%USERPROFILE%\.local\bin\uvx.exe" set "UVX=%USERPROFILE%\.local\bin\uvx.exe"
if not defined UVX set "UVX=NAO_ENCONTRADO"
> "%~dp0caminho_uvx.txt" echo %UVX%
