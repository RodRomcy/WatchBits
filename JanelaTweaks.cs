using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        JanelaTweaks tweaks;

        sealed class JanelaTweaks
        {
            readonly FrameworkElement raiz;
            Window Tela { get{return pai.Tela;} }
            internal bool Automatico {get{return troca.Rodando;}}
            readonly Painel pai;
            readonly StackPanel corpo;
            readonly ComboBox planos;
            readonly TrocaApps troca=new TrocaApps();
            readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
            readonly List<PlanoLido> destinos=new List<PlanoLido>();
            bool ocupado;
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

            internal JanelaTweaks(Painel principal)
            {
                pai=principal;
                using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowsTweaks.xaml"))raiz=(FrameworkElement)XamlReader.Load(s);
                pai.Obter<ContentControl>("CorpoTweaks").Content=raiz;
                corpo=Item<StackPanel>("Body");
                planos=Item<ComboBox>("AppPlan");
                B("Licenses").Click+=delegate{
                    var destino=new SaveFileDialog{FileName="WatchBits-3.2-Licenses.zip",Filter="ZIP|*.zip",
                        OverwritePrompt=false,Title=L("Salvar licenças e fontes em um novo ZIP","Save licenses and sources to a new ZIP")};
                    if(destino.ShowDialog(Tela)!=true)return;
                    try{Ferramentas.Licencas(destino.FileName);}
                    catch(Exception ex){Avisar(ex.Message);}
                };
                B("Native").Click+=delegate{pai.Abrir("ms-settings:powersleep");};
                B("SelectApp").Click+=delegate{Adicionar();};
                B("StartStop").Click+=delegate{IniciarParar();};
                foreach(string id in new[]{"Settings","Apps","Sensors","Devices"})Aba(id).Checked+=delegate{Mostrar();};
                timer.Tick+=delegate{Observar();};
                Tela.Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){
                    if(ocupado){e.Cancel=true;return;}
                    if(troca.Rodando)Parar();
                };
                Tela.Closed+=delegate{timer.Stop();};
            }

            internal bool EmSensores { get{return Aba("Sensors").IsChecked==true;} }
            internal void Disco()
            {
                Aba("Sensors").IsChecked=true;
                Item<ScrollViewer>("View").ScrollToTop();
            }
            void Disponivel(bool livre)
            {
                ocupado=!livre;
                B("Native").IsEnabled=livre && !troca.Rodando;
                Item<Grid>("AppBar").IsEnabled=livre;
                corpo.IsEnabled=livre;
                pai.Habilitar();
                pai.Rodape();
            }

            void Estado()
            {
                var r=Pc.EnergiaCpu;
                string nome=troca.Rodando?troca.Atual.Nome:Pc.Equipamento.Plano;
                string status=troca.Rodando?L("Automático   ·   ","Automatic   ·   ")+NomePlano(nome):
                    NomePlano(nome)+"   ·   "+L("Efetivo · ","Effective · ")+(r==null?"—":r.Modo());
                Texto("Status",status);
                Item<TextBlock>("Status").ToolTip=status;
            }
            internal void Mostrar()
            {
                corpo.Children.Clear();
                Item<ScrollViewer>("View").ScrollToTop();
                B("Native").Content=L("Energia do Windows   ↗","Windows power   ↗");
                Aba("Settings").Content=L("Ajustes","Settings");
                Aba("Sensors").Content=L("Sensores","Sensors");
                bool sensores=EmSensores;
                B("Licenses").Visibility=sensores?Visibility.Visible:Visibility.Collapsed;
                B("Licenses").Content=L("Licenças…","Licenses…");
                B("Native").Visibility=sensores || Aba("Devices").IsChecked==true?Visibility.Collapsed:Visibility.Visible;
                Aba("Apps").Content=L("Planos por aplicativo","App power plans");
                B("SelectApp").Content=L("Adicionar .exe…","Add .exe…");
                Estado();
                bool apps=Aba("Apps").IsChecked==true;
                Item<Grid>("AppBar").Visibility=apps?Visibility.Visible:Visibility.Collapsed;
                Texto("Hint",L("Backup por conta neste PC   ·   Restaure cada ajuste na mesma conta.",
                               "Local account backup   ·   Restore each setting from the same account."));
                if(sensores)MostrarSensores(Pc.Equipamento);
                else if(apps)Aplicativos();
                else if(Aba("Devices").IsChecked==true)Hardware();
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
            Grid Linha(params double[] colunas)
            {
                var g=new Grid{Margin=new Thickness(9,8,6,8)};
                foreach(var p in colunas)g.ColumnDefinitions.Add(new ColumnDefinition{Width=p==0?GridLength.Auto:new GridLength(p,GridUnitType.Star)});
                corpo.Children.Add(new Border{BorderBrush=Tinta("#E5EAF2"),BorderThickness=new Thickness(0,0,0,1),Child=g});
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
                Texto("Help",L("Cada ajuste requer confirmação. A coluna Atual mostra a preferência salva. O Windows pode aplicar outro modo efetivo.",
                               "Each change needs confirmation. Current shows the saved preference. Windows may apply a different effective mode."));
                var lista=AjusteWindows.Lista(Pc.Equipamento);
                foreach(var a in lista){
                    if(a.Id=="PowerAC")Grupo("Windows Power Mode");
                    if(a.Id=="GameMode")Grupo(L("Jogos e processamento","Gaming and processing"));
                    if(a.Id=="Edge")Grupo(L("Aplicativos e aparência","Apps and appearance"));
                    var g=Linha(1.55,1.1,1.12,0,0);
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
                if(ocupado || troca.Rodando)return;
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
                await pai.Atualizar();
                view.ScrollToVerticalOffset(pos);
                if(erro!=null)Avisar(erro);
                else Texto("Hint",a.Nome+"   ·   "+L("Valor conferido","Verified")+"   ·   "+a.Reinicio);
            }

            void MostrarSensores(Equipamento pc)
            {
                Texto("Help",L("F5 atualiza os sensores. A vida estimada indica a resistência de gravação restante. O smartctl faz uma leitura independente.",
                    "F5 refreshes the sensors. Estimated life measures remaining write endurance. smartctl provides a second reading."));
                string lhm=pc.MonitorIntegrado?L("integrado","built in"):L("indisponível","unavailable");
                string pawn=pc.PawnIO==true?L("detectado","detected"):pc.PawnIO==false?L("não detectado","not detected"):L("sem leitura","unknown");
                Texto("Hint","LibreHardwareMonitor 0.9.6 "+lhm+"    ·    PawnIO "+pawn+"    ·    smartctl 7.5 "+L("sob demanda","on demand"));
                Texto("Status",L("Somente leitura   ·   ","Read only   ·   ")+pc.Sensores.Length+L(" sensores"," sensors"));
                Item<TextBlock>("Status").ToolTip=Item<TextBlock>("Hint").Text;
                var s=pc.Saude;
                Grupo(L("Unidade do Windows","Windows drive")+"    ·    "+pc.Modelo);
                var g=Linha(1,1.35,0,0);
                Em(g,0,Rotulo("Windows  ·  "+s.Estado(),true));
                Em(g,1,Rotulo(s.Resumo(),true,s.Alerta?"#905300":"#007F9E"));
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
                Grupo(L("Temperaturas e ventoinhas","Temperatures and fans"));
                var equipamentos=pc.Sensores.Where(x=>x.Grupo!="ACPI").GroupBy(x=>new{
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
                        var valor=Rotulo(rotulo+" · "+sensor.Leitura(),true,"#007F9E");
                        valor.Margin=new Thickness(0,2,17,2);
                        valor.ToolTip=sensor.Origem=="NVML" && sensor.Unidade!="°C"?
                            L("NVML · alvo solicitado pelo driver","NVML · driver target"):sensor.Origem;
                        itens.Children.Add(valor);
                    }
                    Em(grade,1,itens);
                }
                bool cpu=pc.Sensores.Any(x=>x.Grupo=="Cpu" || (x.Grupo=="WMI" && x.Nome.IndexOf("cpu",StringComparison.OrdinalIgnoreCase)>=0));
                bool placa=pc.Sensores.Any(x=>x.Grupo=="Motherboard" || (x.Grupo=="WMI" && x.Nome.IndexOf("lpc",StringComparison.OrdinalIgnoreCase)>=0));
                if(!cpu || !placa){
                    var faltam=Linha(1,2.5);
                    Em(faltam,0,Rotulo(!cpu && !placa?L("CPU e placa-mãe","CPU and motherboard"):!cpu?"CPU":L("Placa-mãe","Motherboard"),true));
                    Em(faltam,1,Rotulo(pc.PawnIO==false?
                        L("Sem leitura. Estes sensores podem exigir o driver PawnIO. O WatchBits não instala drivers.",
                          "No reading. These sensors may require the PawnIO driver. WatchBits installs no drivers."):
                        L("Sem leitura compatível. Confira as permissões e o suporte da placa.",
                          "No compatible reading. Check permissions and board support.")));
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
                    var resultado=await Task.Run(()=>externo?SaudeUnidade.ConsultarSmart(pc,arquivo):SaudeUnidade.ConsultarIntegrado(pc));
                    if(pc==Pc.Equipamento){
                        pc.Saude=resultado;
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
                Grupo(Pc.Processador);
                Dado(L("Topologia de cache","Cache topology"),Hardware30.Topologia(Pc.Processador,pc.CacheL3MiB),
                    L("Grupos de cache L3 informados pelo Windows. Não identificam o CCD de cada thread.",
                      "L3 groups reported by Windows. They do not identify the CCD used by each thread."));
                if((Pc.Processador??"").IndexOf("X3D",StringComparison.OrdinalIgnoreCase)>=0)
                    Dado("AMD X3D",L("Estacionamento preservado","Parking preserved"),
                        L("O editor protege as políticas de estacionamento e agendamento.","The editor preserves parking and scheduling policies."));
                foreach(var d in pc.DriversVideo){
                    var h=d.Hardware??new DiagnosticoGpu();
                    Grupo(d.Placa+"   ·   "+d.Resumo());
                    Dado(L("PCIe negociado","Negotiated PCIe"),DiagnosticoGpu.Link(h.GeracaoAtual,h.LarguraAtual),
                        L("Máximo informado pela placa · ","Reported device maximum · ")+DiagnosticoGpu.Link(h.GeracaoMaxima,h.LarguraMaxima));
                    Dado("Resizable BAR",h.Rebar(),L("Maior faixa de memória mapeada do dispositivo.","Largest device memory mapping."));
                    Dado("HAGS",h.Hags(),L("Estado do driver em uso · WDDM","Running driver state · WDDM"));
                }
                Grupo("Windows  ·  UEFI");
                if(Pc.EnergiaCpu!=null)foreach(var l in Pc.EnergiaCpu.DetalhesWindows(pc,Pc.Fabricante)){
                    if(new[]{"HPET","WPBT","WriteCacheEnabled","disabledynamictick","useplatformtick","useplatformclock"}.Contains(l[3]) || l[3]=="")
                        Dado(l[0],l[1],l[2]);
                }
                Texto("Hint",L("F5 atualiza os dados. A presença da tabela HPET não comprova uso pelo Windows.",
                    "F5 refreshes data. Presence of the HPET table does not establish Windows use."));
            }
            void Aplicativos()
            {
                Texto("Help",L("Escolha um plano instalado e associe um .exe. Na tomada, o programa em primeiro plano determina o plano. Ao sair dele ou usar bateria, o plano inicial volta.",
                    "Choose an installed plan and add an .exe. On AC the foreground app selects the plan. Leaving it or running on battery restores the starting plan."));
                destinos.Clear();
                if(Pc.EnergiaCpu!=null && Pc.EnergiaCpu.Ativo!=null)destinos.AddRange(Pc.EnergiaCpu.Planos.Where(p=>p.Completo && p.Id!=Pc.EnergiaCpu.Ativo.Id));
                planos.ItemsSource=destinos.Select(p=>NomePlano(p.Nome)+" · "+p.Id.ToString().Substring(0,8)).ToArray();
                planos.SelectedIndex=destinos.Count==0?-1:0;
                planos.IsEnabled=B("SelectApp").IsEnabled=!troca.Rodando && destinos.Count>0;
                B("StartStop").Content=troca.Rodando?L("Parar e voltar","Stop and restore"):L("Iniciar sessão","Start session");
                B("StartStop").IsEnabled=troca.Rodando || (troca.Regras.Count>0 && Pc.EnergiaCpu!=null && Pc.EnergiaCpu.Ativo!=null && Pc.EnergiaCpu.Ativo.Completo);
                Grupo(L("Regras desta sessão","Session rules")+"   ·   "+troca.Regras.Count);
                if(troca.Regras.Count==0){
                    corpo.Children.Add(Rotulo(destinos.Count==0?L("Crie ou ative outro plano em Energia e CPU para começar.","Create or activate another plan under Power & CPU to begin."):
                        L("Você pode associar o executável de um jogo ao plano Gaming criado em Energia e CPU.","For example, link a game's executable to a Gaming plan created under Power & CPU.")));
                }
                foreach(var par in troca.Regras.ToArray()){
                    string caminho=par.Key;
                    var g=Linha(1.3,1,0);
                    var app=Rotulo(Path.GetFileName(caminho),true);
                    app.ToolTip=caminho;
                    Em(g,0,app);
                    Em(g,1,Rotulo(NomePlano(par.Value.Nome)+" · "+par.Value.Id.ToString().Substring(0,8)));
                    var remover=Acao(L("Remover","Remove"));
                    remover.IsEnabled=!troca.Rodando;
                    remover.Click+=delegate{troca.Regras.Remove(caminho);Mostrar();};
                    Em(g,2,remover);
                }
                Texto("Hint",troca.Rodando?L("Sessão ativa. Pode minimizar esta janela. Fechá-la encerra a sessão.","Session active. Minimize this window to continue. Closing it stops the session."):
                    L("Sem instalação. As regras duram até fechar esta janela. Nenhum aplicativo é iniciado.",
                      "No installation. Rules last until you close this window. No app is launched."));
            }
            void Adicionar()
            {
                if(planos.SelectedIndex<0 || troca.Rodando)return;
                var escolha=new OpenFileDialog{Filter=L("Aplicativo","Application")+" (*.exe)|*.exe",CheckFileExists=true,Multiselect=false};
                if(escolha.ShowDialog(Tela)!=true || !string.Equals(Path.GetExtension(escolha.FileName),".exe",StringComparison.OrdinalIgnoreCase))return;
                troca.Regras[escolha.FileName]=destinos[planos.SelectedIndex];
                Mostrar();
            }
            void IniciarParar()
            {
                if(troca.Rodando){Parar();return;}
                if(!Confirmar(L("Ativar as regras listadas enquanto esta janela estiver aberta? O plano de retorno será ",
                    "Use the listed rules while this window is open? The return plan will be ")+NomePlano(Pc.Equipamento.Plano)+".",
                    L("Troca automática","Automatic switching")))return;
                try{
                    troca.Iniciar(Pc.EnergiaCpu.Ativo);
                    Disponivel(true);
                    Aba("Settings").IsEnabled=false;
                    timer.Start();Mostrar();
                }catch(Exception ex){Avisar(ex.Message);}
            }
            void Observar()
            {
                try{
                    bool ac=System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Online;
                    if(troca.Observar(TrocaApps.PrimeiroPlano(),ac)){
                        Estado();
                        pai.Texto("Plano").Text=NomePlano(troca.Atual.Nome);
                    }
                }catch(Exception ex){Parar();Avisar(ex.Message);}
            }
            void Parar()
            {
                timer.Stop();
                try{troca.Parar();}
                catch(Exception ex){Avisar(ex.Message+"\n"+L("Confira o plano de retorno · ","Check return plan · ")+troca.Inicial.Nome);}
                try{
                    var atual=Energia.PlanoAtivo();
                    var p=Pc.EnergiaCpu.Planos.FirstOrDefault(x=>x.Id==atual);
                    if(p==null || Pc.EnergiaCpu.Ativo.Id!=atual){
                        Pc.EnergiaCpu=Energia.LerAsync(Task.FromResult(Pc.Equipamento)).GetAwaiter().GetResult();
                        Pc.Equipamento.Plano=Pc.EnergiaCpu.Ativo==null?"Sem dados":Pc.EnergiaCpu.Ativo.Nome;
                    }
                }catch{Texto("Hint",L("Atualize os dados com F5.","Refresh with F5."));}
                Aba("Settings").IsEnabled=true;
                Disponivel(true);
                pai.Exibir(Pc);
                pai.Rodape();
            }
        }
    }
}
