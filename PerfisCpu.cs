using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace WatchBits
{
    internal sealed class PerfilCpu
    {
        internal readonly string Id,Fornecedor,Pt,En;
        internal readonly uint Valor;
        internal readonly bool HyperV;
        internal bool Reduz {get{return Id.StartsWith("desligar-",StringComparison.Ordinal);}}
        internal string Nome {get{return Visual.EN?En:Pt;}}
        PerfilCpu(string id,string fornecedor,uint valor,string pt,string en,bool vm=false)
        {Id=id;Fornecedor=fornecedor;Valor=valor;Pt=pt;En=en;HyperV=vm;}

        // Catálogo local do WatchBits. O mesmo valor pode ter significados diferentes em Intel e AMD.
        const string Intel="GenuineIntel",Amd="AuthenticAMD";
        static readonly PerfilCpu[] todos={
            new PerfilCpu("padrao","",0,"Padrão do Windows","Windows defaults"),
            new PerfilCpu("ssbd","",8,"SSBD, Spectre v2 e Meltdown","SSBD, Spectre v2 and Meltdown"),
            new PerfilCpu("intel-full",Intel,72,"Mitigações Intel com HT","Intel mitigations with HT",true),
            new PerfilCpu("intel-full-semht",Intel,8264,"Mitigações Intel sem HT","Intel mitigations without HT",true),
            new PerfilCpu("intel-bhi",Intel,8388608,"Histórico de desvios (BHI)","Branch History Injection (BHI)"),
            new PerfilCpu("intel-completo",Intel,8396872,"Mitigações Intel e BHI sem HT","Intel mitigations and BHI without HT",true),
            new PerfilCpu("amd-arm-v2",Amd,64,"Spectre v2 entre usuário e kernel","Spectre v2 between user and kernel"),
            new PerfilCpu("amd-completo",Amd,72,"Spectre v2 e SSBD para AMD","AMD Spectre v2 and SSBD",true),
            new PerfilCpu("amd-btc",Amd,16777280,"Confusão de desvios (BTC)","Branch Type Confusion (BTC)"),
            new PerfilCpu("amd-inception",Amd,67108928,"Inception (SRSO)","Inception (SRSO)"),
            new PerfilCpu("desligar-v2","",1,"Desativar Spectre v2","Disable Spectre v2"),
            new PerfilCpu("desligar-tudo","",3,"Desativar o conjunto de mitigações","Disable the mitigation set")
        };

        internal static PerfilCpu[] Disponiveis(string fabricante)
        {
            if(fabricante!=Intel && fabricante!=Amd)return new PerfilCpu[0];
            return todos.Where(p=>p.Fornecedor=="" || p.Fornecedor==fabricante).ToArray();
        }

        internal static EstadoCpu Prever(string fabricante,EstadoCpu atual,bool hyperV,IEnumerable<string> ids)
        {
            var itens=ids.Distinct().ToArray();
            var escolhas=Disponiveis(fabricante).Where(p=>itens.Contains(p.Id)).ToArray();
            if(itens.Length==0 || itens.Length!=escolhas.Length || (itens.Length>1 && itens.Contains("padrao")))
                throw new ArgumentException(Visual.EN?"Invalid profile selection.":"Seleção de perfis inválida.");
            if(itens.Contains("padrao"))return new EstadoCpu(null,null,null);
            uint valor=0;
            foreach(var p in escolhas)valor|=p.Valor;
            return new EstadoCpu(valor,3,hyperV && escolhas.Any(p=>p.HyperV)?"1.0":atual.Vm);
        }

        internal static string Descrever(string fabricante,EstadoCpu estado)
        {
            if(estado==null)return Visual.T("Sem dados");
            if(estado.Valor==null && estado.Mascara==null && estado.Vm==null)return Visual.T("Padrão do Windows");
            var p=Disponiveis(fabricante).FirstOrDefault(x=>x.Id!="padrao" && x.Valor==estado.Valor && estado.Mascara==3);
            if(p!=null)return p.Nome;
            if(!estado.Valor.HasValue || !estado.Mascara.HasValue || estado.Mascara==0)
                return Visual.EN?"Partial settings":"Configuração parcial";
            return Visual.EN?"Custom settings":"Configuração personalizada";
        }
    }

    internal sealed class EstadoCpu
    {
        internal readonly uint? Valor,Mascara;
        internal readonly string Vm;
        internal const string Memoria=@"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management";
        internal const string Virtualizacao=@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Virtualization";
        internal const string Substituicao="FeatureSettingsOverride",Filtro="FeatureSettingsOverrideMask",
            Versao="MinVmVersionForCpuBasedMitigations";

        internal EstadoCpu(uint? valor,uint? mascara,string vm)
        {
            if(vm!=null && !Regex.IsMatch(vm,@"\A[0-9]{1,3}\.[0-9]{1,3}\z"))throw new InvalidDataException(Versao);
            Valor=valor;Mascara=mascara;Vm=vm;
        }
        internal bool Mesmo(EstadoCpu outro)
        {return outro!=null && outro.Valor==Valor && outro.Mascara==Mascara && outro.Vm==Vm;}

        static object LerValor(RegistryKey chave,string nome,RegistryValueKind tipo)
        {
            var v=chave.GetValue(nome,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
            if(v==null && !chave.GetValueNames().Contains(nome,StringComparer.OrdinalIgnoreCase))return null;
            if(v==null || chave.GetValueKind(nome)!=tipo)throw new InvalidDataException(nome);
            return v;
        }
        static uint? Numero(RegistryKey chave,string nome)
        {
            var v=LerValor(chave,nome,RegistryValueKind.DWord);
            return v==null?(uint?)null:unchecked((uint)(int)v);
        }
        internal static EstadoCpu Ler()
        {
            using(var m=Registry.LocalMachine.OpenSubKey(Memoria))
            using(var v=Registry.LocalMachine.OpenSubKey(Virtualizacao)){
                if(m==null)throw new IOException(Visual.T("Sem dados"));
                return new EstadoCpu(Numero(m,Substituicao),Numero(m,Filtro),v==null?null:(string)LerValor(v,Versao,RegistryValueKind.String));
            }
        }
        internal static bool TemHyperV()
        {
            using(var servico=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\vmms"))
                return servico!=null;
        }
        static void Definir(RegistryKey chave,string nome,uint? valor)
        {
            if(valor.HasValue)chave.SetValue(nome,unchecked((int)valor.Value),RegistryValueKind.DWord);
            else chave.DeleteValue(nome,false);
        }
        static void Gravar(EstadoCpu de,EstadoCpu para)
        {
            if(!Sistema.Admin)throw new UnauthorizedAccessException();
            using(var m=Registry.LocalMachine.OpenSubKey(Memoria,true))
            using(var v=de.Vm==para.Vm?null:Registry.LocalMachine.OpenSubKey(Virtualizacao,true)){
                if(m==null || (de.Vm!=para.Vm && v==null))throw new UnauthorizedAccessException();
                if(!de.Mesmo(Ler()))throw Mudou();
                if(de.Valor!=para.Valor)Definir(m,Substituicao,para.Valor);
                if(de.Mascara!=para.Mascara)Definir(m,Filtro,para.Mascara);
                if(v!=null){
                    if(para.Vm==null)v.DeleteValue(Versao,false);
                    else v.SetValue(Versao,para.Vm,RegistryValueKind.String);
                }
            }
        }
        static Exception Mudou()
        {return new InvalidOperationException(Visual.EN?"CPU settings changed. Refresh and review again.":"Os ajustes da CPU mudaram. Atualize e revise novamente.");}

        internal string[] Campos()
        {
            string ausente=Visual.EN?"Not set":"Ausente";
            return new[]{Valor.HasValue?Valor.Value.ToString():ausente,Mascara.HasValue?Mascara.Value.ToString():ausente,Vm??ausente};
        }

        internal static string Aplicar(EstadoCpu antes,EstadoCpu alvo)
        {
            if(!Sistema.Admin)throw new UnauthorizedAccessException();
            return Executar(antes,alvo,Ler,CopiasCpu.Salvar,Gravar);
        }
        internal static string Executar(EstadoCpu antes,EstadoCpu alvo,Func<EstadoCpu> ler,
            Func<EstadoCpu,string> salvar,Action<EstadoCpu,EstadoCpu> gravar)
        {
            if(alvo==null || antes==null || antes.Mesmo(alvo) || !antes.Mesmo(ler()))throw Mudou();
            string copia=salvar(antes);
            if(string.IsNullOrWhiteSpace(copia) || !antes.Mesmo(ler()))throw Mudou();
            try{
                gravar(antes,alvo);
                if(!alvo.Mesmo(ler()))throw new IOException(Visual.EN?"Verification failed.":"Falha de verificação.");
                return copia;
            }catch(Exception e){
                bool voltou=false;
                try{
                    var agora=ler();
                    if(!antes.Mesmo(agora) && (agora.Valor==antes.Valor || agora.Valor==alvo.Valor) &&
                        (agora.Mascara==antes.Mascara || agora.Mascara==alvo.Mascara) && (agora.Vm==antes.Vm || agora.Vm==alvo.Vm))
                        gravar(agora,antes);
                    voltou=antes.Mesmo(ler());
                }catch(Exception){ }
                string mensagem=voltou?(Visual.EN?"Previous settings verified.":"Configuração anterior conferida."):
                    (Visual.EN?"Check the settings and backup ":"Confira a configuração e o backup ")+copia;
                throw new IOException(e.Message+"\n"+mensagem,e);
            }
        }
    }
}
