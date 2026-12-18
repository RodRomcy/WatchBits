using System;
using System.IO;
using System.Linq;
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
        int perguntasCfg=0,perguntasVbs=0,perguntasGamer=0;
        bool emVbs=false;
        var p=new Painel(Exemplo,(titulo,texto)=>{
            if(titulo=="Gaming preset"){
                Verificar(texto.Contains("→") && !texto.Contains("VBS") && !texto.Contains("CFG"),"Escopo da prévia Gamer");
                perguntasGamer++;
                return false;
            }
            if(titulo=="VBS · HVCI" || (titulo=="Administrator privileges" && emVbs)){
                perguntasVbs++;
                return false;
            }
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
        var simulado=new VbsTeste();
        var virtualizacao=Protecoes.Vbs(simulado.Guard);
        virtualizacao.Controle=simulado.Ler();
        pcTeste.AtualizarVbs(virtualizacao);
        p.Exibir(pcTeste);
        p.AbrirPagina("Tab1");
        var testeVbs=comandos.Children.OfType<Button>().Single(b=>b.Content.ToString().Contains("Disable VBS and HVCI"));
        Verificar(Painel.PreviaVbs(virtualizacao.Controle,AcaoVbs.Testar).Contains("kernel protection"),"Alerta do teste nativo");
        emVbs=true;
        testeVbs.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        emVbs=false;
        Verificar(perguntasVbs==1,"Cancelar teste sem abrir scripts");
        raiz.Background=p.Tela.Background;
        Foto(raiz,pasta,"vbs-en",954,661);
        simulado.Vbs=simulado.Hvci=0;
        simulado.Backup=VbsTeste.Antigo;
        simulado.Reiniciar();
        virtualizacao=Protecoes.Vbs(simulado.Guard);
        virtualizacao.Controle=simulado.Ler();
        pcTeste.AtualizarVbs(virtualizacao);
        idioma.IsChecked=false;tema.IsChecked=true;
        p.MudarVisual(false);
        Verificar(comandos.Children.Count==2 && ((Button)comandos.Children[1]).Content.ToString()=="Restaurar VBS e HVCI…" &&
            Painel.PreviaVbs(virtualizacao.Controle,AcaoVbs.Restaurar).Contains("Padrão do Windows"),"Prévia da restauração legada");
        Verificar(pcTeste.Texto().Contains("Configuração local do HVCI") && pcTeste.Json().Contains("\"BackupVbs\":true") &&
            !pcTeste.Json().Contains(VbsTeste.Antigo),"Relatórios com estado e sem conteúdo da cópia");
        raiz.Background=p.Tela.Background;
        Foto(raiz,pasta,"vbs-pt",1094,779);
        idioma.IsChecked=true;tema.IsChecked=false;
        p.MudarVisual(false);
        raiz.Background=p.Tela.Background;
        p.AbrirPagina("Tweaks");
        var corpo=p.Obter<ContentControl>("CorpoSecoes");
        var controle=corpo.Content as FrameworkElement;
        var gamer=(ContentControl)controle.FindName("CorpoGamer");
        Verificar(controle!=null && corpo.Visibility==Visibility.Visible && p.Obter<Grid>("Protecao").Visibility==Visibility.Collapsed,
            "Tweaks dentro do painel");
        p.AbrirPagina("Gamer");
        Verificar(corpo.Visibility==Visibility.Visible && ((Border)controle.FindName("Table")).Visibility==Visibility.Collapsed && gamer.Visibility==Visibility.Visible && gamer.Content is ScrollViewer,
            "Gamer dentro do painel");
        var cartoes=(StackPanel)((ScrollViewer)gamer.Content).Content;
        var perfil=(StackPanel)((Border)cartoes.Children[0]).Child;
        var cabecalho=(WrapPanel)((DockPanel)perfil.Children[0]).Children[0];
        var revisar=(Button)cabecalho.Children[1];
        if(revisar.IsEnabled){
            revisar.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Verificar(perguntasGamer==1,"Cancelar prévia sem aplicar o perfil");
        }
        var botoes=cartoes.Children.OfType<Border>().SelectMany(b=>((StackPanel)b.Child).Children.OfType<WrapPanel>())
            .SelectMany(g=>g.Children.OfType<Button>()).ToArray();
        Verificar(botoes.Any(b=>b.Content.ToString()=="Restore VBS and HVCI…"),"Gamer usa o mesmo backup de VBS");
        emVbs=true;
        botoes.Single(b=>b.Content.ToString()=="Restore VBS and HVCI…").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        emVbs=false;
        Verificar(perguntasVbs==2 && pcTeste.BackupVbs==true && (string)simulado.Backup==VbsTeste.Antigo,
            "Cancelar restauração no Gamer mantém a cópia");
        Foto(raiz,pasta,"gamer-en",954,661);
        botoes.Single(b=>b.Content.ToString().Contains("MPO settings")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(corpo.Visibility==Visibility.Visible && ((RadioButton)controle.FindName("Settings")).IsChecked==true,
            "Gamer abre o ajuste de MPO em Tweaks → Windows");
        var medida=new Size(954,661);
        raiz.Measure(medida);
        raiz.Arrange(new Rect(medida));
        raiz.UpdateLayout();
        await Dispatcher.Yield(DispatcherPriority.ContextIdle);
        raiz.UpdateLayout();
        Foto(raiz,pasta,"mpo-en",954,661);
        var vista=(ScrollViewer)controle.FindName("View");
        var mpo=((StackPanel)controle.FindName("Body")).Children.OfType<Border>().Select(b=>b.Child).OfType<Grid>()
            .SelectMany(g=>g.Children.OfType<StackPanel>()).SelectMany(s=>s.Children.OfType<ComboBox>())
            .Single(c=>System.Windows.Automation.AutomationProperties.GetName(c).Contains("MPO"));
        double y=mpo.TranslatePoint(new Point(0,0),vista).Y;
        Verificar(y>0 && y+mpo.ActualHeight+15<vista.ActualHeight,"Mostrar o ajuste de MPO por inteiro mesmo sem elevação");
        p.Obter<RadioButton>("VerProtecoes").IsChecked=true;
        p.AbrirPagina("CpuProfiles");
        virtualizacao.Controle.Bloqueio="O Device Guard é gerenciado por política.";
        p.AbrirPagina("Gamer");
        var restrito=(StackPanel)((ScrollViewer)gamer.Content).Content;
        restrito.Children.OfType<Border>().SelectMany(b=>((StackPanel)b.Child).Children.OfType<WrapPanel>())
            .SelectMany(g=>g.Children.OfType<Button>()).Single(b=>b.Content.ToString().Contains("Review VBS"))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(painelCpu.Visibility==Visibility.Collapsed && comandos.Children.Count==1 &&
            p.Obter<TextBlock>("Nota").Text.Contains("managed by policy"),"Revisar VBS com política depois de usar perfis de CPU");
        p.AbrirPagina("Gamer");
        p.Obter<Button>("AbrirDisco").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(corpo.Visibility==Visibility.Visible && ((RadioButton)controle.FindName("Storage")).IsChecked==true &&
            gamer.Visibility==Visibility.Collapsed && p.Obter<RadioButton>("Hardware").IsChecked==true,"Atalho para discos");
        p.Obter<Button>("AbrirSensores").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var hw=new Equipamento{Memoria="32 GB",TipoRam="DDR5",Velocidade="6000 MT/s",Placas=new[]{"NVIDIA GeForce RTX 4070 Ti SUPER","AMD Radeon Graphics"},
            DriversVideo=new[]{new DriverVideo{Placa="NVIDIA GeForce RTX 4070 Ti SUPER",Pacote="NVIDIA",VersaoComercial="621.47"},
                new DriverVideo{Placa="AMD Radeon Graphics",Pacote="AMD",VersaoComercial="25.9.1"}},
            PlacaMae="ASUS ROG STRIX B650E-F GAMING WIFI",Bios="3278  ·  2025-02-01",Unidade="SSD NVMe  ·  1 TB",Plano="Balanced",
            SecureBoot="Ativo",Tpm="Ativo",MonitorIntegrado=true,MinutosLigado=135,
            Saude=new SaudeUnidade{EstadoWindows=0,SmartOk=true,DesgastePct=4,TemperaturaC=37}};
        var energia=Energia.Nova();
        var plano=new PlanoLido{Id=EdicaoPlano.Equilibrado,Nome="Balanced",Completo=true};
        energia.Planos=new[]{plano};
        energia.Ativo=plano;
        energia.Classes=new[]{new ClasseCpu{Classe=0,Nucleos=8,Logicos=16}};
        energia.Alimentacao="Online";
        energia.ModoEfetivo=2;
        foreach(string id in new[]{"893dee8e-2bef-41e0-89c6-b55d0929964c","bc5038f7-23e0-4960-96da-33abaf5935ec"}){
            var campo=ParametroEnergia.Criar("54533251-82be-4824-96c1-47b60b740d00/"+id,new Guid(id),"");
            energia.Chaves.Add(campo);
            uint valor=id.StartsWith("89")?5u:100u;
            plano.Dados[campo.Chave]=new uint?[]{valor,valor};
        }
        var leitura=new HwiLeitura("Live"){Instante=DateTimeOffset.Now.ToString("o")};
        leitura.Itens.Add(new SensorPc{Nome="Placa  ·  CPU Fan",Unidade="RPM",Origem="HWiNFO",Grupo="Fan",Valor=0,Maximo=1300});
        leitura.Itens.Add(new SensorPc{Nome="CPU  ·  CPU Package",Unidade="°C",Origem="HWiNFO",Grupo="Cpu",Valor=41,Maximo=53});
        leitura.Itens.Add(new SensorPc{Nome="GPU [#0]  ·  GPU Temperature",Unidade="°C",Origem="HWiNFO",Grupo="Gpu",Valor=48,Maximo=73});
        hw.AplicarHwi(leitura);
        var resultado=new Resultado{Equipamento=hw,EnergiaCpu=energia,Sistema="Windows 11 Pro 25H2",Processador="AMD Ryzen 7 9800X3D 8-Core Processor",Fabricante="AuthenticAMD",
            Instante=DateTimeOffset.Now.ToString("dd/MM/yyyy HH:mm:ss zzz"),
            Areas=new[]{new Area("Defender",""),new Area("VBS",""),new Area("CPU",""),new Area("CFG","")}};
        p.Exibir(resultado);
        var grupo=(StackPanel)((StackPanel)controle.FindName("Body")).Children[0];
        Verificar(grupo.Children.Count==4,"HWiNFO, CPU, GPU e rotação");
        Verificar(p.Obter<TextBlock>("TempCpu").Text.Contains("41") && p.Obter<TextBlock>("TempGpu").Text.Contains("48") &&
            p.Obter<TextBlock>("FanCpu").Text.Contains("! Fan 0 RPM"),"Três indicadores e aviso de ventoinha");
        Foto(raiz,pasta,"sensors-en",954,661);
        raiz.Measure(medida);
        raiz.Arrange(new Rect(medida));
        raiz.UpdateLayout();
        var gpu=p.Obter<TextBlock>("Gpu");
        var resumo=p.Obter<Border>("Resumo");
        Verificar(gpu.TranslatePoint(new Point(0,gpu.ActualHeight),resumo).Y<=resumo.ActualHeight,
            "Última linha do resumo dentro do cabeçalho após inserir duas placas");
        var linha=(Grid)grupo.Children[3];
        var valorHwi=(TextBlock)((WrapPanel)linha.Children[1]).Children[0];
        Verificar(valorHwi.Text.Contains("0 / 1300 RPM") && valorHwi.ToolTip.ToString().Contains("HWiNFO"),"Valor, máximo e origem");
        Verificar(resultado.Texto().Contains("CPU Package") && resultado.Json().Contains("\"Maximo\":1300"),"Relatórios HWiNFO");
        leitura.Itens[1].Valor=90;
        leitura.Itens[2].Valor=85;
        p.Exibir(resultado);
        Verificar(p.Obter<TextBlock>("TempCpu").Text.StartsWith("!") && p.Obter<TextBlock>("TempGpu").Text.StartsWith("!") &&
            p.Obter<Button>("AbrirTempGpu").ToolTip.ToString().Contains("GPU [#0]"),"Destaques de temperatura e placa na dica");
        leitura.Itens[1].Valor=41;
        leitura.Itens[2].Valor=48;
        hw.AplicarHwi(new HwiLeitura("Stale"));
        p.Exibir(resultado);
        Verificar(((StackPanel)((StackPanel)controle.FindName("Body")).Children[0]).Children.Count==1,"Remover valores HWiNFO vencidos");
        Verificar(p.Obter<TextBlock>("TempCpu").Text=="Sensors" && p.Obter<TextBlock>("FanCpu").Text=="" &&
            p.Obter<Button>("AbrirTempGpu").Visibility==Visibility.Collapsed,"Limpar leituras vencidas também no cabeçalho");
        var local=new LeituraLocal{Monitor=new LeituraMonitor{Ativo=true},Instante=DateTimeOffset.Now.ToString("o"),Itens=new[]{
            new SensorPc{Nome="CPU  ·  CPU Package",Grupo="Cpu",Origem="LibreHardwareMonitor",Valor=49,Unidade="°C"},
            new SensorPc{Nome="Board  ·  CPU Fan",Grupo="Motherboard",Origem="LibreHardwareMonitor",Valor=1010,Unidade="RPM"},
            new SensorPc{Nome="GPU 0  ·  GPU Core",Grupo="GpuNvidia",Origem="LibreHardwareMonitor",Valor=39,Unidade="°C"}}};
        p.ReceberLocais(hw,local);
        Verificar(p.Obter<TextBlock>("TempCpu").Text.Contains("49") && p.Obter<TextBlock>("TempGpu").Text.Contains("39") &&
            p.Obter<TextBlock>("FanCpu").Text.Contains("1010 RPM") && p.Obter<Button>("AbrirSensores").ToolTip.ToString().Contains("automatic local"),
            "Atualizar três indicadores sem HWiNFO ou F5");
        int linhasLocais=((StackPanel)controle.FindName("Body")).Children.Count;
        local.Itens[0].Valor=50;local.Itens[1].Valor=1200;local.Itens[2].Valor=42;
        p.ReceberLocais(hw,local);
        Verificar(p.Obter<TextBlock>("TempCpu").Text.Contains("50") && p.Obter<TextBlock>("TempGpu").Text.Contains("42") &&
            p.Obter<TextBlock>("FanCpu").Text.Contains("1200 RPM") && linhasLocais>2 &&
            ((StackPanel)controle.FindName("Body")).Children.Count==linhasLocais && resultado.Json().Contains("\"AmostraLocal\""),
            "Novo ciclo sem duplicação no painel e com hora no relatório");
        Foto(raiz,pasta,"local-en",954,661);
        p.ReceberLocais(new Equipamento(),new LeituraLocal{Itens=new SensorPc[0],Monitor=new LeituraMonitor()});
        Verificar(p.Obter<TextBlock>("TempCpu").Text.Contains("50"),"Ignorar leitura anterior a uma atualização completa");
        leitura.Itens[0].Valor=940;
        hw.AplicarHwi(leitura);
        p.Exibir(resultado);
        idioma.IsChecked=false;
        tema.IsChecked=true;
        p.MudarVisual(false);
        raiz.Background=p.Tela.Background;
        Foto(raiz,pasta,"sensores-pt",1094,779);
        Verificar(p.Obter<TextBlock>("DetalhesDisco").Text.Contains("Discos") &&
            ((RadioButton)controle.FindName("Sensors")).IsChecked==true,"Tema e idioma na mesma aba");
        destino=null;
        update.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(destino=="ms-settings:windowsupdate" && update.ToolTip.ToString().Contains("Abrir Windows Update"),
            "Clique na informação do Windows em português");
        Verificar(controle.FindName("Apps")==null,"Regras por aplicativo centralizadas em Energia e CPU");
        foreach(string id in new[]{"AbrirCpu","AbrirRam","AbrirPlaca","AbrirGpu","AbrirDriver"}){
            p.Obter<Button>(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Verificar(((RadioButton)controle.FindName("Overview")).IsChecked==true,"Visão geral por "+id);
        }
        Foto(raiz,pasta,"geral-pt",954,661);
        p.Obter<Button>("AbrirTempGpu").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(((RadioButton)controle.FindName("Sensors")).IsChecked==true,"Atalho da GPU");
        p.Obter<Button>("AbrirEnergia").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var editor=(FrameworkElement)((ContentControl)controle.FindName("CorpoEnergia")).Content;
        Verificar(editor!=null && ((RadioButton)controle.FindName("Energy")).IsChecked==true,"Energia no corpo da tela");
        foreach(string id in new[]{"Modes","Plans","Profiles","AppRules","Compare","Main"}){
            ((RadioButton)editor.FindName(id)).IsChecked=true;
            if(id=="Modes"){
                ((Button)editor.FindName("Native")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Verificar(destino=="ms-settings:powersleep","Atalho nativo do modo de energia");
            }
            Foto(raiz,pasta,"energia-"+id,954,661);
        }
        p.AbrirPagina("Gamer");
        Foto(raiz,pasta,"gamer-pt",1094,779);
        var painelGamer=(StackPanel)((ScrollViewer)gamer.Content).Content;
        perfil=(StackPanel)((Border)painelGamer.Children[0]).Child;
        var linhaPlano=(Grid)perfil.Children.OfType<Border>().Last().Child;
        ((Button)((WrapPanel)linhaPlano.Children[3]).Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verificar(((RadioButton)editor.FindName("Profiles")).IsChecked==true && ((ComboBox)editor.FindName("Preset")).SelectedIndex==1 &&
            ((ComboBox)editor.FindName("BasePlan")).SelectedIndex==0,"Plano Gamer abre somente o rascunho Gaming com Balanced");
        var linhas=(StackPanel)editor.FindName("Rows");
        if(linhas.Children.Count>0){
            Func<ComboBox> campo=()=> (ComboBox)((StackPanel)((Grid)((Border)linhas.Children[0]).Child).Children[1]).Children[0];
            int inicial=campo().SelectedIndex;
            int proximo=inicial==0?1:0;
            campo().SelectedIndex=proximo;
            p.AbrirPagina("Overview");
            idioma.IsChecked=true;
            p.MudarVisual(false);
            p.AbrirPagina("Energy");
            Verificar(campo().SelectedIndex==proximo && ((ComboBox)editor.FindName("Preset")).SelectedIndex==1,
                "Preservar rascunho ao navegar e trocar idioma");
            campo().SelectedIndex=inicial;
            idioma.IsChecked=false;
            p.MudarVisual(false);
        }
        p.AbrirPagina("Sensors");
        p.AbrirPagina("Settings");
        p.AbrirPagina("Hardware");
        Verificar(((RadioButton)controle.FindName("Sensors")).IsChecked==true,"Manter subaba de Hardware");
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
