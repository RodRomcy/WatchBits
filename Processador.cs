using System;
using System.Linq;

namespace WatchBits
{
    internal static class Processador
    {
        static bool Tem(uint valor, uint mascara) { return (valor & mascara) != 0; }

        static void SemDado(Area a, string nome)
        {
            a.Adicionar(nome, "Não informado", Tom.Incerto);
        }

        // Campos de estado com um bit separado para indicar se o Windows os expôs.
        static void LerEstado(Area a, string nome, uint? extra, int informado, int inicio, bool gds = false)
        {
            if (!extra.HasValue || !Tem(extra.Value, 1u << informado))
            {
                SemDado(a, nome);
                return;
            }
            var estado = (extra.Value >> inicio) & (gds ? 7u : 3u);
            switch (estado)
            {
                case 0: a.Adicionar(nome, "Sem suporte", Tom.Rever); break;
                case 1: a.Adicionar(nome, "Desativada", Tom.Rever); break;
                case 2: a.Adicionar(nome, "CPU não afetada", Tom.Ativo); break;
                case 3: a.Adicionar(nome, "Ativa", Tom.Ativo); break;
                case 4: a.Adicionar(nome, "Ativa e bloqueada", Tom.Ativo); break;
                default: SemDado(a, nome); break;
            }
        }

        static void Meltdown(Area a, Nucleo n, bool amd)
        {
            const string nome = "Meltdown (KVA Shadow)";
            var k = n.Kva.GetValueOrDefault();
            var x = n.Extra.GetValueOrDefault();
            if (Tem(k, 1)) a.Adicionar(nome, "Ativa", Tom.Ativo);
            else if (Tem(k, 0x20) && Tem(k, 0x10)) a.Adicionar(nome, "Desativada", Tom.Rever);
            else if (Tem(k, 0x20) || (x & 0x1800) == 0x1800 || (amd && n.Kva.HasValue))
                a.Adicionar(nome, "Dispensada", Tom.Ativo);
            else SemDado(a, nome);
        }

        public static Area Avaliar(string fabricante, Nucleo n)
        {
            var a = new Area("Mitigações de CPU", "NtQuerySystemInformation 201 e 196  ·  " + n.ToString());
            bool amd = fabricante == "AuthenticAMD";
            if (!amd && fabricante != "GenuineIntel")
            {
                a.Resumo("Sem dados", Tom.Incerto, "A leitura das mitigações exige um processador Intel ou AMD identificado pelo Windows.");
                return a;
            }
            var f = n.Basico.GetValueOrDefault();
            var x = n.Extra.GetValueOrDefault();
            const string bti = "Spectre v2 (BTI)";
            if (!n.Basico.HasValue) SemDado(a, bti);
            else if (Tem(f, 1)) a.Adicionar(bti, "Ativa", Tom.Ativo);
            else if (Tem(f, 2)) a.Adicionar(bti, "Desativada por política", Tom.Rever);
            else if (Tem(f, 4)) a.Adicionar(bti, "Sem suporte da CPU", Tom.Rever);
            else a.Adicionar(bti, "Inativa", Tom.Rever);

            Meltdown(a, n, amd);
            const string ssbd = "Speculative Store Bypass (SSBD)";
            if (!Tem(f, 0x100)) SemDado(a, ssbd);
            else if (!Tem(f, 0x1000)) a.Adicionar(ssbd, "Dispensada", Tom.Ativo);
            else if (Tem(f, 0x400)) a.Adicionar(ssbd, "Ativa no sistema", Tom.Ativo);
            else if (!Tem(f, 0x200)) a.Adicionar(ssbd, "Sem suporte da CPU", Tom.Rever);
            else a.Adicionar(ssbd, "Sem ativação global", Tom.Rever);

            if (amd)
            {
                LerEstado(a, "Retbleed (Branch Confusion)", n.Extra, 10, 8);
                LerEstado(a, "Inception (SRSO)", n.Extra, 17, 18);
                if (!Tem(x, 0x100000)) SemDado(a, "Divisão por zero");
                else a.Adicionar("Divisão por zero", Tem(x, 0x200000) ? "Mitigada" : "CPU não afetada", Tom.Ativo);
            }
            else
            {
                const string bhb = "Histórico de desvios (BHB)";
                if (Tem(x, 0x20)) a.Adicionar(bhb, "Ativa", Tom.Ativo);
                else if (Tem(x, 0x40)) a.Adicionar(bhb, "Desativada por política", Tom.Rever);
                else if (Tem(x, 0x80)) a.Adicionar(bhb, "Sem suporte da CPU", Tom.Rever);
                else SemDado(a, bhb);
                const string mds = "Amostragem de dados (MDS)";
                if (Tem(f, 0x1000000)) a.Adicionar(mds, "CPU não afetada", Tom.Ativo);
                else if (Tem(f, 0x2000000)) a.Adicionar(mds, "Ativa", Tom.Ativo);
                else if (Tem(f, 0x4000000)) a.Adicionar(mds, "Desativada", Tom.Rever);
                else SemDado(a, mds);

                const string mmio = "Buffers de E/S (MMIO)";
                if ((x & 7) == 7) a.Adicionar(mmio, "CPU não afetada", Tom.Ativo);
                else if (Tem(x, 8)) a.Adicionar(mmio, "Limpeza ativa", Tom.Ativo);
                else if (Tem(x, 16)) a.Adicionar(mmio, "Limpeza inativa", Tom.Rever);
                else SemDado(a, mmio);
                LerEstado(a, "Downfall (GDS)", n.Extra, 13, 14, true);
                LerEstado(a, "Arquivos de registradores (RFDS)", n.Extra, 22, 23);
            }

            int rever = a.Medidas.Count(m => m.Sinal == "Rever");
            int faltam = a.Medidas.Count(m => m.Sinal == "Incerto");
            string nota = "O Windows informa o estado destas mitigações para a CPU " + (amd ? "AMD" : "Intel") + ".";
            if (a.Medidas.Any(m => m.Valor == "Sem ativação global"))
                nota += " O SSBD pode variar por processo.";
            if (rever > 0) nota += " Uma mitigação inativa pode refletir a política padrão do Windows.";
            if (faltam > 0) nota += " Faltam dados para " + faltam + (faltam == 1 ? " item." : " itens.");
            if (rever > 0) a.Resumo(rever + (rever == 1 ? " item a revisar" : " itens a revisar"), Tom.Rever, nota);
            else if (faltam == a.Medidas.Count) a.Falha("O Windows não forneceu os indicadores do processador.");
            else if (faltam > 0) a.Resumo("Leitura parcial", Tom.Incerto, nota);
            else a.Resumo("Sem alertas", Tom.Ativo, nota);
            return a;
        }
    }
}
