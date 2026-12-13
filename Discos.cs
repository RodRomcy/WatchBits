using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using RegistroDisco=System.Collections.Generic.Dictionary<string,string>;

namespace WatchBits
{
    public sealed class VolumePc
    {
        public string Letra {get;set;}
        public long? Capacidade {get;set;}
        public long? Livre {get;set;}
        public bool Windows {get;set;}
        public int? Estado {get;set;}
        public double? PercentualLivre {get{
            if(!(Capacidade>0) || !Livre.HasValue || Livre<0 || Livre>Capacidade)return null;
            return Math.Round(100.0*Livre.Value/Capacidade.Value,2);
        }}
        public bool PoucoEspaco {get{
            return PercentualLivre.HasValue && (Livre.Value<Capacidade.Value*0.10 || (Windows && Livre.Value<10L*1073741824));
        }}
        internal string Espaco(bool? ingles=null)
        {
            if(!PercentualLivre.HasValue)return (ingles??Visual.EN)?"Free space unavailable":"Espaço livre indisponível";
            var valor=Livre.Value/1073741824.0;
            string pct=PercentualLivre.Value>0 && PercentualLivre.Value<0.1?"<0.1":PercentualLivre.Value.ToString(PercentualLivre.Value<10?"0.##":"0.#");
            return valor.ToString(valor<10?"0.#":"0")+((ingles??Visual.EN)?" GiB free":" GiB livres")+" ("+pct+"%)";
        }
    }

    public sealed class DiscoPc
    {
        public uint Numero {get;set;}
        public string Modelo {get;set;}
        public string Tipo {get;set;}
        public long Bytes {get;set;}
        public bool Offline {get;set;}
        public bool Windows {get{return Volumes.Any(x=>x.Windows);}}
        public VolumePc[] Volumes {get;set;}
        public SaudeUnidade Saude {get;set;}
        internal bool Nvme;
        internal bool Sata;
        internal bool Consultado;
        internal bool Complementar {get{return Sata && !Offline && Saude.Direto && Numero<=255 && !string.IsNullOrEmpty(Saude.IdFisico)
            && !Consultado && (!Saude.TemperaturaC.HasValue || !Saude.SmartOk.HasValue || (Saude.SSD && !Saude.DesgastePct.HasValue));}}
        internal string Capacidade(){
            return Bytes<=0?"":Bytes>=1e12?(Bytes/1e12).ToString("0.##")+" TB":(Bytes/1e9).ToString("0.#")+" GB";
        }
        internal string Id(){
            return Volumes.Length==0?(Visual.EN?"Disk ":"Disco ")+Numero:string.Join(" / ",Volumes.Select(v=>v.Letra));
        }
        internal string Descricao(){
            return string.Join("  ·  ",new[]{Tipo,Capacidade()}.Where(x=>!string.IsNullOrEmpty(x)));
        }
        internal string Linha1(){
            return Id()+(Windows?"  Windows":"")+"    "+Modelo+"    "+Descricao();
        }
        internal string VolumesTexto(){
            if(Offline)return "Offline";
            string livre=Volumes.Length==0?(Visual.EN?"No drive letter":"Sem letra de unidade"):
                string.Join("   /   ",Volumes.Select(v=>(Volumes.Length>1?v.Letra+" ":"")+v.Espaco()+
                    (v.PoucoEspaco?(Visual.EN?" · Low space":" · Pouco espaço"):"")+
                    (v.Estado==1 || v.Estado==2?(Visual.EN?" · Check volume":" · Verificar volume"):"")));
            return livre;
        }
        internal string Linha2(){
            return VolumesTexto()+(Offline?"":"    ·    "+Saude.Resumo());
        }
        internal bool Alerta {get{return !Offline && (Saude.Alerta || Volumes.Any(v=>v.PoucoEspaco || v.Estado==1 || v.Estado==2));}}
    }

    public sealed partial class Equipamento
    {
        public DiscoPc[] Discos {get;set;}
        internal void AtualizarSaude(SaudeUnidade resultado){
            Saude=resultado;
            foreach(var d in Discos.Where(x=>x.Windows))d.Saude=resultado;
        }
        internal string AlertaDiscos(){
            var pouco=Discos.Where(d=>!d.Offline).SelectMany(d=>d.Volumes).Where(v=>v.PoucoEspaco).Select(v=>v.Letra).ToArray();
            var saude=Discos.Where(d=>!d.Offline && (d.Saude.Alerta || d.Volumes.Any(v=>v.Estado==1 || v.Estado==2))).Select(d=>d.Id()).ToArray();
            var alertas=new List<string>();
            if(pouco.Length>0)alertas.Add((Visual.EN?"Low space ":"Pouco espaço ")+string.Join(" ",pouco));
            if(saude.Length>0)alertas.Add((Visual.EN?"Check ":"Verificar ")+string.Join(" ",saude));
            return string.Join("  ·  ",alertas);
        }
    }

