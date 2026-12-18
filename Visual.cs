using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace WatchBits
{
    internal static class Visual
    {
        public static bool EN, Dark;
        static readonly string Diretorio=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WatchBits");
        static readonly string Preferencias=Path.Combine(Diretorio,"interface.ini");
        static readonly string PreferenciasAntigas=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vigia","interface.ini");
        static readonly Dictionary<string,string> Ingles=new Dictionary<string,string>();
        static readonly Dictionary<string,string> Cores=new Dictionary<string,string>();
        static readonly List<string> Idiomas=new List<string>();
        static Visual()
        {
            using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Visual.txt"),Encoding.UTF8))
            {
                string linha;
                while((linha=reader.ReadLine())!=null)
                {
                    int i=linha.IndexOf('|');
                    if(i<1) continue;
                    string k=linha.Substring(0,i), v=linha.Substring(i+1);
                    if(k.StartsWith("#")) Cores[k]=v;
                    else { Ingles[k]=v; Idiomas.Add(k); }
                }
            }
            try {
                string[] preferencias=File.ReadAllLines(File.Exists(Preferencias)?Preferencias:PreferenciasAntigas);
                EN=preferencias.Contains("en");
                Dark=preferencias.Contains("dark");
            } catch {}
        }

        public static void Salvar()
        {
            Directory.CreateDirectory(Diretorio);
            File.WriteAllLines(Preferencias,new[]{EN?"en":"pt",Dark?"dark":"light"});
        }
        public static string T(string s)
        {
            if(!EN || string.IsNullOrEmpty(s))return s;
            string trad;
            if(Ingles.TryGetValue(s,out trad))return trad;
            if(Ingles.TryGetValue(s.Trim(),out trad)) return s.Replace(s.Trim(),trad);
            if(s.Contains("   ↗"))return T(s.Replace("   ↗",""))+"   ↗";
            if(s.Contains("  ·  "))return string.Join("  ·  ",s.Split(new[]{"  ·  "},StringSplitOptions.None).Select(T));
            if(s.Contains(" · "))return string.Join(" · ",s.Split(new[]{" · "},StringSplitOptions.None).Select(T));
            if(s.Contains(" + "))return string.Join(" + ",s.Split(new[]{" + "},StringSplitOptions.None).Select(T));
            if(s.EndsWith(" (inativo)"))return T(s.Replace(" (inativo)",""))+" (inactive)";
            if(s.EndsWith(" Sem dados"))return s.Replace(" Sem dados"," Unavailable");
            if(s.EndsWith(" canais (SMBIOS)"))return s.Replace(" canais"," channels");
            if(s.EndsWith(" canais (estimativa)"))return s.Replace(" canais (estimativa)"," channels (estimated)");
            if(s.Contains(" GiB livres"))return s.Replace(" GiB livres"," GiB free");
            if(s.Contains(" GB livres"))return s.Replace(" GB livres"," GB free");
            if(s.Contains(" a revisar"))return s.Replace("itens a revisar","items to review").Replace("item a revisar","item to review");
            if(s.StartsWith("O Windows informa o estado destas mitigações para a CPU "))
                s=s.Replace("O Windows informa o estado destas mitigações para a CPU ","Windows reports these mitigations for the ").Replace("Intel.","Intel CPU.").Replace("AMD.","AMD CPU.")
                .Replace("Faltam dados para","Missing data for").Replace(" itens."," items.");
            if(s.Contains(". ") || s.Contains("Falha ao consultar o Windows"))
                return string.Join(". ",s.Split(new[]{". "},StringSplitOptions.None).Select(q=>{
                    string t;
                    if(Ingles.TryGetValue(q,out t)) return t;
                    if(Ingles.TryGetValue(q+".",out t)) return t.TrimEnd('.');
                    return q.Replace("Falha ao consultar o Windows","Windows query failed");
                }));
            return s;
        }

        public static SolidColorBrush Tinta(string cor)
        {
            string outra;
            if(Dark && Cores.TryGetValue(cor,out outra))cor=outra;
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(cor));
            b.Freeze();
            return b;
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr janela, int propriedade, ref int valor,int n);
        public static void Barra(Window tela)
        {
            try {
                var id=new WindowInteropHelper(tela).Handle;
                int v=Dark?1:0;
                if(id!=IntPtr.Zero)DwmSetWindowAttribute(id,20,ref v,4);
            }catch{}
        }
        public static void Recursos(Window tela)
        {
            foreach(string cor in Cores.Keys)tela.Resources["Cor"+cor.Substring(1)]=Tinta(cor);
            for(int j=0;j<Idiomas.Count;j++)tela.Resources["Frase"+j]=T(Idiomas[j]);
            Barra(tela);
        }
    }

    internal sealed partial class Painel
    {
        private ToggleButton Idioma { get{return Obter<ToggleButton>("Idioma");} }
        private ToggleButton Tema { get{return Obter<ToggleButton>("Tema");} }
        static string T(string s){return Visual.T(s);}

        void IniciarVisual()
        {
            Tela.SourceInitialized+=delegate{Visual.Barra(Tela);};
            Tema.IsChecked=Visual.Dark;
            Idioma.IsChecked=Visual.EN;
            Idioma.Click+=delegate{MudarVisual(true);};
            Tema.Click+=delegate{MudarVisual(true);};
            Rotulos();
        }
        static void AtualizarMedidas(DependencyObject pai)
        {
            // O tamanho do texto pode mudar mesmo quando a janela continua com a mesma largura.
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(pai);i++)
                AtualizarMedidas(VisualTreeHelper.GetChild(pai,i));
            var elemento=pai as UIElement;
            if(elemento!=null)elemento.InvalidateMeasure();
        }

        internal void MudarVisual(bool salvar)
        {
            bool idiomaMudou=Visual.EN!=(Idioma.IsChecked==true);
            Visual.Dark=Tema.IsChecked==true;
            Visual.EN=Idioma.IsChecked==true;
            Visual.Recursos(Tela);
            Rotulos();
            Contar();
            Exibir(dados);
            if(inventario!=null) {
                int anterior=Filtro.SelectedIndex;
                var item=Tabela.SelectedItem;
                Categorias(Classe,anterior);
                Filtrar();
                if(item!=null)Tabela.SelectedItem=item;
            }
            Rodape();
            if(idiomaMudou) AtualizarMedidas(Obter<Grid>("Raiz"));
            if(salvar)try{Visual.Salvar();}catch(Exception ex){Avisar(ex);}
        }
        void Rotulos()
        {
            if(Sistema.Admin)Botao("Elevar").Content=T("Administrador");
            Botao("Elevar").ToolTip=(Visual.EN?"Current account · ":"Conta atual · ")+Environment.UserDomainName+"\\"+Environment.UserName;
            Botao("Elevar").SetValue(ToolTipService.ShowOnDisabledProperty,true);
            Botao("Salvar").ToolTip=Botao("Copiar").ToolTip=T("Na inicialização, o relatório inclui as linhas filtradas da lista atual.");
            Tabela.Columns[0].Header=T("Nome");
            Tabela.Columns[3].Header=T("Ajuste");
            NomeLista(Classe);
        }

        static string NomePlano(string plano)
        {
            if(Visual.EN)return T(plano);
            switch(plano){
                case "High performance":return "Alto desempenho";
                case "Balanced":return "Equilibrado";
                case "Power saver":return "Economia de energia";
                case "Ultimate Performance":return "Desempenho máximo";
                default:return plano;
            }
        }
        void DadosPc(Resultado r)
        {
            var h=r.Equipamento??new Equipamento();
            Texto("Cpu").ToolTip=T(r.Processador)+"\n"+Hardware30.Topologia(r.Processador,h.CacheL3MiB);
            Texto("Ram").Text=h.ResumoRam();
            Obter<StackPanel>("BlocoRam").ToolTip=h.DetalhesRam();
            var bios=h.Bios.Split(new[]{"  ·  "},StringSplitOptions.None)[0];
            Texto("Placa").Text=h.Bios=="Sem dados" || string.IsNullOrWhiteSpace(bios)?T(h.PlacaMae):
                h.PlacaMae=="Sem dados"?"BIOS "+bios:T(h.PlacaMae)+"  ·  "+bios;
            Texto("Placa").ToolTip=(h.MarcaPlaca==""?"":h.MarcaPlaca+"\n")+T(h.PlacaMae)+"\nBIOS  ·  "+T(h.Bios);
            Texto("Driver").Text=h.DriversVideo.Length==0?T("Sem dados"):string.Join("\n",h.DriversVideo.Select(d=>d.Resumo()));
            Texto("Driver").ToolTip=string.Join("\n",h.Placas.Zip(h.DriversVideo,(g,d)=>T(g)+"\n"+d.Detalhes()))+
                (h.Telas.Length==0?"":"\n\n"+T("Telas")+"\n"+string.Join("\n",h.Telas));
            IndicarPlano();
            Texto("Gpu").Text=string.Join("\n",h.Placas.Select(T));
            Texto("Disco").Text=T(h.Unidade)+(h.Livre==""?"":"  ·  "+T(h.Livre));
            Texto("DetalhesDisco").Text=Visual.EN?"Storage   ›":"Discos   ›";
            Texto("SaudeDisco").Text=h.Saude.Resumo();
            Texto("SaudeDisco").Foreground=Cor(h.Saude.Alerta?"Rever":h.Saude.SmartOk==true || h.Saude.EstadoWindows==0?"Ativo":"Incerto");
            Cabecalho(h,r.Sistema);
            Texto("Gpu").ToolTip=string.Join("\n",h.Placas.Select(T));
            Indicadores(h);
            Texto("Tpm").Text=T(h.Tpm);
            Texto("Tpm").ToolTip=h.Tpm=="Não detectado" ? (Visual.EN?"Windows did not detect a TPM. It may be absent or disabled in firmware.":"O Windows não detectou um TPM. Ele pode estar ausente ou desativado no firmware.") : null;
            Texto("Boot").Text=T(h.SecureBoot);
            Texto("Boot").Foreground=Cor(h.SecureBoot=="Ativo"?"Ativo":h.SecureBoot=="Desativado"?"Rever":"Incerto");
            Texto("Tpm").Foreground=Cor(h.Tpm.Contains("Ativo") || h.Tpm.Contains("Disponível") ? "Ativo":h.Tpm=="Sem dados"?"Incerto":"Rever");
        }
    }
}
