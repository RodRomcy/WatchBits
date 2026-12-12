using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Vigia
{
    public enum Tom { Normal, Ativo, Rever, Inativo, Incerto }

    public sealed class Medida
    {
        public string Item { get; set; }
        public string Valor { get; set; }
        public string Sinal { get; set; }
    }

    public sealed class Area
    {
        public string Nome { get; set; }
        public string Estado { get; set; }
        public string Sinal { get; set; }
        public string Nota { get; set; }
        public string Fonte { get; set; }
        public List<Medida> Medidas { get; set; }

        public Area(string nome, string fonte)
        {
            Nome = nome;
            Fonte = fonte;
            Medidas = new List<Medida>();
            Resumo("Sem dados", Tom.Incerto, "O Windows não informou o estado desta proteção.");
        }

        public void Adicionar(string item, string valor, Tom tom = Tom.Normal)
        {
            Medidas.Add(new Medida { Item = item, Valor = valor, Sinal = tom.ToString() });
        }

        public void Resumo(string estado, Tom tom, string nota)
        {
            Estado = estado;
            Sinal = tom.ToString();
            Nota = nota;
        }

        public void Falha(string motivo)
        {
            Resumo("Sem dados", Tom.Incerto, motivo + " Tente verificar novamente como administrador.");
        }
    }

    public sealed class Resultado
    {
        public string Instante { get; set; }
        public string Sistema { get; set; }
        public string Processador { get; set; }
        public string Fabricante { get; set; }
        public int? Processos { get; set; }
        public string ConfiguracaoVbs { get; set; }
        public Area[] Areas { get; set; }

        public string Json()
        {
            return new JavaScriptSerializer().Serialize(this);
        }

        public string Texto()
        {
            var sb = new StringBuilder();
            sb.AppendLine("VIGIA    /    PROTEÇÕES DO WINDOWS");
            sb.AppendLine(Instante).AppendLine(Sistema).AppendLine(Processador);
            sb.AppendLine("Processos na consulta    " + (Processos.HasValue ? Processos.ToString() : "Sem dados"));
            sb.AppendLine("Configuração local do VBS    " + ConfiguracaoVbs);
            foreach (var a in Areas)
            {
                sb.AppendLine().AppendLine(a.Nome.ToUpperInvariant() + "   |   " + a.Estado);
                sb.AppendLine(new string('─', 58));
                foreach (var linha in a.Medidas)
                    sb.AppendLine(linha.Item.PadRight(38) + "  " + linha.Valor);
                sb.AppendLine().AppendLine(a.Nota);
                sb.AppendLine("Fonte • " + a.Fonte);
            }
            return sb.ToString();
        }
    }
}
