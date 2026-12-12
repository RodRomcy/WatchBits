using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace WatchBits
{
    // As classes 201 e 196 são as consultas de leitura usadas pelo SpeculationControl 1.0.19.
    // Somente o comprimento efetivamente retornado determina se o segundo campo existe.
    internal sealed class Nucleo
    {
        [DllImport("ntdll.dll", ExactSpelling = true)]
        private static extern uint NtQuerySystemInformation(uint tipo, [Out] byte[] dados, uint tamanho, out uint lidos);

        public uint? Basico, Extra, Kva;
        public string ErroSC, ErroKva;

        private static uint? Consultar(uint tipo, uint tamanho, out uint? extra, out string erro)
        {
            extra = null;
            erro = null;
            var dados = new byte[tamanho];
            uint lidos;
            uint status = NtQuerySystemInformation(tipo, dados, tamanho, out lidos);
            if (status == 0xc0000004 && tamanho == 8)
                status = NtQuerySystemInformation(tipo, dados, 4, out lidos);
            if (status != 0 || lidos < 4 || lidos > tamanho)
            {
                erro = status == 0 ? "Resposta incompleta" : "NTSTATUS 0x" + status.ToString("X8");
                return null;
            }
            if (lidos >= 8) extra = BitConverter.ToUInt32(dados, 4);
            return BitConverter.ToUInt32(dados, 0);
        }

        public static Nucleo Ler()
        {
            var n = new Nucleo();
            n.Basico = Consultar(201, 8, out n.Extra, out n.ErroSC);
            uint? descartado;
            n.Kva = Consultar(196, 4, out descartado, out n.ErroKva);
            return n;
        }

        static string Hex(uint? numero, string erro)
        {
            return numero.HasValue ? "0x" + numero.Value.ToString("X8") : (erro ?? "sem dados");
        }

        public override string ToString()
        {
            return "SC " + Hex(Basico, ErroSC) + " / " + Hex(Extra, ErroSC) + "   ·   KVA " + Hex(Kva, ErroKva);
        }
    }
}
