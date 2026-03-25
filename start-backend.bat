@echo off
echo Starting AI Code Review Backend...
cd /d "%~dp0backend"
dotnet run --urls "http://localhost:5000"
