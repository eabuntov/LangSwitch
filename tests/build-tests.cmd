@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo .NET Framework 4.8 compiler was not found. 1>&2
  exit /b 1
)
if not exist tests\bin mkdir tests\bin
set WPF=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF
if not exist "%WPF%\UIAutomationClient.dll" set WPF=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\WPF
set UIAREFS=/reference:"%WPF%\UIAutomationClient.dll" /reference:"%WPF%\UIAutomationTypes.dll" /reference:"%WPF%\WindowsBase.dll"
"%CSC%" /nologo /target:exe /out:tests\bin\LayoutConverterTests.exe /reference:System.dll src\LangSwitch\Keymaps.cs src\LangSwitch\LayoutConverter.cs tests\LayoutConverterTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:exe /out:tests\bin\KeymapTableTests.exe /reference:System.dll src\LangSwitch\Keymaps.cs src\LangSwitch\LayoutConverter.cs tests\KeymapTableTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:exe /out:tests\bin\KeymapPairsTests.exe /reference:System.dll src\LangSwitch\Keymaps.cs src\LangSwitch\KeymapPairs.cs tests\KeymapPairsTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:exe /out:tests\bin\AppSettingsTests.exe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll src\LangSwitch\AppSettings.cs tests\AppSettingsTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:exe /out:tests\bin\UiTextTests.exe /reference:System.dll src\LangSwitch\Keymaps.cs src\LangSwitch\UiText.cs tests\UiTextTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:exe /out:tests\bin\OfflineScorerTests.exe /reference:System.dll src\LangSwitch\Keymaps.cs src\LangSwitch\KeymapPairs.cs src\LangSwitch\LayoutConverter.cs src\LangSwitch\OfflineScorer.cs tests\OfflineScorerTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:exe /out:tests\bin\KeystrokeHoldTests.exe /reference:System.dll src\LangSwitch\InjectedInput.cs src\LangSwitch\KeystrokeHold.cs tests\KeystrokeHoldTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:exe /out:tests\bin\CanvasPolicyTests.exe /reference:System.dll src\LangSwitch\CanvasTargets.cs tests\CanvasPolicyTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:exe /out:tests\bin\CanvasBridgeSmoke.exe /reference:System.dll %UIAREFS% src\LangSwitch\Keymaps.cs src\LangSwitch\KeymapPairs.cs src\LangSwitch\LayoutConverter.cs src\LangSwitch\OfflineScorer.cs src\LangSwitch\InjectedInput.cs src\LangSwitch\KeystrokeHold.cs src\LangSwitch\CanvasTargets.cs src\LangSwitch\CanvasTextBridge.cs src\LangSwitch\WindowsInputAdapter.cs tests\CanvasBridgeSmoke.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:winexe /out:tests\bin\ControlledTextHost.exe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll %UIAREFS% tests\ControlledTextHost.cs src\LangSwitch\AppSettings.cs src\LangSwitch\Keymaps.cs src\LangSwitch\KeymapPairs.cs src\LangSwitch\LayoutConverter.cs src\LangSwitch\OfflineScorer.cs src\LangSwitch\InjectedInput.cs src\LangSwitch\KeystrokeHold.cs src\LangSwitch\CanvasTargets.cs src\LangSwitch\CanvasTextBridge.cs src\LangSwitch\WindowsInputAdapter.cs
if errorlevel 1 exit /b %ERRORLEVEL%
if not exist tests\bin\data\en mkdir tests\bin\data\en
if not exist tests\bin\data\ru mkdir tests\bin\data\ru
if not exist tests\bin\data\fr mkdir tests\bin\data\fr
if not exist tests\bin\data\de mkdir tests\bin\data\de
if not exist tests\bin\data\es mkdir tests\bin\data\es
if not exist tests\bin\data\it mkdir tests\bin\data\it
copy /y data\en\en_50k.txt tests\bin\data\en\en_50k.txt >nul
copy /y data\ru\ru_50k.txt tests\bin\data\ru\ru_50k.txt >nul
copy /y data\fr\fr_50k.txt tests\bin\data\fr\fr_50k.txt >nul
copy /y data\de\de_50k.txt tests\bin\data\de\de_50k.txt >nul
copy /y data\es\es_50k.txt tests\bin\data\es\es_50k.txt >nul
copy /y data\it\it_50k.txt tests\bin\data\it\it_50k.txt >nul
exit /b 0
