using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyTitle("WatchBits")]
[assembly: AssemblyDescription("WatchBits · Advanced Windows Insights & Tweaks")]
[assembly: AssemblyVersion("4.1.0.0")]

namespace WatchBits
{
    internal static class Arquivo
    {
        public static void Gravar(Resultado r, string destino, bool json)
        {
            File.WriteAllText(destino, json ? r.Json() : r.Texto(), new UTF8Encoding(!json));
        }
    }

    internal sealed partial class Painel
    {
        public Window Tela;
        readonly HwiPortatil hwi=new HwiPortatil();
        private Resultado dados;
        private int atual;
        private bool ocupado;
        private readonly string[] nomes = { "Microsoft Defender", "VBS", "Mitigações de CPU", "Control Flow Guard" };
        private readonly string[] icones = {
            "M12,1 L22,5 V12 Q22,20 12,25 Q2,20 2,12 V5 Z M7,12 L11,16 L17,9",
            "M1,7 L12,1 L23,7 L12,13 Z M1,12 L12,18 L23,12 M1,17 L12,23 L23,17",
            "M4,4 H20 V20 H4 Z M8,8 H16 V16 H8 Z M8,1 V4 M12,1 V4 M16,1 V4 M8,20 V23 M12,20 V23 M16,20 V23 M1,8 H4 M1,12 H4 M1,16 H4 M20,8 H23 M20,12 H23 M20,16 H23",
            "M2,1 H9 V8 H2 Z M15,1 H22 V8 H15 Z M9,16 H16 V23 H9 Z M5.5,8 V12 H18.5 V8 M12.5,12 V16"
        };

        internal T Obter<T>(string nome) where T : class { return (T)Tela.FindName(nome); }
        private TextBlock Texto(string nome) { return Obter<TextBlock>(nome); }
        private Button Botao(string nome) { return Obter<Button>(nome); }
        private RadioButton Aba(int indice) { return Obter<RadioButton>("Tab" + indice); }
        static SolidColorBrush Tinta(string hex)
        {
            return Visual.Tinta(hex);
        }

        static SolidColorBrush Cor(string sinal, bool fundo = false)
        {
            switch (sinal) {
                case "Ativo": return Tinta(fundo ? "#E1F5EC" : "#066846");
                case "Inativo": return Tinta(fundo ? "#FDE9E9" : "#B12532");
                case "Rever": return Tinta(fundo ? "#FFF0D8" : "#905300");
                case "Incerto": return Tinta(fundo ? "#EDF0F5" : "#52657B");
                default: return Tinta(fundo ? "#EBF1FC" : "#253F61");
            }
        }

        internal Painel(Func<string,Arranque> ler = null, Func<string,string,bool> perguntar = null, Action<string> abrir = null)
        {
            lerLista=ler ?? Arranque.Ler;
            confirmar=perguntar;
            Abrir=abrir ?? AbrirNoWindows;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Painel.xaml"))
                Tela = (Window)XamlReader.Load(s);
            using (var icon = Assembly.GetExecutingAssembly().GetManifestResourceStream("WatchBits.ico"))
                Tela.Icon = System.Windows.Media.Imaging.BitmapFrame.Create(icon, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            Visual.Recursos(Tela);
            var area = SystemParameters.WorkArea;
            // Em telas com escala elevada, mantenha o resumo e os comandos dentro da área útil.
            Tela.MinWidth=Math.Min(Tela.MinWidth,Math.Max(1,area.Width-24));
            Tela.MinHeight=Math.Min(Tela.MinHeight,Math.Max(1,area.Height-24));
            Obter<Grid>("AreaUtil").SizeChanged+=delegate(object remetente, SizeChangedEventArgs ev){
                AjustarArea(ev.NewSize.Width,ev.NewSize.Height);
            };
            Tela.Width = Math.Min(Tela.Width, area.Width - 24);
            Tela.Height = Math.Min(Tela.Height, area.Height - 24);
            for (int i = 0; i < 4; i++)
            {
                int indice = i;
                Aba(i).Checked += delegate { Detalhar(indice); };
            }
            Configurar();
            Tela.Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){if(mudando)e.Cancel=true;};
            IniciarVisual();
            Botao("Atualizar").Click += async delegate { await Recarregar(); };
            Botao("Copiar").Click += delegate { Copiar(); };
            Botao("Salvar").Click += delegate { Salvar(); };
            Tela.PreviewKeyDown += async (s, e) => {
                if (e.Key == Key.F5 && !ocupado && !mudando) { e.Handled = true; await Recarregar(); }
            };
            Tela.Loaded += async delegate { await hwi.Iniciar(); };
            Tela.Closed += delegate { hwi.Dispose(); };
            Tela.Loaded += async delegate { await Atualizar(); };
            Exibir(null);
            Aba(0).IsChecked = true;
        }

