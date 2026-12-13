using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        sealed partial class PainelEnergia
        {
            EdicaoPlano edicao;
            PlanoLido anterior;
            string notaRetorno;
            bool aplicando,manual;
            int intervalosInvalidos;
            ComboBox perfis,instalados,bases;

            void ConfigurarEditor(Painel principal)
            {
                Aba("Profiles").Content=L("Perfis e ajustes","Profiles & tweaks");
                perfis=Item<ComboBox>("Preset");
                bases=Item<ComboBox>("BasePlan");
                bases.SelectionChanged+=delegate{
                    if(montando || edicao==null || bases.SelectedIndex<0 || edicao.Bases[bases.SelectedIndex]==edicao.Base)return;
                    if(!DescartarEdicao()){bases.SelectedIndex=Array.IndexOf(edicao.Bases,edicao.Base);return;}
                    manual=false;
                    edicao.EscolherBase(edicao.Bases[bases.SelectedIndex]);
                    perfis.SelectedIndex=edicao.Perfil;
                    Mostrar();
                };
                instalados=Item<ComboBox>("Installed");
                perfis.SelectionChanged+=delegate{
                    if(montando || edicao==null || perfis.SelectedIndex<0 || perfis.SelectedIndex==edicao.Perfil)return;
                    if(!DescartarEdicao()){
                        perfis.SelectedIndex=edicao.Perfil;
                        return;
                    }
                    manual=false;
                    edicao.Carregar(perfis.SelectedIndex);
                    bases.SelectedIndex=Array.IndexOf(edicao.Bases,edicao.Base);
                    Mostrar();
                };
                instalados.SelectionChanged+=delegate{if(!montando)AtualizarBotoes();};
                Botao("ResetEdit").Content=L("Recomeçar","Reset draft");
                Botao("ResetEdit").Click+=delegate{
                    if(!DescartarEdicao())return;
                    manual=false;
                    edicao.Carregar(0);perfis.SelectedIndex=0;
                    Mostrar();
                };
                Botao("ReviewEdit").Click+=async delegate{await Rever(null,false);};
                Botao("ActivatePlan").Content=L("Ativar…","Activate…");
                Botao("ActivatePlan").Click+=async delegate{
                    if(instalados.SelectedIndex>=0)await Rever(dados.Planos[instalados.SelectedIndex+1],false);
                };
                Botao("RestorePlan").Content=L("Restaurar…","Restore…");
                Botao("RestorePlan").Click+=async delegate{if(anterior!=null)await Rever(anterior,true);};
                Botao("Backups").Content=L("Backups   ↗","Backups   ↗");
                Botao("Backups").Click+=delegate{
                    if(Directory.Exists(CopiaPlano.Pasta))principal.Abrir(CopiaPlano.Pasta);
                    else Aviso(L("Os backups aparecerão aqui após a primeira troca.","Backups will appear here after the first switch."));
                };
                janela.Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){
                    if(aplicando || !DescartarEdicao())e.Cancel=true;
                };
                janela.KeyDown+=delegate(object s,KeyEventArgs e){
                    if(e.Key==Key.Escape && !e.Handled){e.Handled=true;janela.Close();}
                };
            }

            bool DescartarEdicao()
            {
                return !manual || edicao==null || edicao.Mudancas.Count==0 ||
                    MessageBox.Show(janela,L("Descartar as alterações manuais ainda não aplicadas?","Discard your unapplied manual changes?"),
                    "WatchBits",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
            }

            void Aviso(string texto)
            {
                MessageBox.Show(janela,texto,"WatchBits",MessageBoxButton.OK,MessageBoxImage.Information);
            }

            void PrepararEditor()
            {
                manual=false;
                anterior=null;
                notaRetorno=L("Sem plano anterior registrado para esta conta.","No previous plan recorded for this account.");
                edicao=new EdicaoPlano(dados,pc.Fabricante,pc.Processador,Energia.Opcoes);
                bases.ItemsSource=edicao.Bases.Select(p=>Nome(p)+"  ·  "+Id(p)+(p.Id==dados.Ativo.Id?L("  (ativo)","  (active)"):"")).ToArray();
                bases.SelectedIndex=Array.IndexOf(edicao.Bases,edicao.Base);
                perfis.ItemsSource=edicao.Perfis;
                perfis.SelectedIndex=0;
                instalados.ItemsSource=dados.Planos.Skip(1).Select(p=>Nome(p)+"   ·   "+Id(p)).ToArray();
                instalados.SelectedIndex=instalados.Items.Count>0?0:-1;
                if(dados.Ativo!=null)try{
                    var retorno=CopiaPlano.Anterior(dados.Ativo.Id);
                    if(retorno!=null){
                        anterior=dados.Planos.FirstOrDefault(retorno.Corresponde);
                        notaRetorno=anterior==null?
                            L("O plano anterior está ausente ou mudou. Verifique os backups.","Previous plan missing or changed. Check backups."):
                            L("Restaurar ativa ","Restore switches to ")+Nome(anterior)+" · "+Id(anterior)+".";
                    }
                }catch(Exception ex){notaRetorno=L("Backup indisponível. ","Backup unavailable. ")+ex.Message;}
                AtualizarBotoes();
            }

            void HabilitarEditor(bool livre)
            {
                atualizar.IsEnabled=livre;
                Item<Grid>("AppBar").IsEnabled=livre;
                Item<Grid>("EditBar").IsEnabled=livre && !Sessao.Rodando;
                Item<Grid>("PlanBar").IsEnabled=livre && !Sessao.Rodando;
                Aba("Profiles").IsEnabled=!Sessao.Rodando;
                linhas.IsEnabled=livre;
                Botao("Power").IsEnabled=livre && !Sessao.Rodando;
                Botao("Done").IsEnabled=!aplicando;
                if(livre)AtualizarBotoes();
            }

            void AtualizarBotoes()
            {
                if(edicao==null)return;
                bool completo=dados.Ativo!=null && dados.Ativo.Completo;
                bool editavel=completo && edicao.Campos.Count>0;
                perfis.IsEnabled=editavel;
                bases.IsEnabled=editavel;
                Botao("ResetEdit").IsEnabled=editavel;
                Botao("ActivatePlan").IsEnabled=completo && instalados.SelectedIndex>=0 && dados.Planos[instalados.SelectedIndex+1].Completo;
                Botao("RestorePlan").IsEnabled=completo && anterior!=null;
                Botao("ReviewEdit").Content=L("Revisar","Review")+"  ("+edicao.Mudancas.Count+")   →";
                string erro=edicao.Validar();
                if(intervalosInvalidos>0)erro=L("Confira o intervalo de desempenho em milissegundos.","Check the performance interval in milliseconds.");
                Botao("ReviewEdit").IsEnabled=editavel && edicao.Mudancas.Count>0 && erro=="" && !Sessao.Rodando;
                if(Aba("Profiles").IsChecked!=true)return;
                info.Foreground=Tinta(erro==""?"#52657B":"#905300");
                if(!completo)info.Text=L("Leitura incompleta. Atualize com F5 antes de editar.","Incomplete reading. Press F5 before editing.");
                else if(!editavel)info.Text=L("Nenhum ajuste compatível disponível.","No compatible settings available.");
                else if(erro!="")info.Text=erro;
                else{
                    info.Text=(edicao.TemBalanced?"":L("Balanced indisponível. Confira a base. ","Balanced unavailable. Check the base. "))+
                        L("A base e o perfil valem para tomada. A bateria conserva o plano ativo até edição manual. A revisão inclui valores ocultos.",
                          "Base and preset apply to AC. Battery keeps active values until edited. Review includes hidden settings.");
                    bases.ToolTip=Nome(edicao.Base)+"  ·  "+edicao.Base.Id;
                    perfis.ToolTip=edicao.Perfis[edicao.Perfil];
                    if(edicao.X3D)info.Text+=L(" X3D mantém o estacionamento e o agendamento originais."," X3D keeps original parking and scheduling.");
                    if(edicao.Perfil!=0 && edicao.Mudancas.Count==0)info.Text+=L(" Já corresponde ao plano ativo."," Already matches the active plan.");
                }
            }

            FrameworkElement Intervalo(ParametroEnergia k,bool dc,uint atual,string titulo)
            {
                var opcoes=edicao.Campos[k];
                var faixa=opcoes.First()+"–"+opcoes.Last()+" ms";
                var caixa=new StackPanel{Margin=new Thickness(0,0,10,0)};
                var linha=new DockPanel();
                var unidade=new TextBlock{Text="ms",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(7,0,5,0),Foreground=Tinta("#52657B")};
                DockPanel.SetDock(unidade,Dock.Right);
                linha.Children.Add(unidade);
                var entrada=new TextBox{Text=edicao.Valor(k,dc).ToString(),MinHeight=28,Padding=new Thickness(7,3,5,3),
                    VerticalContentAlignment=VerticalAlignment.Center,Background=Tinta("#FFFFFF"),CaretBrush=Tinta("#162439"),
                    ToolTip=faixa+"   ·   "+L("Atual","Current")+" "+k.Valor(atual)};
                System.Windows.Automation.AutomationProperties.SetName(entrada,titulo+(dc?L(" bateria"," battery"):L(" tomada"," AC"))+" (ms)");
                linha.Children.Add(entrada);
                caixa.Children.Add(linha);
                var aviso=new TextBlock{FontSize=11.5,Margin=new Thickness(1,2,0,0)};
                caixa.Children.Add(aviso);
                bool invalido=false;
                Action pintar=delegate{
                    bool mudou=edicao.Valor(k,dc)!=atual;
                    entrada.BorderBrush=Tinta(invalido?"#B12532":"#CAD5E3");
                    entrada.Foreground=Tinta(mudou?"#007F9E":"#243B58");
                    aviso.Foreground=Tinta(invalido?"#B12532":"#007F9E");
                    aviso.Text=invalido?faixa:L("Atual","Current")+"   "+k.Valor(atual);
                    aviso.Visibility=invalido || mudou?Visibility.Visible:Visibility.Collapsed;
                };
                pintar();
                entrada.TextChanged+=delegate{
                    uint valor;
                    bool ok=uint.TryParse(entrada.Text.Trim(),System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture,out valor) && Array.BinarySearch(opcoes,valor)>=0;
                    bool novoInvalido=!ok;
                    if(invalido!=novoInvalido)intervalosInvalidos+=novoInvalido?1:-1;
                    invalido=novoInvalido;
                    if(ok){edicao.Escolher(k,dc,valor);manual=true;}
                    pintar();
                    AtualizarBotoes();
                };
                return caixa;
            }

            void Editor()
            {
                intervalosInvalidos=0;
                Cabecalho(L("Ajuste  ·  rascunho","Setting  ·  draft"),L("Tomada","Plugged in"),L("Bateria","Battery"));
                foreach(var campo in dados.Chaves.Where(k=>edicao.Campos.ContainsKey(k))){
                    var grid=Colunas(campo.Titulo(dados.Classes,pc.Fabricante),"","",false,false);
                    grid.Children.RemoveRange(1,2);
                    var titulo=(TextBlock)grid.Children[0];
                    titulo.ToolTip=campo.Alias+"\n"+campo.Nome;
                    for(int col=1;col<=2;col++){
                        var k=campo;
                        bool dc=col==2;
                        uint[] opcoes=edicao.Campos[k];
                        uint atual=dados.Ativo.Valor(k.Chave,dc).Value;
                        if(k.Formato=="ms"){
                            var intervalo=Intervalo(k,dc,atual,titulo.Text);
                            Grid.SetColumn(intervalo,col);
                            grid.Children.Add(intervalo);
                            continue;
                        }
                        string prefixo=L("Atual","Current")+"   "+k.Valor(atual);
                        var seletor=new ComboBox{ItemsSource=opcoes.Select(n=>k.Valor(n)).ToArray(),
                            SelectedIndex=Array.IndexOf(opcoes,edicao.Valor(k,dc)),MinHeight=28,MaxDropDownHeight=240,
                            Margin=new Thickness(0,0,10,0),FontSize=13,ToolTip=prefixo};
                        System.Windows.Automation.AutomationProperties.SetName(seletor,titulo.Text+(dc?L(" bateria"," battery"):L(" tomada"," AC")));
                        var etiqueta=new TextBlock{Text=prefixo,FontSize=11.5,Foreground=Tinta("#007F9E"),Margin=new Thickness(1,2,0,0)};
                        var caixa=new StackPanel();
                        caixa.Children.Add(seletor);caixa.Children.Add(etiqueta);
                        Action marcar=delegate{
                            bool mudou=edicao.Valor(k,dc)!=atual;
                            etiqueta.Visibility=mudou?Visibility.Visible:Visibility.Collapsed;
                            seletor.FontWeight=mudou?FontWeights.SemiBold:FontWeights.Normal;
                            seletor.Foreground=Tinta(mudou?"#007F9E":"#243B58");
                        };
                        marcar();
                        seletor.SelectionChanged+=delegate{
                            if(seletor.SelectedIndex<0 || ocupado || montando)return;
                            edicao.Escolher(k,dc,opcoes[seletor.SelectedIndex]);
                            manual=true;
                            marcar();
                            AtualizarBotoes();
                        };
                        seletor.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){
                            if(!seletor.IsDropDownOpen){
                                e.Handled=true;
                                var scroll=Item<ScrollViewer>("Scroll");
                                scroll.ScrollToVerticalOffset(scroll.VerticalOffset-e.Delta/2.0);
                            }
                        };
                        Grid.SetColumn(caixa,col);
                        grid.Children.Add(caixa);
                    }
                    linhas.Children.Add(new Border{Child=grid,BorderBrush=Tinta("#E5EAF2"),BorderThickness=new Thickness(0,0,0,1)});
                }
                AtualizarBotoes();
            }

            Window Previa(PlanoLido destino,bool novo,bool retorno,bool igual)
            {
                string titulo=novo?L("Criar e ativar cópia","Create and activate copy"):
                    retorno?L("Restaurar plano anterior","Restore previous plan"):L("Ativar plano existente","Activate existing plan");
                var area=SystemParameters.WorkArea;
                var caixa=new Window{Owner=janela,Icon=janela.Icon,Title="WatchBits   ·   "+titulo,
                    Width=Math.Min(830,area.Width-24),Height=Math.Min(630,area.Height-24),
                    WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Tinta("#F4F6FA"),
                    Foreground=Tinta("#162439"),FontFamily=janela.FontFamily,FontSize=14,UseLayoutRounding=true};
                Visual.Recursos(caixa);
                caixa.SourceInitialized+=delegate{Visual.Barra(caixa);};
                caixa.Resources[typeof(ScrollBar)]=janela.FindResource(typeof(ScrollBar));
                var raiz=new DockPanel{Margin=new Thickness(18)};
                caixa.Content=raiz;
                var botoes=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
                DockPanel.SetDock(botoes,Dock.Bottom);
                raiz.Children.Add(botoes);
                var cancelar=new Button{Style=(Style)janela.FindResource("Compacto"),IsCancel=true,Content=L("Cancelar","Cancel")};
                var sim=new Button{Style=cancelar.Style,Content=titulo,Margin=new Thickness(10,0,0,0),Background=Tinta("#007F9E"),Foreground=Tinta("#F4F6FA")};
                sim.Click+=delegate{caixa.DialogResult=true;};
                botoes.Children.Add(cancelar);botoes.Children.Add(sim);
                var topo=new StackPanel();
                DockPanel.SetDock(topo,Dock.Top);
                raiz.Children.Add(topo);
                var ativo=dados.Ativo;
                topo.Children.Add(new TextBlock{Text=Nome(ativo)+"   →   "+Nome(destino),TextWrapping=TextWrapping.Wrap,FontSize=19,FontWeight=FontWeights.SemiBold});
                string mensagem=novo || igual?L("Base de tomada · ","AC base · ")+Nome(edicao.Base)+" ["+Id(edicao.Base)+"]. ":"";
                if(igual)mensagem+=L("Já existe uma cópia equivalente. O plano existente será ativado. ","A matching plan exists. It will be activated. ");
                mensagem+=novo?L("O plano original será preservado. ","The original plan will be kept. "):
                    L("Destino ","Target ")+destino.Id+". ";
                mensagem+=L("Backup local ","Local backup ")+(Sistema.Admin?"JSON + .pow":"JSON")+
                    L(". O consumo e a temperatura podem mudar. Para desfazer, abra Planos.",". Power use and temperature may change. To switch back, open Plans.");
                topo.Children.Add(new TextBlock{Text=mensagem,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,9,0,12),Foreground=Tinta("#52657B")});
                var itens=new StackPanel();
                int n=0;
                foreach(var k in dados.Chaves){
                    foreach(bool dc in new[]{false,true}){
                        var a=ativo.Valor(k.Chave,dc);
                        var b=destino.Valor(k.Chave,dc);
                        if(a==b)continue;
                        n++;
                        var linha=Colunas(k.Titulo(dados.Classes,pc.Fabricante)+(dc?L(" · Bateria"," · Battery"):L(" · Tomada"," · AC")),k.Valor(a),k.Valor(b),false,true);
                        itens.Children.Add(new Border{Child=linha,BorderBrush=Tinta("#E5EAF2"),BorderThickness=new Thickness(0,0,0,1)});
                    }
                }
                topo.Children.Add(new Border{Background=Tinta("#E3EDFF"),Child=Colunas(L("Alterações","Changes")+"  ("+n+")",L("Atual","Current"),L("Após a troca","After switch"),true,false)});
                if(n==0)itens.Children.Add(new TextBlock{Text=L("Os valores coincidem. Só muda o plano selecionado.","Settings match. Only the selected plan changes."),Margin=new Thickness(10)});
                raiz.Children.Add(new ScrollViewer{Content=itens,VerticalScrollBarVisibility=ScrollBarVisibility.Visible,Background=Tinta("#FFFFFF")});
                return caixa;
            }

            async Task Rever(PlanoLido plano,bool retorno)
            {
                if(ocupado || Sessao.Rodando || dados.Ativo==null)return;
                try{
                    bool igual=false;
                    if(plano==null){
                        var proposta=edicao.Proposta();
                        plano=dados.Planos.FirstOrDefault(p=>p.MesmoConteudo(proposta));
                        igual=plano!=null;
                        if(!igual)plano=proposta;
                    }else if(!DescartarEdicao())return;
                    bool novo=plano.Id==Guid.Empty;
                    if(Previa(plano,novo,retorno,igual).ShowDialog()!=true)return;
                    aplicando=ocupado=true;
                    HabilitarEditor(false);
                    Escrever("Footer",L("Verificando os planos e salvando o backup…","Checking plans and saving backup…"));
                    string backup=null,erro=null;
                    try{
                        var original=dados.Ativo;
                        var pedido=novo?edicao:null;
                        backup=await Task.Run(()=>new OperacaoPlano().Executar(original,plano,pedido,retorno));
                    }catch(Exception ex){
                        erro=ex.Message;
                        var w=ex as System.ComponentModel.Win32Exception;
                        if(w!=null && (w.NativeErrorCode==5 || w.NativeErrorCode==1314))
                            erro+="\n"+L("Use Abrir como administrador no painel principal e revise a operação novamente.",
                                         "Use Run as administrator in the main dashboard and review again.");
                    }finally{
                        aplicando=ocupado=manual=false;
                        HabilitarEditor(true);
                    }
                    await Atualizar();
                    if(!janela.IsVisible)return;
                    if(erro!=null)Aviso(L("Não foi possível concluir a troca. ","Could not complete the switch. ")+erro);
                    else{
                        Aba("Plans").IsChecked=true;
                        Aviso(L("Plano ativado e conferido. Backup em ","Plan activated and verified. Backup at ")+"\n"+backup);
                    }
                }catch(Exception ex){Aviso(ex.Message);}
            }
        }
    }
}
