using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace WatchBits
{
    public sealed class ClasseCpu
    {
        public int Classe {get;set;}
        public int Nucleos {get;set;}
        public int Logicos {get;set;}
        public int Estacionados {get;set;}
    }

    public sealed class PlanoLido
    {
        public Guid Id {get;set;}
        public string Nome {get;set;}
        public int ValoresLidos {get;set;}
        public bool Completo {get;set;}
        internal readonly Dictionary<string,uint?[]> Dados=new Dictionary<string,uint?[]>();
        internal uint? Valor(string chave,bool bateria)
        {
            uint?[] par;
            return Dados.TryGetValue(chave,out par)?par[bateria?1:0]:null;
        }

        // Só agrupar conjuntos completos, com as mesmas chaves e ambos os índices.
        internal bool MesmoConteudo(PlanoLido outro)
        {
            return Completo && outro.Completo && Dados.Count>0 && Dados.Count==outro.Dados.Count &&
                Dados.All(x=>outro.Dados.ContainsKey(x.Key) && x.Value.SequenceEqual(outro.Dados[x.Key]));
        }
    }

    public sealed partial class LeituraEnergia
    {
        public string Instante {get;set;}
        public string Alimentacao {get;set;}
        public int? ModoEfetivo {get;set;}
        public int? ModoAC {get;set;}
        public int? ModoDC {get;set;}
        public ClasseCpu[] Classes {get;set;}
        public PlanoLido Ativo {get;set;}
        public PlanoLido[] Planos {get;set;}
        public Guid[][] Equivalentes {get;set;}
        public bool Parcial {get;set;}
        public Dictionary<string,uint?[]> ValoresAtivosACDC {get;set;}
        public Dictionary<string,string> AjustesWindows {get;set;}
        internal List<ParametroEnergia> Chaves=new List<ParametroEnergia>();
    }

    internal static partial class Energia
    {
        const string Powr="powrprof.dll";
        const uint Esquema=16,Subgrupo=17,Individual=18;
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerEnumerate(IntPtr root,[In] Guid[] scheme,[In] Guid[] group,
            uint accessor,uint index,out Guid value,ref uint size);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerReadFriendlyName(IntPtr root,ref Guid scheme,[In] Guid[] group,
            [In] Guid[] setting,[Out] byte[] buffer,ref uint size);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerReadACValueIndex(IntPtr root,ref Guid scheme,ref Guid group,ref Guid setting,out uint value);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerReadDCValueIndex(IntPtr root,ref Guid scheme,ref Guid group,ref Guid setting,out uint value);

        internal static Guid PlanoAtivo()
        {
            IntPtr ptr;
            if(PowerGetActiveScheme(IntPtr.Zero,out ptr)!=0 || ptr==IntPtr.Zero)return Guid.Empty;
            try { return (Guid)Marshal.PtrToStructure(ptr,typeof(Guid)); }
            finally { LocalFree(ptr); }
        }
        static string Nome(Guid plano,Guid[] grupo,Guid[] chave)
        {
            uint n=4096;
            byte[] buf=new byte[n];
            if(PowerReadFriendlyName(IntPtr.Zero,ref plano,grupo,chave,buf,ref n)!=0 || n>buf.Length)return "";
            return Encoding.Unicode.GetString(buf,0,(int)n).TrimEnd('\0').Trim();
        }
        static List<Guid> Listar(Guid[] plano,Guid[] grupo,uint tipo,ref bool parcial)
        {
            var lista=new List<Guid>();
            for(uint i=0;i<4096;i++){
                Guid id;
                uint n=16;
                uint erro=PowerEnumerate(IntPtr.Zero,plano,grupo,tipo,i,out id,ref n);
                if(erro==259)return lista; // ERROR_NO_MORE_ITEMS
                if(erro!=0 || n!=16 || id==Guid.Empty || lista.Contains(id))break;
                lista.Add(id);
            }
            parcial=true;
            return lista;
        }

        static void LerPlanos(LeituraEnergia r)
        {
            var ativo=PlanoAtivo();
            bool parcial=false;
            var ids=Listar(null,null,Esquema,ref parcial);
            if(ativo==Guid.Empty){r.Parcial=true;return;}
            ids.Remove(ativo);
            ids.Insert(0,ativo);
            var planos=new List<PlanoLido>();
            var catalogo=new Dictionary<string,ParametroEnergia>();
            foreach(Guid id in ids){
                var plano=new PlanoLido { Id=id, Nome=Nome(id,null,null) };
                if(string.IsNullOrWhiteSpace(plano.Nome))plano.Nome=id.ToString();
                planos.Add(plano);
                bool falhou=false;
                var referencia=new[]{id};
                var subgrupos=Listar(referencia,null,Subgrupo,ref falhou);
                // SUB_NONE contém os parâmetros do próprio plano e pode ficar fora da enumeração.
                var semGrupo=new Guid("fea3413e-7e05-4911-9a71-700331f1c294");
                if(!subgrupos.Contains(semGrupo))subgrupos.Add(semGrupo);
                foreach(Guid grupo in subgrupos){
                    var sub=new[]{grupo};
                    foreach(Guid chave in Listar(referencia,sub,Individual,ref falhou)){
                        string k=grupo+"/"+chave;
                        ParametroEnergia item;
                        if(!catalogo.TryGetValue(k,out item)){
                            item=ParametroEnergia.Criar(k,chave,Nome(id,sub,new[]{chave}));
                            catalogo.Add(k,item);
                        }
                        Guid p=id,g=grupo,c=chave;
                        uint valor;
                        var par=new uint?[2];
                        if(PowerReadACValueIndex(IntPtr.Zero,ref p,ref g,ref c,out valor)==0)par[0]=valor;
                        if(PowerReadDCValueIndex(IntPtr.Zero,ref p,ref g,ref c,out valor)==0)par[1]=valor;
                        plano.Dados[k]=par;
                        plano.ValoresLidos+=par.Count(v=>v.HasValue);
                    }
                }
                plano.Completo=!falhou && plano.Dados.Count>0 && plano.ValoresLidos==plano.Dados.Count*2;
                parcial|=!plano.Completo;
            }
            r.Chaves=catalogo.Values.OrderBy(x=>x.Ordem).ThenBy(x=>x.Nome).ToList();
            r.Planos=planos.ToArray();
            r.Ativo=planos[0];
            foreach(var item in r.Chaves.Where(x=>x.Alias!=null))
                r.ValoresAtivosACDC[item.Alias]=new[]{r.Ativo.Valor(item.Chave,false),r.Ativo.Valor(item.Chave,true)};
            var grupos=new List<List<PlanoLido>>();
            foreach(var plano in planos.Where(x=>x.Completo)){
                var grupo=grupos.FirstOrDefault(x=>x[0].MesmoConteudo(plano));
                if(grupo==null)grupos.Add(new List<PlanoLido>{plano});
                else grupo.Add(plano);
            }
            r.Equivalentes=grupos.Where(x=>x.Count>1).Select(x=>x.Select(p=>p.Id).ToArray()).ToArray();
            r.Parcial=parcial;
        }

        [DllImport("kernel32.dll")]
        static extern bool GetSystemCpuSetInformation([Out] byte[] buffer,uint capacity,out uint size,IntPtr process,uint flags);

        internal static ClasseCpu[] Amostra()
        {
            uint n;
            GetSystemCpuSetInformation(null,0,out n,IntPtr.Zero,0);
            if(n<20 || n>16777216)return new ClasseCpu[0];
            var buf=new byte[n];
            if(!GetSystemCpuSetInformation(buf,(uint)buf.Length,out n,IntPtr.Zero,0) || n>buf.Length)return new ClasseCpu[0];
            var classes=new Dictionary<int,ClasseCpu>();
            var nucleos=new HashSet<int>();
            for(int pos=0;pos<n;){
                if(n-pos<8)return new ClasseCpu[0];
                int tam=BitConverter.ToInt32(buf,pos);
                if(tam<8 || tam>n-pos)return new ClasseCpu[0];
                // SYSTEM_CPU_SET_INFORMATION (CpuSetInformation), tamanho variável.
                if(BitConverter.ToInt32(buf,pos+4)==0 && tam>=20){
                    int id=buf[pos+18], grupo=BitConverter.ToUInt16(buf,pos+12);
                    ClasseCpu c;
                    if(!classes.TryGetValue(id,out c))classes[id]=c=new ClasseCpu{Classe=id};
                    if(nucleos.Add((grupo<<8)|buf[pos+15]))c.Nucleos++;
                    c.Logicos++;
                    if((buf[pos+19]&1)!=0)c.Estacionados++;
                }
                pos+=tam;
            }
            return classes.Values.OrderBy(c=>c.Classe).ToArray();
        }

        delegate void MudancaModo(int modo,IntPtr contexto);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int PowerRegisterForEffectivePowerModeNotifications(uint versao,MudancaModo funcao,IntPtr contexto,out IntPtr registro);
        [DllImport(Powr),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int PowerUnregisterFromEffectivePowerModeNotifications(IntPtr registro);

        static int? ModoAtual()
        {
            int recebido=-1;
            MudancaModo ler=delegate(int modo,IntPtr ctx){Interlocked.Exchange(ref recebido,modo);};
            IntPtr registro;
            if(PowerRegisterForEffectivePowerModeNotifications(2,ler,IntPtr.Zero,out registro)!=0 &&
               PowerRegisterForEffectivePowerModeNotifications(1,ler,IntPtr.Zero,out registro)!=0)return null;
            try { SpinWait.SpinUntil(()=>Volatile.Read(ref recebido)>=0,350); }
            finally {
                PowerUnregisterFromEffectivePowerModeNotifications(registro);
                GC.KeepAlive(ler);
            }
            return recebido<0?(int?)null:recebido;
        }

        [DllImport("kernel32.dll")]
        static extern uint EnumSystemFirmwareTables(uint provedor,[Out] byte[] dados,uint tamanho);

        static void Tabelas(Dictionary<string,string> itens)
        {
            itens["HPET"]=itens["WPBT"]="Unknown";
            const uint acpi=0x41435049;
            uint n=EnumSystemFirmwareTables(acpi,null,0);
            if(n==0 || n%4!=0 || n>1048576)return;
            var dados=new byte[n];
            if(EnumSystemFirmwareTables(acpi,dados,n)!=n)return;
            var lista=new HashSet<string>();
            for(int i=0;i<n;i+=4)lista.Add(Encoding.ASCII.GetString(dados,i,4));
            foreach(string nome in new[]{"HPET","WPBT"})itens[nome]=lista.Contains(nome)?"Present":"Absent";
        }

        static string Registro(string chave,string nome,bool hex=false)
        {
            try {
                object v=Microsoft.Win32.Registry.GetValue(chave,nome,null);
                if(v==null)return "Default";
                if(!(v is int))return "Unknown";
                int i=(int)v;
                if(hex)return "0x"+i.ToString("X2");
                return i==0?"Off":i==1?"On":i.ToString(CultureInfo.InvariantCulture);
            }catch{return "Unknown";}
        }

        static void Inicializacao(Dictionary<string,string> itens)
        {
            string[] opcoes={"disabledynamictick","useplatformclock","useplatformtick"};
            foreach(var k in opcoes)itens[k]=Sistema.Admin?"Unknown":"Admin";
            if(!Sistema.Admin)return;
            // Ler somente a entrada de inicialização deste Windows. Ausência não significa "não".
            var inicio=new System.Diagnostics.ProcessStartInfo(
                System.IO.Path.Combine(Environment.SystemDirectory,"bcdedit.exe"),"/enum {current}"){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,
                StandardOutputEncoding=Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage)
            };
            using(var p=System.Diagnostics.Process.Start(inicio)){
                var leitura=p.StandardOutput.ReadToEndAsync();
                if(!p.WaitForExit(2200)){p.Kill();return;}
                if(p.ExitCode!=0 || !leitura.Wait(300) || string.IsNullOrWhiteSpace(leitura.Result))return;
                foreach(var k in opcoes)itens[k]="Default";
                foreach(var linha in leitura.Result.Split('\n')){
                    string[] par=linha.Trim().Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
                    if(par.Length!=2)continue;
                    string k=par[0].ToLowerInvariant(),v=par[1].ToLowerInvariant();
                    if(opcoes.Contains(k))itens[k]=v=="yes" || v=="sim"?"On":v=="no" || v=="não" || v=="nao"?"Off":par[1];
                }
            }
        }

        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern SafeFileHandle CreateFile(string nome,uint acesso,uint compartilhar,IntPtr atributos,
            uint disposicao,uint flags,IntPtr modelo);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool DeviceIoControl(SafeFileHandle dispositivo,uint codigo,[In] byte[] pedido,uint tamanho,
            [Out] byte[] resposta,uint capacidade,out uint lidos,IntPtr assincrono);

        // IOCTL_STORAGE_QUERY_PROPERTY, sem acesso de leitura ou gravação de setores.
        static string Cache(uint? indice)
        {
            if(!indice.HasValue)return "Unknown";
            try{
                using(var disco=CreateFile(@"\\.\PhysicalDrive"+indice.Value,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
                    if(disco.IsInvalid)return "Unknown";
                    var consulta=new byte[12];
                    consulta[0]=4; // StorageDeviceWriteCacheProperty, PropertyStandardQuery
                    var dados=new byte[128];
                    uint n;
                    if(!DeviceIoControl(disco,0x002D1400,consulta,(uint)consulta.Length,dados,(uint)dados.Length,out n,IntPtr.Zero)
                        || n<16 || BitConverter.ToUInt32(dados,4)<16)return "Unknown";
                    uint estado=BitConverter.ToUInt32(dados,12); // STORAGE_WRITE_CACHE_PROPERTY.WriteCacheEnabled
                    return estado==2?"On":estado==1?"Off":"Unknown";
                }
            }catch{return "Unknown";}
        }

        internal static void LerPreferencias(Dictionary<string,string> itens)
        {
            const string user=@"HKEY_CURRENT_USER\Software\Microsoft\";
            const string win=user+@"Windows\CurrentVersion\";
            const string sistema=@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\";
            const string edge=@"\SOFTWARE\Policies\Microsoft\Edge";
            itens["AutoGameModeEnabled"]=Registro(user+"GameBar","AutoGameModeEnabled");
            itens["AppCaptureEnabled"]=Registro(win+"GameDVR","AppCaptureEnabled");
            itens["HistoricalCaptureEnabled"]=Registro(win+"GameDVR","HistoricalCaptureEnabled");
            itens["EnableTransparency"]=Registro(win+@"Themes\Personalize","EnableTransparency");
            itens["Win32PrioritySeparation"]=Registro(sistema+"PriorityControl","Win32PrioritySeparation",true);
            itens["EdgeMachine"]=Registro("HKEY_LOCAL_MACHINE"+edge,"BackgroundModeEnabled");
            itens["EdgeUser"]=Registro("HKEY_CURRENT_USER"+edge,"BackgroundModeEnabled");
            itens["HwSchMode"]=Registro(sistema+"GraphicsDrivers","HwSchMode",true);
        }
        static void LerWindows(Dictionary<string,string> itens)
        {
            LerPreferencias(itens);
            try{Tabelas(itens);}catch{}
            try{Inicializacao(itens);}catch{}
        }

        internal static LeituraEnergia Nova()
        {
            return new LeituraEnergia {
                Instante=DateTimeOffset.Now.ToString("o"), Alimentacao="Unknown", Parcial=true,
                Classes=new ClasseCpu[0],Planos=new PlanoLido[0],Equivalentes=new Guid[0][],
                ValoresAtivosACDC=new Dictionary<string,uint?[]>(),AjustesWindows=new Dictionary<string,string>()
            };
        }
        internal static void LerModos(LeituraEnergia r)
        {
            try{r.ModoEfetivo=ModoAtual();}catch{r.ModoEfetivo=null;}
            r.ModoAC=ModoWindows.Ler(false);
            r.ModoDC=ModoWindows.Ler(true);
        }
        static LeituraEnergia LerTudo()
        {
            var r=Nova();
            try{LerWindows(r.AjustesWindows);}catch{}
            try{LerPlanos(r);}catch{r.Parcial=true;}
            try{r.Alimentacao=System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus.ToString();}catch{}
            LerModos(r);
            try{r.Classes=Amostra();}catch{}
            r.Instante=DateTimeOffset.Now.ToString("o");
            return r;
        }
        internal static async Task<LeituraEnergia> LerAsync(Task<Equipamento> hardware)
        {
            var leitura=Task.Run((Func<LeituraEnergia>)LerTudo);
            var pc=await hardware.ConfigureAwait(false);
            var cache=Task.Run(()=>Cache(pc.DiscoWindows));
            if(await Task.WhenAny(leitura,Task.Delay(9000)).ConfigureAwait(false)!=leitura)return Nova();
            var r=await leitura.ConfigureAwait(false);
            r.AjustesWindows["WriteCacheEnabled"]=await Task.WhenAny(cache,Task.Delay(1800)).ConfigureAwait(false)==cache?cache.Result:"Unknown";
            return r;
        }
    }
}
