@echo off
echo Instalando o uv (ferramenta do Blender MCP)...
winget install --id=astral-sh.uv -e --accept-package-agreements --accept-source-agreements
echo.
echo ===== Versao do uv =====
where uv >nul 2>nul && (uv --version) || (
  if exist "%LOCALAPPDATA%\Microsoft\WinGet\Links\uv.exe" (
    "%LOCALAPPDATA%\Microsoft\WinGet\Links\uv.exe" --version
  ) else if exist "%USERPROFILE%\.local\bin\uv.exe" (
    "%USERPROFILE%\.local\bin\uv.exe" --version
  ) else (
    echo uv nao encontrado ainda. Feche esta janela e me avise.
  )
)
echo.
pause
