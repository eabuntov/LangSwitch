@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo .NET Framework 4.8 compiler was not found. 1>&2
  exit /b 1
)
if not exist tests\bin mkdir tests\bin
"%CSC%" /nologo /target:exe /out:tests\bin\LayoutConverterTests.exe /reference:System.dll src\LangSwitch\LayoutConverter.cs tests\LayoutConverterTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:exe /out:tests\bin\OfflineScorerTests.exe /reference:System.dll src\LangSwitch\LayoutConverter.cs src\LangSwitch\OfflineScorer.cs tests\OfflineScorerTests.cs
if errorlevel 1 exit /b %ERRORLEVEL%
"%CSC%" /nologo /target:winexe /out:tests\bin\ControlledTextHost.exe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll tests\ControlledTextHost.cs src\LangSwitch\AppSettings.cs src\LangSwitch\LayoutConverter.cs src\LangSwitch\OfflineScorer.cs src\LangSwitch\WindowsInputAdapter.cs
if errorlevel 1 exit /b %ERRORLEVEL%
if not exist tests\bin\data\en mkdir tests\bin\data\en
if not exist tests\bin\data\ru mkdir tests\bin\data\ru
copy /y data\en\en_50k.txt tests\bin\data\en\en_50k.txt >nul
copy /y data\ru\ru_50k.txt tests\bin\data\ru\ru_50k.txt >nul
exit /b 0
