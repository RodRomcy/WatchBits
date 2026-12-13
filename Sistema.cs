using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Principal;
using Microsoft.Win32;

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

        const string Local = @"SYSTEM\CurrentControlSet\Control\DeviceGuard";
        const string Nome = "EnableVirtualizationBasedSecurity";

        internal static int? LerVbs()
        {
            using(var chave = Registry.LocalMachine.OpenSubKey(Local))
            {
                if(chave == null) throw new InvalidOperationException("A configuração local do VBS está indisponível.");
                object v = chave.GetValue(Nome);
                if(v == null) return null;
                if(!(v is int) || ((int)v != 0 && (int)v != 1))
                    throw new InvalidOperationException("O valor de VBS é desconhecido.");
                return (int)v;
            }
        }

        internal static string EstadoVbs(int? v)
        {
            return v == 1 ? "Ativar" : v == 0 ? "Desativar" : "Padrão do Windows";
        }

        internal static bool TesteVbsSalvo()
        {
            using(var chave=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Vigia\GamerV1"))
                return chave!=null && chave.GetValue("EstadoOriginal")!=null;
        }

        internal static string RestricaoVbs()
        {
            using(var regra = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\DeviceGuard"))
                if(regra != null && regra.GetValue(Nome) != null) return "O VBS está definido por política.";
            foreach (var sufixo in new[]{"", @"\Scenarios\HypervisorEnforcedCodeIntegrity", @"\Scenarios\CredentialGuard"})
                using(var chave = Registry.LocalMachine.OpenSubKey(Local+sufixo))
                    if(chave != null && (Convert.ToInt32(chave.GetValue("Locked",0)) != 0 ||
                        Convert.ToInt32(chave.GetValue("Mandatory",0)) != 0))
                        return "Existe um bloqueio ou uma configuração obrigatória do Device Guard.";
            return null;
        }

        internal static void AplicarVbs(int? antes, int? depois)
        {
            if(!Admin) throw new UnauthorizedAccessException();
            if(depois==0 || TesteVbsSalvo())throw new InvalidOperationException(Visual.EN?"Use the VBS and HVCI test window.":"Use a janela de teste de VBS e HVCI.");
            string bloqueio = RestricaoVbs();
            if(bloqueio != null) throw new InvalidOperationException(bloqueio);
            if(antes != LerVbs() || (depois.HasValue && depois != 0 && depois != 1))
                throw new InvalidOperationException("A configuração mudou. Atualize o painel.");
            using(var chave = Registry.LocalMachine.OpenSubKey(Local,true))
            {
                if (depois.HasValue) chave.SetValue(Nome,depois.Value,RegistryValueKind.DWord);
                else chave.DeleteValue(Nome,false);
            }
            if(LerVbs() != depois) throw new InvalidOperationException("O Windows não confirmou a configuração local.");
        }
    }
}