        internal void AjustarArea(double largura,double altura)
        {
            if(largura<=0 || altura<=0)return;
            var raiz=Obter<Grid>("Raiz");
            double escala=Math.Min(1.0,Math.Min(largura/954.0,altura/661.0));
            if(Math.Abs(raiz.LayoutTransform.Value.M11-escala)<0.0001)return;
            raiz.LayoutTransform=escala>=1?Transform.Identity:new ScaleTransform(escala,escala);
        }

        internal void Exibir(Resultado r)
        {
            dados = r;
            Habilitar();
            for (int i = 0; i < 4; i++)
            {
                var a = r == null ? null : r.Areas[i];
                int excecoes=a!=null && a.Sinal=="Ativo"?a.CfgDesativado:0;
                Aba(i).DataContext = new {
                    Nome = T(nomes[i]), Icone = Geometry.Parse(icones[i]),
                    Estado = a == null ? (Visual.EN?"Checking…":"Consultando…") : T(excecoes>0?"Ativo":a.Estado),
                    Excecoes = excecoes==0?"":"  ·  "+excecoes+(Visual.EN?(excecoes==1?" exception":" exceptions"):(excecoes==1?" exceção":" exceções")),
                    CorExcecoes = Cor("Rever"),
                    Cor = Cor(a == null ? "Incerto" : a.Sinal)
                };
            }
            if (r != null)
            {
                DadosPc(r);
                MostrarPagina();
                Texto("Sistema").Text = r.Sistema;
                Texto("Cpu").Text = T(r.Processador);
                AtualizarMedidas(Obter<Border>("Resumo"));
                Obter<Grid>("Raiz").InvalidateMeasure();
                Rodape();
            }
            Detalhar(atual);
        }

        internal void Detalhar(int indice)
        {
            atual = indice;
            var area = dados == null ? null : dados.Areas[indice];
            var linhas = Obter<StackPanel>("Linhas");
            linhas.Children.Clear();
            Texto("Titulo").Text = T(area == null ? nomes[indice] : area.Nome);
            Texto("Nota").Text = T(area == null ? "Lendo os indicadores do Windows…" : area.Nota);
            Texto("Fonte").Text = area == null ? "" : T("Fonte")+"  •  " + T(area.Fonte);
            Texto("Estado").Text = T(area == null ? "Aguarde" : area.Estado);
            string sinal = area == null ? "Incerto" : area.Sinal;
            Texto("Estado").Foreground = Cor(sinal);
            Obter<Border>("FundoEstado").Background = Cor(sinal, true);
            if (area != null)
                foreach (var item in area.Medidas.OrderByDescending(m=>m.Aplicativo)) linhas.Children.Add(Linha(item));
            Acoes(indice);
            Obter<ScrollViewer>("Rolagem").ScrollToTop();
        }

