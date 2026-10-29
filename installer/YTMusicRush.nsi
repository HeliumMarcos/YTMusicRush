Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
Name "YTMusicRush"
OutFile "${PROJECT_DIR}\artifacts\release\YTMusicRush-1.3.5-win-x64-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\YTMusicRush"
RequestExecutionLevel user
; Compress files independently: the bundled tools make a very large solid block.
SetCompressor zlib
SetDatablockOptimize on
BrandingText "YTMusicRush · Seu som, no seu ritmo."
VIProductVersion "1.3.5.0"
VIAddVersionKey /LANG=1046 "ProductName" "YTMusicRush"
VIAddVersionKey /LANG=1046 "FileDescription" "Instalador do YTMusicRush"
VIAddVersionKey /LANG=1046 "FileVersion" "1.3.5"
VIAddVersionKey /LANG=1046 "LegalCopyright" "Copyright © 2026 HeliumMarcos"
!define MUI_ICON "${PROJECT_DIR}\assets\icon.ico"
!define MUI_UNICON "${PROJECT_DIR}\assets\icon.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Bem-vindo ao YTMusicRush"
!define MUI_WELCOMEPAGE_TEXT "Suas músicas favoritas, sempre com você.$\r$\n$\r$\nEste instalador inclui o aplicativo, o runtime .NET e todas as ferramentas de áudio. Você não precisa instalar dependências separadamente.$\r$\n$\r$\nSua coleção e suas preferências são preservadas ao atualizar."
!define MUI_FINISHPAGE_RUN "$INSTDIR\YTMusicRush.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Abrir YTMusicRush"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "${PROJECT_DIR}\LICENSE"
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "PortugueseBR"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Este instalador requer Windows de 64 bits."
    Abort
  ${EndIf}
  SetShellVarContext current
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\YTMusicRush.Desktop") p.r0'
  StrCmp $0 0 ready
  System::Call 'kernel32::CloseHandle(p r0)'
  MessageBox MB_ICONEXCLAMATION "Feche o YTMusicRush antes de instalar ou atualizar."
  Abort
  ready:
FunctionEnd

Section "YTMusicRush (obrigatório)" MainSection
  SectionIn RO
  SetOutPath "$INSTDIR"
  File /r "${PUBLISH_DIR}\*"
  WriteRegStr HKCU "Software\Google\Chrome\NativeMessagingHosts\com.ytmusicrush.bridge" "" "$INSTDIR\com.ytmusicrush.bridge.json"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateDirectory "$SMPROGRAMS\YTMusicRush"
  ; Keep the existing shell link and its identity so Start pins survive updates.
  IfFileExists "$SMPROGRAMS\YTMusicRush\YTMusicRush.lnk" start_link_exists
  CreateShortcut "$SMPROGRAMS\YTMusicRush\YTMusicRush.lnk" "$INSTDIR\YTMusicRush.exe"
  start_link_exists:
  IfFileExists "$SMPROGRAMS\YTMusicRush\Desinstalar YTMusicRush.lnk" uninstall_link_exists
  CreateShortcut "$SMPROGRAMS\YTMusicRush\Desinstalar YTMusicRush.lnk" "$INSTDIR\Uninstall.exe"
  uninstall_link_exists:
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "DisplayName" "YTMusicRush"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "DisplayVersion" "1.3.5"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "Publisher" "HeliumMarcos"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "QuietUninstallString" '$\"$INSTDIR\Uninstall.exe$\" /S'
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "DisplayIcon" "$INSTDIR\YTMusicRush.exe"
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "NoRepair" 1
SectionEnd

Section /o "Atalho na área de trabalho" DesktopSection
  IfFileExists "$DESKTOP\YTMusicRush.lnk" desktop_link_exists
  CreateShortcut "$DESKTOP\YTMusicRush.lnk" "$INSTDIR\YTMusicRush.exe"
  desktop_link_exists:
SectionEnd

Function un.onInit
  SetShellVarContext current
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\YTMusicRush.Desktop") p.r0'
  StrCmp $0 0 ready
  System::Call 'kernel32::CloseHandle(p r0)'
  MessageBox MB_ICONEXCLAMATION "Feche o YTMusicRush antes de desinstalar."
  Abort
  ready:
FunctionEnd

Section "Uninstall"
  ; A pasta de instalação é fixa. A pasta de músicas e os dados de usuário nunca são removidos.
  StrCmp $INSTDIR "$LOCALAPPDATA\Programs\YTMusicRush" safe_path
  MessageBox MB_ICONSTOP "Pasta de instalação inesperada. A desinstalação foi interrompida."
  Abort
  safe_path:
  Delete "$DESKTOP\YTMusicRush.lnk"
  Delete "$SMPROGRAMS\YTMusicRush\YTMusicRush.lnk"
  Delete "$SMPROGRAMS\YTMusicRush\Desinstalar YTMusicRush.lnk"
  RMDir "$SMPROGRAMS\YTMusicRush"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush"
  DeleteRegKey HKCU "Software\Google\Chrome\NativeMessagingHosts\com.ytmusicrush.bridge"
  RMDir /r "$INSTDIR"
SectionEnd
