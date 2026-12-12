using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Management;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace WatchBits
{
    internal sealed class Entrada
    {
        public string Nome { get; set; }
        public string Origem { get; set; }
        public string Detalhe { get; set; }
        public string Estado { get; set; }
        public bool? Ativa { get; set; }
        public bool Admin;
        public string Chave;
        public string Categoria;
        public string Motivo;
        public Action<string> Alterar;
        public bool Servico { get { return Categoria == "Serviços"; } }
        public string OrigemTela { get { return Visual.T(Origem); } }
        public string EstadoTela { get { return Visual.T(Estado); } }
        public string AcessoTela { get { return Visual.T(Acesso); } }
        public System.Windows.Media.Brush Cor { get { return Visual.Tinta(Ativa == true ? "#056747" : "#586981"); } }
        public string Acesso { get { return Alterar==null ? "No Windows" : Admin && !Sistema.Admin ? "Administrador" : "No painel"; } }
    }

    internal sealed partial class Arranque
    {
        const string Versao = @"SOFTWARE\Microsoft\Windows\CurrentVersion\";
        const string Aprovados = Versao + @"Explorer\StartupApproved\";
        public List<Entrada> Itens = new List<Entrada>();
        public List<string> Falhas = new List<string>();

        internal static Arranque Ler(string classe)
        {
            var lista = new Arranque();
            if(classe == "Aplicativos")
            {
                foreach(bool maquina in new []{false,true})
                {
                    foreach(string chave in new[]{"Run", "RunOnce", @"Policies\Explorer\Run"})
                        lista.Tentar(chave, () => lista.Registro(maquina,false,chave));
                    if(maquina)
                        foreach(string chave in new[]{"Run","RunOnce"})
                            lista.Tentar(chave+" 32 bits", () => lista.Registro(true,true,chave));
                    lista.Tentar("Pasta Inicializar",() => lista.Pasta(maquina));
                }
            }
            else if(classe == "Serviços") lista.Tentar("Serviços",lista.Servicos);
            else if(classe == "Tarefas") lista.Tentar("Agendador",lista.Tarefas);
            return lista;
        }

        void Tentar(string fonte, Action acao)
        {
            try { acao(); }
            catch(Exception ex) { Falhas.Add(fonte + "  (0x"+ex.HResult.ToString("X8")+")"); }
        }

        internal static bool? Situacao(object dado)
        {
            if(dado==null) return true;
            var b = dado as byte[];
            if(b==null || b.Length!=12 || b[1]!=0 || b[2]!=0 || b[3]!=0) return null;
            if(b[0]==2 || b[0]==6) return true;
            if(b[0]==3 || b[0]==7) return false;
            return null;
        }

        internal static byte[] Aprovar(object dado, bool ativar)
        {
            if(Situacao(dado)==null) throw new InvalidOperationException("Formato não reconhecido.");
            var bytes = new byte[12];
            bytes[0] = (byte)((dado!=null && ((byte[])dado)[0]>=6 ? 6 : 2)+(ativar ? 0 : 1));
            if(!ativar) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(bytes,4);
            return bytes;
        }

        static bool Protegido(string valor)
        {
            return Regex.IsMatch(valor,@"defender|senseir|antivirus|antimalware|securityhealth|security center|crowdstrike|sentinelone|malwarebytes|sophos|avast|kaspersky|eset service|norton|mcafee|endpoint security|firewall|bitlocker|credential guard",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        }

        internal static void Conferir(bool confere)
        {
            if(!confere) throw new InvalidOperationException("O item mudou ou saiu da lista. Atualize o painel antes de continuar.");
        }

        static RegistryKey Raiz(bool maquina) { return maquina ? Registry.LocalMachine : Registry.CurrentUser; }
        static object Dado(bool maquina, string caminho, string nome)
        {
            using(var k = Raiz(maquina).OpenSubKey(caminho))
                return k == null ? null : k.GetValue(nome,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
        }

        void IncluirApp(bool maquina, string grupo, string id, string origem, string caminho, string valor, Func<bool> confere)
        {
            string aprovacao = Aprovados + grupo;
            object info = grupo == null ? null : Dado(maquina,aprovacao,id);
            bool? habilitada = grupo == null ? (bool?)null : Situacao(info);
            var e = new Entrada {
                Categoria="Aplicativos", Origem=origem, Chave=caminho+"|"+id, Nome=id, Admin=maquina,
                Detalhe=caminho+"   ·   "+valor, Ativa=habilitada,
                Estado=grupo==null ? (origem.StartsWith("RunOnce") ? "Uma vez" : "Por política") :
                    habilitada==true ? "Habilitado" : habilitada==false ? "Desabilitado" : "Indefinido"
            };
            if(grupo==null || !habilitada.HasValue || Protegido(id+" "+valor))
                e.Motivo="Use o controle do aplicativo ou a ferramenta do Windows para esta entrada.";
            else e.Alterar=modo=>{
                object agora = Dado(maquina,aprovacao,id);
                Conferir(confere() && Situacao(agora)==habilitada);
                bool ligar=modo=="Ativar";
                var novo = Aprovar(agora,ligar);
                using(var k=Raiz(maquina).CreateSubKey(aprovacao))
                    k.SetValue(id,novo,RegistryValueKind.Binary);
                Conferir(Situacao(Dado(maquina,aprovacao,id))==ligar);
            };
            Itens.Add(e);
        }
        void Registro(bool maquina,bool x86,string area)
        {
            string local=(x86 ? @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\" : Versao)+area;
            string rotulo=(area=="Run"?"Registro":area=="RunOnce"?"RunOnce":"Política")+
                (x86?" 32 bits":"")+(maquina?" · PC":" · Usuário");
            using(var k=Raiz(maquina).OpenSubKey(local))
            {
                if(k==null) return;
                foreach(string id in k.GetValueNames())
                {
                    string programa = k.GetValue(id,null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                    if(String.IsNullOrEmpty(id) || string.IsNullOrWhiteSpace(programa)) continue;
                    IncluirApp(maquina,area=="Run" ? (x86?"Run32":"Run") : null,id,rotulo,
                        (maquina ? @"HKLM\" : @"HKCU\")+local,programa,()=> object.Equals(Dado(maquina,local,id),programa));
                }
            }
        }

        void Pasta(bool maquina)
        {
            string pasta=Environment.GetFolderPath(maquina ? Environment.SpecialFolder.CommonStartup : Environment.SpecialFolder.Startup);
            if(!Directory.Exists(pasta)) return;
            foreach(string caminho in Directory.GetFiles(pasta))
            {
                var f=new FileInfo(caminho);
                if(f.Name.Equals("desktop.ini",StringComparison.OrdinalIgnoreCase)) continue;
                long tamanho = f.Length;
                DateTime data = f.LastWriteTimeUtc;
                IncluirApp(maquina,"StartupFolder",f.Name,maquina?"Inicializar · PC":"Inicializar · Usuário",
                    pasta,f.Name,()=> { f.Refresh(); return f.Exists && f.Length==tamanho && f.LastWriteTimeUtc==data; });
            }
        }
    }
}
