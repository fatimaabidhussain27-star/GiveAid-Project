@echo off
REM ===========================================================================
REM Give-AID one-click setup (Windows + SQL Server Express .\SQLEXPRESS)
REM  1. restores NuGet packages
REM  2. installs the EF Core CLI tool if missing
REM  3. creates the migration(s): InitialCreate on first run, AddSecurityFeatures when upgrading an older copy
REM  4. creates / updates the EProjectDb database
REM  5. starts the website
REM Run this BEFORE the first F5 in Visual Studio (see README for why).
REM Upgrading from an older copy that was started with F5 (no Migrations folder)? Run reset-db.bat first.
REM ===========================================================================
setlocal
cd /d "%~dp0src\GiveAid.Web"

where dotnet >nul 2>nul || (echo [ERROR] .NET 8 SDK not found. Install from https://dotnet.microsoft.com/download/dotnet/8.0 & exit /b 1)

dotnet tool list -g | findstr /i "dotnet-ef" >nul || dotnet tool install --global dotnet-ef --version 8.*

dotnet restore || exit /b 1

if not exist "Migrations" (
    echo Creating the InitialCreate migration...
    dotnet ef migrations add InitialCreate || exit /b 1
) else (
    findstr /s /i /m "AuditLogs" Migrations\*.cs >nul 2>nul
    if errorlevel 1 (
        echo Adding the AddSecurityFeatures migration...
        dotnet ef migrations add AddSecurityFeatures || exit /b 1
    )
)

echo Applying migrations to .\SQLEXPRESS / EProjectDb ...
dotnet ef database update || exit /b 1

echo Starting Give-AID at https://localhost:7100 ...
dotnet run --launch-profile GiveAid.Web
