using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace WatchBits
{
    // A saída bruta do PowerShell pode conter nomes de usuários e caminhos do cliente.
    internal sealed class FalhaScript
    {
        internal readonly string Codigo;
        readonly int? numero;
        readonly Dictionary<string,string> politica=new Dictionary<string,string>();
        static readonly string[] escopos={"MachinePolicy","UserPolicy","Process","CurrentUser","LocalMachine"};
        static readonly string[] valores={"Undefined","Default","Restricted","AllSigned","RemoteSigned","Unrestricted","Bypass"};
        static readonly string[] modos={"FullLanguage","ConstrainedLanguage","RestrictedLanguage","NoLanguage"};
        FalhaScript(string codigo,int saida){Codigo=codigo;numero=saida;}
        internal static FalhaScript Identificar(string erro,int saida)
        {
            foreach(var id in new[]{"PSSecurityException","MethodInvocationNotSupportedInConstrainedLanguage",
                "CannotDefineNewType","UnauthorizedAccess","PermissionDenied"})
                if(erro.IndexOf(id,StringComparison.OrdinalIgnoreCase)>=0)return new FalhaScript(id,saida);
            return null;
        }
        internal void LerPolitica(string texto)
        {
            politica.Clear();
            foreach(var linha in texto.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
                var partes=linha.Split('=');
                if(partes.Length!=2)continue;
                string chave=partes[0],valor=partes[1];
                if(chave=="Language" ? modos.Contains(valor) :
                    (chave=="Effective" || escopos.Contains(chave)) && valores.Contains(valor))
                    politica[chave]=valor;
            }
        }
        string Dado(string chave)
        {
            string valor;
            return politica.TryGetValue(chave,out valor)?valor:null;
        }
        internal string Origem
        {
            get{
                foreach(string escopo in escopos){
                    string valor=Dado(escopo);
                    if(valor==null)return null;
                    if(valor!="Undefined")return valor==Dado("Effective")?escopo:null;
                }
                return null;
            }
        }
        internal void Consultar()
        {
            // Apenas diagnóstico, no mesmo Windows PowerShell e com as mesmas permissões.
            const string consulta=@"$ErrorActionPreference='Stop'
'Effective=' + (Get-ExecutionPolicy)
foreach($p in (Get-ExecutionPolicy -List)){'{0}={1}' -f $p.Scope,$p.ExecutionPolicy}
'Language=' + $ExecutionContext.SessionState.LanguageMode";
            var inicio=new ProcessStartInfo{
                FileName=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments="-NoLogo -NoProfile -NonInteractive -STA -Command \""+consulta+"\"",
                WorkingDirectory=Environment.SystemDirectory,UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardOutput=true,RedirectStandardError=true
            };
            try{
                using(var p=Process.Start(inicio)){
                    var saida=p.StandardOutput.ReadToEndAsync();
                    var erro=p.StandardError.ReadToEndAsync();
                    if(!p.WaitForExit(4000)){p.Kill();return;}
                    if(p.ExitCode==0 && Task.WaitAll(new Task[]{saida,erro},500))LerPolitica(saida.Result);
                }
            }catch(Exception){ /* A consulta também pode ser restrita. Preservar o erro original. */ }
        }
        static string L(string pt,string en){return Visual.EN?en:pt;}
        internal string Motivo()
        {
            if(Dado("Effective")=="Restricted")
                return L("A política Restricted impede a execução de arquivos de script.","The Restricted policy prevents script files from running.");
            if(Dado("Effective")=="AllSigned")
                return L("A política AllSigned exige uma assinatura de um editor confiável. O script integrado não é assinado.",
                    "AllSigned requires a trusted publisher's signature. The bundled script is unsigned.");
            if(Dado("Language")=="ConstrainedLanguage" || Codigo=="MethodInvocationNotSupportedInConstrainedLanguage")
                return L("O PowerShell está em modo de linguagem restrita. Algumas operações podem estar indisponíveis.",
                    "PowerShell is in constrained language mode. Some operations may be unavailable.");
            if(Codigo=="PSSecurityException")
                return L("O PowerShell recusou o script. A causa exata não foi confirmada.","PowerShell rejected the script. The exact cause is unconfirmed.");
            if(Codigo=="CannotDefineNewType")
                return L("O PowerShell não conseguiu carregar os componentes da janela.","PowerShell could not load the window components.");
            return L("Acesso negado durante a execução. Confira as permissões com o responsável pelo PC.",
                "Access was denied during execution. Check permissions with the PC administrator.");
        }
        internal string Relatorio()
        {
            var linhas=new List<string>{"WatchBits "+Assembly.GetExecutingAssembly().GetName().Version.ToString(3)+" · Windows Gamer",
                Motivo(),"Error="+Codigo+(numero.HasValue?" ("+numero+")":""),"Admin="+Sistema.Admin};
            if(Origem!=null)linhas.Add("Scope="+Origem);
            else if(Dado("Effective")=="Restricted" && escopos.All(k=>Dado(k)=="Undefined"))
                linhas.Add(L("Padrão do Windows. Nenhum escopo definido.","Windows default. No explicit scope."));
            foreach(var k in new[]{"Effective","Language"}.Concat(escopos))
                if(Dado(k)!=null)linhas.Add(k+"="+Dado(k));
            return string.Join(Environment.NewLine,linhas);
        }
    }

}
