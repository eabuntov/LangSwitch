@echo off
setlocal
if "%LANGSWITCH_BUILD_DIR%"=="" set LANGSWITCH_BUILD_DIR=dist\LangSwitch-Offline-2026.12.3
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo .NET Framework 4.8 compiler was not found. 1>&2
  exit /b 1
)
if not exist "%LANGSWITCH_BUILD_DIR%" mkdir "%LANGSWITCH_BUILD_DIR%"
set WPF=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF
if not exist "%WPF%\UIAutomationClient.dll" set WPF=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\WPF
set UIAREFS=/reference:"%WPF%\UIAutomationClient.dll" /reference:"%WPF%\UIAutomationTypes.dll" /reference:"%WPF%\WindowsBase.dll"
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:assets\LangSwitch.ico /out:"%LANGSWITCH_BUILD_DIR%\LangSwitch.exe" /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll %UIAREFS% src\LangSwitch\Program.cs src\LangSwitch\UiText.cs src\LangSwitch\AppSettings.cs src\LangSwitch\Keymaps.cs src\LangSwitch\KeymapPairs.cs src\LangSwitch\LayoutConverter.cs src\LangSwitch\OfflineScorer.cs src\LangSwitch\InjectedInput.cs src\LangSwitch\KeystrokeHold.cs src\LangSwitch\CanvasTargets.cs src\LangSwitch\CanvasTextBridge.cs src\LangSwitch\WindowsInputAdapter.cs
if errorlevel 1 exit /b %ERRORLEVEL%
if not exist "%LANGSWITCH_BUILD_DIR%\data\en" mkdir "%LANGSWITCH_BUILD_DIR%\data\en"
if not exist "%LANGSWITCH_BUILD_DIR%\data\ru" mkdir "%LANGSWITCH_BUILD_DIR%\data\ru"
if not exist "%LANGSWITCH_BUILD_DIR%\data\fr" mkdir "%LANGSWITCH_BUILD_DIR%\data\fr"
if not exist "%LANGSWITCH_BUILD_DIR%\data\de" mkdir "%LANGSWITCH_BUILD_DIR%\data\de"
if not exist "%LANGSWITCH_BUILD_DIR%\data\es" mkdir "%LANGSWITCH_BUILD_DIR%\data\es"
if not exist "%LANGSWITCH_BUILD_DIR%\data\it" mkdir "%LANGSWITCH_BUILD_DIR%\data\it"
copy /y data\en\en_50k.txt "%LANGSWITCH_BUILD_DIR%\data\en\en_50k.txt" >nul
copy /y data\ru\ru_50k.txt "%LANGSWITCH_BUILD_DIR%\data\ru\ru_50k.txt" >nul
copy /y data\fr\fr_50k.txt "%LANGSWITCH_BUILD_DIR%\data\fr\fr_50k.txt" >nul
copy /y data\de\de_50k.txt "%LANGSWITCH_BUILD_DIR%\data\de\de_50k.txt" >nul
copy /y data\es\es_50k.txt "%LANGSWITCH_BUILD_DIR%\data\es\es_50k.txt" >nul
copy /y data\it\it_50k.txt "%LANGSWITCH_BUILD_DIR%\data\it\it_50k.txt" >nul
copy /y data\NOTICE.md "%LANGSWITCH_BUILD_DIR%\NOTICE.md" >nul
copy /y README.md "%LANGSWITCH_BUILD_DIR%\README.md" >nul
copy /y LICENSE "%LANGSWITCH_BUILD_DIR%\LICENSE" >nul
exit /b 0
