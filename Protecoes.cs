using System;
using System.Collections.Generic;
using System.Linq;

namespace WatchBits
{
    using Valores = Dictionary<string, object>;

    internal static class Protecoes
    {
        public const string FonteDefender = "MSFT_MpComputerStatus  ·  Central de Segurança do Windows";
        public const string FonteVbs = "Win32_DeviceGuard  ·  VirtualizationBasedSecurityStatus";
        public const string FonteCfg = "Get-ProcessMitigation -System / -FullPolicy  ·  CFG.Enable";

        static object Ler(Valores v, string chave)
        {
            object valor;
            return v.TryGetValue(chave, out valor) ? valor : null;
        }

        static void Mostrar(Area a, string item, bool? estado, bool destacar = false)
        {
            if (!estado.HasValue) a.Adicionar(item, "Não informado", Tom.Incerto);
            else if (estado.Value) a.Adicionar(item, "Ativo", Tom.Ativo);
            else a.Adicionar(item, "Inativo", destacar ? Tom.Inativo : Tom.Normal);
        }

        public static Area Defender(Valores v, string registrados)
        {
            var a = new Area("Microsoft Defender", FonteDefender);
            bool? servico = Ler(v, "AMServiceEnabled") as bool?;
            bool? av = Ler(v, "AntivirusEnabled") as bool?;
            bool? tempo = Ler(v, "RealTimeProtectionEnabled") as bool?;
            bool? desatualizado = Ler(v, "DefenderSignaturesOutOfDate") as bool?;
            string modo = Convert.ToString(Ler(v, "AMRunningMode")).Trim();
            bool passivo = modo.IndexOf("passive", StringComparison.OrdinalIgnoreCase) >= 0 ||
                modo.IndexOf("EDR", StringComparison.OrdinalIgnoreCase) >= 0;
            if (passivo)
                a.Resumo("Modo passivo", Tom.Normal, "O Defender não é o antivírus principal. Confira qual provedor está ativo em Segurança do Windows.");
            else if (modo.Equals("Not running", StringComparison.OrdinalIgnoreCase) || servico == false || av == false)
                a.Resumo("Inativo", Tom.Inativo, "O Defender está inativo. Confira o provedor em Segurança do Windows → Proteção contra vírus e ameaças. O registro de um antivírus não confirma que ele esteja ativo.");
            else if (tempo == false)
                a.Resumo("Tempo real desligado", Tom.Rever, "O Defender informa que a proteção em tempo real está desligada.");
            else if (av != true || tempo != true || servico != true || !modo.Equals("Normal", StringComparison.OrdinalIgnoreCase))
                a.Resumo("Leitura parcial", Tom.Incerto, "O Windows não confirmou todos os indicadores do modo ativo.");
            else if (desatualizado == true)
                a.Resumo("Atualização pendente", Tom.Rever, "O Defender está ativo e sinalizou que as assinaturas estão desatualizadas.");
            else
                a.Resumo("Ativo", Tom.Ativo, "O antivírus e a proteção em tempo real estão ativos. O estado é o informado pelo Defender nesta consulta.");

            a.Adicionar("Modo de operação", modo == "Not running" ? "Parado" : string.IsNullOrEmpty(modo) ? "Não informado" : modo);
            Mostrar(a, "Serviço antimalware", servico, !passivo);
            Mostrar(a, "Antivírus", av, !passivo);
            Mostrar(a, "Monitoramento em tempo real", tempo, !passivo);
            Mostrar(a, "Bloqueio de adulterações", Ler(v, "IsTamperProtected") as bool?);
            string versao = Convert.ToString(Ler(v, "AntivirusSignatureVersion"));
            a.Adicionar("Assinaturas", desatualizado == true ? "Desatualizadas" :
                desatualizado == false ? "Em dia" : "Não informado", desatualizado == true ? Tom.Rever : Tom.Normal);
            if (!string.IsNullOrWhiteSpace(versao)) a.Adicionar("Versão das assinaturas", versao);
            a.Adicionar("Antivírus registrados", registrados);
            return a;
        }

        internal static int[] Servicos(Valores v, string nome)
        {
            var lista = Ler(v, nome) as Array;
            if (lista == null || lista.Length == 0 || lista.Cast<object>().Any(i=>i==null)) return null;
            return lista.Cast<object>().Select(i => Convert.ToInt32(i)).ToArray();
        }

        static void Servico(Area a, int[] ativos, int[] configurados, int id, string nome)
        {
            bool previsto = configurados != null && configurados.Contains(id);
            if (ativos == null) a.Adicionar(nome, "Não informado", Tom.Incerto);
            else if (ativos.Contains(id)) a.Adicionar(nome, "Em execução", Tom.Ativo);
            else if (previsto) a.Adicionar(nome, "Configurado e parado", Tom.Rever);
            else a.Adicionar(nome, "Fora de execução");
        }

