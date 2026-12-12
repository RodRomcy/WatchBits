using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace WatchBits
{
    using Valores = Dictionary<string, object>;

    internal static class Consulta
    {
        static Valores Primeiro(string espaco, string classe, params string[] campos)
        {
            using (var busca = new ManagementObjectSearcher(@"root\" + espaco, "SELECT * FROM " + classe))
            {
                busca.Options.Timeout = TimeSpan.FromSeconds(7);
                using (var itens = busca.Get())
                {
                    foreach (ManagementObject item in itens)
                    using (item)
                    {
                        var saida = new Valores(StringComparer.OrdinalIgnoreCase);
                        foreach (PropertyData p in item.Properties)
                            if (campos.Contains(p.Name, StringComparer.OrdinalIgnoreCase)) saida[p.Name] = p.Value;
                        return saida;
                    }
                }
            }
            throw new InvalidOperationException("Sem resposta de " + classe);
        }

        static string Antivirus()
        {
            try
            {
                var nomes = new List<string>();
                using (var busca = new ManagementObjectSearcher(@"root\SecurityCenter2", "SELECT displayName FROM AntiVirusProduct"))
                {
                    busca.Options.Timeout = TimeSpan.FromSeconds(3);
                    using (var itens = busca.Get())
                    foreach (ManagementObject item in itens)
                    using (item)
                    {
                        string nome = Convert.ToString(item["displayName"]).Trim();
                        if (nome.Length > 0) nomes.Add(nome);
                    }
                }
                return nomes.Count == 0 ? "Nenhum listado" : string.Join(", ", nomes.Distinct());
            }
            catch { return "Consulta indisponível"; }
        }

        static Area Defender()
        {
            var v = Primeiro(@"Microsoft\Windows\Defender", "MSFT_MpComputerStatus",
                "AMRunningMode", "AMServiceEnabled", "AntivirusEnabled", "RealTimeProtectionEnabled",
                "DefenderSignaturesOutOfDate", "AntivirusSignatureVersion", "IsTamperProtected");
            return Protecoes.Defender(v, Antivirus());
        }

        static Area Vbs()
        {
            return Protecoes.Vbs(Primeiro(@"Microsoft\Windows\DeviceGuard", "Win32_DeviceGuard",
                "VirtualizationBasedSecurityStatus", "SecurityServicesRunning", "SecurityServicesConfigured"));
        }

        static Area Cfg()
        {
            // Comando constante. O Windows PowerShell usa o módulo distribuído com o sistema.
            const string comando = @"$ErrorActionPreference='Stop'
Import-Module ([IO.Path]::Combine([Environment]::SystemDirectory,'WindowsPowerShell\v1.0\Modules\ProcessMitigations\ProcessMitigations.psd1'))
[Console]::Write((Get-ProcessMitigation -System).CFG.Enable.ToString())";
            var inicio = new ProcessStartInfo {
                FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = "-NoLogo -NoProfile -NonInteractive -Command \"" + comando + "\"",
                WorkingDirectory = Environment.SystemDirectory,
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            using (var p = Process.Start(inicio))
            {
                var saida = p.StandardOutput.ReadToEndAsync();
                var erro = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(12000))
                {
                    p.Kill();
                    throw new TimeoutException();
                }
                if (p.ExitCode != 0 || !Task.WaitAll(new Task[] { saida, erro }, 1500))
                    throw new InvalidOperationException("Falha do módulo ProcessMitigations.");
                return Protecoes.Cfg(saida.Result);
            }
        }

        static string Registro(string subchave, string chave, string padrao = "")
        {
            try
            {
                var valor = Registry.GetValue(@"HKEY_LOCAL_MACHINE\" + subchave, chave, padrao);
                string texto = Convert.ToString(valor).Trim();
                return texto.Length == 0 ? padrao : texto;
            }
            catch { return padrao; }
        }

        static string Windows()
        {
            const string chave = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
            string versao = Registro(chave, "DisplayVersion");
            string build = Registro(chave, "CurrentBuild");
            string revisao = Registro(chave, "UBR");
            int numero;
            string sistema = "Windows";
            if (Registro(chave, "InstallationType") == "Client" && int.TryParse(build, out numero))
                sistema += numero >= 22000 ? " 11" : (numero >= 10240 ? " 10" : "");
            return sistema + (versao == "" ? "" : " " + versao) +
                (build == "" ? "" : "  ·  Build " + build + (revisao == "" ? "" : "." + revisao));
        }

        static Area Erro(string nome, string fonte, Exception ex)
        {
            var a = new Area(nome, fonte);
            var wmi = ex as ManagementException;
            bool negado = ex is UnauthorizedAccessException || (wmi != null && wmi.ErrorCode == ManagementStatus.AccessDenied);
            a.Falha(negado ? "O Windows negou acesso à consulta." :
                ex is TimeoutException ? "O tempo de consulta terminou." :
                "Falha ao consultar o Windows (0x" + ex.HResult.ToString("X8") + ").");
            return a;
        }

        public static async Task<Area> Limitar(string nome, string fonte, Func<Area> obter)
        {
            try
            {
                var tarefa = Task.Run(obter);
                if (await Task.WhenAny(tarefa, Task.Delay(16000)).ConfigureAwait(false) != tarefa)
                    return Erro(nome, fonte, new TimeoutException());
                return await tarefa.ConfigureAwait(false);
            }
            catch (Exception ex) { return Erro(nome, fonte, ex); }
        }

        public static async Task<Resultado> Ler()
        {
            const string cpu = @"HARDWARE\DESCRIPTION\System\CentralProcessor\0";
            var r = new Resultado {
                Sistema = Windows(),
                Processador = Registro(cpu, "ProcessorNameString", "Processador não identificado"),
                Fabricante = Registro(cpu, "VendorIdentifier")
            };
            var hardware=Inventario.Ler();
            var energia=Energia.LerAsync(hardware);
            r.Areas = await Task.WhenAll(
                Limitar("Microsoft Defender", Protecoes.FonteDefender, Defender),
                Limitar("Segurança baseada em virtualização", Protecoes.FonteVbs, Vbs),
                Limitar("Mitigações de CPU", "NtQuerySystemInformation", () => Processador.Avaliar(r.Fabricante, Nucleo.Ler())),
                Limitar("Control Flow Guard", Protecoes.FonteCfg, Cfg)).ConfigureAwait(false);
            r.Equipamento=await hardware.ConfigureAwait(false);
            r.EnergiaCpu=await energia.ConfigureAwait(false);
            if(r.EnergiaCpu.Ativo!=null)r.Equipamento.Plano=r.EnergiaCpu.Ativo.Nome;
            r.Instante = DateTimeOffset.Now.ToString("dd/MM/yyyy HH:mm:ss zzz");
            r.Processos = Sistema.Contar();
            try { r.ConfiguracaoVbs = Sistema.EstadoVbs(Sistema.LerVbs()); }
            catch { r.ConfiguracaoVbs = "Indisponível"; }
            return r;
        }
    }
}
