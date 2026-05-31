@echo off
setlocal

set "ROOT=%~dp0"
cd /d "%ROOT%"
set "DOTNET_ROOT=%ROOT%.dotnet"
set "PATH=%DOTNET_ROOT%;%PATH%"
set "DOTNET_EXE=%DOTNET_ROOT%\dotnet.exe"
set "PROJECT=%ROOT%src\ResolutionSwitcher\ResolutionSwitcher.csproj"
set "APP_EXE=%ROOT%src\ResolutionSwitcher\bin\Debug\net10.0-windows\ResolutionSwitcher.exe"

if not exist "%DOTNET_EXE%" (
  echo Missing local .NET SDK:
  echo %DOTNET_EXE%
  pause
  exit /b 1
)

if not exist "%APP_EXE%" (
  echo First launch is building the app...
  "%DOTNET_EXE%" build "%PROJECT%"
  if errorlevel 1 (
    echo Build failed.
    pause
    exit /b 1
  )
)

start "" "%APP_EXE%"
exit /b 0
