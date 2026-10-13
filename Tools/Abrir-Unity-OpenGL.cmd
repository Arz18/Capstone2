@echo off
rem Abre este proyecto con el backend que evita el UI magenta en esta maquina.
set "CAPSTONE_UNITY=C:\Program Files\Unity\Hub\Editor\6000.2.10f1\Editor\Unity.exe"
if not exist "%CAPSTONE_UNITY%" (
    echo No se encontro Unity 6000.2.10f1 en la ruta esperada.
    pause
    exit /b 1
)
start "" "%CAPSTONE_UNITY%" -projectPath "%~dp0.." -force-glcore
