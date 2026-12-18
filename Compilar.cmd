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
set "extras=bin\deps32"
if not exist "%extras%\Ferramentas.zip" goto preparar
if not exist "%extras%\Licencas.zip" goto preparar
if exist "%extras%\LHM\LibreHardwareMonitorLib.dll" goto compilar
:preparar
echo Execute Componentes.ps1 com 7-Zip antes da primeira compilacao. Consulte LEIA-ME.md.
popd
exit /b 1
:compilar
set "watchBitsTarget=/target:winexe /out:WatchBits.exe /win32icon:WatchBits.ico"
if /i "%~1"=="portatil" (
    if not exist "bin\4.1" mkdir "bin\4.1"
    set "watchBitsTarget=/target:winexe /out:bin\4.1\WatchBits.exe /win32icon:WatchBits.ico"
)
if /i "%~1"=="testes" set "watchBitsTarget=/target:exe /main:Cenarios /out:testes\Cenarios.exe"
set "watchBitsFiles=Nucleo.cs Consulta.cs Processador.cs Protecoes.cs Resultado.cs WatchBits.cs Visual.cs Video.cs DriverVideo.cs Inventario.cs Discos.cs VisaoGeral.cs Canais.cs Detalhes.cs Energia.cs DiagnosticoEnergia.cs ParametrosEnergia.cs PerfisEnergia.cs PainelEnergia.cs WinUtil.cs Sistema.cs Arranque.cs Tarefas.cs Servicos.cs Gestao.cs"
set "watchBitsFiles=%watchBitsFiles% OperacaoPlano.cs EditorEnergia.cs Hardware30.cs AjustesWindows.cs TrocaApps.cs EnergiaApps.cs JanelaTweaks.cs Gamer.cs Sensores.cs Saude.cs MonitorIntegrado.cs Ferramentas.cs HwiSensores.cs HwiPortatil.cs"
set "watchBitsFiles=%watchBitsFiles% PainelHwi.cs LeiturasLocais.cs Indicadores.cs PerfilGamer.cs DiagnosticoScript.cs CfgGlobal.cs PerfisCpu.cs CopiasCpu.cs PainelPerfisCpu.cs ControleVbs.cs PainelVbs.cs"
if /i "%~1"=="testes" set "watchBitsFiles=%watchBitsFiles% testes\Cenarios.cs testes\Planos.cs testes\Windows30.cs testes\HwiTestes.cs testes\PerfisCpuTeste.cs testes\VbsTeste.cs"
if /i "%~1"=="interface" set "watchBitsTarget=/target:exe /main:PainelTeste /out:testes\PainelTeste.exe"
if /i "%~1"=="interface" set "watchBitsFiles=%watchBitsFiles% testes\PainelTeste.cs testes\VbsTeste.cs"
"%fx%\csc.exe" /nologo /optimize+ /platform:x64 /codepage:65001 %watchBitsTarget% /r:System.IO.Compression.dll /r:"%extras%\LHM\LibreHardwareMonitorLib.dll" /resource:"%extras%\Ferramentas.zip",Ferramentas.zip /resource:"%extras%\Licencas.zip",Licencas.zip /r:Microsoft.CSharp.dll /r:System.Windows.Forms.dll /r:System.Xml.Linq.dll /r:System.Management.dll /r:System.Web.Extensions.dll /r:System.Xaml.dll /lib:"%fx%\WPF" /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /resource:WindowsTweaks.xaml,WindowsTweaks.xaml /resource:Visual.txt,Visual.txt /resource:Painel.xaml,Painel.xaml /resource:PainelEnergia.xaml,PainelEnergia.xaml /resource:WatchBits.ico,WatchBits.ico /resource:WinUtil.ps1,WinUtil.ps1 /resource:Windows-Gamer.ps1,Windows-Gamer.ps1 %watchBitsFiles%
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
