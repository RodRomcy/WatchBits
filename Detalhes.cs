using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using Linha = System.Collections.Generic.Dictionary<string,string>;

namespace Vigia
{
    public sealed partial class Equipamento
    {
        public string PlacaMae {get;set;}
        public string MarcaPlaca {get;set;}
        public string Bios {get;set;}
        public string TipoRam {get;set;}
        public string Velocidade {get;set;}
        public string PerfilRam {get;set;}
        public string[] Modulos {get;set;}
        public string[] Drivers {get;set;}
        public DriverVideo[] DriversVideo {get;set;}
        public string Plano {get;set;}
        public string[] Telas {get;set;}
    }

    internal static partial class Inventario
    {
        static int Numero(string s)
        {
            int n;
            return int.TryParse(s,out n) && n>0 && n!=65535 ? n : 0;
        }
        internal static string Data(string wmi)
        {
            DateTime data;
            return wmi.Length>=8 && DateTime.TryParseExact(wmi.Substring(0,8),"yyyyMMdd",
                CultureInfo.InvariantCulture,DateTimeStyles.None,out data) ? data.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture) : "";
        }
        static string Juntar(params string[] itens)
        {
            return string.Join("  ·  ",itens.Where(i=>!string.IsNullOrWhiteSpace(i)));
        }
        static string TipoRam(string s)
        {
            switch(s){
                case "20":return "DDR";
                case "21":return "DDR2";
                case "24":return "DDR3";
                case "26":return "DDR4";
                case "29":return "LPDDR3";
                case "30":return "LPDDR4";
                case "34":return "DDR5";
                case "35":return "LPDDR5";
                default:return "";
            }
        }
        static string Taxa(string s){return Numero(s)==0?"":Numero(s)+" MT/s";}
        static string DetalheModulo(Linha m)
        {
            string taxa=Taxa(m["ConfiguredClockSpeed"]),spd=Taxa(m["Speed"]);
            int mv=Numero(m["ConfiguredVoltage"]);
            return Juntar(m["DeviceLocator"],m["PartNumber"],taxa,mv==0?"":mv+" mV",
                spd==""?"":"SMBIOS Speed "+spd);
        }
        internal static Equipamento ResumirRam(List<Linha> modulos)
        {
            var e=new Equipamento();
            e.Modulos=modulos.Select(DetalheModulo).ToArray();
            if(modulos.Count==0)return e;
            var tamanhos=modulos.Select(m=>Convert.ToDouble(m["Capacity"])/1073741824.0).ToArray();
            if(tamanhos.All(n=>n>0))
                e.Memoria=tamanhos.Sum().ToString("0.##")+" GB"+(tamanhos.Length>1 && tamanhos.Distinct().Count()==1 ?
                    "  ·  "+tamanhos.Length+" × "+tamanhos[0].ToString("0.##")+" GB":"");
            var tipos=modulos.Select(m=>TipoRam(m["SMBIOSMemoryType"])).Distinct().ToArray();
            e.TipoRam=tipos.Length==1?tipos[0]:"";
            var taxas=modulos.Select(m=>Numero(m["ConfiguredClockSpeed"])).Distinct().OrderBy(t=>t).ToArray();
            if(taxas.All(n=>n>0)) e.Velocidade=string.Join(" / ",taxas)+" MT/s";
            return e;
        }
        static Equipamento Memoria()
        {
            return ResumirRam(Ler(Cim,"Win32_PhysicalMemory","Capacity,ConfiguredClockSpeed,Speed,SMBIOSMemoryType,DeviceLocator,PartNumber,ConfiguredVoltage"));
        }

