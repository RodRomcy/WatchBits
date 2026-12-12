using System;
using System.IO;
using System.Net;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Windows;

namespace WatchBits
{
    // O painel consulta a versão somente depois do clique. Não aceita uma URL fornecida pelo usuário.
    internal static class WinUtil
    {
        const string Api="https://api.github.com/repos/ChrisTitusTech/winutil/releases/latest";
        const string Origem="https://github.com/ChrisTitusTech/winutil/releases/download/";
        const int Limite=16*1024*1024;
        internal sealed class Anexo
        {
            public string name {get;set;}
            public string digest {get;set;}
            public string browser_download_url {get;set;}
            public int size {get;set;}
        }
        internal sealed class Versao
        {
            public string tag_name {get;set;}
            public bool? draft {get;set;}
            public bool? prerelease {get;set;}
            public Anexo[] assets {get;set;}
        }
        internal static Anexo Selecionar(Versao versao)
        {
            if(versao==null || versao.draft!=false || versao.prerelease!=false || versao.assets==null ||
                !Regex.IsMatch(versao.tag_name??"",@"\Av?[0-9]+(?:\.[0-9]+){1,3}\z"))return null;
            var candidatos=versao.assets.Where(a=>a!=null && string.Equals(a.name,"winutil.ps1",StringComparison.OrdinalIgnoreCase)).ToArray();
            if(candidatos.Length!=1)return null;
            var f=candidatos[0];
            if(f.browser_download_url!=Origem+versao.tag_name+"/"+f.name || f.size<1 || f.size>Limite ||
                !Regex.IsMatch(f.digest??"",@"\Asha256:[0-9a-fA-F]{64}\z"))return null;
            return f;
        }
        internal static bool PermitirRedirecionamento(Uri u)
        {
            return u!=null && u.IsAbsoluteUri && u.Scheme=="https" && u.IsDefaultPort && u.UserInfo.Length==0 &&
                (u.Host=="release-assets.githubusercontent.com" || u.Host=="objects.githubusercontent.com");
        }
        static byte[] Obter(string endereco,int maximo,bool recurso)
        {
            var atual=new Uri(endereco);
            for(int i=0;i<4;i++){
                var pedido=(HttpWebRequest)WebRequest.Create(atual);
                pedido.UserAgent="WatchBits-Windows/2.7";
                pedido.AllowAutoRedirect=false;
                pedido.Timeout=15000;
                pedido.ReadWriteTimeout=15000;
                pedido.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
                using(var resposta=(HttpWebResponse)pedido.GetResponse()){
                    if((int)resposta.StatusCode>=300 && (int)resposta.StatusCode<400){
                        Uri redir;
                        if(!recurso || !Uri.TryCreate(resposta.Headers["Location"],UriKind.Absolute,out redir) || !PermitirRedirecionamento(redir))throw new InvalidDataException();
                        atual=redir;
                        continue;
                    }
                    if(resposta.StatusCode!=HttpStatusCode.OK || resposta.ContentLength>maximo)throw new InvalidDataException();
                    using(var entrada=resposta.GetResponseStream())
                    using(var memoria=new MemoryStream()){
                        byte[] bloco=new byte[16384];
                        int n;
                        while((n=entrada.Read(bloco,0,bloco.Length))>0){
                            if(memoria.Length+n>maximo)throw new InvalidDataException();
                            memoria.Write(bloco,0,n);
                        }
                        return memoria.ToArray();
                    }
                }
            }
            throw new InvalidDataException();
        }
        internal static Versao Ultima()
        {
            var dados=Encoding.UTF8.GetString(Obter(Api,2*1024*1024,false));
            return new JavaScriptSerializer().Deserialize<Versao>(dados);
        }
        internal static bool Verificar(Anexo a,Stream dados)
        {
            if(dados.Length!=a.size)return false;
            using(var sha=SHA256.Create()){
                string hash=BitConverter.ToString(sha.ComputeHash(dados)).Replace("-","");
                return string.Equals(a.digest,"sha256:"+hash,StringComparison.OrdinalIgnoreCase);
            }
        }
        internal static void Executar(Anexo anexo)
        {
            byte[] dados=Obter(anexo.browser_download_url,anexo.size,true);
            using(var s=new MemoryStream(dados))if(!Verificar(anexo,s))throw new InvalidDataException();
            string caminho=Path.Combine(Path.GetTempPath(),"WatchBits-WinUtil-"+Guid.NewGuid().ToString("N")+".ps1");
            bool criado=false;
            try{
                using(var saida=new FileStream(caminho,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    criado=true;
                    saida.Write(dados,0,dados.Length);
                }
                using(var copia=new FileStream(caminho,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    if(!Verificar(anexo,copia))throw new InvalidDataException();
                    var inicio=new ProcessStartInfo {
                        FileName=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                        Arguments="-NoLogo -NoProfile -STA -File \""+caminho+"\"",
                        UseShellExecute=true, Verb="runas", WorkingDirectory=Environment.SystemDirectory
                    };
                    using(var processo=Process.Start(inicio)){
                        processo.WaitForExit();
                        if(processo.ExitCode!=0)throw new InvalidOperationException();
                    }
                }
            }finally{if(criado)try{File.Delete(caminho);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
    }

    internal sealed partial class Painel
    {
        async Task AbrirWinUtil()
        {
            var botao=Botao("WinUtil");
            botao.IsEnabled=false;
            botao.Content=Visual.EN?"Checking…":"Consultando…";
            try{
                var v=await Task.Run(()=>WinUtil.Ultima());
                var a=WinUtil.Selecionar(v);
                if(a==null)throw new InvalidDataException();
                var origem="github.com/ChrisTitusTech/winutil  ·  "+v.tag_name;
                var aviso=Visual.EN?
                    "Download this stable release and run WinUtil as administrator in Windows PowerShell?\n\nWatchBits checks the SHA-256 published by GitHub. This external tool can change system settings. No preset will be applied by WatchBits.":
                    "Baixar esta versão estável e abrir o WinUtil como administrador no Windows PowerShell?\n\nO WatchBits confere o SHA-256 publicado pelo GitHub. A ferramenta externa pode alterar o Windows. O WatchBits não aplicará nenhum perfil automaticamente.";
                if(!Tela.IsVisible || MessageBox.Show(Tela,origem+"\n\n"+aviso,"CTT WinUtil",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                botao.Content="WinUtil  ·  "+v.tag_name;
                await Task.Run(()=>WinUtil.Executar(a));
            }
            catch(Win32Exception ex){if(ex.NativeErrorCode!=1223)Avisar(ex);}
            catch(Exception ex){
                if(!Tela.IsVisible)return;
                string motivo=ex is WebException?
                    (Visual.EN?"GitHub is unavailable. Check your connection or try again later.":"Não foi possível acessar o GitHub. Verifique a conexão ou tente mais tarde."):
                    ex is InvalidDataException?
                    (Visual.EN?"Release or SHA-256 verification failed. Nothing was run.":"Falha na validação da versão ou do SHA-256. Nada foi executado."):
                    (Visual.EN?"Could not open WinUtil. Check Windows PowerShell permissions and policy.":"Não foi possível abrir o WinUtil. Confira as permissões e a política do Windows PowerShell.");
                string pergunta=Visual.EN?"Open the official releases page?":"Abrir a página oficial de versões?";
                if(MessageBox.Show(Tela,motivo+"\n\n"+pergunta,"CTT WinUtil",MessageBoxButton.YesNo,MessageBoxImage.Information,MessageBoxResult.No)==MessageBoxResult.Yes)
                    Abrir("https://github.com/ChrisTitusTech/winutil/releases/latest");
            }
            finally{botao.Content="CTT WinUtil   ↗";botao.IsEnabled=true;}
        }
    }
}
