@echo off
setlocal
set APP_VERSION=2026.12.3
pushd "%~dp0"
if errorlevel 1 exit /b 1

call build.cmd
if errorlevel 1 (
  popd
  exit /b 1
)

set ISCC=
where ISCC.exe >nul 2>&1
if not errorlevel 1 set "ISCC=ISCC.exe"
if not defined ISCC if exist "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe
if not defined ISCC goto missing_compiler

"%ISCC%" /DAppVersion=%APP_VERSION% installer\LangSwitch.iss
if errorlevel 1 (
  popd
  exit /b 1
)

if not exist "dist\LangSwitch-Setup-%APP_VERSION%.exe" (
  echo Installer compiler finished without creating the expected setup executable. 1>&2
  popd
  exit /b 1
)
echo Created dist\LangSwitch-Setup-%APP_VERSION%.exe
popd
exit /b 0

:missing_compiler
echo Inno Setup 6 compiler (ISCC.exe) was not found. Install Inno Setup 6 or add ISCC.exe to PATH. 1>&2
popd
exit /b 2
