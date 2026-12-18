using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using LibreHardwareMonitor.Hardware;

namespace WatchBits
{
    public sealed class LeituraMonitor
    {
        public List<SensorPc> Itens {get;set;}
        public bool Ativo {get;set;}
        public bool? PawnIO {get;set;}
        public LeituraMonitor(){Itens=new List<SensorPc>();}
    }

    internal sealed class MonitorIntegrado : IDisposable
    {
        internal const string Comando="--sensores-internos";
        [DllImport("kernel32.dll")]
        static extern bool SetDefaultDllDirectories(uint flags);

        internal const string Sessao="--sensores-sessao";
        readonly object controle=new object();
        Process processo;
        bool fechado;
        DateTime tentarApos;

        // A janela pede uma amostra por vez. Reutilizar a mesma instância mantém
        // o acesso ao hardware isolado sem reiniciar a biblioteca a cada ciclo.
        internal LeituraMonitor Consultar()
        {
            Process p=null;
            try{
                lock(controle){
                    if(fechado || DateTime.UtcNow<tentarApos)return new LeituraMonitor();
                    if(processo==null){
                        var atual=Assembly.GetExecutingAssembly();
                        if(atual.EntryPoint==null || atual.EntryPoint.DeclaringType!=typeof(Programa) ||
                           string.IsNullOrEmpty(atual.Location))return new LeituraMonitor();
                        processo=Process.Start(new ProcessStartInfo(atual.Location,Sessao){
                            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory,
                            RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8});
                    }
                    p=processo;
                }
                p.StandardInput.WriteLine("1");
                p.StandardInput.Flush();
                var linha=p.StandardOutput.ReadLineAsync();
                if(!linha.Wait(5500) || string.IsNullOrEmpty(linha.Result))throw new IOException();
                var leitura=new JavaScriptSerializer().Deserialize<LeituraMonitor>(linha.Result);
                if(leitura==null || leitura.Itens==null)throw new InvalidDataException();
                return leitura;
            }catch(Exception){
                lock(controle){
                    if(!fechado && processo==p){
                        processo=null;
                        tentarApos=DateTime.UtcNow.AddSeconds(30);
                        Encerrar(p);
                    }
                }
                return new LeituraMonitor();
            }
        }

        static void Encerrar(Process p)
        {
            if(p==null)return;
            using(p){
                try{p.StandardInput.Close();}catch{}
                // Somente o auxiliar iniciado por esta instância do WatchBits.
                try{if(!p.WaitForExit(500))p.Kill();}catch{}
            }
        }
        public void Dispose()
        {
            Process p;
            lock(controle){fechado=true;p=processo;processo=null;}
            Encerrar(p);
        }

        internal static int Executar(bool continuo)
        {
            try{
                // As DLLs gerenciadas são lidas do recurso. As DLLs nativas vêm do Windows.
                if(!SetDefaultDllDirectories(0x800))return 3;
                var libs=new Dictionary<string,Assembly>(StringComparer.OrdinalIgnoreCase);
                AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs e){
                    Assembly a;
                    return libs.TryGetValue(new AssemblyName(e.Name).Name,out a)?a:null;
                };
                foreach(string nome in new[]{"System.Buffers","System.Numerics.Vectors","System.Runtime.CompilerServices.Unsafe","System.Memory","LibreHardwareMonitorLib"})
                    libs.Add(nome,Assembly.Load(Ferramentas.Binario(nome+".dll")));
                using(var entrada=new StreamReader(Console.OpenStandardInput(),Encoding.UTF8))
                using(var saida=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false))){
                    saida.AutoFlush=true;
                    Ler(libs["LibreHardwareMonitorLib"],continuo?entrada:null,saida);
                }
                return 0;
            }catch(Exception){return 1;}
        }

        // Não referenciar tipos externos antes de registrar o resolvedor no processo filho.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Ler(Assembly biblioteca,TextReader entrada,TextWriter saida)
        {
            if(typeof(Computer).Assembly!=biblioteca)throw new InvalidDataException("LibreHardwareMonitorLib");
            var json=new JavaScriptSerializer();
            bool? pawn=null;
            try{pawn=LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled;}catch{}
            var pc=new Computer();
            try{
                pc.Open();
                // Grupos separados para preservar a GPU se uma placa-mãe não responder.
                try{pc.IsCpuEnabled=true;}catch{}
                try{pc.IsGpuEnabled=true;}catch{}
                try{pc.IsMotherboardEnabled=true;}catch{}
                while(entrada==null || entrada.ReadLine()=="1"){
                    var leitura=new LeituraMonitor{Ativo=pc.Hardware.Count>0,PawnIO=pawn};
                    foreach(var h in pc.Hardware)Capturar(h,h.HardwareType.ToString(),leitura.Itens);
                    saida.WriteLine(json.Serialize(leitura));
                    if(entrada==null)break;
                }
            }finally{pc.Close();}
        }
        static void Capturar(IHardware hw,string grupo,List<SensorPc> itens)
        {
            try{
                hw.Update();
                foreach(var sensor in hw.Sensors){
                    bool fan=sensor.SensorType==SensorType.Fan;
                    if(!fan && sensor.SensorType!=SensorType.Temperature)continue;
                    float? valor=sensor.Value;
                    if(!valor.HasValue || !SensorPc.Valido(valor.Value,fan) ||
                        sensor.Name.IndexOf("Distance to TjMax",StringComparison.OrdinalIgnoreCase)>=0)continue;
                    itens.Add(new SensorPc{Origem="LibreHardwareMonitor",Grupo=grupo,
                        Nome=hw.Name+"  ·  "+sensor.Name,Unidade=fan?"RPM":"°C",Valor=Math.Round(valor.Value,1)});
                }
            }catch(Exception){}
            try{foreach(var sub in hw.SubHardware)Capturar(sub,grupo,itens);}catch(Exception){}
        }
    }
}
