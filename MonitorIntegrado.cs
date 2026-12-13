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

    internal static class MonitorIntegrado
    {
        internal const string Comando="--sensores-internos";
        [DllImport("kernel32.dll")]
        static extern bool SetDefaultDllDirectories(uint flags);

        // O processo de leitura tem prazo próprio. Um driver travado não prende a janela.
        internal static LeituraMonitor Consultar()
        {
            try {
                var atual=Assembly.GetExecutingAssembly();
                if(atual.EntryPoint==null || atual.EntryPoint.DeclaringType!=typeof(Programa))return new LeituraMonitor();
                string exe=atual.Location;
                if(string.IsNullOrEmpty(exe))return new LeituraMonitor();
                var cmd=new ProcessStartInfo(exe,Comando){UseShellExecute=false,CreateNoWindow=true,
                    WorkingDirectory=Environment.SystemDirectory,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
                using(var p=Process.Start(cmd)){
                    var json=p.StandardOutput.ReadToEndAsync();
                    if(!p.WaitForExit(5500)){
                        try{p.Kill();}catch{}
                        return new LeituraMonitor();
                    }
                    if(p.ExitCode==0 && json.Wait(500))
                        return new JavaScriptSerializer().Deserialize<LeituraMonitor>(json.Result)??new LeituraMonitor();
                }
            }catch(Exception){}
            return new LeituraMonitor();
        }

        internal static int Executar()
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
                var resultado=Ler(libs["LibreHardwareMonitorLib"]);
                using(var saida=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)))
                    saida.Write(new JavaScriptSerializer().Serialize(resultado));
                return 0;
            }catch(Exception){return 1;}
        }

        // Não referenciar tipos externos antes de registrar o resolvedor no processo filho.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static LeituraMonitor Ler(Assembly biblioteca)
        {
            if(typeof(Computer).Assembly!=biblioteca)throw new InvalidDataException("LibreHardwareMonitorLib");
            var leitura=new LeituraMonitor();
            try{leitura.PawnIO=LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled;}catch{}
            var pc=new Computer();
            try{
                pc.Open();
                // Grupos separados para preservar a GPU se uma placa-mãe não responder.
                try{pc.IsCpuEnabled=true;}catch{}
                try{pc.IsGpuEnabled=true;}catch{}
                try{pc.IsMotherboardEnabled=true;}catch{}
                leitura.Ativo=pc.Hardware.Count>0;
                foreach(var h in pc.Hardware){
                    string tipo=h.HardwareType.ToString();
                    Capturar(h,tipo,leitura.Itens);
                }
            }finally{pc.Close();}
            return leitura;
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
