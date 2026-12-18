using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace WatchBits
{
    public enum Tom { Normal, Ativo, Rever, Inativo, Incerto }

    public sealed class Medida
    {
        internal bool Aplicativo;
        public string Item { get; set; }
        public string Valor { get; set; }
        public string Sinal { get; set; }
    }

    public sealed class Area
    {
        internal ControleVbs Controle;
        internal string ErroControle;
        internal int CfgDesativado;
        internal string CfgSistema;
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
        public string ConfiguracaoHvci { get; set; }
        public bool? BackupVbs { get; set; }
        public string ConfiguracaoMpo { get; set; }
        internal void AtualizarVbs(Area area)
        {
            Areas[1]=area;
            var c=area.Controle;
            if(c!=null){
                ConfiguracaoVbs=WatchBits.Sistema.EstadoVbs(c.Vbs);
                ConfiguracaoHvci=WatchBits.Sistema.EstadoVbs(c.Hvci);
                BackupVbs=c.Copia!=null;
                return;
            }
            // Preservar a leitura local mesmo sem WMI. Isso não habilita nenhum comando.
            var r=new RegistroVbs();
            try{ConfiguracaoVbs=WatchBits.Sistema.EstadoVbs(ControleVbs.Opcao(r.Ler(ControleVbs.Local,ControleVbs.Nome)));}
            catch(Exception){ConfiguracaoVbs="Indisponível";}
            try{ConfiguracaoHvci=WatchBits.Sistema.EstadoVbs(ControleVbs.Opcao(r.Ler(ControleVbs.Ci,"Enabled")));}
            catch(Exception){ConfiguracaoHvci="Indisponível";}
            try{BackupVbs=r.Ler(ControleVbs.Backup,ControleVbs.EstadoOriginal)!=null;}
            catch(Exception){BackupVbs=null;}
        }
        internal void AtualizarPreferencias()
        {
            LerMpo();
            if(EnergiaCpu!=null)Energia.LerPreferencias(EnergiaCpu.AjustesWindows);
        }
        internal void LerMpo()
        {
            try{
                string v=AjusteWindows.Mpo().Ler();
                ConfiguracaoMpo=v=="-"?"Padrão do Windows":v=="5"?"Desativado":"OverlayTestMode = "+v;
            }catch(Exception){ConfiguracaoMpo="Indisponível";}
        }
        public Equipamento Equipamento {get;set;}
        public LeituraEnergia EnergiaCpu {get;set;}
        public Area[] Areas { get; set; }

        public string Json()
        {
            return new JavaScriptSerializer().Serialize(this);
        }

        static string T(string s) { return Visual.T(s); }
        public string Texto()
        {
            var sb = new StringBuilder();
            sb.AppendLine("WatchBits    /    "+T("Proteções do Windows").ToUpperInvariant());
            sb.AppendLine(Instante).AppendLine(Sistema).AppendLine(T(Processador));
            var h=Equipamento??new Equipamento();
            if(h.MinutosLigado.HasValue)sb.AppendLine(h.Tempo()+"    "+h.Reinicio());
            if(h.CacheL3MiB!=null)sb.AppendLine(Hardware30.Topologia(Processador,h.CacheL3MiB));
            sb.AppendLine(T("Placa-mãe e BIOS")+"    "+h.MarcaPlaca+"  "+T(h.PlacaMae)+"  ·  "+T(h.Bios));
            sb.AppendLine(T("Memória RAM")+"    "+h.ResumoRam());
            sb.AppendLine("    "+T(h.FonteCanaisRam));
            if(!string.IsNullOrEmpty(h.IntercalacaoRam))sb.AppendLine("    "+T("Posições de intercalação")+"    "+h.IntercalacaoRam);
            foreach(var modulo in h.Modulos)sb.AppendLine("    "+modulo);
            sb.AppendLine(T("Plano de energia")+"    "+T(h.Plano));
            foreach(var tela in h.Telas)sb.AppendLine(T("Telas")+"    "+tela);
            foreach(var driver in h.Placas.Zip(h.DriversVideo,(g,d)=>T(g)+"    "+d.Detalhes()))sb.AppendLine(T("Driver de vídeo")+"    "+driver);
            sb.AppendLine(T("GPUs habilitadas")+"    "+string.Join(", ",h.Placas.Select(T)));
            sb.AppendLine(T("Unidade do Windows")+"    "+T(h.Unidade)+"    "+h.Modelo+"    "+T(h.Livre));
            sb.AppendLine("    "+h.Saude.Resumo()+"    "+h.Saude.Fonte);
            if(h.Saude.Horas!=null)sb.AppendLine("    "+(Visual.EN?"Power-on hours":"Horas de uso")+"    "+h.Saude.Horas);
            if(h.Saude.DesgastePct!=null)sb.AppendLine("    "+(Visual.EN?"Wear":"Desgaste")+"    "+h.Saude.DesgastePct+"%");
            foreach(var disco in h.Discos){
                sb.AppendLine("    "+disco.Linha1());
                sb.AppendLine("    "+disco.Linha2());
            }
            sb.AppendLine("PawnIO    "+h.Pawn());
            if(h.AmostraLocal!=null)sb.AppendLine((Visual.EN?"Local sensors    ":"Sensores locais    ")+h.AmostraLocal);
            if(h.AmostraHWiNFO!=null)sb.AppendLine("HWiNFO    "+h.AmostraHWiNFO);
            foreach(var sensor in h.Sensores)sb.AppendLine("    "+sensor.Nome+"    "+sensor.Leitura()+
                (sensor.Maximo.HasValue?(Visual.EN?"    Max ":"    Máx. ")+sensor.Maximo.Value.ToString("0.#")+" "+sensor.Unidade:"")+"    "+sensor.Origem);
            sb.AppendLine("Secure Boot    "+T(h.SecureBoot)+"    TPM    "+T(h.Tpm));
            sb.AppendLine(T("Processos na consulta")+"    " + (Processos.HasValue ? Processos.ToString() : T("Sem dados")));
            sb.AppendLine(T("Configuração local do VBS")+"    " + T(ConfiguracaoVbs));
            sb.AppendLine(T("Configuração local do HVCI")+"    " + T(ConfiguracaoHvci));
            sb.AppendLine(T("Backup de VBS e HVCI")+"    "+T(BackupVbs==null?"Indisponível":BackupVbs.Value?"Sim":"Não"));
            sb.AppendLine(T("Configuração do MPO")+"    "+T(ConfiguracaoMpo));
            if(EnergiaCpu!=null)sb.Append(EnergiaCpu.Texto(Fabricante,h));
            foreach (var a in Areas)
            {
                sb.AppendLine().AppendLine(T(a.Nome).ToUpperInvariant() + "   |   " + T(a.Estado));
                sb.AppendLine(new string('─', 58));
                foreach (var linha in a.Medidas)
                    sb.AppendLine((linha.Aplicativo?linha.Item:T(linha.Item)).PadRight(38) + "  " + T(linha.Valor));
                sb.AppendLine().AppendLine(T(a.Nota));
                sb.AppendLine(T("Fonte")+" • " + T(a.Fonte));
            }
            return sb.ToString();
        }
    }
}
