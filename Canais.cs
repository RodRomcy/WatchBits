using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Linha = System.Collections.Generic.Dictionary<string,string>;

namespace WatchBits
{
    public sealed partial class Equipamento
    {
        public string CanaisRam {get;set;}
        public string FonteCanaisRam {get;set;}
        public int? QuantidadeCanaisRam {get;set;}
        public string IntercalacaoRam {get;set;}

        internal string ResumoRam()
        {
            if(Memoria=="Sem dados" && TipoRam=="" && Velocidade=="Sem dados" && PerfilRam=="Não confirmado")return Visual.T("Sem dados");
            string[] capacidade=Memoria.Split(new[]{"  ·  "},StringSplitOptions.None);
            var partes=new List<string>();
            partes.Add((Visual.T(capacidade[0])+" "+TipoRam).Trim());
            if(capacidade.Length>1)partes.Add(capacidade[1]);
            if(Velocidade!="Sem dados")partes.Add(Velocidade);
            partes.Add(Visual.T(CanaisRam));
            if(!TipoRam.StartsWith("LPDDR",StringComparison.Ordinal) || PerfilRam!="Não confirmado")
                partes.Add(PerfilRam=="Não confirmado"?Visual.T("XMP/EXPO não confirmado"):Visual.T(PerfilRam));
            return string.Join("  ·  ",partes);
        }
        internal string DetalhesRam()
        {
            var linhas=new List<string>{Visual.T(CanaisRam)+"  ·  "+Visual.T(FonteCanaisRam)};
            if(!string.IsNullOrEmpty(IntercalacaoRam))linhas.Add(Visual.T("Posições de intercalação")+"  ·  "+IntercalacaoRam);
            if(QuantidadeCanaisRam.HasValue)linhas.Add(Visual.T("A distribuição dos módulos não confirma o modo em tempo real."));
            if(Modulos.Length>0){linhas.Add("");linhas.AddRange(Modulos);}
            if(PerfilRam=="Não confirmado" && !TipoRam.StartsWith("LPDDR",StringComparison.Ordinal)){
                linhas.Add("");
                linhas.Add(Visual.T("Para confirmar o perfil XMP/EXPO, consulte a UEFI."));
            }
            return string.Join("\n",linhas);
        }
    }

    internal static class Canais
    {
        [DllImport("kernel32.dll",ExactSpelling=true)]
        static extern uint GetSystemFirmwareTable(uint provedor,uint id,[Out]byte[] dados,uint tamanho);
        internal static byte[] Firmware()
        {
            try{
                const uint rsmb=0x52534D42;
                uint n=GetSystemFirmwareTable(rsmb,0,null,0);
                if(n<8 || n>4*1024*1024)return null;
                byte[] buf=new byte[n];
                return GetSystemFirmwareTable(rsmb,0,buf,n)==n?buf:null;
            }catch(Exception){return null;}
        }

        // SMBIOS 17 identifica os dispositivos instalados. O tipo 37, opcional, liga cada
        // canal aos identificadores do tipo 17. Não contamos conectores vazios.
        internal static long[] PorFirmware(byte[] b,long[] capacidades)
        {
            if(b==null || b.Length<8 || BitConverter.ToUInt32(b,4)!=b.Length-8)return null;
            var slots=new Dictionary<ushort,long>();
            var grupos=new Dictionary<ushort,ushort[]>();
            int i=8;
            while(i<=b.Length-4){
                int tipo=b[i],n=b[i+1];
                ushort id=BitConverter.ToUInt16(b,i+2);
                if(n<4 || i+n>b.Length)return null;
                if(tipo==127)break;
                if(tipo==17){
                    if(n<14 || slots.ContainsKey(id))return null;
                    int valor=BitConverter.ToUInt16(b,i+12);
                    if(valor==65535)return null;
                    long bytes=(valor&32767)*((valor&32768)==0?1048576L:1024L);
                    if(valor==32767){
                        if(n<32)return null;
                        bytes=(BitConverter.ToUInt32(b,i+28)&0x7fffffff)*1048576L;
                        if(bytes==0)return null;
                    }
                    slots[id]=bytes;
                }else if(tipo==37){
                    if(n<7 || n<7+3*b[i+6] || grupos.ContainsKey(id))return null;
                    ushort[] ids=new ushort[b[i+6]];
                    for(int j=0;j<ids.Length;j++)ids[j]=BitConverter.ToUInt16(b,i+8+3*j);
                    grupos[id]=ids;
                }
                i+=n;
                while(i+1<b.Length && (b[i]!=0 || b[i+1]!=0))i++;
                if(i+1>=b.Length)return null;
                i+=2;
            }
            if(grupos.Count==0 || !slots.Values.Where(t=>t>0).OrderBy(t=>t).SequenceEqual(capacidades.OrderBy(t=>t)))return null;
            var vistos=new HashSet<ushort>();
            var totais=new List<long>();
            foreach(var grupo in grupos.Values){
                long total=0;
                foreach(ushort id in grupo){
                    long bytes;
                    if(!slots.TryGetValue(id,out bytes))return null;
                    if(bytes==0)continue;
                    if(!vistos.Add(id))return null;
                    total+=bytes;
                }
                if(total>0)totais.Add(total);
            }
            return vistos.Count==capacidades.Length && totais.Count>0?totais.ToArray():null;
        }

