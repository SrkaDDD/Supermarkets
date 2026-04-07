@echo off
echo.
echo  Publish SUPERMARKETS.Admin na Ubuntu server...
echo.

dotnet publish SUPERMARKETS.Admin/SUPERMARKETS.Admin.csproj -c Release -o ./publish-admin -r linux-x64 --self-contained false

if %errorlevel% neq 0 (
    echo  Publish nije uspio!
    pause
    exit /b 1
)

echo.
echo  Kopiram fajlove na server...
scp -o StrictHostKeyChecking=no -r ./publish-admin/* root@77.237.238.187:/var/www/supermarkets-admin/

if %errorlevel% neq 0 (
    echo  SCP nije uspio!
    pause
    exit /b 1
)

echo.
echo  Restartujem servis...
ssh -o StrictHostKeyChecking=no root@77.237.238.187 "sudo systemctl restart supermarkets-admin"

echo.
echo  Deploy gotov! Provjeri: https://admin.napopustu.me
pause
