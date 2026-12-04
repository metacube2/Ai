@echo off
rem Operations1-Token verdeckt in appsettings.Production.json auf dem Server eintragen (Shopfloor Punkt 7b).
cd /d "%~dp0..\.."
dotnet run --project Tools\Operations1Token -c Release
echo.
pause
