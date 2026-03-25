@echo off
echo Installing dependencies and starting Angular frontend...
cd /d "%~dp0frontend"
call npm install
call npm start
