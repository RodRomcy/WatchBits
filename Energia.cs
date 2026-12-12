using System;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace WatchBits
{
    internal static partial class Energia
    {
        [DllImport("powrprof.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerGetActiveScheme(IntPtr raiz,out IntPtr esquema);
        [DllImport("powrprof.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerReadFriendlyName(IntPtr raiz,IntPtr esquema,IntPtr sub,IntPtr chave,[Out]byte[] dados,ref uint n);
        [DllImport("kernel32.dll")]
        static extern IntPtr LocalFree(IntPtr mem);
        internal static string Atual()
        {
            IntPtr esquema;
            if(PowerGetActiveScheme(IntPtr.Zero,out esquema)!=0 || esquema==IntPtr.Zero)return "Sem dados";
            try{
                uint n=4096;
                var dados=new byte[n];
                if(PowerReadFriendlyName(IntPtr.Zero,esquema,IntPtr.Zero,IntPtr.Zero,dados,ref n)!=0 || n>dados.Length)return "Sem dados";
                string nome=Encoding.Unicode.GetString(dados,0,(int)n).TrimEnd('\0').Trim();
                return nome.Length>0?nome:"Sem dados";
            }finally{LocalFree(esquema);}
        }

        // Campos usados de DEVMODEW, com offsets em bytes segundo o SDK do Windows.
        [StructLayout(LayoutKind.Explicit,Size=220)]
        struct Modo
        {
            [FieldOffset(68)] public ushort Tamanho;
            [FieldOffset(172)] public uint Largura;
            [FieldOffset(176)] public uint Altura;
            [FieldOffset(184)] public uint Frequencia;
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern bool EnumDisplaySettings(string dispositivo,int modo,ref Modo atual);
        internal static string[] Telas()
        {
            var lista=new List<string>();
            foreach(var tela in System.Windows.Forms.Screen.AllScreens){
                var atual=new Modo {Tamanho=(ushort)Marshal.SizeOf(typeof(Modo))};
                if(!EnumDisplaySettings(tela.DeviceName,-1,ref atual) || atual.Largura==0 || atual.Altura==0) continue;
                string leitura=atual.Largura+" × "+atual.Altura+(atual.Frequencia>1?"  ·  "+atual.Frequencia+" Hz":"");
                if(tela.Primary)lista.Insert(0,leitura);else lista.Add(leitura);
            }
            return lista.ToArray();
        }
    }
}
