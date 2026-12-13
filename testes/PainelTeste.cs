using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading.Tasks;
using WatchBits;
using Visual=WatchBits.Visual;

class PainelTeste
{
    private static bool ligado=true, aprovar=false;
    private static int propostas, gravacoes;
    static Arranque Exemplo(string grupo)
    {
        var a=new Arranque();
        for(int i=0;i<18;i++)
        {
            var e=new Entrada{Chave="app"+i, Nome="Aplicativo de teste "+i, Origem=i%2==0?"Registro · Usuário":"Inicializar · PC",
                Ativa=i==0 ? ligado : i%3==0, Detalhe=@"C:\Aplicativos\Exemplo\editor.exe",Categoria=grupo};
            e.Estado=e.Ativa==true?"Habilitado":"Desabilitado";
            if(i==0) e.Alterar=m=>{ligado=m=="Ativar";gravacoes++;};
            a.Itens.Add(e);
        }
        return a;
    }

    static void Verificar(bool ok,string msg)
    {
        if(!ok) throw new Exception(msg);
    }

    static void Foto(Grid raiz,string pasta,string id,int w,int h)
    {
        if(pasta==null) return;
        var size=new Size(w,h);
        raiz.Measure(size);
        raiz.Arrange(new Rect(size));
        raiz.UpdateLayout();
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bmp.Render(raiz);
        var enc=new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using(var stream=File.Create(Path.Combine(pasta,"painel"+id+".png"))) enc.Save(stream);
    }

    static async Task Esperar(Button atualizar)
    {
        for(int i=0;i<100 && !atualizar.IsEnabled;i++) await Task.Delay(20);
        Verificar(atualizar.IsEnabled,"Tempo limite da lista");
    }

