@echo off
echo.
echo  Publish Web App na Ubuntu server...
echo.

dotnet publish SUPERMARKETS.Web/SUPERMARKETS.Web.csproj -c Release -o ./publish-web -r linux-x64 --self-contained false

if %errorlevel% neq 0 (
    echo  Publish nije uspio!
    pause
    exit /b 1
)

echo.
echo  Kopiram fajlove na server...
scp -o StrictHostKeyChecking=no -r ./publish-web/* root@77.237.238.187:/var/www/supermarkets-web/

if %errorlevel% neq 0 (
    echo  SCP nije uspio!
    pause
    exit /b 1
)

echo.
echo  Restartujem servis...
ssh -o StrictHostKeyChecking=no root@77.237.238.187 "sudo systemctl restart supermarkets-web"

echo.
echo  Deploy gotov!
pause
