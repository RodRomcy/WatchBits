using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;

namespace WatchBits
{
    public sealed partial class Equipamento
    {
        public string EstadoHWiNFO {get;set;}
        public string AmostraHWiNFO {get;set;}
        internal SensorPc[] SensoresLocais;
        internal void AplicarHwi(HwiLeitura leitura)
        {
            if(SensoresLocais==null)SensoresLocais=Sensores;
            EstadoHWiNFO=leitura.Estado;
            AmostraHWiNFO=leitura.Instante;
            // Nunca conservar valores de uma sessão encerrada ou sem dados atuais.
            Sensores=SensoresLocais.Concat(leitura.Itens).ToArray();
        }
    }

    // Interface pública Shared Memory v2. Abre somente para leitura e solta a seção a cada amostra.
    internal sealed class HwiLeitura
    {
        internal string Estado,Instante;
        internal readonly List<SensorPc> Itens=new List<SensorPc>();
        internal HwiLeitura(string estado){Estado=estado;}
        const int Limite=16*1024*1024;
        internal static HwiLeitura Ler(string semMapa=null)
        {
            foreach(string nome in new[]{@"Global\HWiNFO_SENS_SM2",@"Local\HWiNFO_SENS_SM2"}){
                try{return LerMapa(nome);}
                catch(FileNotFoundException){}
                catch(UnauthorizedAccessException){return new HwiLeitura("Denied");}
                catch(Exception){return new HwiLeitura("Invalid");}
            }
            if(semMapa=="Absent" || semMapa=="SharingOff")return new HwiLeitura(semMapa);
            try{return new HwiLeitura(HwiPortatil.Rodando()?"SharingOff":"Absent");}
            catch(Exception){return new HwiLeitura("Denied");}
        }
        internal static HwiLeitura LerMapa(string nome)
        {
            using(var mapa=MemoryMappedFile.OpenExisting(nome,MemoryMappedFileRights.Read))
            using(var view=mapa.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read)){
                // O HWiNFO pode reservar dezenas de MiB mesmo para poucos KiB de leituras.
                // Validar os deslocamentos e limitar a cópia aos registros efetivamente usados.
                if(view.Capacity<44)return new HwiLeitura("Invalid");
                var cabecalho=new byte[44];
                var fim=new byte[44];
                for(int i=0;i<2;i++){
                    if(view.ReadArray(0,cabecalho,0,44)!=44)break;
                    int total=Tamanho(cabecalho,(int)Math.Min(view.Capacity,Limite));
                    if(total==0)return Decodificar(cabecalho,DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    var bytes=new byte[total];
                    if(view.ReadArray(0,bytes,0,total)!=total || view.ReadArray(0,fim,0,44)!=44)break;
                    if(cabecalho.SequenceEqual(fim) && cabecalho.SequenceEqual(bytes.Take(44)))
                        return Decodificar(bytes,DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                }
                return new HwiLeitura("Busy");
            }
        }
        static string Texto(byte[] dados,int p,int n)
        {
            int fim=Array.IndexOf(dados,(byte)0,p,n);
            string s=Encoding.Default.GetString(dados,p,fim<0?n:fim-p);
            return new string(s.Where(c=>!char.IsControl(c) && c!='\u202e').ToArray()).Trim();
        }
        static bool Secao(int offset,int tamanho,int quantidade,int minimo,int limite)
        {
            return offset>=44 && tamanho>=minimo && quantidade>=0 &&
                offset+(long)tamanho*quantidade<=limite;
        }
        static int Tamanho(byte[] b,int limite)
        {
            int eq=BitConverter.ToInt32(b,20),te=BitConverter.ToInt32(b,24),ne=BitConverter.ToInt32(b,28);
            int val=BitConverter.ToInt32(b,32),tv=BitConverter.ToInt32(b,36),nv=BitConverter.ToInt32(b,40);
            if(!Secao(eq,te,ne,264,limite) || !Secao(val,tv,nv,316,limite) ||
               ne>2048 || nv>16384 || eq+(long)te*ne>val)return 0;
            return val+tv*nv;
        }
        static bool Selecionar(string grupo,string nome,bool fan,out string tipo)
        {
            string g=grupo.ToUpperInvariant(),n=nome.ToUpperInvariant();
            bool cpu=g.StartsWith("CPU ") || g.StartsWith("CPU:") || g=="CPU";
            bool gpu=g.StartsWith("GPU");
            tipo=fan?"Fan":cpu?"Cpu":"Motherboard";
            if(gpu){
                tipo="Gpu";
                return !fan && (n=="GPU TEMPERATURE" || n=="GPU CORE" || n=="GPU EDGE" || n=="GPU CORE TEMPERATURE");
            }
            if(n.StartsWith("GPU") || g.StartsWith("ACPI") || g.StartsWith("S.M.A.R.T."))return false;
            if(fan)return true;
            if(n.Contains("DISTANCE") || n.Contains("LIMIT") || n.Contains("THROTTL") ||
               n.Contains("TJMAX") || n.Contains("TJ MAX") || n.Contains("MARGIN"))return false;
            if(cpu)return n.Contains("PACKAGE") || n.Contains("TCTL") || n.Contains("TDIE") ||
                n.Contains("CCD") || n.Contains("CORE MAX") || n.Contains("CORE TEMPERATURES") ||
                n=="CPU" || n=="CPU TEMPERATURE" || n.Contains("CPU DIE") || n.StartsWith("CORE ");
            return n=="CPU" || n.StartsWith("CPU ") || n.Contains("VRM") || n.Contains("MOS") ||
                n.Contains("CHIPSET") || n.Contains("MOTHERBOARD") || n.StartsWith("PCH") ||
                n.StartsWith("SYSTEM") || n.Contains("MAINBOARD") || n.StartsWith("VR VCC");
        }
        internal static HwiLeitura Decodificar(byte[] b,long agora)
        {
            var falha=new HwiLeitura("Invalid");
            if(b==null || b.Length<44 || b.Length>Limite)return falha;
            var id=Encoding.ASCII.GetString(b,0,4);
            if(id=="DEAD" || id=="DAED")return new HwiLeitura("Stopped");
            if(id!="HWiS" && id!="SiWH")return falha;
            int versao=BitConverter.ToInt32(b,4);
            if(versao<1 || versao>2)return falha;
            long data=BitConverter.ToInt64(b,12);
            int eq=BitConverter.ToInt32(b,20),te=BitConverter.ToInt32(b,24),ne=BitConverter.ToInt32(b,28);
            int val=BitConverter.ToInt32(b,32),tv=BitConverter.ToInt32(b,36),nv=BitConverter.ToInt32(b,40);
            if(Tamanho(b,b.Length)==0)return falha;
            int intervalo=eq>=48?BitConverter.ToInt32(b,44):0;
            int espera=intervalo>0 && intervalo<=60000?Math.Max(15,intervalo*4/1000):15;
            if(data<agora-espera || data>agora+5)return new HwiLeitura("Stale");
            var r=new HwiLeitura("Live"){Instante=DateTimeOffset.FromUnixTimeSeconds(data).ToLocalTime().ToString("o")};
            var nomes=new string[ne];
            for(int i=0;i<ne;i++)nomes[i]=Texto(b,eq+i*te+8,128);
            for(int j=0;j<nv && r.Itens.Count<256;j++){
                int p=val+j*tv;
                int tipo=BitConverter.ToInt32(b,p),indice=BitConverter.ToInt32(b,p+4);
                if((tipo!=1 && tipo!=3) || indice<0 || indice>=ne)continue;
                bool fan=tipo==3;
                string grupo=nomes[indice],nome=Texto(b,p+12,128),classe;
                if(grupo=="" || nome=="" || !Selecionar(grupo,nome,fan,out classe))continue;
                string unidade=Texto(b,p+268,16).ToUpperInvariant();
                bool f=unidade.EndsWith("F");
                if(fan?unidade!="RPM":(!f && !unidade.EndsWith("C")))continue;
                double atual=BitConverter.ToDouble(b,p+284),max=BitConverter.ToDouble(b,p+300);
                if(!fan && f){atual=(atual-32)/1.8;max=(max-32)/1.8;}
                if(!SensorPc.Valido(atual,fan))continue;
                r.Itens.Add(new SensorPc{Origem="HWiNFO",Grupo=classe,Nome=grupo+"  ·  "+nome,
                    Valor=Math.Round(atual,1),Unidade=fan?"RPM":"°C",
                    Maximo=SensorPc.Valido(max,fan) && max>=atual?(double?)Math.Round(max,1):null});
            }
            if(r.Itens.Count==0)r.Estado="NoMatch";
            return r;
        }
    }
}
