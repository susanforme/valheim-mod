@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "smi=%SystemRoot%\System32\nvidia-smi.exe"
if not exist "%smi%" set "smi=%ProgramFiles%\NVIDIA Corporation\NVSMI\nvidia-smi.exe"
if not exist "%smi%" (
    echo NVIDIA System Management Interface was not found. Check your NVIDIA driver.
    pause
    exit /b 1
)
set "file=%~dp0valheim-gpu-%RANDOM%-%RANDOM%.csv"
if exist "%file%" exit /b 1
echo Return to Valheim within 10 seconds. Keep it in the foreground for 60 samples.
echo Output: "%file%"
timeout /t 10 /nobreak >nul || goto failed
> "%file%" echo timestamp,index,name,utilization.gpu.pct,utilization.memory.pct,memory.used.MiB,power.draw.W,temperature.gpu.C,clocks.current.graphics.MHz
if errorlevel 1 goto failed
for /l %%N in (1,1,60) do (
    "%smi%" --query-gpu=timestamp,index,name,utilization.gpu,utilization.memory,memory.used,power.draw,temperature.gpu,clocks.current.graphics --format=csv,noheader,nounits >> "%file%" || goto failed
    if %%N LSS 60 timeout /t 1 /nobreak >nul || goto failed
)
echo Completed. Results: "%file%"
pause
exit /b 0
:failed
echo Capture stopped. Check NVIDIA driver support and write permissions in this folder.
pause
exit /b 1