        public static Area Vbs(Valores v)
        {
            var a = new Area("Segurança baseada em virtualização", FonteVbs);
            object estado = Ler(v, "VirtualizationBasedSecurityStatus");
            int? codigo = estado == null ? (int?)null : Convert.ToInt32(estado);
            if (codigo == 2) a.Resumo("Em execução", Tom.Ativo, "O Windows iniciou o VBS. A lista mostra quais serviços estão em execução nesta inicialização.");
            else if (codigo == 1) a.Resumo("Configurado e parado", Tom.Rever, "O VBS está habilitado na configuração, mas não entrou em execução nesta inicialização.");
            else if (codigo == 0) a.Resumo("Desativado", Tom.Inativo, "O Windows informou que o VBS está desativado.");
            a.Adicionar("VBS", a.Estado, (Tom)Enum.Parse(typeof(Tom), a.Sinal));
            int[] ativos = Servicos(v, "SecurityServicesRunning");
            int[] previstos = Servicos(v, "SecurityServicesConfigured");
            Servico(a, ativos, previstos, 2, "Integridade da memória (HVCI)");
            Servico(a, ativos, previstos, 7, "Tradução de páginas pelo hipervisor");
            Servico(a, ativos, previstos, 1, "Credential Guard");
            Servico(a, ativos, previstos, 3, "System Guard Secure Launch");
            if ((ativos != null && ativos.Contains(4)) || (previstos != null && previstos.Contains(4)))
                Servico(a, ativos, previstos, 4, "Medição do firmware SMM");
            Servico(a, ativos, previstos, 5, "Proteção de pilha do kernel");
            if (ativos != null && ativos.Contains(6))
                a.Adicionar("Auditoria da proteção de pilha", "Em execução", Tom.Ativo);
            if (ativos != null) a.Adicionar("Códigos de serviços em execução", string.Join(", ", ativos));
            if (previstos != null) a.Adicionar("Códigos de serviços configurados", string.Join(", ", previstos));
            return a;
        }

        internal static void AdicionarLsa(Area area,bool confirmada)
        {
            area.Medidas.Insert(Math.Min(2,area.Medidas.Count),new Medida{
                Item="Proteção da LSA",Valor=confirmada?"Ativa":"Não confirmado",Sinal=(confirmada?Tom.Ativo:Tom.Incerto).ToString()});
            area.Fonte+="  ·  Wininit 12 (LSA)";
        }

        sealed class RegraCfg
        {
            public string Nome {get;set;}
            public string Estado {get;set;}
        }
        sealed class PoliticaCfg
        {
            public string Sistema {get;set;}
            public RegraCfg[] Aplicativos {get;set;}
            public bool Completa {get;set;}
        }
        internal static Area CfgRelatorio(string json)
        {
            var dados=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<PoliticaCfg>(json);
            var a=Cfg(dados.Sistema);
            if(!dados.Completa || dados.Aplicativos==null){
                a.Adicionar("Regras por aplicativo","Consulta indisponível",Tom.Incerto);
                return a;
            }
            var regras=dados.Aplicativos.OrderBy(r=>r.Estado=="OFF"?0:1)
                .ThenBy(r=>r.Nome,StringComparer.OrdinalIgnoreCase).ToArray();
            a.CfgDesativado=regras.Count(r=>r.Estado=="OFF");
            a.Adicionar("CFG desativado por aplicativo",a.CfgDesativado.ToString(),a.CfgDesativado>0?Tom.Rever:Tom.Normal);
            foreach(var regra in regras){
                bool ativo=regra.Estado=="ON";
                a.Medidas.Add(new Medida{Item=regra.Nome,Valor=ativo?"Ativo":"Desativado",
                    Sinal=(ativo?Tom.Ativo:Tom.Rever).ToString(),Aplicativo=true});
            }
            return a;
        }
        public static Area Cfg(string valor)
        {
            var a = new Area("Control Flow Guard", FonteCfg);
            valor = (valor ?? "").Trim().ToUpperInvariant();
            const string nota = "A política global do CFG vale para aplicativos compatíveis. Um programa pode ter sua própria configuração.";
            switch (valor)
            {
                case "NOTSET": a.Resumo("Ativo por padrão", Tom.Ativo, "O Windows usa o padrão do sistema. " + nota); break;
                case "ON": a.Resumo("Ativo", Tom.Ativo, nota); break;
                case "OFF": a.Resumo("Desativado", Tom.Inativo, nota); break;
                default: a.Falha("Não foi possível confirmar a configuração global do CFG."); return a;
            }
            a.CfgSistema=valor;
            a.Adicionar("Política do sistema", a.Estado, valor == "OFF" ? Tom.Inativo : Tom.Ativo);
            a.Adicionar("Valor informado pelo Windows", valor);
            return a;
        }
    }
}
