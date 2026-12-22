@echo off
rem Testes em pasta temporaria. "testar.cmd ia" tambem mede a IA (Ollama ligado) e salva fotos da caixa em testes\saida.
cd /d "%~dp0"
set TECLA_TESTE=%~dp0testes\saida\dados-%RANDOM%%RANDOM%
mkdir "%TECLA_TESTE%" 2>nul
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:exe /platform:x64 /main:Testes /out:testes\saida\Testes.exe /win32manifest:src\tecla.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll src\Nucleo.cs src\Tecla.cs src\Central.cs testes\Testes.cs testes\Estresse.cs
if errorlevel 1 exit /b 1
if "%1"=="ia" (testes\saida\Testes.exe testes\saida ia) else (testes\saida\Testes.exe)
