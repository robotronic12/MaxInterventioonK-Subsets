@echo off
cd /d "C:\Users\fran1\Desktop\TFG\MaxInterventioonK-Subsets"
start /B powershell -NoProfile -ExecutionPolicy Bypass -File "ejecutarRemoto.ps1" > "progreso.log" 2>&1
echo Proceso lanzado en segundo plano. Revisa progreso.log
