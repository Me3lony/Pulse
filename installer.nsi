Unicode True
!include "MUI2.nsh"
!include "x64.nsh"
Name "PULSE"
OutFile "out\PULSE-Setup-x64.exe"
InstallDir "$LOCALAPPDATA\Programs\PULSE"
RequestExecutionLevel user
SetCompressor /SOLID lzma
!define MUI_ICON "App\Pulse.ico"
!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\PULSE.exe"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Russian"
!define Key "Software\Microsoft\Windows\CurrentVersion\Uninstall\PULSE"
Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK "Windows x64 required."
    Abort
  ${EndIf}
FunctionEnd
Section
  SetOutPath "$INSTDIR"
  File /r "out\app\*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\PULSE.lnk" "$INSTDIR\PULSE.exe"
  WriteRegStr HKCU "${Key}" "DisplayName" "PULSE"
  WriteRegStr HKCU "${Key}" "DisplayVersion" "0.1.1-preview.1"
  WriteRegStr HKCU "${Key}" "DisplayIcon" "$INSTDIR\PULSE.exe"
  WriteRegStr HKCU "${Key}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
SectionEnd
Section "Uninstall"
  ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "PULSE"
  StrCmp $0 '"$INSTDIR\PULSE.exe"' 0 +2
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "PULSE"
  DeleteRegKey HKCU "${Key}"
  Delete "$SMPROGRAMS\PULSE.lnk"
  !include "out\remove.nsh"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
