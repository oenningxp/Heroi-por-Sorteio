@echo off
set "UVX="
for /f "delims=" %%i in ('where uvx 2^>nul') do if not defined UVX set "UVX=%%i"
if not defined UVX if exist "%LOCALAPPDATA%\Microsoft\WinGet\Links\uvx.exe" set "UVX=%LOCALAPPDATA%\Microsoft\WinGet\Links\uvx.exe"
if not defined UVX for /d %%d in ("%LOCALAPPDATA%\Microsoft\WinGet\Packages\astral-sh.uv*") do if exist "%%d\uvx.exe" set "UVX=%%d\uvx.exe"
if not defined UVX if exist "%USERPROFILE%\.local\bin\uvx.exe" set "UVX=%USERPROFILE%\.local\bin\uvx.exe"
if not defined UVX (
  echo Nao achei o uvx. Reinicie o PC e rode este arquivo de novo.
  pause
  exit /b
)
echo ===== Caminho do uvx =====
echo %UVX%
echo.
echo Instalando o addon MCP for Blender...
"%UVX%" mcp-for-blender install-addon
echo.
echo ===== Fim =====
pause
