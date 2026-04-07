@echo off
echo.
echo  Publish API na Ubuntu server...
echo.

dotnet publish SUPERMARKETS.Api/SUPERMARKETS.Api.csproj -c Release -o ./publish-output -r linux-x64 --self-contained false

if %errorlevel% neq 0 (
    echo  Publish nije uspio!
    pause
    exit /b 1
)

echo.
echo  Kopiram fajlove na server...
scp -r ./publish-output/* root@77.237.238.187:/var/www/myapi/

if %errorlevel% neq 0 (
    echo  SCP nije uspio!
    pause
    exit /b 1
)

echo.
echo  Restartujem servis...
ssh root@77.237.238.187 "sudo systemctl restart supermarkets-api"

echo.
echo  Deploy gotov!
pause
