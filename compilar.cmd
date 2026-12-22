@echo off
rem Gera o TeclaMagica.exe com o compilador que ja vem no Windows. Feche a Tecla antes.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /out:TeclaMagica.exe /win32manifest:src\tecla.manifest /win32icon:src\tecla.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll src\Nucleo.cs src\Tecla.cs src\Central.cs
if errorlevel 1 exit /b 1
echo Pronto: TeclaMagica.exe
