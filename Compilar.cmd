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
set "watchBitsTarget=/target:winexe /out:WatchBits.exe /win32icon:WatchBits.ico"
if /i "%~1"=="portatil" (
    if not exist "bin\3.1" mkdir "bin\3.1"
    set "watchBitsTarget=/target:winexe /out:bin\3.1\WatchBits.exe /win32icon:WatchBits.ico"
)
if /i "%~1"=="testes" set "watchBitsTarget=/target:exe /main:Cenarios /out:testes\Cenarios.exe"
set "watchBitsFiles=Nucleo.cs Consulta.cs Processador.cs Protecoes.cs Resultado.cs WatchBits.cs Visual.cs Video.cs DriverVideo.cs Inventario.cs Canais.cs Detalhes.cs Energia.cs DiagnosticoEnergia.cs ParametrosEnergia.cs PerfisEnergia.cs PainelEnergia.cs WinUtil.cs Sistema.cs Arranque.cs Tarefas.cs Servicos.cs Gestao.cs"
set "watchBitsFiles=%watchBitsFiles% OperacaoPlano.cs EditorEnergia.cs Hardware30.cs AjustesWindows.cs TrocaApps.cs JanelaTweaks.cs Gamer.cs Sensores.cs Saude.cs"
if /i "%~1"=="testes" set "watchBitsFiles=%watchBitsFiles% testes\Cenarios.cs testes\Planos.cs testes\Windows30.cs"
if /i "%~1"=="interface" set "watchBitsTarget=/target:exe /main:PainelTeste /out:testes\PainelTeste.exe"
if /i "%~1"=="interface" set "watchBitsFiles=%watchBitsFiles% testes\PainelTeste.cs"
"%fx%\csc.exe" /nologo /optimize+ /platform:x64 /codepage:65001 %watchBitsTarget% /r:Microsoft.CSharp.dll /r:System.Windows.Forms.dll /r:System.Xml.Linq.dll /r:System.Management.dll /r:System.Web.Extensions.dll /r:System.Xaml.dll /lib:"%fx%\WPF" /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /resource:WindowsTweaks.xaml,WindowsTweaks.xaml /resource:Visual.txt,Visual.txt /resource:Painel.xaml,Painel.xaml /resource:PainelEnergia.xaml,PainelEnergia.xaml /resource:WatchBits.ico,WatchBits.ico /resource:WinUtil.ps1,WinUtil.ps1 /resource:Windows-Gamer.ps1,Windows-Gamer.ps1 /resource:WatchBits-CPU.ps1,WatchBits-CPU.ps1 %watchBitsFiles%
if errorlevel 1 (
    popd
    exit /b 1
)
if /i "%~1"=="testes" (
    testes\Cenarios.exe
    if not errorlevel 0 goto fim
    if errorlevel 1 goto fim
    "%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -File "testes\WinUtil.ps1"
)
if /i "%~1"=="interface" testes\PainelTeste.exe
:fim
set "watchBitsCode=%errorlevel%"
popd
exit /b %watchBitsCode%
