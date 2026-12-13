using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;

namespace WatchBits
{
    internal static class CopiasCpu
    {
        internal static readonly string Raiz=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"MitigacoesEspeculativas");
        internal static readonly string Pasta=Path.Combine(Raiz,"Backup");
        const string Cabecalho="Windows Registry Editor Version 5.00";
        const string Data="yyyyMMdd_HHmmss";
        const string Seguranca="O:BAD:P(A;OICI;FA;;;BA)(A;OICI;FA;;;SY)";
        static Exception Invalida(){
            return new InvalidDataException(Visual.EN?"Invalid or untrusted CPU backup. Check the protected folder and the file pair.":
                "Backup da CPU inválido ou sem proteção. Confira a pasta protegida e o par de arquivos.");
        }
        static bool Confiavel(SecurityIdentifier sid){
            return sid!=null && (sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || sid.IsWellKnown(WellKnownSidType.LocalSystemSid));
        }
        internal static bool Segura(FileSystemSecurity regras,bool pasta)
        {
            if(!Confiavel(regras.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier) ||
                (pasta && !regras.AreAccessRulesProtected))return false;
            var acl=new RawSecurityDescriptor(regras.GetSecurityDescriptorBinaryForm(),0).DiscretionaryAcl;
            if(acl==null || acl.Count==0)return false;
            foreach(GenericAce ace in acl){
                var a=ace as CommonAce;
                if(a==null || a.IsCallback || a.AceQualifier!=AceQualifier.AccessAllowed || !Confiavel(a.SecurityIdentifier))return false;
            }
            return true;
        }
        static bool Preparar(bool criar)
        {
            if(!Sistema.Admin)throw new UnauthorizedAccessException();
            foreach(var dir in new[]{Raiz,Pasta}){
                if(!Directory.Exists(dir)){
                    if(!criar)return false;
                    var regras=new DirectorySecurity();
                    regras.SetSecurityDescriptorSddlForm(Seguranca);
                    Directory.CreateDirectory(dir,regras);
                }
                if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0 || !Segura(Directory.GetAccessControl(dir),true))throw Invalida();
            }
            return true;
        }

        internal static string DataVisivel(string id)
        {
            DateTime t;
            if(!DateTime.TryParseExact(id,Data,CultureInfo.InvariantCulture,DateTimeStyles.None,out t))throw Invalida();
            return t.ToString(Visual.EN?"yyyy-MM-dd HH:mm:ss":"dd/MM/yyyy HH:mm:ss",CultureInfo.InvariantCulture);
        }
        static string Caminho(string id,bool vm)
        {
            DataVisivel(id);
            return Path.Combine(Pasta,(vm?"Virtualizacao_":"Memoria_")+id+".reg");
        }
        internal static string[] Listar()
        {
            if(!Preparar(false))return new string[0];
            return Directory.EnumerateFiles(Pasta,"Memoria_*.reg").Select(p=>Path.GetFileNameWithoutExtension(p).Substring(8))
                .Where(id=>{DateTime t;return DateTime.TryParseExact(id,Data,CultureInfo.InvariantCulture,DateTimeStyles.None,out t)
                    && File.Exists(Caminho(id,true));}).OrderByDescending(s=>s,StringComparer.Ordinal).ToArray();
        }
        static string Secao(bool vm){return @"[HKEY_LOCAL_MACHINE\"+(vm?EstadoCpu.Virtualizacao:EstadoCpu.Memoria)+"]";}
        internal static string Formatar(EstadoCpu e,bool vm)
        {
            var b=new StringBuilder().AppendLine(Cabecalho).AppendLine();
            if(vm){
                if(e.Vm!=null)b.AppendLine(Secao(true)).AppendLine("\""+EstadoCpu.Versao+"\"=\""+e.Vm+"\"");
            }else{
                if(e.Valor.HasValue || e.Mascara.HasValue)b.AppendLine(Secao(false));
                if(e.Valor.HasValue)b.AppendLine("\""+EstadoCpu.Substituicao+"\"=dword:"+e.Valor.Value.ToString("x8"));
                if(e.Mascara.HasValue)b.AppendLine("\""+EstadoCpu.Filtro+"\"=dword:"+e.Mascara.Value.ToString("x8"));
            }
            return b.ToString();
        }
        // O arquivo é dado, nunca é importado. Cada metade só pode conter sua própria seção.
        internal static EstadoCpu Interpretar(string memoria,string virtualizacao)
        {
            uint? valor=null,mascara=null;
            string versao=null;
            foreach(bool vm in new[]{false,true}){
                var texto=vm?virtualizacao:memoria;
                if(string.IsNullOrEmpty(texto) || texto.Length>4096)throw Invalida();
                var l=texto.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim()).Where(s=>s!="").ToArray();
                if(l.Length==0 || l[0]!=Cabecalho)throw Invalida();
                if(l.Length==1)continue;
                if(l.Length<3 || l[1]!=Secao(vm))throw Invalida();
                foreach(string linha in l.Skip(2)){
                    if(vm){
                        var m=Regex.Match(linha,"^\""+EstadoCpu.Versao+"\"=\"([0-9]{1,3}\\.[0-9]{1,3})\"$");
                        if(!m.Success || versao!=null)throw Invalida();
                        versao=m.Groups[1].Value;
                    }else{
                        var m=Regex.Match(linha,"^\"(FeatureSettingsOverride(?:Mask)?)\"=dword:([0-9a-fA-F]{8})$");
                        if(!m.Success)throw Invalida();
                        uint v=Convert.ToUInt32(m.Groups[2].Value,16);
                        if(m.Groups[1].Value==EstadoCpu.Filtro && mascara==null)mascara=v;
                        else if(m.Groups[1].Value==EstadoCpu.Substituicao && valor==null)valor=v;
                        else throw Invalida();
                    }
                }
            }
            return new EstadoCpu(valor,mascara,versao);
        }
        static string LerArquivo(string caminho)
        {
            if((File.GetAttributes(caminho)&FileAttributes.ReparsePoint)!=0)throw Invalida();
            using(var s=new FileStream(caminho,FileMode.Open,FileAccess.Read,FileShare.Read)){
                if(s.Length>4096 || !Segura(s.GetAccessControl(),false))throw Invalida();
                using(var leitor=new StreamReader(s,new UnicodeEncoding(false,true,true),true))return leitor.ReadToEnd();
            }
        }
        internal static EstadoCpu Ler(string id)
        {
            if(!Preparar(false))throw Invalida();
            return Interpretar(LerArquivo(Caminho(id,false)),LerArquivo(Caminho(id,true)));
        }
        static void Criar(string arquivo,string texto,Encoding codificacao)
        {
            var acesso=new FileSecurity();
            acesso.SetSecurityDescriptorSddlForm("O:BAD:P(A;;FA;;;BA)(A;;FA;;;SY)");
            using(var s=new FileStream(arquivo,FileMode.CreateNew,FileSystemRights.Write,FileShare.None,4096,FileOptions.None,acesso))
            using(var w=new StreamWriter(s,codificacao))w.Write(texto);
        }
        internal static string Salvar(EstadoCpu estado)
        {
            Preparar(true);
            var agora=DateTime.Now;
            for(int i=0;i<60;i++){
                string id=agora.AddSeconds(i).ToString(Data,CultureInfo.InvariantCulture);
                string resumo=Path.Combine(Pasta,"Resumo_"+id+".txt");
                if(File.Exists(resumo) || File.Exists(Caminho(id,false)) || File.Exists(Caminho(id,true)))continue;
                Criar(Caminho(id,false),Formatar(estado,false),Encoding.Unicode);
                Criar(Caminho(id,true),Formatar(estado,true),Encoding.Unicode);
                if(!estado.Mesmo(Ler(id)))throw Invalida();
                var campos=estado.Campos();
                Criar(resumo,"WatchBits    "+DataVisivel(id)+"\r\n"+EstadoCpu.Substituicao+" = "+campos[0]+
                    "\r\n"+EstadoCpu.Filtro+" = "+campos[1]+"\r\n"+EstadoCpu.Versao+" = "+campos[2]+"\r\n",Encoding.UTF8);
                return id;
            }
            throw Invalida();
        }
    }
}
