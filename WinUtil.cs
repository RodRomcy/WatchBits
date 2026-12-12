using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace WatchBits
{
    internal static class WinUtil
    {
        internal const string Pagina="https://github.com/ChrisTitusTech/winutil/releases/latest";

        internal static ProcessStartInfo Inicio(bool ingles)
        {
            // Somente texto fixo do executável. O PowerShell é responsável pela conexão
            // e pela validação, inclusive se a elevação usar outra conta do cliente.
            string comando;
            using(var fonte=Assembly.GetExecutingAssembly().GetManifestResourceStream("WinUtil.ps1"))
            using(var leitor=new StreamReader(fonte,new UTF8Encoding(false,true)))
                comando=leitor.ReadToEnd();
            comando+="\nStart-WatchBitsWinUtil "+(ingles?"$true":"$false");
            return new ProcessStartInfo {
                FileName=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments="-NoLogo -NoProfile -STA -Command \""+comando.Replace("\"","\\\"")+"\"",
                UseShellExecute=true, Verb="runas", WorkingDirectory=Environment.SystemDirectory,
                WindowStyle=ProcessWindowStyle.Normal
            };
        }

        internal static string Falha(int codigo,bool en)
        {
            switch(codigo){
                case 10: return en?
                    "Could not connect to GitHub. Check the connection, proxy and outbound HTTPS for powershell.exe in Windows Firewall Control.":
                    "Falha ao conectar ao GitHub. Confira a conexão, o proxy e a saída HTTPS de powershell.exe no Windows Firewall Control.";
                case 11: return en?
                    "Release, download or SHA-256 validation failed. WinUtil was not started.":
                    "Falha na validação da versão, do download ou do SHA-256. O WinUtil não foi iniciado.";
                case 12: return en?
                    "Could not read the WinUtil release. Check PowerShell permissions and the GitHub response.":
                    "Não foi possível ler a versão do WinUtil. Confira as permissões do PowerShell e a resposta do GitHub.";
                case 14: return en?
                    "GitHub returned an HTTP error. The release may be unavailable or the API request limit may have been reached.":
                    "O GitHub retornou um erro HTTP. A versão pode estar indisponível ou o limite de consultas à API pode ter sido atingido.";
                default: return (en?"Windows PowerShell ended with code ":"O Windows PowerShell terminou com o código ")+codigo+".";
            }
        }
    }

    internal sealed partial class Painel
    {
        async Task AbrirWinUtil()
        {
            var botao=Botao("WinUtil");
            var aviso=Visual.EN?
                "Open Windows PowerShell as administrator to download and run the latest stable WinUtil from ChrisTitusTech on GitHub?\n\nThe download is checked against the published SHA-256. WinUtil can change this PC. No preset will be applied automatically.":
                "Abrir o Windows PowerShell como administrador para baixar e executar a versão estável mais recente do WinUtil de ChrisTitusTech no GitHub?\n\nO download será conferido pelo SHA-256 publicado. O WinUtil pode alterar este PC. Nenhum perfil será aplicado automaticamente.";
            if(MessageBox.Show(Tela,aviso,"CTT WinUtil",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            botao.IsEnabled=false;
            botao.Content="PowerShell…";
            try {
                var inicio=WinUtil.Inicio(Visual.EN);
                using(var processo=Process.Start(inicio)){
                    if(processo==null)throw new InvalidOperationException();
                    await Task.Run(()=>processo.WaitForExit());
                    if(!Tela.IsVisible || processo.ExitCode==0 || processo.ExitCode==unchecked((int)0xC000013A))return;
                    FalhaWinUtil(WinUtil.Falha(processo.ExitCode,Visual.EN));
                }
            }
            catch(Win32Exception ex){
                if(ex.NativeErrorCode!=1223 && Tela.IsVisible)FalhaWinUtil(ex.Message);
            }
            catch(Exception ex){if(Tela.IsVisible)FalhaWinUtil(ex.Message);}
            finally{botao.Content="CTT WinUtil   ↗";botao.IsEnabled=true;}
        }

        void FalhaWinUtil(string motivo)
        {
            string pergunta=Visual.EN?"Open the official releases page?":"Abrir a página oficial de versões?";
            if(MessageBox.Show(Tela,motivo+"\n\n"+pergunta,"CTT WinUtil",MessageBoxButton.YesNo,MessageBoxImage.Information,MessageBoxResult.No)==MessageBoxResult.Yes)
                Abrir(WinUtil.Pagina);
        }
    }
}
