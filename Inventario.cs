using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace WatchBits
{
    public sealed partial class Equipamento
    {
        public string Memoria {get;set;}
        public string[] Placas {get;set;}
        public string SecureBoot {get;set;}
        public string Tpm {get;set;}
        public string Unidade {get;set;}
        public string Modelo {get;set;}
        internal uint? DiscoWindows;
        public string Livre {get;set;}
        public Equipamento()
        {
            Discos=new DiscoPc[0];
            Saude=new SaudeUnidade();
            Sensores=new SensorPc[0];
            Memoria=SecureBoot=Tpm=Unidade="Sem dados";
            Placas=new[]{"Sem dados"};
            Modelo=Livre=TipoRam=MarcaPlaca="";
            PlacaMae=Bios=Velocidade=Plano="Sem dados";
            PerfilRam="Não confirmado";
            CanaisRam="Canais não confirmados";
            FonteCanaisRam="O firmware não identificou os canais com precisão";
            IntercalacaoRam="";
            Telas=Drivers=Modulos=new string[0];
            DriversVideo=new DriverVideo[0];
        }
    }
    internal static partial class Inventario
    {
        const string Storage=@"root\Microsoft\Windows\Storage";
        const string Cim=@"root\cimv2";
        static List<Dictionary<string,string>> Ler(string ns,string tabela,string campos)
        {
            var dados=new List<Dictionary<string,string>>();
            using(var q=new ManagementObjectSearcher(ns,"SELECT "+campos+" FROM "+tabela))
            {
                q.Options.Timeout=TimeSpan.FromSeconds(5);
                using(var saida=q.Get())
                foreach(ManagementObject obj in saida)
                using(obj)
                {
                    var d=new Dictionary<string,string>();
                    foreach(var nome in campos.Split(',')) d[nome]=Convert.ToString(obj[nome]).Trim();
                    dados.Add(d);
                }
            }
            return dados;
        }


        internal static string[] SelecionarPlacas(IEnumerable<Dictionary<string,string>> gpus,Dictionary<string,bool> tipos)
        {
            var lista=new List<string>();
            foreach(var gpu in gpus)
            {
                string nome=gpu["Name"];
                if(!Habilitada(gpu))continue;
                bool integrada;
                string categoria=tipos.TryGetValue(nome,out integrada) ? (integrada?"integrada":"dedicada") : "";
                lista.Add(nome+(categoria.Length==0?"":"  ·  "+categoria));
            }
            return lista.Count>0 ? lista.ToArray() : new[]{"Nenhuma GPU confirmada"};
        }
        static string Boot()
        {
            object valor=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\SecureBoot\State","UEFISecureBootEnabled",null);
            return object.Equals(valor,1)?"Ativo":object.Equals(valor,0)?"Desativado":"Sem dados";
        }

        [DllImport("tbs.dll",ExactSpelling=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint Tbsi_GetDeviceInfo(uint tamanho,[Out] uint[] info);
        static string Tpm()
        {
            uint[] info=new uint[4];
            uint status=Tbsi_GetDeviceInfo(16,info);
            if(status==0x8028400F && !Sistema.Admin) return "Não detectado";
            if(Sistema.Admin) try {
                var t=Ler(@"root\cimv2\Security\MicrosoftTpm","Win32_Tpm","SpecVersion,IsEnabled_InitialValue").FirstOrDefault();
                if(t!=null) {
                    string versao=t["SpecVersion"].Split(',')[0];
                    if(t["IsEnabled_InitialValue"]=="True")return versao+"  ·  Ativo";
                    if(t["IsEnabled_InitialValue"]=="False")return versao+"  ·  Desativado";
                }
            } catch(Exception) {}
            if(status==0) return (info[1]==2?"2.0  ·  ":info[1]==1?"1.2  ·  ":"")+"Disponível";
            return status==0x8028400F ? "Não detectado" : "Sem dados";
        }

        internal static string Tipo(string barramento,string meio)
        {
            string conexao;
            switch(barramento){
                case "17":conexao="NVMe";break;
                case "11":conexao="SATA";break;
                case "7":conexao="USB";break;
                case "10":conexao="SAS";break;
                case "8":conexao="RAID";break;
                case "1":conexao="SCSI";break;
                case "3":conexao="ATA";break;
                case "13":conexao="MMC";break;
                case "14":case "15":conexao="Virtual";break;
                case "16":conexao="Storage Spaces";break;
                default:conexao="";break;
            }
            var formato=meio=="3"?"HDD":meio=="4"?"SSD":meio=="5"?"SCM":"";
            return (formato+" "+conexao).Trim();
        }

        static async Task<T> Consultar<T>(Func<T> ler,T padrao,int prazo=8500)
        {
            var tarefa=Task.Run(()=>{try{return ler();}catch(Exception){return padrao;}});
            return await Task.WhenAny(tarefa,Task.Delay(prazo)).ConfigureAwait(false)==tarefa ? tarefa.Result : padrao;
        }

        internal static async Task<Equipamento> SessaoGamer()
        {
            var plano=Consultar(Energia.Atual,"Sem dados");
            var telas=Consultar(Energia.Telas,new string[0]);
            await Task.WhenAll(plano,telas).ConfigureAwait(false);
            return new Equipamento { Plano=plano.Result, Telas=telas.Result };
        }

        public static async Task<Equipamento> Ler()
        {
            var ram=Consultar(Memoria,new Equipamento());
            var placa=Consultar(PlacaMae,new Equipamento());
            var bios=Consultar(Firmware,"Sem dados");
            var sessao=SessaoGamer();
            var gpu=Consultar(Graficos,new Equipamento());
            var tpm=Consultar(Tpm,"Sem dados");
            var boot=Consultar(Boot,"Sem dados");
            var monitor=Consultar(MonitorIntegrado.Consultar,new LeituraMonitor());
            var sensores=Consultar(SensorPc.Ler,new SensorPc[0]);
            var disco=DiscosLocais();
            var reinicio=Consultar<bool?>(PedeReinicio,null,2500);
            var pawn=Consultar(EstadoDriver,"Unknown",2500);
            await Task.WhenAll(ram,gpu,tpm,boot,disco,placa,bios,sessao,sensores,monitor,reinicio,pawn).ConfigureAwait(false);
            var e=disco.Result;
            e.Sensores=SensorPc.Mesclar(monitor.Result,sensores.Result);
            e.AplicarHwi(HwiLeitura.Ler());
            e.MonitorIntegrado=monitor.Result.Ativo;
            e.PawnIO=monitor.Result.PawnIO;
            e.EstadoPawnIO=pawn.Result;
            e.MinutosLigado=(long)(GetTickCount64()/60000);
            e.ReinicioWindowsUpdate=reinicio.Result;
            e.CacheL3MiB=Hardware30.CachesL3();
            e.Memoria=ram.Result.Memoria;
            e.TipoRam=ram.Result.TipoRam;
            e.Velocidade=ram.Result.Velocidade;
            e.Modulos=ram.Result.Modulos;
            e.CanaisRam=ram.Result.CanaisRam;
            e.FonteCanaisRam=ram.Result.FonteCanaisRam;
            e.QuantidadeCanaisRam=ram.Result.QuantidadeCanaisRam;
            e.IntercalacaoRam=ram.Result.IntercalacaoRam;
            e.Placas=gpu.Result.Placas;
            e.Drivers=gpu.Result.Drivers;
            e.DriversVideo=gpu.Result.DriversVideo;
            e.PlacaMae=placa.Result.PlacaMae;
            e.MarcaPlaca=placa.Result.MarcaPlaca;
            e.PerfilRam=placa.Result.PerfilRam;
            e.Bios=bios.Result;
            e.Plano=sessao.Result.Plano;
            e.Telas=sessao.Result.Telas;
            e.Tpm=tpm.Result;
            e.SecureBoot=boot.Result;
            return e;
        }
    }
}
