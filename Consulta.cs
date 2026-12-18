using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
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

        internal static Valores DeviceGuard()
        {
            return Primeiro(@"Microsoft\Windows\DeviceGuard","Win32_DeviceGuard",
                "VirtualizationBasedSecurityStatus","SecurityServicesRunning","SecurityServicesConfigured");
        }

        internal static ControleVbs LerControleVbs(IRegistroVbs registro,Valores guard)
        {
            // Mesma referência UTC de LastBootUpTime usada pelo backup do Windows-Gamer.ps1.
            string inicio=(string)Primeiro("CIMV2","Win32_OperatingSystem","LastBootUpTime")["LastBootUpTime"];
            return ControleVbs.Ler(registro,guard,ManagementDateTimeConverter.ToDateTime(inicio).ToUniversalTime().Ticks);
        }

        internal static Area Vbs()
        {
            Area area;
            try{
                var guard=DeviceGuard();
                area=Protecoes.Vbs(guard);
                try{area.Controle=LerControleVbs(new RegistroVbs(),guard);}
                catch(InvalidDataException ex){area.ErroControle=ex.Message;}
                catch(Exception){area.ErroControle="Configuração local indisponível.";}
            }catch(Exception ex){area=Erro("Segurança baseada em virtualização",Protecoes.FonteVbs,ex);}
            Protecoes.AdicionarLsa(area,LsaConfirmada());
            return area;
        }

        static bool LsaConfirmada()
        {
            try{
                // Wininit 12, nível 4. Eventos de outras inicializações não atestam a proteção atual.
                var sessao=DateTime.UtcNow.AddMilliseconds(-(double)Inventario.GetTickCount64());
                var q=new EventLogQuery("System",PathType.LogName,
                    "*[System[Provider[@Name='Microsoft-Windows-Wininit'] and EventID=12]]"){ReverseDirection=true};
                using(var leitor=new EventLogReader(q))
                using(var evento=leitor.ReadEvent(TimeSpan.FromSeconds(1))){
                    if(evento==null || !evento.TimeCreated.HasValue || evento.TimeCreated.Value.ToUniversalTime()<sessao)return false;
                    return evento.Properties.Count==1 && Convert.ToInt32(evento.Properties[0].Value)==4;
                }
            }catch(Exception){return false;}
        }

        // O Windows PowerShell usa o módulo distribuído com o sistema.
        const string ModuloCfg=@"$ErrorActionPreference='Stop'
Import-Module ([IO.Path]::Combine([Environment]::SystemDirectory,'WindowsPowerShell\v1.0\Modules\ProcessMitigations\ProcessMitigations.psd1'))
[Console]::OutputEncoding=[System.Text.UTF8Encoding]::new($false)
";
        static Area Cfg()
        {
            const string comando = @"$politica=@{Sistema=$null;Aplicativos=@();Completa=$false}
try { $politica.Sistema=(Get-ProcessMitigation -System).CFG.Enable.ToString() } catch {}
try {
    $politica.Aplicativos=@(foreach($app in (Get-ProcessMitigation -FullPolicy -ErrorAction Stop)){
        $estado=$app.CFG.Enable.ToString()
        if($estado -eq 'NOTSET'){continue}
        if($estado -notin 'ON','OFF' -or [string]::IsNullOrWhiteSpace($app.ProcessName)){throw 'CFG'}
        @{Nome=$app.ProcessName;Estado=$estado}
    })
    $politica.Completa=$true
} catch {}
[Console]::Write((ConvertTo-Json -InputObject $politica -Depth 4 -Compress))";
            return Protecoes.CfgRelatorio(ExecutarCfg(comando));
        }

        internal static void AlterarCfg(AjusteCfg ajuste)
        {
            if(!Sistema.Admin)throw new UnauthorizedAccessException();
            if(AjusteCfg.Gerenciado())throw new InvalidOperationException(AjusteCfg.Bloqueio);
            ajuste.Verificar(ExecutarCfg(ajuste.Comando).Trim());
        }

        static string ExecutarCfg(string comando)
        {
            var inicio = new ProcessStartInfo {
                FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = "-NoLogo -NoProfile -NonInteractive -Command \"" + ModuloCfg + comando + "\"",
                WorkingDirectory = Environment.SystemDirectory,
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8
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
                    throw new InvalidOperationException(Visual.EN?"The ProcessMitigations module could not complete the operation.":
                        "O módulo ProcessMitigations não concluiu a operação.");
                return saida.Result;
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

        public static async Task<Resultado> Ler(ColetaLocal coleta)
        {
            const string cpu = @"HARDWARE\DESCRIPTION\System\CentralProcessor\0";
            var r = new Resultado {
                Sistema = Windows(),
                Processador = Registro(cpu, "ProcessorNameString", "Processador não identificado"),
                Fabricante = Registro(cpu, "VendorIdentifier")
            };
            var hardware=Inventario.Ler(coleta);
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
            r.AtualizarVbs(r.Areas[1]);
            r.LerMpo();
            return r;
        }
    }
}
