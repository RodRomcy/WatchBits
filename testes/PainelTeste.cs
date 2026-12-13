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
        string destino=null;
        int perguntasCfg=0;
        var p=new Painel(Exemplo,(titulo,texto)=>{
            if(titulo=="Control Flow Guard" || titulo=="Administrator privileges"){
                perguntasCfg++;
                return false;
            }
            Verificar(texto.Contains("Aplicativo de teste 0"),"Item da confirmação");
            propostas++;
            return aprovar;
        },alvo=>destino=alvo);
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
        var cfg=Protecoes.CfgRelatorio(@"{""Sistema"":""NOTSET"",""Completa"":true,""Aplicativos"":[{""Nome"":""D:\\Teste\\App.exe"",""Estado"":""OFF""}]}");
        var cpu=Processador.Avaliar("GenuineIntel",new Nucleo{Basico=1});
        var pcTeste=new Resultado{Equipamento=new Equipamento(),Sistema="Windows",Processador="Intel CPU",Fabricante="GenuineIntel",
            Areas=new[]{new Area("Defender",""),new Area("VBS",""),cpu,cfg}};
        p.Exibir(pcTeste);
        p.Obter<RadioButton>("Tab2").IsChecked=true;
        var comandos=p.Obter<WrapPanel>("Comandos");
        var painelCpu=p.Obter<Grid>("PerfisCpu");
        Verificar(painelCpu.Visibility==Visibility.Collapsed,"Editor fechado na leitura inicial");
        ((Button)comandos.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var opcoes=p.Obter<StackPanel>("EscolhasCpu");
        Verificar(painelCpu.Visibility==Visibility.Visible && p.Obter<Grid>("ListaProtecoes").Visibility==Visibility.Collapsed &&
            p.Obter<TextBlock>("TituloCpu").Text=="CPU profiles" && opcoes.Children.Count>=8 &&
            Application.Current.Windows.Count==janelas,"Perfis no próprio WatchBits");
        Verificar(typeof(Painel).Assembly.GetManifestResourceInfo("WatchBits-CPU.ps1")==null,"CPU sem script embutido");
        var padrao=(CheckBox)opcoes.Children[0];
        var escolha=(CheckBox)opcoes.Children[1];
        padrao.IsChecked=true;
        padrao.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        escolha.IsChecked=true;
        escolha.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(padrao.IsChecked==false && escolha.IsChecked==true,"Exclusividade do padrão");
        Foto(raiz,pasta,"cpu-en",954,661);
        idioma.IsChecked=false;tema.IsChecked=true;
        p.MudarVisual(false);
        Verificar(p.Obter<TextBlock>("TituloCpu").Text=="Perfis de CPU" && ((CheckBox)opcoes.Children[1]).IsChecked==true,
            "Preservar seleção na troca de idioma e tema");
        raiz.Background=p.Tela.Background;
        Foto(raiz,pasta,"cpu-pt",1094,779);
        p.Obter<Button>("VoltarCpu").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(painelCpu.Visibility==Visibility.Collapsed && p.Obter<Grid>("ListaProtecoes").Visibility==Visibility.Visible,
            "Voltar para mitigações sem aplicar");
        p.AbrirPagina("CpuProfiles");
        Verificar(painelCpu.Visibility==Visibility.Visible && !p.Obter<Button>("AplicarCpu").IsEnabled,
            "Reabrir por elevação sem executar nem selecionar perfil");
        p.Obter<Button>("VoltarCpu").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        idioma.IsChecked=true;tema.IsChecked=false;
        p.MudarVisual(false);
        var update=p.Obter<Button>("AbrirWindowsUpdate");
        update.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(destino=="ms-settings:windowsupdate" && update.ToolTip.ToString().Contains("Open Windows Update"),
            "Clique na informação do Windows em inglês");
        p.Obter<RadioButton>("Tab3").IsChecked=true;
        var linhasCfg=p.Obter<StackPanel>("Linhas");
        var regra=(Grid)((Border)linhasCfg.Children[0]).Child;
        Verificar(p.Obter<TextBlock>("Estado").Text=="On by default" &&
            ((TextBlock)regra.Children[0]).Text==@"D:\Teste\App.exe" && ((TextBlock)regra.Children[1]).Text=="App.exe" &&
            ((TextBlock)regra.Children[2]).Text=="Off","CFG global e caminho da exceção na interface");
        if(!AjusteCfg.Gerenciado()){
            var desligar=(Button)comandos.Children[1];
            Verificar(desligar.Content.ToString().Contains("Disable global CFG") && desligar.ToolTip.ToString().Contains("NOTSET"),
                "Ação global independente da exceção do aplicativo");
            desligar.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Verificar(perguntasCfg==1 && pcTeste.Areas[3].CfgSistema=="NOTSET" && p.Tela.IsEnabled,"Cancelar o ajuste do CFG");
            Foto(raiz,pasta,"cfg-en",954,661);
            pcTeste.Areas[3]=Protecoes.Cfg("OFF");
            idioma.IsChecked=false;
            p.MudarVisual(false);
            Verificar(((Button)comandos.Children[1]).Content.ToString().Contains("Ativar CFG global (padrão)"),
                "Volta ao padrão pelo botão global em português");
            Foto(raiz,pasta,"cfg-pt",954,661);
        }
        pcTeste.Areas[3]=Protecoes.Cfg(null);
        p.Exibir(pcTeste);
        Verificar(comandos.Children.Count==1,"Somente o atalho nativo sem leitura do CFG");
        pcTeste.Areas[3]=cfg;
        idioma.IsChecked=true;
        p.MudarVisual(false);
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
        destino=null;
        update.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(destino=="ms-settings:windowsupdate" && update.ToolTip.ToString().Contains("Abrir Windows Update"),
            "Clique na informação do Windows em português");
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
