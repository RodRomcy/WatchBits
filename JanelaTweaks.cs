using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Microsoft.Win32;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        SecoesPainel secoes;

        sealed partial class SecoesPainel
        {
            readonly FrameworkElement raiz;
            Window Tela { get{return pai.Tela;} }
            readonly Painel pai;
            readonly StackPanel corpo;
            bool ocupado;
            ComboBox seletorMpo;
            Resultado Pc {get{return pai.dados;}}
            static string L(string pt,string en){return LeituraEnergia.L(pt,en);}
            TCampo Item<TCampo>(string id) where TCampo:FrameworkElement{return (TCampo)raiz.FindName(id);}
            Button B(string id){return Item<Button>(id);}
            RadioButton Aba(string id){return Item<RadioButton>(id);}
            void Texto(string id,string texto){Item<TextBlock>(id).Text=texto;}
            void Avisar(string texto){MessageBox.Show(Tela,texto,"WatchBits",MessageBoxButton.OK,MessageBoxImage.Information);}
            bool Confirmar(string texto,string titulo){
                return MessageBox.Show(Tela,texto,titulo,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
            }

            internal SecoesPainel(Painel principal)
            {
                pai=principal;
                using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowsTweaks.xaml"))raiz=(FrameworkElement)XamlReader.Load(s);
                pai.Obter<ContentControl>("CorpoSecoes").Content=raiz;
                corpo=Item<StackPanel>("Body");
                B("Licenses").Click+=delegate{
                    var destino=new SaveFileDialog{FileName="WatchBits-4.1-Licenses.zip",Filter="ZIP|*.zip",
                        OverwritePrompt=false,Title=L("Salvar licenças e fontes em um novo ZIP","Save licenses and sources to a new ZIP")};
                    if(destino.ShowDialog(Tela)!=true)return;
                    try{Ferramentas.Licencas(destino.FileName);}
                    catch(Exception ex){Avisar(ex.Message);}
                };
                foreach(string id in HardwareIds.Concat(TweaksIds))Aba(id).Checked+=delegate{if(!navegando)Mostrar();};
                Tela.Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){if(ocupado)e.Cancel=true;};
            }

            internal static readonly string[] HardwareIds={"Overview","Sensors","Storage"};
            internal static readonly string[] TweaksIds={"Settings","Energy","Gamer"};
            bool navegando;
            bool EmHardware {get{return pai.Visivel("Hardware")==Visibility.Visible;}}
            internal string Atual {get{return (EmHardware?HardwareIds:TweaksIds).First(id=>Aba(id).IsChecked==true);}}
            internal ContentControl Gamer {get{return Item<ContentControl>("CorpoGamer");}}
            internal ContentControl Energia {get{return Item<ContentControl>("CorpoEnergia");}}
            internal void MostrarMpo()
            {
                Aba("Settings").IsChecked=true;
                var alvo=seletorMpo;
                if(alvo==null)return;
                var vista=Item<ScrollViewer>("View");
                raiz.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(delegate{
                    if(alvo!=seletorMpo)return;
                    double y=alvo.TranslatePoint(new Point(0,alvo.ActualHeight/2),corpo).Y;
                    vista.ScrollToVerticalOffset(Math.Max(0,y-vista.ActualHeight/2));
                    alvo.Focus();
                }));
            }
            void Disponivel(bool livre)
            {
                ocupado=!livre;
                corpo.IsEnabled=livre;
                pai.Habilitar();
                pai.Rodape();
            }

            internal void Estado()
            {
                var r=Pc.EnergiaCpu;
                string nome=pai.Automatico?pai.troca.Atual.Nome:Pc.Equipamento.Plano;
                string status=pai.Automatico?L("Automático   ·   ","Automatic   ·   ")+NomePlano(nome):
                    NomePlano(nome)+"   ·   "+L("Efetivo · ","Effective · ")+(r==null?"—":r.Modo());
                Texto("Status",status);
                Item<TextBlock>("Status").ToolTip=status;
            }
            internal void Mostrar(string destino=null)
            {
                if(destino!=null){
                    navegando=true;
                    try{Aba(destino).IsChecked=true;}finally{navegando=false;}
                }
                Item<StackPanel>("HardwareTabs").Visibility=EmHardware?Visibility.Visible:Visibility.Collapsed;
                Item<StackPanel>("TweakTabs").Visibility=EmHardware?Visibility.Collapsed:Visibility.Visible;
                Aba("Overview").Content=L("Visão geral","Overview");
                Aba("Storage").Content=L("Discos","Storage");
                Aba("Sensors").Content=L("Sensores","Sensors");
                Aba("Energy").Content=L("Energia e CPU","Power & CPU");
                string aba=Atual;
                bool tabela=aba!="Gamer" && aba!="Energy";
                Item<Border>("Table").Visibility=Item<DockPanel>("Notes").Visibility=tabela?Visibility.Visible:Visibility.Collapsed;
                Energia.Visibility=aba=="Energy"?Visibility.Visible:Visibility.Collapsed;
                Gamer.Visibility=aba=="Gamer"?Visibility.Visible:Visibility.Collapsed;
                B("Licenses").Visibility=aba=="Sensors" || aba=="Storage"?Visibility.Visible:Visibility.Collapsed;
                B("Licenses").Content=L("Licenças…","Licenses…");
                Texto("Status","");
                Item<TextBlock>("Status").ToolTip=null;
                if(!EmHardware)Estado();
                if(aba=="Energy"){pai.MostrarEnergia(destino=="Energy");return;}
                if(aba=="Gamer"){pai.MostrarGamer();return;}
                corpo.Children.Clear();
                seletorMpo=null;
                Item<ScrollViewer>("View").ScrollToTop();
                Texto("Hint",L("Backup por conta neste PC   ·   Restaure cada ajuste na mesma conta.",
                               "Local account backup   ·   Restore each setting from the same account."));
                if(aba=="Sensors")MostrarSensores(Pc.Equipamento);
                else if(aba=="Storage")MostrarDiscos(Pc.Equipamento);
                else if(aba=="Overview")Hardware();
                else Ajustes();
            }
            TextBlock Rotulo(string texto,bool forte=false,string cor=null,double tamanho=13)
            {
                return new TextBlock{Text=texto,FontSize=tamanho,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,
                    Foreground=Tinta(cor??(forte?"#162439":"#52657B")),FontWeight=forte?FontWeights.SemiBold:FontWeights.Normal};
            }
            void Grupo(string nome)
            {
                corpo.Children.Add(new Border{CornerRadius=new CornerRadius(6),Background=Tinta("#EFF4FD"),
                    Margin=new Thickness(0,4,2,2),Padding=new Thickness(10,7,10,7),Child=Rotulo(nome,true,"#1347AA",13)});
            }
            Grid Linha(params double[] colunas){return LinhaEm(corpo,colunas);}
            Grid LinhaEm(StackPanel grupo,params double[] colunas)
            {
                var g=new Grid{Margin=new Thickness(9,8,6,8)};
                foreach(var p in colunas)g.ColumnDefinitions.Add(new ColumnDefinition{Width=p==0?GridLength.Auto:new GridLength(p,GridUnitType.Star)});
                grupo.Children.Add(new Border{BorderBrush=Tinta("#E5EAF2"),BorderThickness=new Thickness(0,0,0,1),Child=g});
                return g;
            }
            static void Em(Grid g,int coluna,FrameworkElement e)
            {
                Grid.SetColumn(e,coluna);
                e.Margin=new Thickness(0,0,7,0);
                g.Children.Add(e);
            }
            Button Acao(string nome)
            {
                return new Button{Style=(Style)Tela.FindResource("Compacto"),Content=nome,FontSize=12.5,
                    Padding=new Thickness(8,6,8,6),VerticalAlignment=VerticalAlignment.Center};
            }
            void Dado(string nome,string valor,string nota)
            {
                var g=Linha(1.1,1.2,1.6);
                Em(g,0,Rotulo(nome,true));Em(g,1,Rotulo(valor,true,"#007F9E"));Em(g,2,Rotulo(nota));
            }
            void Ajustes()
            {
                Texto("Help",L("Confira a preferência atual e o valor original. Passe o mouse sobre o ajuste para ver detalhes. Cada alteração pede confirmação.",
                               "Check the current and original values. Hover over a setting for details. Each change requires confirmation."));
                LinhasAjustes(corpo,false);
            }
            internal void LinhasAjustes(StackPanel alvo,bool modos)
            {
                foreach(var a in AjusteWindows.Lista(Pc.Equipamento)){
                    if((a.Id=="PowerAC" || a.Id=="PowerDC")!=modos)continue;
                    if(pai.Automatico && (a.Id=="PowerAC" || a.Id=="PowerDC"))
                        a.Restricao=L("Pare a sessão em Energia e CPU","Stop the session in Power & CPU");
                    if(a.Id=="GameMode")Grupo(L("Jogos e processamento","Gaming and processing"));
                    if(a.Id=="Edge")Grupo(L("Aplicativos e aparência","Apps and appearance"));
                    var g=LinhaEm(alvo,1.55,1.1,1.12,0,0);
                    var nome=new StackPanel{VerticalAlignment=VerticalAlignment.Center,ToolTip=a.Nota};
                    nome.Children.Add(Rotulo(a.Nome,true,null,14));
                    nome.Children.Add(Rotulo(string.IsNullOrEmpty(a.Restricao)?a.Reinicio:a.Restricao,false,
                        string.IsNullOrEmpty(a.Restricao)?"#52657B":"#905300",12));
                    if(a.Id=="HAGS"){
                        var hags=Pc.Equipamento.DriversVideo.Where(d=>d.Hardware!=null && d.Hardware.HagsSuportado==true).Select(d=>d.Hardware.Hags()).Distinct().ToArray();
                        if(hags.Length>0)nome.Children.Add(Rotulo(L("Em uso · ","In use · ")+string.Join(" / ",hags),false,"#007F9E",12));
                    }
                    Em(g,0,nome);
                    var valores=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                    valores.Children.Add(Rotulo(L("Atual · ","Current · ")+a.Texto(a.Atual),true,"#007F9E"));
                    valores.Children.Add(Rotulo(L("Original · ","Original · ")+a.Texto(a.Original),false,null,12));
                    Em(g,1,valores);
                    var op=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                    int indice=Array.IndexOf(a.Valores,a.Atual);
                    int offset=indice<0?1:0;
                    string[] opcoes=offset==0?a.Rotulos:new[]{L("Selecionar…","Choose…")}.Concat(a.Rotulos).ToArray();
                    var seletor=new ComboBox{ItemsSource=opcoes,SelectedIndex=indice+offset,
                        IsEnabled=string.IsNullOrEmpty(a.Restricao),FontSize=12.5,MinHeight=29,ToolTip=a.Nota};
                    System.Windows.Automation.AutomationProperties.SetName(seletor,a.Nome);
                    if(a.Id=="MPO")seletorMpo=seletor;
                    if(indice<0 && a.Sugestao>=0 && seletor.IsEnabled)seletor.SelectedIndex=a.Sugestao+offset;
                    op.Children.Add(seletor);
                    op.Children.Add(Rotulo(a.Sugestao<0?L("Opcional","Optional"):L("Sugestão · ","Suggested · ")+a.Rotulos[a.Sugestao],false,null,12));
                    Em(g,2,op);
                    var aplicar=Acao(L("Aplicar","Apply"));
                    var voltar=Acao(L("Restaurar","Restore"));
                    aplicar.Foreground=Tinta("#1347AA");
                    Action habilitar=delegate{
                        aplicar.IsEnabled=seletor.IsEnabled && seletor.SelectedIndex>=offset && a.Valores[seletor.SelectedIndex-offset]!=a.Atual;
                        voltar.IsEnabled=seletor.IsEnabled && a.TemCopia;
                    };
                    seletor.SelectionChanged+=delegate{habilitar();};
                    habilitar();
                    aplicar.Click+=async delegate{if(seletor.SelectedIndex>=offset)await Mudar(a,a.Valores[seletor.SelectedIndex-offset],false);};
                    voltar.Click+=async delegate{await Mudar(a,a.Original,true);};
                    Em(g,3,aplicar);Em(g,4,voltar);
                }
            }

            async Task Mudar(AjusteWindows a,string valor,bool restaurar)
            {
                if(ocupado || (pai.Automatico && (a.Id=="PowerAC" || a.Id=="PowerDC")))return;
                var texto=a.Nome+"    "+a.Texto(a.Atual)+"   →   "+a.Texto(valor)+"\n\n"+a.Nota+"\n"+a.Reinicio+"\n"+
                    (a.Maquina?L("Afeta todos os usuários deste computador.","Affects all users of this PC."):
                       L("Aplica-se à conta atual.","Applies to this account."));
                if(a.Id=="DVR")texto+="\n\nAppCaptureEnabled  |  GameDVR_Enabled\n"+a.Atual+"   →   "+valor+L("   (– indica ausência)","   (– means absent)");
                if(!Confirmar(texto,restaurar?L("Restaurar original?","Restore original?"):L("Aplicar alteração?","Apply change?")))return;
                var view=Item<ScrollViewer>("View");
                double pos=view.VerticalOffset;
                string erro=null;
                try{a.Aplicar(valor,restaurar);}
                catch(Exception ex){erro=ex.Message;}
                if(a.Id=="PowerAC" || a.Id=="PowerDC"){
                    await pai.editorAberto.AtualizarModo();
                    if(erro!=null)Avisar(erro);
                    return;
                }
                Pc.AtualizarPreferencias();
                Mostrar();
                view.ScrollToVerticalOffset(pos);
                if(erro!=null)Avisar(erro);
                else Texto("Hint",a.Nome+"   ·   "+L("Valor conferido","Verified")+"   ·   "+a.Reinicio);
            }

            readonly Dictionary<DiscoPc,ContentControl> secundarios=new Dictionary<DiscoPc,ContentControl>();
            internal void AtualizarDiscos()
            {
                foreach(var par in secundarios)par.Value.Content=DetalheDisco(par.Key);
            }
            void MostrarDiscos(Equipamento pc)
            {
                Texto("Status",L("Somente leitura   ·   ","Read only   ·   ")+pc.Discos.Length+L(" discos"," drives"));
                Texto("Help",L("F5 atualiza os discos. A vida estimada indica a resistência de gravação restante.",
                    "F5 refreshes drives. Estimated life measures remaining write endurance."));
                Texto("Hint",L("smartctl 7.5 integrado   ·   Consulta SMART sob demanda","Built-in smartctl 7.5   ·   SMART checks on demand"));
                var s=pc.Saude;
                Grupo(L("Unidade do Windows","Windows drive")+"    ·    "+pc.Modelo);
                var g=Linha(1,1.35,0,0);
                Em(g,0,Rotulo("Windows  ·  "+s.Estado(),true));
                Em(g,1,Rotulo(s.Resumo(),true,s.Alerta || s.LeituraParcial?"#905300":"#007F9E"));
                var smart=Acao(L("Consultar smartctl","Run smartctl"));
                var outro=Acao(L("Outro EXE…","Other EXE…"));
                smart.Foreground=Tinta("#1347AA");
                smart.IsEnabled=outro.IsEnabled=pc.SmartDisponivel;
                smart.ToolTip=pc.SmartDisponivel?L("Cópia integrada · somente leitura","Bundled copy · read only")+"   /dev/pd"+pc.DiscoWindows:
                    L("Unidade física não confirmada.","Physical drive not confirmed.");
                outro.ToolTip=L("Escolher uma cópia externa de smartctl.exe","Select an external copy of smartctl.exe");
                smart.Click+=async delegate{await LerSmart(pc,false);};
                outro.Click+=async delegate{await LerSmart(pc,true);};
                Em(g,2,smart);Em(g,3,outro);
                string ausente=L("Sem leitura","Unavailable");
                var linha=Linha(1,1,1);
                Em(linha,0,Rotulo(L("Desgaste   ·   ","Wear   ·   ")+(s.DesgastePct.HasValue?s.DesgastePct+"%":ausente)));
                Em(linha,1,Rotulo(L("Uso   ·   ","Power-on time   ·   ")+(s.Horas.HasValue?s.Horas+" h":ausente)));
                Em(linha,2,Rotulo((s.Fonte??"Windows")+(s.AvisoNvme.HasValue?"   ·   NVMe 0x"+s.AvisoNvme.Value.ToString("X2"):"")));
                secundarios.Clear();
                foreach(var disco in pc.Discos.Where(x=>!x.Windows)){
                    var secundario=Linha(1,1.4);
                    Em(secundario,0,Rotulo(disco.Linha1(),true));
                    var detalhe=new ContentControl{Content=DetalheDisco(disco),HorizontalContentAlignment=HorizontalAlignment.Stretch};
                    secundarios.Add(disco,detalhe);
                    Em(secundario,1,detalhe);
                }
                pai.ComplementarSata(pc);
            }
            void MostrarSensores(Equipamento pc)
            {
                Texto("Help",L("Atualização automática a cada 2 s. Passe o mouse sobre a leitura para ver a origem.",
                    "Automatic refresh every 2 s. Hover over a reading to see the source."));
                painelHwi=new StackPanel();
                corpo.Children.Add(painelHwi);
                DesenharHwi(pc);
                DesenharLocais(pc);
            }
            internal void DesenharLocais(Equipamento pc)
            {
                ContarSensores(pc);
                Texto("Hint","LibreHardwareMonitor 0.9.6 "+(pc.MonitorIntegrado?L("integrado","built in"):L("indisponível","unavailable"))+
                    "    ·    PawnIO "+pc.Pawn());
                // Manter a rolagem e a seção HWiNFO enquanto atualizamos apenas os sensores locais.
                if(corpo.Children.Count>1)corpo.Children.RemoveRange(1,corpo.Children.Count-1);
                bool locais=pc.Sensores.Any(x=>x.Origem!="HWiNFO");
                if(!locais && pc.AmostraLocal==null)return;
                DateTimeOffset hora;
                string quando=DateTimeOffset.TryParse(pc.AmostraLocal,out hora)?"   ·   "+hora.ToLocalTime().ToString("HH:mm:ss"):"";
                Grupo((locais?L("Sensores locais","Local sensors"):L("Nenhuma leitura local disponível","No local readings available"))+quando);
                var equipamentos=pc.Sensores.Where(x=>x.Grupo!="ACPI" && x.Origem!="HWiNFO").GroupBy(x=>new{
                    Nome=x.Nome.Split(new[]{"  ·  "},StringSplitOptions.None)[0],x.Origem,x.Grupo});
                foreach(var equipamento in equipamentos){
                    var grade=Linha(1,2.5);
                    var nome=Rotulo(equipamento.Key.Nome,true);
                    nome.ToolTip=equipamento.Key.Origem;
                    Em(grade,0,nome);
                    var itens=new WrapPanel();
                    foreach(var sensor in equipamento.OrderBy(x=>x.Unidade=="RPM").ThenBy(x=>x.Nome)){
                        string rotulo=sensor.Nome.Substring(equipamento.Key.Nome.Length).Trim(' ','·');
                        if(rotulo.StartsWith("GPU "))rotulo=rotulo.Substring(4);
                        if(!Visual.EN && sensor.Grupo!=null && sensor.Grupo.StartsWith("Gpu")){
                            if(rotulo=="Core")rotulo="Núcleo";
                            if(rotulo=="Memory Junction")rotulo="Memória";
                        }
                        var valor=Rotulo((rotulo==""?"":rotulo+" · ")+sensor.Leitura(),true,"#007F9E");
                        valor.Margin=new Thickness(0,2,17,2);
                        valor.ToolTip=sensor.Origem=="NVML" && sensor.Unidade!="°C"?
                            L("NVML · alvo solicitado pelo driver","NVML · driver target"):sensor.Origem;
                        itens.Children.Add(valor);
                    }
                    Em(grade,1,itens);
                }
                var zonas=pc.Sensores.Where(x=>x.Grupo=="ACPI").ToArray();
                if(zonas.Length>0){
                    var linhaAcpi=Linha(1,2.5);
                    Em(linhaAcpi,0,Rotulo(L("Zonas do firmware","Firmware zones"),true));
                    Em(linhaAcpi,1,Rotulo(string.Join("     ",zonas.Select(x=>x.Nome+"  "+x.Leitura()))+
                        L("    ·    ACPI não identifica o componente.","    ·    ACPI does not identify the component.")));
                }
            }

            async Task LerSmart(Equipamento pc,bool externo)
            {
                if(ocupado || pai.ocupado || pc!=Pc.Equipamento || !pc.SmartDisponivel)return;
                string arquivo=null;
                if(externo){
                    var seletor=new OpenFileDialog{Filter="smartctl.exe|smartctl.exe",FileName="smartctl.exe",CheckFileExists=true,Multiselect=false};
                    string pasta=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"smartmontools","bin");
                    if(Directory.Exists(pasta))seletor.InitialDirectory=pasta;
                    if(seletor.ShowDialog(Tela)!=true)return;
                    arquivo=seletor.FileName;
                    if(!Confirmar(L("Execute somente uma cópia confiável. O programa usará as permissões atuais do WatchBits.",
                                "Run only a trusted copy. It will use WatchBits' current privileges.")+"\n\n"+arquivo+
                                " -j -a /dev/pd"+pc.DiscoWindows+"\n"+pc.Modelo+"\n\n"+
                                L("F5 volta à leitura nativa.","F5 returns to native readings."),"smartmontools"))return;
                }
                Texto("Hint",L("Consultando o disco com smartctl…","Reading the drive with smartctl…"));
                Disponivel(false);
                pai.mudando=true;
                pai.Habilitar();
                try{
                    var resultado=await SaudeUnidade.LerSmartAsync(()=>externo?SaudeUnidade.ConsultarSmart(pc,arquivo):SaudeUnidade.ConsultarIntegrado(pc));
                    if(pc==Pc.Equipamento){
                        pc.AtualizarSaude(resultado);
                        pai.DadosPc(Pc);
                        Mostrar();
                        Texto("Hint",L("Consulta concluída. F5 retorna à leitura nativa.","Query complete. F5 returns to native readings.")+
                            "    ·    "+resultado.Fonte+"    ·    "+DateTime.Now.ToString("HH:mm:ss"));
                    }
                }catch(Exception ex){
                    Texto("Hint",L("A última leitura foi preservada.","Previous readings preserved."));
                    Avisar(ex.Message);
                }
                finally{pai.mudando=false;Disponivel(true);}
            }

            void Hardware()
            {
                Texto("Help",L("Diagnóstico de leitura. O link PCIe pode variar com a carga. Uma janela BAR grande é um indício e não confirma ReBAR por jogo.",
                    "Read-only diagnostics. PCIe links may vary under load. A large BAR suggests ReBAR but cannot confirm per-game use."));
                var pc=Pc.Equipamento;
                Texto("Status",L("Somente leitura","Read only"));
                Grupo(Pc.Processador);
                Dado(L("Placa-mãe e BIOS","Motherboard and BIOS"),pc.MarcaPlaca+"  "+Visual.T(pc.PlacaMae),Visual.T(pc.Bios));
                Dado(L("Memória RAM","Memory"),pc.ResumoRam(),pc.DetalhesRam());
                Dado("Secure Boot",Visual.T(pc.SecureBoot),"TPM   ·   "+Visual.T(pc.Tpm));
                Dado(L("Topologia de cache","Cache topology"),Hardware30.Topologia(Pc.Processador,pc.CacheL3MiB),
                    L("Grupos de cache L3 informados pelo Windows. Não identificam o CCD de cada thread.",
                      "L3 groups reported by Windows. They do not identify the CCD used by each thread."));
                if((Pc.Processador??"").IndexOf("X3D",StringComparison.OrdinalIgnoreCase)>=0)
                    Dado("AMD X3D",L("Estacionamento preservado","Parking preserved"),
                        L("O editor protege as políticas de estacionamento e agendamento.","The editor preserves parking and scheduling policies."));
                if(pc.DriversVideo.Length==0)Grupo(string.Join("   ·   ",pc.Placas.Select(Visual.T)));
                foreach(var d in pc.DriversVideo){
                    var h=d.Hardware??new DiagnosticoGpu();
                    Grupo(d.Placa+"   ·   "+d.Resumo());
                    Dado("Driver",d.Detalhes(),string.Join("  ·  ",pc.Telas));
                    Dado(L("PCIe negociado","Negotiated PCIe"),DiagnosticoGpu.Link(h.GeracaoAtual,h.LarguraAtual),
                        L("Máximo informado pela placa · ","Reported device maximum · ")+DiagnosticoGpu.Link(h.GeracaoMaxima,h.LarguraMaxima));
                    Dado("Resizable BAR",h.Rebar(),L("Maior faixa de memória mapeada do dispositivo.","Largest device memory mapping."));
                    Dado("HAGS",h.Hags(),L("Estado do driver em uso · WDDM","Running driver state · WDDM"));
                }
                Grupo("Windows  ·  UEFI");
                if(Pc.EnergiaCpu!=null)foreach(var l in Pc.EnergiaCpu.DetalhesWindows(pc,Pc.Fabricante)){
                    Dado(l[0],l[1],l[2]);
                }
                Texto("Hint",L("F5 atualiza os dados. A presença da tabela HPET não comprova uso pelo Windows.",
                    "F5 refreshes data. Presence of the HPET table does not establish Windows use."));
            }
        }
    }
}
