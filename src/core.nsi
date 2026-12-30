Unicode true
!include "FileFunc.nsh"
!include "LogicLib.nsh"
Name "Nexus Gaming Edition 0.16.1"
OutFile "Core.exe"
RequestExecutionLevel user
SilentInstall silent
InstallDir "$LOCALAPPDATA\Programs\Nexus Gaming Edition"
Icon "Nexus.ico"
UninstallIcon "Nexus.ico"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\NexusPreview"
!define RUN "Software\Microsoft\Windows\CurrentVersion\Run"
!include "MUI2.nsh"
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Russian"
Section
 SetErrorLevel 1
 SetOutPath "$INSTDIR"
 SetOverwrite on
 File "Nexus Gaming Edition 0.16.1.exe"
 File "LICENSE.txt"
 File "PresentMon.exe"
 File "PresentMon-LICENSE.txt"
 WriteUninstaller "$INSTDIR\Uninstall.exe"
 CreateShortcut "$SMPROGRAMS\Nexus Gaming Edition 0.16.1.lnk" "$INSTDIR\Nexus Gaming Edition 0.16.1.exe"
 WriteRegStr HKCU "${KEY}" "DisplayName" "Nexus Gaming Edition 0.16.1"
 WriteRegStr HKCU "${KEY}" "DisplayVersion" "0.16.1"
 WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\Nexus Gaming Edition 0.16.1.exe"
 WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
 IfErrors failed
 ${GetParameters} $0
 ClearErrors
 ${GetOptions} $0 "/desktop" $1
 ${IfNot} ${Errors}
 CreateShortcut "$DESKTOP\Nexus Gaming Edition 0.16.1.lnk" "$INSTDIR\Nexus Gaming Edition 0.16.1.exe"
 IfErrors failed
 ${Else}
 Delete "$DESKTOP\Nexus Gaming Edition 0.16.1.lnk"
 ${EndIf}
 ClearErrors
 ${GetOptions} $0 "/startup" $1
 ${IfNot} ${Errors}
 WriteRegStr HKCU "${RUN}" "NexusPreview" '"$INSTDIR\Nexus Gaming Edition 0.16.1.exe" --tray'
 IfErrors failed
 ${Else}
 DeleteRegValue HKCU "${RUN}" "NexusPreview"
 ${EndIf}
 Delete "$DESKTOP\Nexus Preview.lnk"
 Delete "$SMPROGRAMS\Nexus Preview.lnk"
 Delete "$INSTDIR\NexusOptimizer.exe"
 SetErrorLevel 0
 failed:
SectionEnd
Section "Uninstall"
 Delete "$INSTDIR\Nexus Gaming Edition 0.16.1.exe"
 IfErrors 0 +3
 MessageBox MB_OK "Закройте Nexus и повторите удаление."
 Abort
 Delete "$INSTDIR\LICENSE.txt"
 Delete "$INSTDIR\PresentMon.exe"
 Delete "$INSTDIR\PresentMon-LICENSE.txt"
 Delete "$INSTDIR\Uninstall.exe"
 Delete "$DESKTOP\Nexus Gaming Edition 0.16.1.lnk"
 Delete "$SMPROGRAMS\Nexus Gaming Edition 0.16.1.lnk"
 DeleteRegKey HKCU "${KEY}"
 DeleteRegValue HKCU "${RUN}" "NexusPreview"
 RMDir "$INSTDIR"
SectionEnd
