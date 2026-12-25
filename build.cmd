@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo .NET Framework 4.8 compiler was not found. 1>&2
  exit /b 1
)
if not exist dist\LangSwitch-Offline-2026.12.3 mkdir dist\LangSwitch-Offline-2026.12.3
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:assets\LangSwitch.ico /out:dist\LangSwitch-Offline-2026.12.3\LangSwitch.exe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll src\LangSwitch\Program.cs src\LangSwitch\AppSettings.cs src\LangSwitch\Keymaps.cs src\LangSwitch\KeymapPairs.cs src\LangSwitch\LayoutConverter.cs src\LangSwitch\OfflineScorer.cs src\LangSwitch\WindowsInputAdapter.cs
if errorlevel 1 exit /b %ERRORLEVEL%
if not exist dist\LangSwitch-Offline-2026.12.3\data\en mkdir dist\LangSwitch-Offline-2026.12.3\data\en
if not exist dist\LangSwitch-Offline-2026.12.3\data\ru mkdir dist\LangSwitch-Offline-2026.12.3\data\ru
if not exist dist\LangSwitch-Offline-2026.12.3\data\fr mkdir dist\LangSwitch-Offline-2026.12.3\data\fr
if not exist dist\LangSwitch-Offline-2026.12.3\data\de mkdir dist\LangSwitch-Offline-2026.12.3\data\de
if not exist dist\LangSwitch-Offline-2026.12.3\data\es mkdir dist\LangSwitch-Offline-2026.12.3\data\es
if not exist dist\LangSwitch-Offline-2026.12.3\data\it mkdir dist\LangSwitch-Offline-2026.12.3\data\it
copy /y data\en\en_50k.txt dist\LangSwitch-Offline-2026.12.3\data\en\en_50k.txt >nul
copy /y data\ru\ru_50k.txt dist\LangSwitch-Offline-2026.12.3\data\ru\ru_50k.txt >nul
copy /y data\fr\fr_50k.txt dist\LangSwitch-Offline-2026.12.3\data\fr\fr_50k.txt >nul
copy /y data\de\de_50k.txt dist\LangSwitch-Offline-2026.12.3\data\de\de_50k.txt >nul
copy /y data\es\es_50k.txt dist\LangSwitch-Offline-2026.12.3\data\es\es_50k.txt >nul
copy /y data\it\it_50k.txt dist\LangSwitch-Offline-2026.12.3\data\it\it_50k.txt >nul
copy /y data\NOTICE.md dist\LangSwitch-Offline-2026.12.3\NOTICE.md >nul
copy /y README.md dist\LangSwitch-Offline-2026.12.3\README.md >nul
copy /y LICENSE dist\LangSwitch-Offline-2026.12.3\LICENSE >nul
exit /b 0