        internal static string Campo(Linha l,string chave)
        {
            string s;
            return l.TryGetValue(chave,out s) && s!=null?s.Trim():"";
        }
        internal static long Capacidade(Linha l)
        {
            long n;
            return long.TryParse(Campo(l,"Capacity"),out n) && n>0 && n<=(1L<<52)?n:0;
        }
        static string Rotulo(string s)
        {
            string t=s.ToUpperInvariant().Trim();
            // Exemplos: ChannelA-DIMM0, Controller0-ChannelB-DIMM0, P0 CHANNEL A.
            var canal=Regex.Match(t,@"(?:^|[\s_\-])(?:CHANNEL|CHAN|CH)[\s_\-]*([A-H]|[0-9]{1,2})(?=$|[\s_\-]|DIMM)");
            if(canal.Success)return canal.Groups[1].Value;
            // A1 e A2 são posições do mesmo canal. BANK 0, DIMM0 e DIMM1 são ambíguos.
            var dimm=Regex.Match(t,@"^(?:(?:DDR[2-5]|(?:SO)?DIMM)[\s_\-]*)?([A-H])[\s_\-]*[0-9]{1,2}$");
            return dimm.Success?dimm.Groups[1].Value:"";
        }

        static long[] PorSlots(List<Linha> modulos,long[] tamanhos)
        {
            var totais=new Dictionary<string,long>();
            var conhecidos=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var processadores=new HashSet<string>();
            var formatos=new HashSet<string>();
            for(int i=0;i<modulos.Count;i++){
                string slot=Campo(modulos[i],"DeviceLocator"), banco=Campo(modulos[i],"BankLabel");
                string a=Rotulo(slot),b=Rotulo(banco);
                if(a!="" && b!="" && a!=b)return null;
                string canal=a!=""?a:b;
                if(canal=="" || !conhecidos.Add(slot+"|"+banco))return null;
                var origem=(slot+" "+banco).ToUpperInvariant();
                var cpu=Regex.Match(origem,@"\b(?:CPU|PROC|P)[\s_\-]*([0-9]+)\b");
                if(cpu.Success)processadores.Add(cpu.Groups[1].Value);
                var ctrl=Regex.Match(origem,@"\bCONTROLLER[\s_\-]*([0-9]+)\b");
                formatos.Add((ctrl.Success?"ctrl":"")+(char.IsDigit(canal[0])?"n":"l"));
                if(ctrl.Success)canal=ctrl.Groups[1].Value+"/"+canal;
                if(!totais.ContainsKey(canal))totais[canal]=0;
                totais[canal]+=tamanhos[i];
            }
            if(processadores.Count>1 || formatos.Count!=1)return null;
            return totais.Values.ToArray();
        }
        internal static void Preencher(Equipamento e,List<Linha> modulos,byte[] firmware)
        {
            if(modulos.Count==0 || modulos.Count>512)return;
            long[] tamanhos=modulos.Select(Capacidade).ToArray();
            if(tamanhos.Any(t=>t<=0))return;
            int[] posicoes=modulos.Select(m=>{
                int v;
                return int.TryParse(Campo(m,"InterleavePosition"),out v) && v>0 && v<255?v:0;
            }).ToArray();
            // InterleaveDataDepth mede linhas consecutivas, nunca a quantidade de canais.
            if(posicoes.All(p=>p>0))e.IntercalacaoRam=string.Join(", ",posicoes);
            long[] canais=PorFirmware(firmware,tamanhos);
            bool direto=canais!=null;
            if(direto)e.FonteCanaisRam="Mapa de canais do firmware (SMBIOS 37)";
            else{
                if(!e.TipoRam.StartsWith("DDR",StringComparison.Ordinal) ||
                   modulos.Any(m=>!new[]{"","0","1","8","12"}.Contains(Campo(m,"FormFactor"))))return;
                canais=PorSlots(modulos,tamanhos);
                if(canais!=null)e.FonteCanaisRam="Estimativa pelos slots informados pelo firmware";
                else if(modulos.Count==1 && new[]{"8","12"}.Contains(Campo(modulos[0],"FormFactor"))){
                    canais=tamanhos;
                    e.FonteCanaisRam="Estimativa por um único módulo DIMM ou SO-DIMM";
                }else return;
            }
            int n=canais.Length;
            e.QuantidadeCanaisRam=n;
            bool assimetrico=canais.Distinct().Count()>1;
            if(n==1)e.CanaisRam=direto?"Single Channel (SMBIOS)":"Single Channel (provável)";
            else if(n==2 && !assimetrico)e.CanaisRam=direto?"Dual Channel (SMBIOS)":"Dual Channel (provável)";
            else if(n==2)e.CanaisRam=direto?"2 canais assimétricos (SMBIOS)":"2 canais assimétricos (estimativa)";
            else e.CanaisRam=n+(direto?" canais (SMBIOS)":" canais (estimativa)");
        }
    }
}
