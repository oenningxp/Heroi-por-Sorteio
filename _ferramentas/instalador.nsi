; Instalador do Herói por Sorteio (NSIS 3).
; Uso, na raiz do projeto, depois de gerar a build do Windows:
;   makensis -INPUTCHARSET UTF8 _ferramentas/instalador.nsi
Unicode true
!define VERSAO "1.0-alpha"
!define NOME "Herói por Sorteio"
!define PASTA "HeroiPorSorteio"
!define CHAVE "Software\Microsoft\Windows\CurrentVersion\Uninstall\${PASTA}"
!include "MUI2.nsh"

Name "${NOME} ${VERSAO}"
OutFile "../Builds/Instalador/HeroiPorSorteio_${VERSAO}_Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\${PASTA}"
RequestExecutionLevel user
SetCompressor zlib   ; lzma fica menor, mas demora muito mais

!define MUI_ICON "jogo.ico"
!define MUI_UNICON "jogo.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\HeroiPorSorteio.exe"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "PortugueseBR"

Section
  SetOutPath "$INSTDIR"
  File /r /x "*_BackUpThisFolder_ButDontShipItWithYourGame" /x "*_BurstDebugInformation_DoNotShip" "../Builds/Windows/*"
  WriteUninstaller "$INSTDIR\Desinstalar.exe"
  CreateShortcut "$SMPROGRAMS\${NOME}.lnk" "$INSTDIR\HeroiPorSorteio.exe"
  CreateShortcut "$DESKTOP\${NOME}.lnk" "$INSTDIR\HeroiPorSorteio.exe"
  WriteRegStr HKCU "${CHAVE}" "DisplayName" "${NOME}"
  WriteRegStr HKCU "${CHAVE}" "DisplayVersion" "${VERSAO}"
  WriteRegStr HKCU "${CHAVE}" "Publisher" "Everaldo Oenning"
  WriteRegStr HKCU "${CHAVE}" "DisplayIcon" "$INSTDIR\HeroiPorSorteio.exe"
  WriteRegStr HKCU "${CHAVE}" "UninstallString" '"$INSTDIR\Desinstalar.exe"'
SectionEnd

; apaga só o que o instalador colocou; os saves (AppData\LocalLow) ficam
Section "Uninstall"
  RMDir /r "$INSTDIR\HeroiPorSorteio_Data"
  RMDir /r "$INSTDIR\MonoBleedingEdge"
  RMDir /r "$INSTDIR\D3D12"
  Delete "$INSTDIR\HeroiPorSorteio.exe"
  Delete "$INSTDIR\UnityCrashHandler64.exe"
  Delete "$INSTDIR\UnityPlayer.dll"
  Delete "$INSTDIR\concrt140.dll"
  Delete "$INSTDIR\dstorage.dll"
  Delete "$INSTDIR\dstoragecore.dll"
  Delete "$INSTDIR\msvcp140*.dll"
  Delete "$INSTDIR\vcruntime140*.dll"
  Delete "$INSTDIR\Desinstalar.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\${NOME}.lnk"
  Delete "$DESKTOP\${NOME}.lnk"
  DeleteRegKey HKCU "${CHAVE}"
SectionEnd