        // Só aceita o valor atual de uma configuração de perfil explícita do firmware.
        // Frequência, tensão, modelo do pente e CPU não identificam o perfil utilizado.
        static string Token(string s){return Regex.Replace(s.ToUpperInvariant(),"[^A-Z0-9]","");}
        internal static string IdentificarPerfil(string chave,string valor)
        {
            string c=Token(chave),v=Token(valor);
            bool xmp=Regex.IsMatch(c,@"^(?:INTEL)?(?:XMP|EXTREMEMEMORYPROFILE|EXTREMEMEMORYPROFILEXMP)(?:PROFILE|MEMORYPROFILE|MODE|ENABLE)?$");
            bool expo=Regex.IsMatch(c,@"^(?:AMD)?EXPO(?:PROFILE|MEMORYPROFILE|MODE|ENABLE)?$");
            bool comum=c=="MEMORYPROFILE" || c=="DRAMPROFILE" || c=="XMPEXPO" || c=="EXPOXMP";
            if(!xmp && !expo && !comum)return "";
            string tipo=xmp?"XMP":expo?"EXPO":"XMP/EXPO";
            if(v=="DISABLED" || v=="DISABLE" || v=="OFF")return tipo+"  ·  Desativado";
            if(comum && !v.StartsWith("XMP") && !v.StartsWith("EXPO"))return "";
            if(v.StartsWith("XMP") && !expo){tipo="XMP";v=v.Substring(3);}
            else if(v.StartsWith("EXPO") && !xmp){tipo="EXPO";v=v.Substring(4);}
            if(v=="ENABLED" || v=="ENABLE" || v=="ON" || (comum && v==""))return tipo+"  ·  Ativo";
            var perfil=Regex.Match(v,@"^(?:PROFILE)?(I{1,3}|[1-5])$");
            if(perfil.Success && (v.StartsWith("PROFILE") || Token(valor).StartsWith(tipo)))
                return tipo+" "+perfil.Groups[1].Value+"  ·  Ativo";
            return "";
        }
        internal static string ResolverPerfis(IEnumerable<string> resultados)
        {
            var estados=resultados.Where(s=>!string.IsNullOrEmpty(s)).Distinct().ToArray();
            var ligados=estados.Where(s=>s.EndsWith("Ativo")).ToArray();
            if(ligados.Length==1 && !estados.Any(s=>s.EndsWith("Desativado") && s.Split(' ')[0]==ligados[0].Split(' ')[0])) return ligados[0];
            if(estados.Length==1)return estados[0];
            return "Não confirmado";
        }
        static string PerfilFabricante(string marca)
        {
            var valores=new List<string>();
            try {
                if(marca.Contains("LENOVO")){
                    foreach(var l in Ler(@"root\wmi","Lenovo_BiosSetting","CurrentSetting")){
                        string[] p=l["CurrentSetting"].Split(';')[0].Split(',');
                        if(p.Length==2)valores.Add(IdentificarPerfil(p[0],p[1]));
                    }
                }
                if(marca.Contains("DELL")){
                    foreach(var l in Ler(@"root\dcim\sysman\biosattributes","EnumerationAttribute","AttributeName,CurrentValue"))
                        valores.Add(IdentificarPerfil(l["AttributeName"],l["CurrentValue"]));
                }
                if(marca=="HP" || marca.Contains("HEWLETT")){
                    foreach(var l in Ler(@"root\HP\InstrumentedBIOS","HP_BIOSEnumeration","Name,CurrentValue"))
                        valores.Add(IdentificarPerfil(l["Name"],l["CurrentValue"]));
                }
            }catch(Exception){}
            return ResolverPerfis(valores);
        }
        static Equipamento PlacaMae()
        {
            var e=new Equipamento();
            var p=Ler(Cim,"Win32_BaseBoard","Manufacturer,Product").FirstOrDefault();
            if(p!=null){
                e.MarcaPlaca=p["Manufacturer"];
                string nome=p["Product"];
                if(nome!="" && !Regex.IsMatch(nome,@"^(?:Default string|To be filled by O\.E\.M\.|Base Board Product Name)$",RegexOptions.IgnoreCase))
                    e.PlacaMae=nome;
                e.PerfilRam=PerfilFabricante(e.MarcaPlaca.ToUpperInvariant());
            }
            return e;
        }
        static string Firmware()
        {
            var b=Ler(Cim,"Win32_BIOS","SMBIOSBIOSVersion,ReleaseDate").FirstOrDefault();
            return b==null?"Sem dados":Juntar(b["SMBIOSBIOSVersion"],Data(b["ReleaseDate"]));
        }
        static Equipamento Graficos()
        {
            var e=new Equipamento();
            List<Linha> placas;
            const string campos="Name,Status,ConfigManagerErrorCode,DriverVersion,DriverDate";
            try{placas=Ler(Cim,"Win32_VideoController",campos+",PNPDeviceID,AdapterCompatibility");}
            catch(Exception){
                try{placas=Ler(Cim,"Win32_VideoController",campos);}
                catch(Exception){placas=Ler(Cim,"Win32_VideoController","Name,Status,ConfigManagerErrorCode");}
            }
            var tipos=Video.Classificar();
            e.Placas=SelecionarPlacas(placas,tipos);
            e.DriversVideo=placas.Where(Habilitada).Select(p=>VersoesVideo.Identificar(
                p["Name"],p.ContainsKey("PNPDeviceID")?p["PNPDeviceID"]:"",
                p.ContainsKey("AdapterCompatibility")?p["AdapterCompatibility"]:"",
                p.ContainsKey("DriverVersion")?p["DriverVersion"]:"",
                p.ContainsKey("DriverDate")?Data(p["DriverDate"]):"",VersoesVideo.Registro)).ToArray();
            e.Drivers=e.DriversVideo.Select(d=>d.VersaoWindows==""?"Sem dados":Juntar(d.VersaoWindows,d.Data)).ToArray();
            return e;
        }
        static bool Habilitada(Linha gpu)
        {
            return gpu["Name"]!="" && (gpu["ConfigManagerErrorCode"]=="0" ||
                        (gpu["ConfigManagerErrorCode"]=="" && gpu["Status"]=="OK"));
        }
    }
}