        static Border Linha(Medida m)
        {
            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44, GridUnitType.Star) });
            var rotulo = new TextBlock { Text = T(m.Item), TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,10,0), Foreground = Tinta("#354961") };
            var valor = new TextBlock { Text = T(m.Valor), TextWrapping = TextWrapping.Wrap,
                Foreground = Cor(m.Sinal), TextAlignment = TextAlignment.Right,
                FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(valor, 1);
            if(m.Aplicativo){
                rotulo.Text=m.Item.Substring(m.Item.LastIndexOf('\\')+1);
                rotulo.FontWeight=FontWeights.SemiBold;
                rotulo.ToolTip=m.Item;
                if(rotulo.Text!=m.Item){
                    grade.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                    grade.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                    var caminho=new TextBlock{Text=m.Item,TextWrapping=TextWrapping.Wrap,FontSize=12,
                        Margin=new Thickness(0,3,0,0),Foreground=Tinta("#52657B")};
                    Grid.SetRow(caminho,1);
                    Grid.SetColumnSpan(caminho,2);
                    grade.Children.Add(caminho);
                }
            }
            grade.Children.Add(rotulo);
            grade.Children.Add(valor);
            return new Border { Child = grade, Padding = new Thickness(0,10,0,10),
                BorderThickness = new Thickness(0,1,0,0), BorderBrush = Tinta("#E5EAF2") };
        }

        internal async Task Atualizar()
        {
            if (ocupado || (editorAberto!=null && !editorAberto.DescartarEdicao())) return;
            ocupado = true;
            Habilitar();
            Botao("Atualizar").IsEnabled = Botao("Salvar").IsEnabled = Botao("Copiar").IsEnabled = false;
            Texto("Rodape").Text = T("Consulta em andamento…");
            bool sucesso=false;
            try { Exibir(await Consulta.Ler(coleta)); sucesso=true; }
            catch (Exception ex)
            {
                Texto("Rodape").Text = T("Falha ao atualizar os resultados.");
                Avisar(ex);
            }
            finally
            {
                ocupado = false;
                Habilitar();
                if(sucesso)Rodape();
            }
        }

        private void Avisar(Exception ex)
        {
                MessageBox.Show(Tela, T(ex.Message), "WatchBits", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private async void Confirmar(string frase)
        {
            var antigo = dados;
            Texto("Rodape").Text = T(frase);
            await Task.Delay(3000);
            if (dados == antigo && !ocupado && !mudando) Rodape();
        }

        private void Copiar()
        {
            if(!EmInicio && dados!=null)dados.Equipamento.AplicarHwi(HwiLeitura.Ler());
            try { Clipboard.SetText(EmInicio ? RelatorioLista(false) : dados.Texto()); Confirmar("Relatório copiado."); }
            catch (Exception ex) { Avisar(ex); }
        }

        private void Salvar()
        {
            var destino = new SaveFileDialog {
                Title = T("Salvar relatório"), Filter = T("Texto")+" (*.txt)|*.txt|JSON (*.json)|*.json",
                FileName = "WatchBits-" + (EmInicio ? Classe+"-" : "") + DateTime.Now.ToString("yyyyMMdd-HHmmss"),
                AddExtension = true, OverwritePrompt = true
            };
            if (destino.ShowDialog(Tela) != true) return;
            try
            {
                string ext = Path.GetExtension(destino.FileName).ToLowerInvariant();
                if (ext != ".json" && ext != ".txt") throw new IOException(T("Use a extensão .txt ou .json."));
                if(EmInicio) File.WriteAllText(destino.FileName,RelatorioLista(ext==".json"),new UTF8Encoding(ext!=".json"));
                else {
                    dados.Equipamento.AplicarHwi(HwiLeitura.Ler());
                    Arquivo.Gravar(dados, destino.FileName, ext == ".json");
                }
                Confirmar("Relatório salvo.");
            }
            catch (Exception ex) { Avisar(ex); }
        }
    }

    internal static class Programa
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if(args.Length==1 && (args[0]==MonitorIntegrado.Comando || args[0]==MonitorIntegrado.Sessao))
                return MonitorIntegrado.Executar(args[0]==MonitorIntegrado.Sessao);
            if(args.Length==2 && args[0]=="--licencas"){
                try{Ferramentas.Licencas(args[1]);return 0;}
                catch{return 1;}
            }
            bool pagina=args.Length==2 && args[0]=="--pagina";
            bool normal=args.Length==1 && args[0]=="--normal";
            if (args.Length==0 && Sistema.PodeElevarNaConta())
            {
                try {
                    using(var iniciado=Sistema.Elevar("Tab0"))
                        if(iniciado!=null)return 0;
                }
                catch(System.ComponentModel.Win32Exception) { /* Cancelamento ou bloqueio pelo Windows. */ }
                catch(UnauthorizedAccessException) {}
            }
            if (args.Length != 0 && !pagina && !normal)
            {
                if (args.Length != 2 || args[0] != "--relatorio") return 2;
                try
                {
                    string ext = Path.GetExtension(args[1]).ToLowerInvariant();
                    if (ext != ".json" && ext != ".txt") return 2;
                    using(var coleta=new ColetaLocal()){
                        Resultado r = Consulta.Ler(coleta).GetAwaiter().GetResult();
                        Arquivo.Gravar(r, args[1], ext == ".json");
                    }
                    return 0;
                }
                catch { return 1; }
            }
            try
            {
                var app = new Application();
                var painel = new Painel();
                if(pagina) painel.Tela.Loaded+=delegate { painel.AbrirPagina(args[1]); };
                return app.Run(painel.Tela);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "WatchBits", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }
}
