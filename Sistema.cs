using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Principal;

namespace WatchBits
{
    internal static class Sistema
    {
        internal static bool Admin
        {
            get
            {
                using(var identidade = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(identidade).IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        [System.Runtime.InteropServices.DllImport("advapi32.dll",SetLastError=true)]
        static extern bool GetTokenInformation(IntPtr token,int classe,out int tipo,int tamanho,out int retorno);

        // TokenElevationTypeLimited: a conta atual tem um token administrativo vinculado.
        internal static bool PodeElevarNaConta()
        {
            try {
                using(var id=WindowsIdentity.GetCurrent()){
                    int tipo,tamanho;
                    return GetTokenInformation(id.Token,18,out tipo,sizeof(int),out tamanho) && tipo==3 && !Admin;
                }
            } catch { return false; }
        }

        internal static Process Elevar(string pagina)
        {
            return Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,"--pagina "+pagina)
                {UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory});
        }

        public static int? Contar()
        {
            try
            {
                Process[] lista = Process.GetProcesses();
                try { return lista.Count(p => p.Id != 0); }
                finally { foreach(var p in lista) p.Dispose(); }
            }
            catch { return null; }
        }

        internal static string EstadoVbs(int? v)
        {
            return v == 1 ? "Ativar" : v == 0 ? "Desativar" : "Padrão do Windows";
        }
    }
}
