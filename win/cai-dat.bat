@echo off
rem Danh cho nguoi co ma nguon: bien dich ra 1 tep MicChepLoi.exe roi cai. Nhan vien chi can tep MicChepLoi.exe, bam dup la tu cai.
rem   cai-dat.bat                 bien dich + cai + mo
rem   cai-dat.bat <duong dan exe> chi bien dich ra tep do
rem Dung csc.exe co san trong Windows (.NET Framework 4), khong can cai them.
chcp 65001 >nul
setlocal
set "NGUON=%~dp0"
if not exist "%NGUON%App.cs" goto chuagiainen
if not exist "%NGUON%CaiMay.cs" goto chuagiainen
set "NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%NET%\csc.exe" set "NET=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%NET%\csc.exe" goto thieunet
set "RA=%~1"
if not defined RA set "RA=%TEMP%\MicChepLoi-cai.exe"
echo Dang bien dich Mic Chep Loi...
"%NET%\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:"%RA%" /win32icon:"%NGUON%mic.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:Accessibility.dll "%NGUON%Loi.cs" "%NGUON%Claude.cs" "%NGUON%GhiAm.cs" "%NGUON%Phim.cs" "%NGUON%CaiMay.cs" "%NGUON%App.cs"
if errorlevel 1 goto loibiendich
if not "%~1"=="" exit /b 0
start "" /wait "%RA%" --cai
if errorlevel 1 goto loicai
echo Da cai: %LOCALAPPDATA%\MicChepLoi\MicChepLoi.exe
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
:loicai
echo Chua cai duoc. Thoat Mic Chep Loi o khay he thong roi chay lai.
:dung
if not defined MIC_KHONG_DUNG pause
exit /b 1
