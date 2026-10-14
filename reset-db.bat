@echo off
REM Drops EProjectDb so it can be recreated (and re-seeded) on the next run.
setlocal
cd /d "%~dp0src\GiveAid.Web"
dotnet ef database drop --force
echo Database dropped. Run setup.bat (or start the project) to recreate it.
