@echo off
setlocal

set "GPS_PORT=COM5"
set "GPS_BAUD=115200"
set "GPS_BRIDGE=%~dp0serial-to-udp.py"
set "AGOPENWEB_DIR=%~dp0..\Platforms\AgOpenWeb.Desktop\bin\Release\net10.0"
set "AGOPENWEB_EXE=%AGOPENWEB_DIR%\AgOpenWeb.Desktop.exe"

if not exist "%GPS_BRIDGE%" (
    echo ERROR: GPS bridge not found: "%GPS_BRIDGE%"
    goto error
)
if not exist "%AGOPENWEB_EXE%" (
    echo ERROR: AgOpenWeb executable not found: "%AGOPENWEB_EXE%"
    echo Build the AgOpenWeb.Desktop project in Release configuration first.
    goto error
)
where py >nul 2>&1
if errorlevel 1 (
    echo ERROR: Python launcher "py" was not found.
    goto error
)
py -c "import serial"
if errorlevel 1 (
    echo ERROR: Python or pyserial is not available. Install pyserial with: py -m pip install pyserial
    goto error
)
for /f "delims=" %%I in ('py -c "import sys; print(sys.executable)"') do set "GPS_PYTHON=%%I"
if not defined GPS_PYTHON (
    echo ERROR: Could not determine the Python executable.
    goto error
)

echo Starting GPS bridge on %GPS_PORT% at %GPS_BAUD% baud.
echo Leave this window open while AgOpenWeb is running.
powershell.exe -NoProfile -Command "$ErrorActionPreference = 'Stop'; $bridge = $null; try { $q = [char]34; $args = '-u ' + $q + $env:GPS_BRIDGE + $q + ' ' + $env:GPS_PORT + ' --baud ' + $env:GPS_BAUD; $bridge = Start-Process -FilePath $env:GPS_PYTHON -ArgumentList $args -NoNewWindow -PassThru; Start-Sleep -Seconds 2; if ($bridge.HasExited) { throw 'GPS bridge stopped during startup. See the error above.' }; $app = Start-Process -FilePath $env:AGOPENWEB_EXE -WorkingDirectory $env:AGOPENWEB_DIR -PassThru -Wait; if ($app.ExitCode -ne 0) { throw ('AgOpenWeb exited with code ' + $app.ExitCode) } } catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 } finally { if ($null -ne $bridge -and -not $bridge.HasExited) { Stop-Process -Id $bridge.Id -ErrorAction Stop } }"
if errorlevel 1 goto error
exit /b 0

:error
echo.
pause
exit /b 1
