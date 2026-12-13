using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace WatchBits
{
    public sealed class SensorPc
    {
        public string Origem {get;set;}
        public string Nome {get;set;}
        public double Valor {get;set;}
        public string Unidade {get;set;}
        public string Leitura(){return Valor.ToString("0.#")+" "+Unidade;}
        internal static SensorPc[] Ler()
        {
            var itens=new List<SensorPc>();
            foreach(string origem in new[]{"LibreHardwareMonitor","OpenHardwareMonitor"}){
                try{
                    using(var q=new ManagementObjectSearcher(@"root\"+origem,
                        "SELECT Name,Value,SensorType,Parent FROM Sensor WHERE SensorType='Temperature' OR SensorType='Fan'")){
                        q.Options.Timeout=TimeSpan.FromSeconds(2);
                        using(var r=q.Get())foreach(ManagementObject s in r)using(s){
                            if(s["Value"]==null)continue;
                            bool fan=Convert.ToString(s["SensorType"])=="Fan";
                            double v=Convert.ToDouble(s["Value"]);
                            if(!Valido(v,fan))continue;
                            itens.Add(new SensorPc{Origem=origem,Nome=s["Parent"]+"  ·  "+s["Name"],Valor=v,Unidade=fan?"RPM":"°C"});
                        }
                    }
                } catch(Exception){}
                if(itens.Count>0)break;
            }
            try{
                if(File.Exists(Path.Combine(Environment.SystemDirectory,"nvml.dll")))Nvidia(itens);
            } catch(Exception){}
            return itens.OrderBy(s=>s.Nome).ToArray();
        }
        internal static bool Valido(double valor,bool fan)
        {
            return fan?valor>=0 && valor<100000:valor>-50 && valor<150;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct InfoFan {internal uint version,fan,speed;}
        const string Lib="nvml.dll";
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]
        static extern int nvmlInit_v2();
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]
        static extern int nvmlShutdown();
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]
        static extern int nvmlDeviceGetCount_v2(out uint count);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]
        static extern int nvmlDeviceGetHandleByIndex_v2(uint index,out IntPtr device);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib,ExactSpelling=true)]
        static extern int nvmlDeviceGetName(IntPtr device,StringBuilder name,uint length);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]
        static extern int nvmlDeviceGetTemperature(IntPtr device,uint sensor,out uint value);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]
        static extern int nvmlDeviceGetNumFans(IntPtr device,out uint count);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]
        static extern int nvmlDeviceGetFanSpeedRPM(IntPtr device,ref InfoFan info);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)]
        static extern int nvmlDeviceGetFanSpeed_v2(IntPtr device,uint index,out uint percent);
        static void Nvidia(List<SensorPc> lista)
        {
            if(nvmlInit_v2()!=0)return;
            try{
                uint n;
                if(nvmlDeviceGetCount_v2(out n)!=0)return;
                for(uint i=0;i<Math.Min(32,n);i++){
                    IntPtr d;
                    if(nvmlDeviceGetHandleByIndex_v2(i,out d)!=0)continue;
                    var b=new StringBuilder(128);
                    string placa="GPU "+i+(nvmlDeviceGetName(d,b,128)==0?"  ·  "+b:"");
                    uint valor;
                    if(nvmlDeviceGetTemperature(d,0,out valor)==0 && Valido(valor,false))
                        lista.Add(new SensorPc{Nome=placa,Origem="NVML",Valor=valor,Unidade="°C"});
                    uint fans=1;
                    try{if(nvmlDeviceGetNumFans(d,out fans)!=0)fans=1;}catch(EntryPointNotFoundException){}
                    for(uint j=0;j<Math.Min(16,fans);j++){
                        var info=new InfoFan{version=0x100000c,fan=j};
                        string nome=placa+"  ·  Fan "+(j+1);
                        try{
                            if(nvmlDeviceGetFanSpeedRPM(d,ref info)==0 && Valido(info.speed,true)){
                                lista.Add(new SensorPc{Nome=nome,Origem="NVML",Valor=info.speed,Unidade="RPM"});
                                continue;
                            }
                        }catch(EntryPointNotFoundException){}
                        if(nvmlDeviceGetFanSpeed_v2(d,j,out valor)==0 && valor<200)
                            lista.Add(new SensorPc{Nome=nome,Origem="NVML",Valor=valor,Unidade="%"});
                    }
                }
            }finally{nvmlShutdown();}
        }
    }
}
