using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;

namespace WatchBits
{
    // Somente nomes que identificam o componente. Um canal "Fan #1" não identifica o conector CPU_FAN.
    internal sealed class ResumoTermico
    {
        internal SensorPc Cpu,Gpu,Fan;
        internal SensorPc[] Placas;
        static string Rotulo(SensorPc s)
        {
            return (s.Nome??"").Split(new[]{"  ·  "},StringSplitOptions.None).Last().Trim().ToUpperInvariant();
        }
        static bool Video(SensorPc s)
        {
            return (s.Grupo??"").StartsWith("Gpu",StringComparison.OrdinalIgnoreCase) || s.Origem=="NVML" ||
                (s.Grupo=="WMI" && (s.Nome??"").IndexOf("gpu",StringComparison.OrdinalIgnoreCase)>=0);
        }
        static int TipoCpu(SensorPc s)
        {
            string n=Rotulo(s);
            if(n=="CPU PACKAGE" || n=="CPU (TCTL/TDIE)" || n=="CORE (TCTL/TDIE)" ||
               n=="CPU DIE (AVERAGE)" || n=="CPU TDIE" || n=="CORE (TDIE)")return 1;
            if(n=="CPU CORE MAX" || n=="CORE MAX" || n=="CORE TEMPERATURES" || n=="CPU TCTL" ||
               n=="CPU DIE" || n=="CPU (TCTL)" || n=="CPU (TDIE)")return 2;
            if(n=="CPU" || n=="CPU TEMPERATURE")return 3;
            return Regex.IsMatch(n,@"^(CPU )?CORE #?\d+$")?4:0;
        }
        static bool Ventoinha(SensorPc s)
        {
            string n=Rotulo(s);
            return s.Unidade=="RPM" && SensorPc.Valido(s.Valor,true) && !Video(s) &&
                Regex.IsMatch(n,@"^(CPU|CPU1?[_ -]?FAN|PROCESSOR FAN|VENTOINHA (DA )?CPU)([ _-]?#?1)?( SPEED)?$");
        }
        static bool Temperatura(SensorPc s)
        {
            return s.Unidade=="°C" && s.Valor>0 && SensorPc.Valido(s.Valor,false);
        }
        static int Fonte(SensorPc s){return s.Origem=="HWiNFO"?0:1;}
        internal static ResumoTermico Ler(IEnumerable<SensorPc> sensores)
        {
            var lista=sensores.Where(s=>s.Grupo!="ACPI").ToArray();
            var temps=lista.Where(Temperatura).ToArray();
            var video=temps.Where(s=>Video(s) && (s.Origem=="NVML" ||
                new[]{"GPU CORE","GPU TEMPERATURE","GPU EDGE","GPU CORE TEMPERATURE","GPU"}.Contains(Rotulo(s))))
                .OrderBy(Fonte).ThenByDescending(s=>s.Valor).ToArray();
            return new ResumoTermico{
                Cpu=temps.Where(s=>!Video(s) && TipoCpu(s)>0).OrderBy(Fonte).ThenBy(TipoCpu).ThenByDescending(s=>s.Valor).FirstOrDefault(),
                Gpu=video.FirstOrDefault(),Placas=video,
                Fan=lista.Where(Ventoinha).OrderBy(Fonte).ThenBy(s=>Rotulo(s)=="CPU"?1:0).FirstOrDefault()
            };
        }
    }

    internal sealed partial class Painel
    {
        string DicaLeitura(SensorPc s)
        {
            if(s==null)return "";
            DateTimeOffset hora;
            string fonte=s.Origem=="HWiNFO"?J("ao vivo","live"):J("amostra local · F5","local sample · F5");
            if(s.Origem!="HWiNFO" && dados!=null && DateTimeOffset.TryParseExact(dados.Instante,"dd/MM/yyyy HH:mm:ss zzz",
                System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out hora))
                fonte+=" · "+hora.ToString("HH:mm:ss");
            return s.Nome+"    "+s.Leitura()+"\n"+s.Origem+" · "+fonte;
        }
        void Indicadores(Equipamento pc)
        {
            var r=ResumoTermico.Ler(pc.Sensores);
            var cpu=Texto("TempCpu");
            var gpu=Texto("TempGpu");
            var fan=Texto("FanCpu");
            // Marcadores de triagem visual, sem inferir o limite térmico do equipamento.
            bool quente=r.Cpu!=null && r.Cpu.Valor>=90,video=r.Gpu!=null && r.Gpu.Valor>=85;
            bool parado=r.Fan!=null && r.Fan.Valor==0;
            cpu.Text=r.Cpu==null?(r.Fan==null?J("Sensores","Sensors"):""):(quente?"! ":"")+r.Cpu.Leitura();
            fan.Text=r.Fan==null?"":(r.Cpu!=null?"   ·   ":"")+(parado?"! ":"")+"Fan "+r.Fan.Leitura();
            gpu.Text=r.Gpu==null?"":(video?"! ":"")+r.Gpu.Leitura()+"  ›";
            cpu.Foreground=Tinta(quente?"#905300":"#007F9E");
            gpu.Foreground=Tinta(video?"#905300":"#007F9E");
            fan.Foreground=Tinta(parado?"#905300":"#007F9E");
            string dica=J("Abrir Hardware → Sensores","Open Hardware → Sensors");
            string nota=J("Destaque para revisão. Confira o limite do modelo.","Review flag. Check the limit for this model.");
            Botao("AbrirSensores").ToolTip=string.Join("\n",new[]{DicaLeitura(r.Cpu),DicaLeitura(r.Fan),quente?nota:"",
                parado?J("0 RPM informado. Confira a curva e o conector da ventoinha.","0 RPM reported. Check the fan curve and connector."):"",dica}.Where(t=>t!=""));
            Botao("AbrirTempGpu").Visibility=r.Gpu==null?Visibility.Collapsed:Visibility.Visible;
            Botao("AbrirTempGpu").ToolTip=string.Join("\n",r.Placas.Select(DicaLeitura))+"\n"+(video?nota+"\n":"")+dica;
        }
    }
}
