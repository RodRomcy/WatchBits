using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace WatchBits
{
    internal enum AcaoVbs { Testar, Restaurar, Ativar, Padrao }

    // Nos testes todas as leituras e gravações passam por um registro em memória.
    internal interface IRegistroVbs
    {
        object Ler(string caminho,string campo);
        void VerificarAcesso(string caminho);
        void Trocar(string caminho,string campo,object antes,object depois);
    }

    internal sealed class RegistroVbs : IRegistroVbs
    {
        static object Valor(RegistryKey chave,string campo)
        {
            if(chave==null || !chave.GetValueNames().Contains(campo,StringComparer.OrdinalIgnoreCase))return null;
            var tipo=campo==ControleVbs.EstadoOriginal?RegistryValueKind.String:RegistryValueKind.DWord;
            if(chave.GetValueKind(campo)!=tipo)throw new InvalidDataException(ControleVbs.Invalido);
            return chave.GetValue(campo,null,RegistryValueOptions.DoNotExpandEnvironmentNames)
                ?? (object)DBNull.Value; // Nunca tratar uma leitura incompleta como valor ausente.
        }
        public object Ler(string caminho,string campo)
        {
            using(var k=Registry.LocalMachine.OpenSubKey(caminho))return Valor(k,campo);
        }
        public void VerificarAcesso(string caminho)
        {
            using(var k=Registry.LocalMachine.OpenSubKey(caminho,true))
                if(k==null)throw new InvalidOperationException(Visual.T("O Windows não disponibilizou a chave local."));
        }
        public void Trocar(string caminho,string campo,object antes,object depois)
        {
            using(var k=caminho==ControleVbs.Backup && antes==null?
                Registry.LocalMachine.CreateSubKey(caminho):Registry.LocalMachine.OpenSubKey(caminho,true)){
                if(k==null || !object.Equals(Valor(k,campo),antes))throw new InvalidOperationException(ControleVbs.Mudou);
                if(depois==null)k.DeleteValue(campo);
                else k.SetValue(campo,depois,campo==ControleVbs.EstadoOriginal?RegistryValueKind.String:RegistryValueKind.DWord);
                if(caminho==ControleVbs.Backup)k.Flush();
            }
        }
    }

    internal sealed class ControleVbs
    {
        internal const string Local=@"SYSTEM\CurrentControlSet\Control\DeviceGuard";
        internal const string Ci=Local+@"\Scenarios\HypervisorEnforcedCodeIntegrity";
        internal const string Nome="EnableVirtualizationBasedSecurity";
        internal const string Backup=@"SOFTWARE\Vigia\GamerV1", EstadoOriginal="EstadoOriginal";
        internal const string Invalido="Formato de configuração ou backup de VBS inválido.";
        internal static string Mudou {get{return Visual.T("A configuração mudou. Atualize com F5 antes de continuar.");}}

        internal int? Vbs,Hvci,AnteriorVbs,AnteriorHvci;
        internal string Copia,Bloqueio;
        internal int Status;
        long boot,bootOriginal;
        int[] ativos,previstos;

        internal static int? Opcao(object v)
        {
            if(v==null)return null;
            if(!(v is int) || ((int)v!=0 && (int)v!=1))throw new InvalidDataException(Invalido);
            return (int)v;
        }
        static bool Marcado(object v){return v!=null && !object.Equals(v,0);}
        static string Politica(IRegistroVbs r)
        {
            foreach(var caminho in new[]{@"SOFTWARE\Policies\Microsoft\Windows\DeviceGuard",
                @"SOFTWARE\Microsoft\PolicyManager\current\device\DeviceGuard",
                @"SOFTWARE\Microsoft\PolicyManager\current\device\VirtualizationBasedTechnology"})
                foreach(var campo in new[]{Nome,"HypervisorEnforcedCodeIntegrity","LsaCfgFlags"})
                    if(r.Ler(caminho,campo)!=null)return "O Device Guard é gerenciado por política.";
            foreach(var caminho in new[]{Local,Ci,Local+@"\Scenarios\CredentialGuard"})
                foreach(var campo in new[]{"Locked","Mandatory"})
                    if(Marcado(r.Ler(caminho,campo)))return "Existe um bloqueio ou uma configuração obrigatória do Device Guard.";
            if(Marcado(r.Ler(@"SYSTEM\CurrentControlSet\Control\Lsa","LsaCfgFlags")) ||
               Marcado(r.Ler(Local+@"\Scenarios\CredentialGuard","Enabled")))return "O Credential Guard está configurado.";
            return null;
        }
        static int? Decodificar(string v){return v=="-1"?(int?)null:int.Parse(v,CultureInfo.InvariantCulture);}
        static string Codificar(int? v){return (v??-1).ToString(CultureInfo.InvariantCulture);}
        internal string Formatar()
        {
            return "v1|"+Codificar(Vbs)+"|"+Codificar(Hvci)+"|"+boot.ToString(CultureInfo.InvariantCulture);
        }

        internal static ControleVbs Ler(IRegistroVbs r,Dictionary<string,object> guard,long inicializacao)
        {
            var ativo=Protecoes.Servicos(guard,"SecurityServicesRunning");
            var previsto=Protecoes.Servicos(guard,"SecurityServicesConfigured");
            object codigo;
            if(!guard.TryGetValue("VirtualizationBasedSecurityStatus",out codigo) || codigo==null ||
                ativo==null || previsto==null || inicializacao<1000000000000000L || inicializacao>DateTime.MaxValue.Ticks)
                throw new InvalidDataException("O Windows não confirmou o estado das proteções.");
            var c=new ControleVbs{
                Status=Convert.ToInt32(codigo),ativos=ativo,previstos=previsto,boot=inicializacao,
                Vbs=Opcao(r.Ler(Local,Nome)),Hvci=Opcao(r.Ler(Ci,"Enabled")),Bloqueio=Politica(r)
            };
            if(c.Status<0 || c.Status>2 || (c.Status!=2 && ativo.Contains(2)))c.Bloqueio="O Windows não confirmou o estado das proteções.";
            if(c.Bloqueio==null && ativo.Concat(previsto).Any(i=>i!=0 && i!=2 && i!=7))
                c.Bloqueio="Outro serviço do VBS está configurado ou ativo.";
            object original=r.Ler(Backup,EstadoOriginal);
            if(original!=null){
                c.Copia=original as string;
                var m=Regex.Match(c.Copia??"",@"\Av1\|(-1|0|1)\|(-1|0|1)\|([0-9]{16,19})\z");
                if(!m.Success || !long.TryParse(m.Groups[3].Value,NumberStyles.None,CultureInfo.InvariantCulture,out c.bootOriginal)
                    || c.bootOriginal<=0 || c.bootOriginal>DateTime.MaxValue.Ticks)throw new InvalidDataException(Invalido);
                c.AnteriorVbs=Decodificar(m.Groups[1].Value);
                c.AnteriorHvci=Decodificar(m.Groups[2].Value);
                if((c.Vbs!=0 && c.Vbs!=c.AnteriorVbs) || (c.Hvci!=0 && c.Hvci!=c.AnteriorHvci))
                    c.Bloqueio="As preferências mudaram fora do teste. O backup foi preservado.";
            }
            return c;
        }

        internal AcaoVbs Teste {get{return Copia==null?AcaoVbs.Testar:AcaoVbs.Restaurar;}}
        internal bool Permite(AcaoVbs acao)
        {
            if(Bloqueio!=null)return false;
            if(Copia!=null)return acao==AcaoVbs.Restaurar;
            switch(acao){
                case AcaoVbs.Testar:return Status==2 && (Vbs!=0 || Hvci!=0);
                case AcaoVbs.Ativar:return Vbs!=1;
                case AcaoVbs.Padrao:return Vbs.HasValue;
                default:return false;
            }
        }
        internal string Aviso()
        {
            if(Bloqueio!=null)return Visual.T(Bloqueio);
            if(Copia==null)return Status==2 && Vbs==0 && Hvci==0?
                Visual.T("As preferências já estão desativadas. Reinicie e confira o estado real."):"";
            if(Vbs!=0 || Hvci!=0)return Visual.T("Restauração pendente. Confira a cópia antes de encerrar o teste.");
            if(boot==bootOriginal)return Visual.T("Cópia salva. Reinicie o PC para verificar o resultado.");
            return Visual.T(Status==0 && !ativos.Contains(2) && !previstos.Contains(2)?
                "O Windows confirmou VBS e HVCI desligados. O backup está disponível.":
                "O Windows ainda informa VBS ou HVCI configurado ou ativo. O backup está disponível.");
        }

        bool Mesmo(ControleVbs outro)
        {
            return outro!=null && Vbs==outro.Vbs && Hvci==outro.Hvci && Copia==outro.Copia && boot==outro.boot &&
                Status==outro.Status && ativos.SequenceEqual(outro.ativos) && previstos.SequenceEqual(outro.previstos);
        }
        static void Conferir(IRegistroVbs r,string caminho,string campo,object valor)
        {
            if(!object.Equals(r.Ler(caminho,campo),valor))throw new IOException(Mudou);
        }
        static void Gravar(IRegistroVbs r,string caminho,string campo,object antes,object depois)
        {
            if(!object.Equals(antes,depois))r.Trocar(caminho,campo,antes,depois);
            Conferir(r,caminho,campo,depois);
        }

        internal void Aplicar(AcaoVbs acao)
        {
            if(!Sistema.Admin)throw new UnauthorizedAccessException();
            using(var trava=new Mutex(false,@"Global\WatchBits.Vbs.GamerV1")){
                try{if(!trava.WaitOne(0))throw new InvalidOperationException(Mudou);}
                catch(AbandonedMutexException){ /* A próxima leitura valida inclusive um teste interrompido. */ }
                try{
                    var r=new RegistroVbs();
                    Executar(acao,r,()=>Consulta.LerControleVbs(r,Consulta.DeviceGuard()));
                }finally{trava.ReleaseMutex();}
            }
        }

        internal void Executar(AcaoVbs acao,IRegistroVbs r,Func<ControleVbs> consultar)
        {
            var atual=consultar();
            if(!Permite(acao) || !Mesmo(atual) || !atual.Permite(acao))throw new InvalidOperationException(Mudou);
            if(acao!=AcaoVbs.Restaurar || Vbs!=AnteriorVbs)r.VerificarAcesso(Local);
            if(acao==AcaoVbs.Ativar || acao==AcaoVbs.Padrao){
                Conferir(r,Backup,EstadoOriginal,null);
                Gravar(r,Local,Nome,Vbs,acao==AcaoVbs.Ativar?(int?)1:null);
                return;
            }
            if(acao!=AcaoVbs.Restaurar || Hvci!=AnteriorHvci)r.VerificarAcesso(Ci);
            if(acao==AcaoVbs.Restaurar){
                r.VerificarAcesso(Backup);
                // Após uma interrupção, cada campo pode já estar restaurado. Não desligar de novo.
                Conferir(r,Backup,EstadoOriginal,Copia);
                Conferir(r,Ci,"Enabled",Hvci);
                Gravar(r,Local,Nome,Vbs,AnteriorVbs);
                Gravar(r,Ci,"Enabled",Hvci,AnteriorHvci);
                Conferir(r,Local,Nome,AnteriorVbs);
                Gravar(r,Backup,EstadoOriginal,Copia,null);
                return;
            }

            string salvo=Formatar();
            Gravar(r,Backup,EstadoOriginal,null,salvo);
            var desfazer=new Stack<Action>();
            try{
                Conferir(r,Local,Nome,Vbs);
                Conferir(r,Ci,"Enabled",Hvci);
                if(Politica(r)!=null)throw new InvalidOperationException(Mudou);
                foreach(bool ci in new[]{true,false}){
                    string caminho=ci?Ci:Local,campo=ci?"Enabled":Nome;
                    int? antes=ci?Hvci:Vbs;
                    if(antes==0)continue;
                    Conferir(r,Backup,EstadoOriginal,salvo);
                    r.Trocar(caminho,campo,antes,0);
                    desfazer.Push(()=>Gravar(r,caminho,campo,0,antes));
                    Conferir(r,caminho,campo,0);
                }
                Conferir(r,Local,Nome,0);
                Conferir(r,Ci,"Enabled",0);
                Conferir(r,Backup,EstadoOriginal,salvo);
            }catch(Exception ex){
                bool falha=false;
                while(desfazer.Count>0){
                    try{desfazer.Pop()();}catch{falha=true;}
                }
                throw new IOException(Visual.T(falha?"Reversão incompleta. Confira o backup e use Restaurar.":
                    "O teste falhou. Confira as preferências e o backup antes de continuar.")+" "+ex.Message,ex);
            }
        }
    }
}
