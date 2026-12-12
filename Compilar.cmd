@echo off
setlocal
pushd "%~dp0"
if errorlevel 1 exit /b 1
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" (
    echo Compilador do .NET Framework de 64 bits indisponivel.
    popd
    exit /b 1
)
set "vigiaTarget=/target:winexe /out:Vigia.exe /win32icon:Vigia.ico"
if /i "%~1"=="testes" set "vigiaTarget=/target:exe /main:Cenarios /out:testes\Cenarios.exe"
set "vigiaFiles=Nucleo.cs Consulta.cs Processador.cs Protecoes.cs Resultado.cs Vigia.cs Visual.cs Video.cs DriverVideo.cs Inventario.cs Canais.cs Detalhes.cs Energia.cs WinUtil.cs Sistema.cs Arranque.cs Tarefas.cs Servicos.cs Gestao.cs"
if /i "%~1"=="testes" set "vigiaFiles=%vigiaFiles% testes\Cenarios.cs"
if /i "%~1"=="interface" set "vigiaTarget=/target:exe /main:PainelTeste /out:testes\PainelTeste.exe"
if /i "%~1"=="interface" set "vigiaFiles=%vigiaFiles% testes\PainelTeste.cs"
"%fx%\csc.exe" /nologo /optimize+ /platform:x64 /codepage:65001 %vigiaTarget% /r:Microsoft.CSharp.dll /r:System.Windows.Forms.dll /r:System.Xml.Linq.dll /r:System.Management.dll /r:System.Web.Extensions.dll /r:System.Xaml.dll /lib:"%fx%\WPF" /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /resource:Visual.txt,Visual.txt /resource:Painel.xaml,Painel.xaml /resource:Windows-Gamer.ps1,Windows-Gamer.ps1 /resource:Vigia-CPU.ps1,Vigia-CPU.ps1 %vigiaFiles%
if errorlevel 1 (
    popd
    exit /b 1
)
if /i "%~1"=="testes" testes\Cenarios.exe
if /i "%~1"=="interface" testes\PainelTeste.exe
set "vigiaCode=%errorlevel%"
popd
exit /b %vigiaCode%