    internal static partial class Inventario
    {
        static string Letra(string valor){
            string letra=(valor??"").Trim().TrimEnd(':').ToUpperInvariant();
            return letra.Length==1 && letra[0]>='A' && letra[0]<='Z'?letra+":":"";
        }
        static int? EstadoDisco(RegistroDisco r){
            int status;
            return r!=null && int.TryParse(r["HealthStatus"],out status)?(int?)status:null;
        }
        internal static DiscoPc[] Associar(string sistema,List<RegistroDisco> discos,List<RegistroDisco> particoes,
            List<RegistroDisco> fisicos,List<RegistroDisco> volumes)
        {
            var itens=new List<DiscoPc>();
            var letras=particoes.Where(p=>Letra(p["DriveLetter"])!="").GroupBy(p=>Letra(p["DriveLetter"]))
                .Where(g=>g.Select(p=>p["DiskNumber"]).Distinct().Count()==1).ToDictionary(g=>g.Key,g=>g.First()["DiskNumber"]);
            foreach(var d in discos){
                uint n;
                long bytes;
                if(!uint.TryParse(d["Number"],out n) || discos.Count(x=>x["Number"]==d["Number"])!=1)continue;
                long.TryParse(d["Size"],out bytes);
                var unidades=new List<VolumePc>();
                foreach(string letra in letras.Where(p=>p.Value==d["Number"]).Select(p=>p.Key).OrderBy(x=>x)){
                    var registros=volumes.Where(v=>Letra(v["DriveLetter"])==letra).ToArray();
                    var vpc=new VolumePc{Letra=letra,Windows=letra==sistema};
                    if(registros.Length==1){
                        var v=registros[0];
                        long total,livre;
                        if(long.TryParse(v["Size"],out total) && total>0 && long.TryParse(v["SizeRemaining"],out livre) && livre>=0 && livre<=total){
                            vpc.Capacidade=total;vpc.Livre=livre;
                        }
                        vpc.Estado=EstadoDisco(v);
                    }
                    unidades.Add(vpc);
                }
                var bus=d["BusType"];
                RegistroDisco real=null;
                if(!new[]{"8","14","15","16"}.Contains(bus)){
                    var match=fisicos.Where(x=>d["UniqueId"]!="" && x["UniqueId"]==d["UniqueId"]).ToArray();
                    if(match.Length==0)match=fisicos.Where(x=>(d["UniqueId"]=="" || x["UniqueId"]=="") && x["FriendlyName"]==d["FriendlyName"] &&
                        x["DeviceId"]==d["Number"] && x["Size"]==d["Size"]).ToArray();
                    if(match.Length==1)real=match[0];
                }
                var midia=real==null?"":real["MediaType"];
                var saude=new SaudeUnidade{IdFisico=real==null?null:real["DeviceId"],EstadoWindows=EstadoDisco(real)??EstadoDisco(d),
                    Direto=new[]{"3","7","10","11","17"}.Contains(bus),SSD=midia=="4" || (bus=="17" && midia!="3")};
                itens.Add(new DiscoPc{Numero=n,Modelo=d["FriendlyName"],Tipo=Tipo(bus,midia),Nvme=bus=="17",Sata=bus=="11",
                    Bytes=bytes,Volumes=unidades.ToArray(),Offline=d["IsOffline"]=="True",Saude=saude});
            }
            return itens.OrderByDescending(x=>x.Windows).ThenBy(x=>x.Numero).ToArray();
        }

        static async Task<SaudeUnidade> LerSaude(DiscoPc disco)
        {
            var atual=disco.Saude;
            if(disco.Offline)return atual;
            return await Consultar(delegate{
                var leitura=new SaudeUnidade{IdFisico=atual.IdFisico,EstadoWindows=atual.EstadoWindows,Direto=atual.Direto,SSD=atual.SSD};
                if(!disco.Nvme || !Energia.SaudeNvme(disco.Numero,leitura))leitura.Contadores();
                return leitura;
            },atual,2800).ConfigureAwait(false);
        }
        static async Task<Equipamento> DiscosLocais()
        {
            string raiz=Path.GetPathRoot(Environment.SystemDirectory);
            string sistema=raiz.Substring(0,2).ToUpperInvariant();
            var e=new Equipamento{Unidade=sistema+"  ·  Sem dados"};
            var padrao=new List<RegistroDisco>();
            var discos=Consultar(()=>Ler(Storage,"MSFT_Disk","Number,BusType,FriendlyName,Size,UniqueId,IsOffline,HealthStatus"),padrao);
            var particoes=Consultar(()=>Ler(Storage,"MSFT_Partition","DriveLetter,DiskNumber"),padrao);
            var fisicos=Consultar(()=>Ler(Storage,"MSFT_PhysicalDisk","DeviceId,MediaType,UniqueId,FriendlyName,Size,HealthStatus"),padrao);
            var volumes=Consultar(()=>Ler(Storage,"MSFT_Volume","DriveLetter,Size,SizeRemaining,HealthStatus"),padrao);
            await Task.WhenAll(discos,particoes,fisicos,volumes).ConfigureAwait(false);
            e.Discos=Associar(sistema,discos.Result,particoes.Result,fisicos.Result,volumes.Result);
            var leituras=await Task.WhenAll(e.Discos.Select(LerSaude)).ConfigureAwait(false);
            for(int i=0;i<e.Discos.Length;i++)e.Discos[i].Saude=leituras[i];
            var os=e.Discos.FirstOrDefault(x=>x.Windows);
            var v=os==null?new VolumePc{Letra=sistema,Windows=true}:os.Volumes.First(x=>x.Windows);
            if(!v.PercentualLivre.HasValue)try{
                var info=new DriveInfo(raiz);
                v.Livre=info.AvailableFreeSpace;v.Capacidade=info.TotalSize;
            }catch{}
            if(v.PercentualLivre.HasValue)e.Livre=v.Espaco(false);
            if(os!=null){
                e.DiscoWindows=os.Numero;
                e.Modelo=os.Modelo;
                e.Saude=os.Saude;
                e.Unidade=sistema+"   "+(os.Descricao()==""?"Sem dados":os.Descricao());
            }
            return e;
        }
    }
}
