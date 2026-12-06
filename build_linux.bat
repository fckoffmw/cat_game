@echo off
setlocal

for %%I in ("%~dp0.") do set "PROJECT_PATH=%%~fI"
if not defined UNITY_EXE set "UNITY_EXE=C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe"
set "BUILD_LOG=%PROJECT_PATH%\Logs\build.log"

if not exist "%UNITY_EXE%" (
    >&2 echo Unity Editor not found: "%UNITY_EXE%"
    exit /b 1
)

if not exist "%PROJECT_PATH%\Logs" mkdir "%PROJECT_PATH%\Logs"
if not exist "%PROJECT_PATH%\Logs" exit /b 1

echo Building Linux Dedicated Server. Log: "%BUILD_LOG%"
set "UNITY_DISABLE_LINUX_TOOLCHAIN_MIGRATOR=1"
set "UNITY_DISABLE_LINUX_AUTO_TOOLCHAIN_INSTALLATION=1"
start "" /wait "%UNITY_EXE%" -quit -batchmode -projectPath "%PROJECT_PATH%" -buildTarget Linux64 -standaloneBuildSubtarget Server -executeMethod Rooftop.Editor.BuildLinuxServer.BuildServer -logFile "%BUILD_LOG%"
set "BUILD_EXIT=%ERRORLEVEL%"
if not "%BUILD_EXIT%"=="0" >&2 echo Build failed with exit code %BUILD_EXIT%. See "%BUILD_LOG%".
exit /b %BUILD_EXIT%
