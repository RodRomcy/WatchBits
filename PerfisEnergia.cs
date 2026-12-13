using System;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace WatchBits
{
    // Uma edição contém somente diferenças em relação ao plano ativo da consulta.
    internal sealed class AjustePlano
    {
        internal ParametroEnergia Campo;
        internal bool Bateria;
        internal uint Antes,Depois;
    }

    internal sealed class EdicaoPlano
    {
        internal readonly LeituraEnergia Leitura;
        internal readonly Dictionary<ParametroEnergia,uint[]> Campos=new Dictionary<ParametroEnergia,uint[]>();
        internal readonly List<AjustePlano> Mudancas=new List<AjustePlano>();
        internal readonly bool X3D,Hibrida,IntelSimples;
        internal readonly string Fabricante;
        internal static readonly Guid Equilibrado=new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
        internal readonly PlanoLido[] Bases;
        internal PlanoLido Base {get;private set;}
        internal bool TemBalanced {get{return Bases.Any(p=>p.Id==Equilibrado);}}
        internal int Perfil;
        internal string[] Perfis {
            get {
                var nomes=new List<string>{L("Personalizado","Custom"),"Gaming",L("Uso diário","Everyday"),L("Eficiência","Efficiency")};
                string baixa=L("Baixa latência","Low latency");
                nomes.Add(Hibrida?baixa:"HTPC");
                nomes.Add(Hibrida?"HTPC":baixa);
                nomes.Add(L("Desempenho","Performance"));
                nomes.Add(L("Mídia","Media"));
                if(TemBalanced)nomes.Add(L("Padrão Windows · Balanced instalado","Windows default · installed Balanced"));
                return nomes.ToArray();
            }
        }
        static string L(string pt,string en){return LeituraEnergia.L(pt,en);}
        internal EdicaoPlano(LeituraEnergia leitura,string fabricante,string cpu,Func<ParametroEnergia,uint[]> opcoes)
        {
            Fabricante=fabricante;
            Leitura=leitura;
            var classes=leitura.Classes;
            X3D=(cpu??"").IndexOf("X3D",StringComparison.OrdinalIgnoreCase)>=0;
            Hibrida=fabricante=="GenuineIntel" && classes.Length==2 && classes[0].Classe==0 && classes[1].Classe==1;
            IntelSimples=fabricante=="GenuineIntel" && classes.Length==1 && classes[0].Classe==0;
            Bases=leitura.Planos.Where(p=>leitura.Ativo!=null && leitura.Ativo.Completo && p.Completo &&
                p.Dados.Count==leitura.Ativo.Dados.Count && p.Dados.Keys.All(leitura.Ativo.Dados.ContainsKey))
                .OrderByDescending(p=>p.Id==Equilibrado).ThenByDescending(p=>p.Id==leitura.Ativo.Id).ToArray();
            Base=Bases.FirstOrDefault();
            if(Base==null)return;
            foreach(var c in leitura.Chaves.Where(k=>k.Destacar(classes))){
                if(c.Classe>=0 && !classes.Any(x=>x.Classe==c.Classe))continue;
                if(X3D && (c.Alias.StartsWith("CP",StringComparison.Ordinal) || c.Alias.EndsWith("SCHEDPOLICY",StringComparison.Ordinal)))continue;
                if(!leitura.Ativo.Dados.ContainsKey(c.Chave))continue;
                var valores=opcoes(c);
                if(c.Formato=="seconds" && valores.Length>1)
                    valores=valores.Concat(Bases.SelectMany(p=>p.Dados[c.Chave]).Where(v=>v.HasValue).Select(v=>v.Value)).Distinct().OrderBy(v=>v).ToArray();
                if(valores.Length>1 && leitura.Ativo.Dados[c.Chave].All(v=>v.HasValue && valores.Contains(v.Value)))
                    Campos[c]=valores;
            }
            Carregar(0);
        }

        internal void EscolherBase(PlanoLido plano)
        {
            if(!Bases.Contains(plano))throw new ArgumentException("Base");
            Base=plano;
            Carregar(Perfil==8?0:Perfil);
        }

        internal uint Valor(ParametroEnergia campo,bool dc)
        {
            var m=Mudancas.FirstOrDefault(a=>a.Campo==campo && a.Bateria==dc);
            return m==null?Leitura.Ativo.Valor(campo.Chave,dc).Value:m.Depois;
        }
        internal void Escolher(ParametroEnergia campo,bool dc,uint valor)
        {
            uint[] validos;
            if(!Campos.TryGetValue(campo,out validos) || !validos.Contains(valor))throw new ArgumentOutOfRangeException("valor");
            Mudancas.RemoveAll(a=>a.Campo==campo && a.Bateria==dc);
            uint antes=Leitura.Ativo.Valor(campo.Chave,dc).Value;
            if(antes!=valor)Mudancas.Add(new AjustePlano{Campo=campo,Bateria=dc,Antes=antes,Depois=valor});
        }

        internal void Carregar(int perfil)
        {
            if(perfil<0 || perfil>=Perfis.Length)throw new ArgumentOutOfRangeException("perfil");
            Mudancas.Clear();
            Perfil=perfil;
            if(Base==null)return;
            if(perfil==8)Base=Bases.First(p=>p.Id==Equilibrado);
            // A base fornece a tomada. Preservar a bateria do plano ativo, inclusive ajustes ocultos.
            foreach(var c in Leitura.Chaves){
                if(!Base.Dados.ContainsKey(c.Chave))continue;
                // Não herdar uma política diferente para desbloqueio após suspensão.
                if(c.Chave.EndsWith("/0e796bdb-100d-47d6-a2d5-f7d2daa51f51",StringComparison.OrdinalIgnoreCase))continue;
                if((Fabricante=="AuthenticAMD" || X3D) && c.Alias!=null &&
                    (c.Alias.StartsWith("CP",StringComparison.Ordinal) || c.Alias=="HETEROPOLICY" || c.Alias.EndsWith("SCHEDPOLICY",StringComparison.Ordinal)))continue;
                uint antes=Leitura.Ativo.Valor(c.Chave,false).Value,depois=Base.Valor(c.Chave,false).Value;
                if(antes!=depois)Mudancas.Add(new AjustePlano{Campo=c,Bateria=false,Antes=antes,Depois=depois});
            }
            if(perfil==0 || perfil==8)return;
            var modelo=Leitura.Referencia(Fabricante);
            bool gaming=perfil==1,eco=perfil==3,htpc=perfil==(Hibrida?5:4),baixa=perfil==(Hibrida?4:5);
            bool desempenho=perfil==6,midia=perfil==7;
            foreach(var c in Campos.Keys){
                uint? v=null;
                if(((gaming || baixa) && Hibrida) || (htpc && IntelSimples)){
                    if(modelo!=null)v=modelo.Valor(c.Chave,false);
                    if(baixa && Hibrida){
                        if(c.Alias=="PERFEPP")v=10;
                        if(c.Alias=="PERFEPP1" || c.Alias=="USBSELECTIVE")v=0;
                        if(c.Alias=="CPMINCORES")v=100;
                    }
                }else{
                    // Perfis gerais preservam estacionamento e escalonamento do fabricante.
                    string chave=c.Classe>0?c.Alias.Substring(0,c.Alias.Length-1):c.Alias;
                    switch(chave){
                        case "PERFEPP":v=baixa?0u:desempenho?10u:midia?60u:htpc?25u:gaming?15u:eco?75u:Hibrida && c.Classe==1?25u:50u;break;
                        case "PROCTHROTTLEMIN":v=5;break;
                        case "PROCTHROTTLEMAX":v=100;break;
                        case "PERFBOOSTMODE":v=gaming || desempenho || baixa || htpc || (perfil==2 && Hibrida)?2u:1u;break;
                        case "ASPM":v=gaming || desempenho || baixa || htpc?0u:eco?2u:1u;break;
                        case "USBSELECTIVE":v=baixa?0u:1u;break;
                    }
                }
                if(v.HasValue && Campos[c].Contains(v.Value))Escolher(c,false,v.Value);
            }
        }

        internal string Validar()
        {
            foreach(var m in Mudancas){
                if(!Campos.ContainsKey(m.Campo))continue;
                var a=m.Campo.Alias;
                bool cpu=a.StartsWith("PROCTHROTTLE",StringComparison.Ordinal);
                if(!cpu && !a.StartsWith("CPMINCORES",StringComparison.Ordinal) && !a.StartsWith("CPMAXCORES",StringComparison.Ordinal))continue;
                string sufixo=m.Campo.Classe>0?m.Campo.Classe.ToString():"";
                var min=Campos.Keys.FirstOrDefault(c=>c.Alias==(cpu?"PROCTHROTTLEMIN":"CPMINCORES")+sufixo);
                var max=Campos.Keys.FirstOrDefault(c=>c.Alias==(cpu?"PROCTHROTTLEMAX":"CPMAXCORES")+sufixo);
                if(min==null || max==null || Valor(min,m.Bateria)>Valor(max,m.Bateria))
                    return L("Confira o mínimo e o máximo de ","Check minimum and maximum for ")+(cpu?"CPU":"Core Parking")+
                        " · "+LeituraEnergia.Rotulo(m.Campo.Classe,Leitura.Classes,Fabricante)+(m.Bateria?L(" · Bateria"," · Battery"):L(" · Tomada"," · AC"));
            }
            return "";
        }

        internal IEnumerable<AjustePlano> Gravacoes(PlanoLido proposta)
        {
            foreach(var c in Leitura.Chaves.Where(k=>Base.Dados.ContainsKey(k.Chave)))
            foreach(bool dc in new[]{false,true}){
                uint antes=Base.Valor(c.Chave,dc).Value,depois=proposta.Valor(c.Chave,dc).Value;
                if(antes!=depois)yield return new AjustePlano{Campo=c,Bateria=dc,Antes=antes,Depois=depois};
            }
        }

        internal PlanoLido Proposta()
        {
            string erro=Validar();
            if(erro!="")throw new InvalidOperationException(erro);
            if(Mudancas.Count==0)throw new InvalidOperationException(L("Não há mudanças.","No changes."));
            var proposta=new PlanoLido{Completo=true,Nome="WatchBits · "+Perfis[Perfil]+" · "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")};
            foreach(var item in Leitura.Ativo.Dados)proposta.Dados.Add(item.Key,(uint?[])item.Value.Clone());
            foreach(var m in Mudancas)proposta.Dados[m.Campo.Chave][m.Bateria?1:0]=m.Depois;
            return proposta;
        }
    }

    internal static partial class Energia
    {
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerReadValueMin(IntPtr raiz,ref Guid grupo,ref Guid chave,out uint valor);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerReadValueMax(IntPtr raiz,ref Guid grupo,ref Guid chave,out uint valor);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerReadValueIncrement(IntPtr raiz,ref Guid grupo,ref Guid chave,out uint valor);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerReadPossibleValue(IntPtr raiz,ref Guid grupo,ref Guid chave,out uint tipo,uint indice,out uint dados,ref uint tamanho);

        internal static uint[] Opcoes(ParametroEnergia c)
        {
            // Somente os campos conhecidos. Os limites e índices vêm do próprio Windows.
            var partes=c.Chave.Split('/');
            var g=new Guid(partes[0]);
            var k=new Guid(partes[1]);
            var valores=new List<uint>();
            uint limite;
            switch(c.Formato){
                case "ms":
                case "seconds":
                case "raw":
                case "pct":
                    uint min,max,passo;
                    if(PowerReadValueMin(IntPtr.Zero,ref g,ref k,out min)==0 &&
                       PowerReadValueMax(IntPtr.Zero,ref g,ref k,out max)==0 &&
                       PowerReadValueIncrement(IntPtr.Zero,ref g,ref k,out passo)==0 &&
                       passo>=1){
                        if(c.Formato=="seconds")
                            return new uint[]{0,60,120,180,300,600,900,1200,1800,2700,3600,5400,7200,10800,14400}
                                .Where(x=>x>=min && x<=max && (x-min)%passo==0).ToArray();
                        if(max>=min && (c.Formato=="ms" ? (max-min)/passo<5000 : max<=100 && passo<=100))
                            for(ulong v=min;v<=max;v+=passo)valores.Add((uint)v);
                    }
                    return valores.ToArray();
                case "perf":case "parking":limite=3;break;
                case "aspm":limite=2;break;
                case "boost":limite=6;break;
                case "sched":limite=5;break;
                case "idle":case "switch":limite=1;break;
                default:return new uint[0];
            }
            for(uint i=0;i<=limite;i++){
                uint tipo,valor,n=4;
                if(PowerReadPossibleValue(IntPtr.Zero,ref g,ref k,out tipo,i,out valor,ref n)==0 && tipo==4 && n==4 && valor==i)valores.Add(i);
            }
            return valores.ToArray();
        }

        internal static LeituraEnergia ConsultarPlanos()
        {
            var leitura=Nova();
            LerPlanos(leitura);
            return leitura;
        }

        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerDuplicateScheme(IntPtr raiz,ref Guid original,ref IntPtr copia);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerWriteFriendlyName(IntPtr raiz,ref Guid plano,IntPtr grupo,IntPtr chave,byte[] texto,uint n);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerWriteACValueIndex(IntPtr raiz,ref Guid plano,ref Guid grupo,ref Guid chave,uint v);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerWriteDCValueIndex(IntPtr raiz,ref Guid plano,ref Guid grupo,ref Guid chave,uint v);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerSetActiveScheme(IntPtr raiz,ref Guid plano);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerDeleteScheme(IntPtr raiz,ref Guid plano);

        static void Conferir(uint codigo)
        {
            if(codigo!=0)throw new Win32Exception((int)codigo);
        }
        internal static Guid Duplicar(Guid original)
        {
            IntPtr destino=IntPtr.Zero;
            Conferir(PowerDuplicateScheme(IntPtr.Zero,ref original,ref destino));
            if(destino==IntPtr.Zero)throw new InvalidOperationException("PowerDuplicateScheme");
            try{return (Guid)Marshal.PtrToStructure(destino,typeof(Guid));}
            finally{LocalFree(destino);}
        }
        internal static void Nomear(Guid id,string nome)
        {
            byte[] bytes=Encoding.Unicode.GetBytes(nome+"\0");
            Conferir(PowerWriteFriendlyName(IntPtr.Zero,ref id,IntPtr.Zero,IntPtr.Zero,bytes,(uint)bytes.Length));
        }
        internal static void GravarValor(Guid id,AjustePlano m)
        {
            var partes=m.Campo.Chave.Split('/');
            var g=new Guid(partes[0]);
            var k=new Guid(partes[1]);
            Conferir(m.Bateria?PowerWriteDCValueIndex(IntPtr.Zero,ref id,ref g,ref k,m.Depois):
                                PowerWriteACValueIndex(IntPtr.Zero,ref id,ref g,ref k,m.Depois));
        }
        internal static void AtivarPlano(Guid id){Conferir(PowerSetActiveScheme(IntPtr.Zero,ref id));}
        internal static void DescartarCopia(Guid id){Conferir(PowerDeleteScheme(IntPtr.Zero,ref id));}
    }
}
