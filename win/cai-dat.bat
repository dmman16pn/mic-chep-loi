@echo off
rem Cai Mic Chep Loi cho Windows 10/11: bien dich bang csc.exe co san trong Windows (.NET Framework 4), khong can cai them.
rem Chay lai tep nay de nang cap; token, dang nhap va so bai hoc giu nguyen.
chcp 65001 >nul
setlocal
set "NGUON=%~dp0"
set "DICH=%LOCALAPPDATA%\MicChepLoi"
if not exist "%NGUON%App.cs" goto chuagiainen
if not exist "%NGUON%Claude.cs" goto chuagiainen
set "NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%NET%\csc.exe" set "NET=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%NET%\csc.exe" goto thieunet
set "NOI=Programs"
if not exist "%DICH%\MicChepLoi.exe" set "NOI=Programs,Startup"
if not exist "%DICH%" mkdir "%DICH%"
echo Dang bien dich Mic Chep Loi...
"%NET%\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:"%DICH%\MicChepLoi-moi.exe" /win32icon:"%NGUON%mic.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:Accessibility.dll "%NGUON%Loi.cs" "%NGUON%Claude.cs" "%NGUON%GhiAm.cs" "%NGUON%Phim.cs" "%NGUON%App.cs"
if errorlevel 1 goto loibiendich
taskkill /im MicChepLoi.exe /f >nul 2>&1
set LAN=0
:thaytep
move /y "%DICH%\MicChepLoi-moi.exe" "%DICH%\MicChepLoi.exe" >nul 2>&1
if not errorlevel 1 goto loitat
set /a LAN+=1
if %LAN% geq 10 goto bikhoa
ping -n 2 127.0.0.1 >nul
goto thaytep
:loitat
rem Loi tat Start Menu; cai lan dau thi them tu mo khi khoi dong may (tat duoc trong menu cua app, nang cap khong bat lai)
powershell -NoProfile -ExecutionPolicy Bypass -Command "$w = New-Object -ComObject WScript.Shell; foreach ($t in $env:NOI.Split(',')) { $s = $w.CreateShortcut([Environment]::GetFolderPath($t) + '\Mic Chep Loi.lnk'); $s.TargetPath = $env:DICH + '\MicChepLoi.exe'; $s.Save() }"
if errorlevel 1 echo Khong tao duoc loi tat, app van dung binh thuong.
echo Da cai: %DICH%\MicChepLoi.exe
start "" "%DICH%\MicChepLoi.exe"
exit /b 0

:chuagiainen
echo Thieu tep nguon. Hay GIAI NEN toan bo tep ZIP (chuot phai, Extract All), mo thu muc win roi chay lai cai-dat.bat.
goto dung
:thieunet
echo Khong tim thay .NET Framework 4. Bat ".NET Framework 4.8" trong Windows Features roi chay lai.
goto dung
:loibiendich
echo.
echo BIEN DICH LOI. Chup man hinh nay gui nguoi ho tro.
goto dung
:bikhoa
echo Khong thay duoc ban cu vi app dang mo. Thoat Mic Chep Loi o khay he thong roi chay lai.
:dung
if not defined MIC_KHONG_DUNG pause
exit /b 1
