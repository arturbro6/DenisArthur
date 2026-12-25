@echo off
setlocal
cd /d "%~dp0"
if exist "App\MathMenu.exe" (
  start "" "%~dp0App\MathMenu.exe"
  exit /b 0
)
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
set "MSBUILD="
if exist "%VSWHERE%" for /f "usebackq delims=" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do if not defined MSBUILD set "MSBUILD=%%i"
if not defined MSBUILD (
  echo Install Visual Studio 2022 with .NET desktop development and .NET Framework 4.7.2 targeting pack.
  pause
  exit /b 1
)
"%MSBUILD%" "MathMenu.sln" /t:Restore /p:RestorePackagesConfig=true /m
if errorlevel 1 goto failed
"%MSBUILD%" "MathMenu.sln" /t:Build /p:Configuration=Release "/p:Platform=Any CPU" /m
if errorlevel 1 goto failed
if not exist "MathMenu\bin\Release\MathMenu.exe" goto failed
start "" "%~dp0MathMenu\bin\Release\MathMenu.exe"
exit /b 0
:failed
echo Build failed. See the messages above or open MathMenu.sln in Visual Studio.
pause
exit /b 1