    static async Task Rodar(string pasta)
    {
        Visual.EN=false;
        Visual.Dark=false;
        var p=new Painel(Exemplo,(titulo,texto)=>{
            Verificar(texto.Contains("Aplicativo de teste 0"),"Item da confirmação");
            propostas++;
            return aprovar;
        });
        var raiz = p.Obter<Grid>("Raiz");
        raiz.Background = p.Tela.Background;
        var tabela=p.Obter<DataGrid>("Tabela");
        var salvar=p.Obter<Button>("Aplicar");
        var atualizar=p.Obter<Button>("Atualizar");
        p.Obter<RadioButton>("VerInicio").IsChecked=true;
        await Esperar(atualizar);
        Verificar(tabela.Items.Count==18,"Faltam entradas");
        tabela.SelectedIndex=0;
        Foto(raiz,pasta,"6",1094,779);
        p.Obter<TextBox>("Busca").Text="de teste 0";
        Verificar(tabela.Items.Count==1,"Busca por título");
        tabela.SelectedIndex=0;
        Foto(raiz,pasta,"7",954,661);
        var idioma=p.Obter<System.Windows.Controls.Primitives.ToggleButton>("Idioma");
        var tema=p.Obter<System.Windows.Controls.Primitives.ToggleButton>("Tema");
        idioma.IsChecked=true; tema.IsChecked=true;
        p.MudarVisual(false);
        Verificar(tabela.Items.Count==1 && tabela.SelectedIndex==0 && p.Obter<TextBox>("Busca").Text=="de teste 0","Busca e seleção após trocar idioma");
        Verificar(tabela.Columns[1].Header.ToString()=="Source" && Visual.Dark && Visual.EN,"Tema e cabeçalho em inglês");
        idioma.IsChecked=false;tema.IsChecked=false;
        p.MudarVisual(false);
        Verificar(tabela.Columns[1].Header.ToString()=="Origem" && !Visual.Dark && !Visual.EN,"Tema e cabeçalho em português");
        salvar.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(ligado && propostas==1 && gravacoes==0,"Cancelar deve preservar o estado");
        aprovar=true;
        salvar.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Esperar(atualizar);
        Verificar(!ligado && gravacoes==1 && salvar.Content.ToString()=="Habilitar","Mudança e releitura");
        salvar.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Esperar(atualizar);
        Verificar(ligado && gravacoes==2,"Reativar entrada");
        p.Obter<ComboBox>("Filtro").SelectedIndex=2;
        Verificar(tabela.Items.Count==0,"Filtro de desabilitados");
        p.Obter<TextBox>("Busca").Text="";
        Verificar(tabela.Items.Count==12,"Combinação de filtros");
        idioma.IsChecked=true;
        p.MudarVisual(false);
        Verificar(p.Obter<ComboBox>("Filtro").SelectedIndex==2 && tabela.Items.Count==12,"Filtro preservado em inglês");
        p.Obter<RadioButton>("VerProtecoes").IsChecked=true;
        Verificar(p.Obter<Border>("Inicio").Visibility==Visibility.Collapsed,"Navegação");
        int janelas=Application.Current.Windows.Count;
        p.Exibir(new Resultado{Equipamento=new Equipamento(),Sistema="Windows",Processador="CPU",
            Areas=new[]{new Area("Defender",""),new Area("VBS",""),new Area("CPU",""),new Area("CFG","")}});
        p.AbrirPagina("Tweaks");
        var corpo=p.Obter<ContentControl>("CorpoTweaks");
        var gamer=p.Obter<ContentControl>("CorpoGamer");
        var controle=corpo.Content as FrameworkElement;
        Verificar(controle!=null && corpo.Visibility==Visibility.Visible && p.Obter<Grid>("Protecao").Visibility==Visibility.Collapsed,
            "Tweaks dentro do painel");
        p.AbrirPagina("Gamer");
        Verificar(corpo.Visibility==Visibility.Collapsed && gamer.Visibility==Visibility.Visible && gamer.Content is ScrollViewer,
            "Gamer dentro do painel");
        p.Obter<Button>("AbrirDisco").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(corpo.Visibility==Visibility.Visible && ((RadioButton)controle.FindName("Sensors")).IsChecked==true &&
            gamer.Visibility==Visibility.Collapsed,"Atalho para sensores");
        var hw=new Equipamento();
        var leitura=new HwiLeitura("Live"){Instante=DateTimeOffset.Now.ToString("o")};
        leitura.Itens.Add(new SensorPc{Nome="Placa  ·  CPU Fan",Unidade="RPM",Origem="HWiNFO",Grupo="Fan",Valor=0,Maximo=1300});
        leitura.Itens.Add(new SensorPc{Nome="CPU  ·  CPU Package",Unidade="°C",Origem="HWiNFO",Grupo="Cpu",Valor=41,Maximo=53});
        hw.AplicarHwi(leitura);
        var resultado=new Resultado{Equipamento=hw,Sistema="Windows",Processador="CPU",
            Areas=new[]{new Area("Defender",""),new Area("VBS",""),new Area("CPU",""),new Area("CFG","")}};
        p.Exibir(resultado);
        var grupo=(StackPanel)((StackPanel)controle.FindName("Body")).Children[0];
        Verificar(grupo.Children.Count==3,"HWiNFO, CPU e rotação");
        var linha=(Grid)grupo.Children[2];
        var valorHwi=(TextBlock)((WrapPanel)linha.Children[1]).Children[0];
        Verificar(valorHwi.Text.Contains("0 / 1300 RPM") && valorHwi.ToolTip.ToString().Contains("HWiNFO"),"Valor, máximo e origem");
        Verificar(resultado.Texto().Contains("CPU Package") && resultado.Json().Contains("\"Maximo\":1300"),"Relatórios HWiNFO");
        hw.AplicarHwi(new HwiLeitura("Stale"));
        p.Exibir(resultado);
        Verificar(((StackPanel)((StackPanel)controle.FindName("Body")).Children[0]).Children.Count==1,"Remover valores HWiNFO vencidos");
        idioma.IsChecked=false;
        tema.IsChecked=true;
        p.MudarVisual(false);
        Verificar(p.Obter<TextBlock>("DetalhesDisco").Text.Contains("Sensores") &&
            ((RadioButton)controle.FindName("Sensors")).IsChecked==true,"Tema e idioma na mesma aba");
        Verificar(controle.FindName("Apps")==null,"Regras por aplicativo centralizadas em Energia e CPU");
        ((RadioButton)controle.FindName("Settings")).IsChecked=true;
        p.AbrirPagina("Gamer");
        p.AbrirPagina("Tweaks");
        Verificar(corpo.Content==controle && ((RadioButton)controle.FindName("Settings")).IsChecked==true,"Manter subaba de ajustes");
        Verificar(Application.Current.Windows.Count==janelas,"Sem novas janelas na navegação");
        Console.WriteLine("Interface, quatro páginas, sensores, idioma, filtros e alternância simulada verificados.");
    }

    [STAThread]
    public static int Main(string[] args)
    {
        var app=new Application();
        app.Dispatcher.InvokeAsync((Action)(async delegate {
            try { await Rodar(args.Length==1?args[0]:null); app.Shutdown(0); }
            catch(Exception ex) { Console.Error.WriteLine(ex); app.Shutdown(1); }
        }));
        return app.Run();
    }
}
