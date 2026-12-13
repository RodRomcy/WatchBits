using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace WatchBits
{
    public sealed class DriverVideo
    {
        public string Placa { get; set; }
        public string Pacote { get; set; }
        public string VersaoComercial { get; set; }
        public string VersaoWindows { get; set; }
        public string Data { get; set; }
        public DiagnosticoGpu Hardware {get;set;}

        internal string Resumo()
        {
            if(!string.IsNullOrEmpty(VersaoComercial))return Pacote+" "+VersaoComercial;
            return string.IsNullOrEmpty(VersaoWindows)?Visual.T("Sem dados"):VersaoWindows;
        }
        internal string Detalhes()
        {
            string tecnico=string.IsNullOrEmpty(VersaoWindows)?Visual.T("Sem dados"):"Windows "+VersaoWindows;
            return (string.IsNullOrEmpty(VersaoComercial)?"":Resumo()+"  ·  ")+tecnico+
                (string.IsNullOrEmpty(Data)?"":"  ·  "+Data)+(Hardware==null?"":"\n    "+Hardware.Resumo());
        }
    }

    internal static class VersoesVideo
    {
        // Abre apenas a chave de software do dispositivo presente. Não enumera drivers antigos.
        [DllImport("cfgmgr32.dll",EntryPoint="CM_Locate_DevNodeW",ExactSpelling=true,CharSet=CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint Localizar(out uint dispositivo,string id,uint flags);
        [DllImport("cfgmgr32.dll",EntryPoint="CM_Open_DevNode_Key",ExactSpelling=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint AbrirChave(uint dispositivo,uint acesso,uint perfil,uint disposicao,out SafeRegistryHandle chave,uint flags);

        internal static string[] Registro(string id)
        {
            const uint SomenteConsulta=1, AbrirExistente=1, Software=1;
            uint dispositivo;
            SafeRegistryHandle handle;
            if(string.IsNullOrWhiteSpace(id) || Localizar(out dispositivo,id,0)!=0 ||
                AbrirChave(dispositivo,SomenteConsulta,0,AbrirExistente,out handle,Software)!=0)return null;
            using(handle)
            using(var chave=RegistryKey.FromHandle(handle)){
                return new[]{Convert.ToString(chave.GetValue("DriverVersion")).Trim(),
                    Convert.ToString(chave.GetValue("RadeonSoftwareVersion")).Trim(),
                    Convert.ToString(chave.GetValue("RadeonSoftwareEdition")).Trim()};
            }
        }
        static bool Tem(string texto,string trecho)
        {
            return !string.IsNullOrEmpty(texto) && texto.IndexOf(trecho,StringComparison.OrdinalIgnoreCase)>=0;
        }
        internal static string Nvidia(string windows)
        {
            Version versao;
            if(!Version.TryParse(windows,out versao) || versao.Build<10 || versao.Build>19 ||
                versao.Revision<0 || versao.Revision>9999)return "";
            // Os quatro algarismos finais incluem zeros omitidos no Windows.
            int codigo=(versao.Build%10)*10000+versao.Revision;
            if(codigo<10000)return "";
            return (codigo/100).ToString(CultureInfo.InvariantCulture)+"."+(codigo%100).ToString("00",CultureInfo.InvariantCulture);
        }

        internal static DriverVideo Identificar(string nome,string id,string fabricante,string windows,string data,Func<string,string[]> ler)
        {
            var d=new DriverVideo{Placa=nome,Pacote="",VersaoComercial="",VersaoWindows=windows,Data=data};
            if(string.IsNullOrWhiteSpace(windows) || Tem(nome,"Microsoft Basic") || Tem(fabricante,"Microsoft"))return d;
            bool pci=Tem(id,@"PCI\VEN_");
            if((!pci || Tem(id,@"PCI\VEN_10DE&")) && (Tem(nome,"NVIDIA") || Tem(fabricante,"NVIDIA"))){
                d.VersaoComercial=Nvidia(windows);
                if(d.VersaoComercial!="")d.Pacote="NVIDIA";
                return d;
            }
            if((pci && !Tem(id,@"PCI\VEN_1002&")) ||
                !(Tem(nome,"Radeon") || Tem(fabricante,"Advanced Micro Devices") || Tem(fabricante,"AMD")))return d;
            // A versão de loja da AMD não tem uma conversão aritmética para Adrenalin.
            string[] dados;
            try{dados=ler(id);}catch(Exception){return d;}
            Version atual,instalado;
            if(dados==null || dados.Length!=3 || !Version.TryParse(windows,out atual) ||
                !Version.TryParse(dados[0],out instalado) || atual!=instalado)return d;
            string v=(dados[1]??"").Trim();
            string edicao=dados[2]??"";
            if(Regex.IsMatch(v,@"\A[0-9]{2}\.(?:[1-9]|1[012])\.[0-9]{1,2}\z")){
                d.Pacote=Tem(edicao,"Adrenalin")?"Adrenalin":"AMD";
                d.VersaoComercial=v;
            }else if(Regex.IsMatch(v,@"\A[0-9]{2}\.[Qq][1-4](?:\.[0-9]{1,2})?\z")){
                d.Pacote="AMD PRO";
                d.VersaoComercial=v.ToUpperInvariant();
            }
            return d;
        }
    }
}
