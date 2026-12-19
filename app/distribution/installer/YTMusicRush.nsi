Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"
!include "WinMessages.nsh"
!include "LogicLib.nsh"
Var InstallerMutex
Var RestartApp
Name "YTMusicRush"
OutFile "${PROJECT_DIR}\artifacts\release\YTMusicRush-${APP_VERSION}-win-x64-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\YTMusicRush"
RequestExecutionLevel user
; Compress files independently: the bundled tools make a very large solid block.
SetCompressor zlib
SetDatablockOptimize on
BrandingText "YTMusicRush · Seu som, no seu ritmo."
VIProductVersion "${APP_VERSION}.0"
VIAddVersionKey /LANG=1046 "ProductName" "YTMusicRush"
VIAddVersionKey /LANG=1046 "FileDescription" "Instalador do YTMusicRush"
VIAddVersionKey /LANG=1046 "FileVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=1046 "LegalCopyright" "Copyright © 2026 HeliumMarcos"
!define MUI_ICON "${PROJECT_DIR}\app\distribution\assets\icon.ico"
!define MUI_UNICON "${PROJECT_DIR}\app\distribution\assets\icon.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Bem-vindo ao YTMusicRush"
!define MUI_WELCOMEPAGE_TEXT "Suas músicas favoritas, sempre com você.$\r$\n$\r$\nEste instalador inclui o aplicativo, o runtime .NET e todas as ferramentas de áudio. Você não precisa instalar dependências separadamente.$\r$\n$\r$\nSua coleção e suas preferências são preservadas ao atualizar."
!define MUI_FINISHPAGE_RUN "$INSTDIR\YTMusicRush.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Abrir YTMusicRush"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "${PROJECT_DIR}\app\LICENSE"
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
  System::Call 'kernel32::CreateMutexW(p 0, i 0, w "Local\YTMusicRush.Installer") p.s'
  Pop $InstallerMutex
  System::Call 'kernel32::GetLastError() i.r0'
  StrCmp $0 183 0 +3
  MessageBox MB_ICONEXCLAMATION "Outro instalador do YTMusicRush já está em execução." /SD IDOK
  Abort
  StrCpy $RestartApp 0
  ${GetParameters} $0
  ${GetOptions} $0 "/RESTART" $1
  IfErrors +2 0
  StrCpy $RestartApp 1
  Call CloseApplication
FunctionEnd

Function CloseApplication
  StrCpy $7 0
  check_running:
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\YTMusicRush.Desktop") p.r0'
  StrCmp $0 0 app_closed
  System::Call 'kernel32::CloseHandle(p r0)'
  FindWindow $1 "" "YTMusicRush"
  StrCmp $1 0 wait_window
  System::Call 'user32::GetWindowThreadProcessId(p r1, *i .r2)'
  System::Call 'kernel32::OpenProcess(i 0x101001, i 0, i r2) p.r3'
  StrCmp $3 0 close_failed
  StrCpy $5 ${NSIS_MAX_STRLEN}
  System::Call 'kernel32::QueryFullProcessImageNameW(p r3, i 0, t .r4, *i r5) i.r6'
  StrCmp $6 0 close_handle_failed
  StrCmp $4 "$INSTDIR\YTMusicRush.exe" 0 close_handle_failed
  StrCpy $RestartApp 1
  ; WM_CLOSE invokes the application's durable queue shutdown, including older versions.
  SendMessage $1 ${WM_CLOSE} 0 0 /TIMEOUT=3000
  System::Call 'kernel32::WaitForSingleObject(p r3, i 15000) i.r0'
  StrCmp $0 0 release_process
  ; Only the process whose executable matched this installation may be terminated.
  System::Call 'kernel32::TerminateProcess(p r3, i 0) i.r0'
  StrCmp $0 0 close_handle_failed
  System::Call 'kernel32::WaitForSingleObject(p r3, i 5000) i.r0'
  StrCmp $0 0 0 close_handle_failed
  release_process:
  System::Call 'kernel32::CloseHandle(p r3)'
  Goto app_closed
  wait_window:
  IntOp $7 $7 + 1
  IntCmp $7 30 close_failed
  Sleep 100
  Goto check_running
  close_handle_failed:
  System::Call 'kernel32::CloseHandle(p r3)'
  close_failed:
  MessageBox MB_ICONSTOP "Não foi possível fechar esta instalação do YTMusicRush. Feche o aplicativo e tente novamente. Nenhum outro programa será encerrado." /SD IDOK
  SetErrorLevel 2
  Abort
  app_closed:
FunctionEnd

Function .onInstSuccess
  StrCmp $RestartApp 1 0 done
  Exec '"$INSTDIR\YTMusicRush.exe"'
  done:
FunctionEnd

Section "YTMusicRush (obrigatório)" MainSection
  SectionIn RO
  SetOutPath "$INSTDIR"
  ClearErrors
  File /r /x update-state.json "${PUBLISH_DIR}\*"
  IfErrors 0 +2
  Abort "Não foi possível copiar todos os arquivos. Feche o aplicativo e tente novamente."
  ClearErrors
  WriteRegStr HKCU "Software\Google\Chrome\NativeMessagingHosts\com.ytmusicrush.bridge" "" "$INSTDIR\com.ytmusicrush.bridge.json"
  IfErrors 0 +2
  Abort "Não foi possível registrar o conector do Chrome neste perfil do Windows."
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
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "Publisher" "HeliumMarcos"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "QuietUninstallString" '$\"$INSTDIR\Uninstall.exe$\" /S'
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "DisplayIcon" "$INSTDIR\YTMusicRush.exe"
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush" "NoRepair" 1
  ; Commit the local extension version only after every payload file has been copied.
  SetOutPath "$INSTDIR\ChromeExtension"
  File "${PUBLISH_DIR}\ChromeExtension\update-state.json"
  SetOutPath "$INSTDIR"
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
