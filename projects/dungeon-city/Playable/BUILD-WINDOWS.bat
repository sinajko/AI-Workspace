@echo off
setlocal
title Dungeon City - Windows Build

set "PROJECT_DIR=%~dp0"
set "UNITY_EXE=%UNITY_EXE%"

if "%UNITY_EXE%"=="" (
  for %%V in (2022.3.20f1 2022.3.62f1 2022.3.50f1) do (
    if exist "%ProgramFiles%\Unity\Hub\Editor\%%V\Editor\Unity.exe" set "UNITY_EXE=%ProgramFiles%\Unity\Hub\Editor\%%V\Editor\Unity.exe"
  )
)

if not exist "%UNITY_EXE%" (
  echo Unity Editor wurde nicht automatisch gefunden.
  echo Setze UNITY_EXE auf den vollstaendigen Pfad zu Unity.exe und starte erneut.
  echo Beispiel:
  echo set UNITY_EXE=C:\Program Files\Unity\Hub\Editor\2022.3.20f1\Editor\Unity.exe
  pause
  exit /b 2
)

echo Unity: %UNITY_EXE%
echo Projekt: %PROJECT_DIR%
"%UNITY_EXE%" -batchmode -quit -projectPath "%PROJECT_DIR%" -executeMethod DungeonCityBuild.BuildWindows -logFile "%PROJECT_DIR%Builds\unity-build.log"
set "RESULT=%ERRORLEVEL%"

if not "%RESULT%"=="0" (
  echo.
  echo BUILD FEHLGESCHLAGEN. Log: Builds\unity-build.log
  pause
  exit /b %RESULT%
)

if exist "%PROJECT_DIR%Builds\Windows\DungeonCity.exe" (
  echo.
  echo BUILD ERSTELLT: Builds\Windows\DungeonCity.exe
) else (
  echo Unity meldete keinen Fehler, aber die EXE fehlt. Bitte Log pruefen.
  pause
  exit /b 3
)
pause
