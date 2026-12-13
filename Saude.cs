using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Management;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace WatchBits
{
    public sealed partial class Equipamento
    {
        public SaudeUnidade Saude {get;set;}
        public SensorPc[] Sensores {get;set;}
        public bool MonitorIntegrado {get;set;}
        public bool? PawnIO {get;set;}
        internal bool SmartDisponivel {get {return DiscoWindows.HasValue && DiscoWindows.Value<=255 && Saude.Direto;}}
    }

    public sealed class SaudeUnidade
    {
        public int? EstadoWindows {get;set;}
        public bool? SmartOk {get;set;}
        public int? CodigoSmartctl {get;set;}
        public bool LeituraParcial {get{return (CodigoSmartctl.GetValueOrDefault()&4)!=0;}}
        public int? AvisoNvme {get;set;}
        public int? DesgastePct {get;set;}
        public int? VidaEstimadaPct {get{return DesgastePct.HasValue?(int?)Math.Max(0,100-DesgastePct.Value):null;}}
        public int? TemperaturaC {get;set;}
        public long? Horas {get;set;}
        public string Fonte {get;set;}
        internal bool Direto,SSD;
        internal string IdFisico;

        static string L(string pt,string en){return Visual.EN?en:pt;}
        internal bool Alerta {get{return SmartOk==false || EstadoWindows==1 || EstadoWindows==2 || DesgastePct>=100 || AvisoNvme>0;}}
        internal string Estado()
        {
            if(EstadoWindows==0)return L("Saudável","Healthy");
            if(EstadoWindows==1)return L("Atenção","Warning");
            if(EstadoWindows==2)return L("Crítico","Unhealthy");
            return L("Indisponível","Unavailable");
        }
        internal string Resumo()
        {
            var lista=new List<string>();
            if(SmartOk==false || AvisoNvme>0)lista.Add(L("Alerta SMART","SMART warning"));
            else if(EstadoWindows==1 || EstadoWindows==2)lista.Add(Estado());
            else if(SmartOk==true)lista.Add(LeituraParcial?"SMART":"SMART OK");
            else lista.Add("Windows · "+Estado());
            if(LeituraParcial)lista.Add(L("Leitura parcial","Partial reading"));
            if(TemperaturaC!=null)lista.Add(TemperaturaC+" °C");
            if(VidaEstimadaPct!=null)lista.Add(L("Vida est. ","Est. life ")+VidaEstimadaPct+"%");
            return string.Join("   ·   ",lista);
        }
        internal void Contadores()
        {
            if(string.IsNullOrEmpty(IdFisico) || !IdFisico.All(char.IsDigit))return;
            try {
                using(var q=new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage",
                    "SELECT DeviceId,Temperature,Wear,PowerOnHours FROM MSFT_StorageReliabilityCounter WHERE DeviceId='"+IdFisico+"'")){
                    q.Options.Timeout=TimeSpan.FromSeconds(3);
                    using(var itens=q.Get()){
                        if(itens.Count!=1)return;
                        foreach(ManagementObject d in itens)using(d){
                            if(Convert.ToString(d["DeviceId"])!=IdFisico)return;
                            int temp,wear;
                            long horas;
                            if(int.TryParse(Convert.ToString(d["Temperature"]),out temp) && temp>0 && temp<150)TemperaturaC=temp;
                            if(long.TryParse(Convert.ToString(d["PowerOnHours"]),out horas) && horas>0)Horas=horas;
                            // Alguns drivers preenchem campos sem suporte com zero.
                            if(SSD && int.TryParse(Convert.ToString(d["Wear"]),out wear) && wear>0 && wear<=100)DesgastePct=wear;
                            if(Horas!=null || TemperaturaC!=null || DesgastePct!=null)Fonte="Windows Storage";
                        }
                    }
                }
            } catch(Exception){}
        }
        internal bool LerNvme(byte[] dados,int tamanho)
        {
            // STORAGE_PROTOCOL_DATA_DESCRIPTOR + NVME_HEALTH_INFO_LOG (512 bytes).
            if(dados==null || tamanho<560 || tamanho>dados.Length || BitConverter.ToUInt32(dados,0)!=48 ||
               BitConverter.ToUInt32(dados,4)!=48 || BitConverter.ToUInt32(dados,8)!=3 || BitConverter.ToUInt32(dados,12)!=2)return false;
            uint offset=BitConverter.ToUInt32(dados,24),bytes=BitConverter.ToUInt32(dados,28);
            if(offset<40 || offset>tamanho-520 || bytes<512 || bytes>tamanho-8-offset)return false;
            int p=8+(int)offset;
            if(dados.Skip(p).Take(6).All(b=>b==0) || dados.Skip(p).Take(6).All(b=>b==255))return false;
            int temp=BitConverter.ToUInt16(dados,p+1)-273;
            if(temp>0 && temp<150)TemperaturaC=temp;
            AvisoNvme=dados[p];
            SmartOk=AvisoNvme==0;
            if(SSD)DesgastePct=dados[p+5];
            long horas=BitConverter.ToInt64(dados,p+128);
            if(horas>=0 && BitConverter.ToUInt64(dados,p+136)==0)Horas=horas;
            Fonte="NVMe SMART";
            return true;
        }

        static Dictionary<string,object> Grupo(Dictionary<string,object> json,string nome)
        {
            object v;
            return json.TryGetValue(nome,out v)?v as Dictionary<string,object>:null;
        }
        static int? Numero(Dictionary<string,object> grupo,string chave,int max)
        {
            object valor;
            int n;
            if(grupo==null || !grupo.TryGetValue(chave,out valor) || !int.TryParse(Convert.ToString(valor),out n) || n<0 || n>max)return null;
            return n;
        }
        internal SaudeUnidade Importar(string json,int codigo)
        {
            var doc=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
            // Bit 3 e seguintes podem relatar falha SMART ou histórico de erros.
            if(doc==null || codigo<0 || codigo>255 || (codigo&3)!=0 || Numero(Grupo(doc,"smartctl"),"exit_status",255)!=codigo)
                throw new IOException(L("O smartctl não conseguiu consultar esta unidade.","smartctl could not query this drive."));
            var nvme=Grupo(doc,"nvme_smart_health_information_log");
            var status=Grupo(doc,"smart_status");
            object passou;
            bool? ok=status!=null && status.TryGetValue("passed",out passou) && passou is bool?(bool?)passou:null;
            int? aviso=Numero(nvme,"critical_warning",255);
            int? temp=Numero(Grupo(doc,"temperature"),"current",149)??Numero(nvme,"temperature",149);
            int? horas=Numero(Grupo(doc,"power_on_time"),"hours",int.MaxValue);
            int? uso=SSD?(Numero(nvme,"percentage_used",255)??Numero(Grupo(doc,"endurance_used"),"current_percent",255)):null;
            if(aviso>0 || (codigo&24)!=0)ok=false;
            if(!ok.HasValue && !aviso.HasValue && !(temp>0) && horas==null && uso==null)
                throw new IOException(L("Sem indicadores SMART reconhecidos.","No recognized SMART readings."));
            var resultado=(SaudeUnidade)MemberwiseClone();
            resultado.CodigoSmartctl=codigo;
            resultado.Fonte=string.IsNullOrEmpty(Fonte)?"smartctl":Fonte.Contains("smartctl")?Fonte:"smartctl + "+Fonte;
            resultado.SmartOk=SmartOk==false?false:ok??SmartOk;
            resultado.AvisoNvme=aviso??AvisoNvme;
            if(temp>0)resultado.TemperaturaC=temp;
            resultado.Horas=horas??Horas;
            resultado.DesgastePct=uso??DesgastePct;
            return resultado;
        }
        // A consulta tem prazo e deve terminar a limpeza mesmo se a janela já fechou.
        internal static Task<SaudeUnidade> LerSmartAsync(Func<SaudeUnidade> ler)
        {
            var fim=new TaskCompletionSource<SaudeUnidade>(TaskCreationOptions.RunContinuationsAsynchronously);
            new Thread(()=>{
                try{fim.SetResult(ler());}
                catch(Exception erro){fim.SetException(erro);}
            }){IsBackground=false,Name="WatchBits SMART"}.Start();
            return fim.Task;
        }
        internal static SaudeUnidade ConsultarIntegrado(Equipamento pc)
        {
            if(!pc.SmartDisponivel)throw new IOException(L("Unidade física não confirmada.","Physical drive not confirmed."));
            return Ferramentas.ComSmart(caminho=>ConsultarSmart(pc,caminho));
        }
        internal static SaudeUnidade ConsultarSmart(Equipamento pc,string caminho)
        {
            if(!pc.SmartDisponivel || !string.Equals(Path.GetFileName(caminho),"smartctl.exe",StringComparison.OrdinalIgnoreCase))
                throw new IOException(L("Selecione smartctl.exe.","Choose smartctl.exe."));
            return ExecutarSmart(caminho,pc.Saude,pc.DiscoWindows.Value,null);
        }
        internal static SaudeUnidade ConsultarSata(DiscoPc disco)
        {
            if(!disco.Sata || disco.Offline || !disco.Saude.Direto || disco.Numero>255 ||
                string.IsNullOrWhiteSpace(disco.Saude.IdFisico) || string.IsNullOrWhiteSpace(disco.Modelo))return null;
            return Ferramentas.ComSmart(path=>ExecutarSmart(path,disco.Saude,disco.Numero,disco.Modelo));
        }
        static SaudeUnidade ExecutarSmart(string caminho,SaudeUnidade anterior,uint numero,string modelo)
        {
            bool sata=modelo!=null;
            string args=(sata?"-j -n standby -i -H -A":"-j -a")+" /dev/pd"+numero;
            var cmd=new ProcessStartInfo(Path.GetFullPath(caminho),args){
                WorkingDirectory=Environment.SystemDirectory,UseShellExecute=false,CreateNoWindow=true,
                StandardOutputEncoding=Encoding.UTF8,RedirectStandardOutput=true,RedirectStandardError=true};
            using(var p=Process.Start(cmd)){
                var saida=p.StandardOutput.ReadToEndAsync();
                var erro=p.StandardError.ReadToEndAsync();
                if(!p.WaitForExit(sata?3500:15000)){
                    try{p.Kill();p.WaitForExit(1500);}catch{}
                    throw new TimeoutException(L("Tempo esgotado ao consultar SMART.","SMART query timed out."));
                }
                if(!System.Threading.Tasks.Task.WaitAll(new System.Threading.Tasks.Task[]{saida,erro},2000))
                    throw new IOException(L("Resposta incompleta.","Incomplete response."));
                string json=saida.Result.TrimStart('\uFEFF');
                if(sata){
                    var doc=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
                    object nome;
                    if(doc==null || !doc.TryGetValue("model_name",out nome) ||
                        !string.Equals(modelo.Trim(),Convert.ToString(nome).Trim(),StringComparison.OrdinalIgnoreCase))return null;
                }
                return anterior.Importar(json,p.ExitCode);
            }
        }
    }

    internal static partial class Energia
    {
        internal static bool SaudeNvme(uint indice,SaudeUnidade saude)
        {
            using(var disco=CreateFile(@"\\.\PhysicalDrive"+indice,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
                if(disco.IsInvalid)return false;
                foreach(int propriedade in new[]{50,49}){
                    // IOCTL_STORAGE_QUERY_PROPERTY, NVMeDataTypeLogPage, NVME_LOG_PAGE_HEALTH_INFO.
                    var pedido=new byte[560];
                    Buffer.BlockCopy(new[]{propriedade,0,3,2,2,0,40,512},0,pedido,0,32);
                    var saida=new byte[560];
                    uint lidos;
                    if(DeviceIoControl(disco,0x002D1400,pedido,560,saida,560,out lidos,IntPtr.Zero) &&
                        saude.LerNvme(saida,(int)lidos))return true;
                }
            }
            return false;
        }
    }
}
