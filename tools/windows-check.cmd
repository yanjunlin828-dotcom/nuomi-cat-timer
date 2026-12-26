@echo off
setlocal
cd /d "%~dp0.."
dotnet --list-sdks | findstr /b "10\." >nul
if errorlevel 1 (
    echo Install .NET 10 SDK first: winget install --id Microsoft.DotNet.SDK.10 --exact
    pause
    exit /b 1
)
dotnet restore tests\Nuomi.Checks --locked-mode || goto failed
dotnet build src\Nuomi.Desktop -c Release --no-restore || goto failed
dotnet run --project tests\Nuomi.ClockChecks -- live || goto failed
dotnet run --project tests\Nuomi.Checks --no-restore || goto failed
start "" "src\Nuomi.Desktop\bin\Release\net10.0\Nuomi.Desktop.exe"
exit /b 0
:failed
echo Checks failed. See the messages above.
pause
exit /b 1
