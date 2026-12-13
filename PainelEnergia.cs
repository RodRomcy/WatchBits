using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        void AbrirEnergia()
        {
            if(dados==null)return;
            try{
                var painel=new PainelEnergia(this);
                editorAberto=painel;
                painel.janela.ShowDialog();
                DadosPc(dados);
                IndicarPlano();
                MostrarPagina();
            }catch(Exception erro){Avisar(erro);}
            finally{editorAberto=null;}
        }

        sealed partial class PainelEnergia
        {
            internal readonly Window janela;
            readonly Resultado pc;
            readonly DispatcherTimer pulso=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
            readonly ComboBox outros,fonte;
            readonly CheckBox mudancas;
            readonly StackPanel linhas;
            readonly TextBlock info;
            readonly Button atualizar;
            readonly List<PlanoLido> opcoes=new List<PlanoLido>();
            LeituraEnergia dados;
            bool montando,ocupado;
            string rodapeDados;

            static string L(string pt,string en){return LeituraEnergia.L(pt,en);}
            TItem Item<TItem>(string nome) where TItem:FrameworkElement {return (TItem)janela.FindName(nome);}
            void Escrever(string id,string valor){Item<TextBlock>(id).Text=valor;}
            RadioButton Aba(string nome){return Item<RadioButton>(nome);}
            Button Botao(string nome){return Item<Button>(nome);}

            internal PainelEnergia(Painel painel)
            {
                dono=painel;
                pc=painel.dados;
                using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("PainelEnergia.xaml"))
                    janela=(Window)XamlReader.Load(s);
                janela.Owner=painel.Tela;
                janela.Icon=painel.Tela.Icon;
                var area=SystemParameters.WorkArea;
                janela.MinWidth=Math.Min(janela.MinWidth,Math.Max(1,area.Width-24));
                janela.MinHeight=Math.Min(janela.MinHeight,Math.Max(1,area.Height-24));
                janela.Width=Math.Min(janela.Width,Math.Max(janela.MinWidth,area.Width-24));
                janela.Height=Math.Max(janela.MinHeight,Math.Min(janela.Height,area.Height-24));
                foreach(object chave in new object[]{"Compacto","Menu",typeof(ComboBox),typeof(ComboBoxItem),typeof(ScrollBar)})
                    janela.Resources[chave]=painel.Tela.FindResource(chave);
                Visual.Recursos(janela);
                janela.SourceInitialized+=delegate{Visual.Barra(janela);};
                string titulo=L("Energia e CPU","Power & CPU");
                janela.Title="WatchBits 3.6   ·   "+titulo;
                Escrever("TitleText",titulo);
                Escrever("Subtitle",Visual.T(pc.Processador));
                Escrever("PlanLabel",L("Plano ativo","Active plan"));
                Escrever("ModeLabel",L("Modo efetivo do Windows","Effective Windows mode"));
                Escrever("SourceLabel",L("Alimentação","Power source"));
                Escrever("Live",L("Ao vivo  ·  2 s","Live  ·  2 s"));
                atualizar=Botao("Reload");
                atualizar.Content=L("Atualizar   F5","Refresh   F5");
                atualizar.Click+=async delegate{await Atualizar();};
                Botao("Power").Content=L("Opções de energia   ↗","Power options   ↗");
                Botao("Power").Click+=delegate{painel.Abrir(Path.Combine(Environment.SystemDirectory,"powercfg.cpl"));};
                Botao("Done").Content=L("Fechar","Close");
                Botao("Done").Click+=delegate{janela.Close();};
                ConfigurarEditor(painel);
                Aba("Main").Content=L("Ajustes do plano","Plan settings");
                Aba("SystemTab").Content=L("Windows e firmware","Windows & firmware");
                Aba("Compare").Content=L("Comparar","Compare");
                Aba("Plans").Content=L("Planos","Plans");
                outros=Item<ComboBox>("Other");
                fonte=Item<ComboBox>("PowerSource");
                fonte.ItemsSource=new[]{L("Tomada","Plugged in"),L("Bateria","Battery")};
                mudancas=Item<CheckBox>("Changes");
                mudancas.Content=L("Só diferenças","Differences only");
                linhas=Item<StackPanel>("Rows");
                info=Item<TextBlock>("Info");
                PrepararApps();
                foreach(var nome in new[]{"Main","Compare","Plans","SystemTab","Profiles","AppRules"})Aba(nome).Checked+=delegate{Mostrar();};
                mudancas.Click+=delegate{Mostrar();};
                outros.SelectionChanged+=delegate{Mostrar();};
                fonte.SelectionChanged+=delegate{Mostrar();};
                janela.PreviewKeyDown+=async (s,e)=>{if(e.Key==Key.F5){e.Handled=true;await Atualizar();}};
                pulso.Tick+=delegate{
                    try{MostrarCpu(Energia.Amostra());}
                    catch{MostrarCpu(new ClasseCpu[0]);}
                };
                janela.Loaded+=async delegate{
                    if(Sessao.Rodando && pc.EnergiaCpu!=null)Preencher(pc.EnergiaCpu);
                    pulso.Start();
                    await Atualizar();
                };
                janela.Closed+=delegate{pulso.Stop();};
            }
            void MostrarCpu(ClasseCpu[] classes)
            {
                Escrever("Cpu",LeituraEnergia.Processadores(classes,pc.Fabricante));
            }
            async Task Atualizar()
            {
                if(ocupado || !DescartarEdicao())return;
                ocupado=true;
                HabilitarEditor(false);
                try{
                    var leitura=await Energia.LerAsync(Task.FromResult(pc.Equipamento));
                    if(!janela.IsVisible)return;
                    Preencher(leitura);
                    pc.EnergiaCpu=leitura;
                    if(leitura.Ativo!=null)pc.Equipamento.Plano=leitura.Ativo.Nome;
                }catch(Exception ex){
                    Escrever("Footer",L("Falha na atualização. ","Refresh failed. ")+ex.GetBaseException().Message);
                }finally{
                    ocupado=false;
                    HabilitarEditor(true);
                }
            }
            static string Nome(PlanoLido p){return NomePlano(p.Nome);}
            static string Id(PlanoLido p){return p.Id.ToString().Substring(0,8);}
            void Preencher(LeituraEnergia r)
            {
                montando=true;
                var anterior=outros.SelectedIndex<0?null:opcoes[outros.SelectedIndex];
                dados=r;
                var ativo=r.Ativo;
                Escrever("Plan",ativo==null?L("Sem dados","Unavailable"):Nome(ativo));
                Item<TextBlock>("Plan").ToolTip=ativo==null?null:ativo.Nome+"\n"+ativo.Id;
                IndicarPlanoAtual();
                Escrever("Mode",r.Modo());
                Escrever("Source",r.Fonte());
                MostrarCpu(r.Classes);
                opcoes.Clear();
                opcoes.AddRange(r.Planos.Skip(1));
                var exemplo=r.Referencia(pc.Fabricante);
                if(exemplo!=null)opcoes.Add(exemplo);
                outros.ItemsSource=opcoes.Select(p=>p.Id==Guid.Empty?p.Nome:Nome(p)+"   ·   "+Id(p)).ToArray();
                int i=opcoes.FindIndex(p=>p.Id==(anterior==null?new Guid("381b4222-f694-41f0-9685-ff5bb260df2e"):anterior.Id));
                outros.SelectedIndex=opcoes.Count==0?-1:Math.Max(0,i);
                if(fonte.SelectedIndex<0)fonte.SelectedIndex=r.Alimentacao=="Offline"?1:0;
                Aba("Plans").Content=L("Planos","Plans")+"  ("+r.Planos.Length+")";
                rodapeDados=(r.Parcial?L("Leitura parcial. ","Partial data. "):"")+
                    L("Consulta às ","Snapshot at ")+DateTimeOffset.Parse(r.Instante).ToString("HH:mm:ss")+
                    L("   ·   F5 atualiza os dados. Volte ao plano anterior em Planos.","   ·   F5 refreshes data. Restore the previous plan under Plans.");
                Escrever("Footer",rodapeDados);
                PrepararEditor();
                montando=false;
                Mostrar();
            }

            Grid Colunas(string a,string b,string c,bool cabecalho,bool realce)
            {
                var grid=new Grid{Margin=new Thickness(10,7,cabecalho?10+SystemParameters.VerticalScrollBarWidth:10,7)};
                foreach(double peso in new[]{2.05,1,1})grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(peso,GridUnitType.Star)});
                int i=0;
                foreach(var texto in new[]{a,b,c}){
                    var t=new TextBlock{
                        Text=texto,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,
                        FontSize=cabecalho?12:13.5,Margin=new Thickness(0,0,10,0),
                        FontWeight=cabecalho || (realce && i>0)?FontWeights.SemiBold:FontWeights.Normal,
                        Foreground=Tinta(cabecalho?"#435878":(realce && i>0?"#007F9E":"#162439"))
                    };
                    Grid.SetColumn(t,i++);
                    grid.Children.Add(t);
                }
                return grid;
            }
            void Cabecalho(string a,string b,string c)
            {
                Item<Border>("Columns").Child=Colunas(a,b,c,true,false);
            }
            void Linha(string a,string b,string c,string dica,bool realce=false)
            {
                var linha=new Border{Child=Colunas(a,b,c,false,realce),BorderBrush=Tinta("#E5EAF2"),BorderThickness=new Thickness(0,0,0,1)};
                if(!string.IsNullOrEmpty(dica))linha.ToolTip=dica;
                if(realce)linha.Background=Tinta("#F8FAFF");
                linhas.Children.Add(linha);
            }
            void Mostrar()
            {
                if(montando || dados==null)return;
                info.Foreground=Tinta("#52657B");
                linhas.Children.Clear();
                Item<ScrollViewer>("Scroll").ScrollToTop();
                Item<Border>("Columns").Child=null;
                bool comparar=Aba("Compare").IsChecked==true;
                Item<Grid>("Choose").Visibility=comparar && outros.SelectedIndex>=0?Visibility.Visible:Visibility.Collapsed;
                bool editar=Aba("Profiles").IsChecked==true;
                Item<Grid>("EditBar").Visibility=editar && dados.Ativo!=null?Visibility.Visible:Visibility.Collapsed;
                Item<Grid>("PlanBar").Visibility=Aba("Plans").IsChecked==true && dados.Ativo!=null?Visibility.Visible:Visibility.Collapsed;
                bool apps=Aba("AppRules").IsChecked==true;
                Item<Grid>("AppBar").Visibility=apps?Visibility.Visible:Visibility.Collapsed;
                Escrever("Footer",Sessao.Rodando?L("Troca automática ativa. Para editar, pare a sessão em Por aplicativo.","App switching is active. Stop the session under By app to edit."):rodapeDados);
                if(apps)RegrasApps();
                else if(Aba("SystemTab").IsChecked==true){
                    info.Text=L("Os valores do registro são preferências ou políticas. A tabela HPET não confirma uso. O BCD mostra a configuração de inicialização.",
                                "Registry values are preferences or policies. The HPET table does not confirm use. BCD shows boot configuration.");
                    Cabecalho(L("Ajuste","Setting"),L("Estado registrado","Recorded state"),L("Fonte","Source"));
                    foreach(var l in dados.DetalhesWindows(pc.Equipamento,pc.Fabricante))Linha(l[0],l[1],l[2],l[3]);
                }else if(dados.Ativo==null){
                    info.Text=L("O Windows não informou o plano ativo. Tente atualizar com F5.","Windows did not report the active plan. Press F5 to refresh.");
                }else if(editar)Editor();
                else if(Aba("Plans").IsChecked==true)Planos();
                else if(comparar)Comparar();
                else Destaques();
            }
            void Destaques()
            {
                info.Text=L("Valores do plano ativo. EPP mais baixo favorece desempenho. Os limites de CPU não indicam a frequência real. O estacionamento ao vivo aparece acima.",
                            "Active plan settings. Lower EPP favors performance. CPU limits do not show actual clock speed. See live parking above.");
                if((pc.Processador??"").IndexOf("X3D",StringComparison.OrdinalIgnoreCase)>=0)
                    info.Text+=L(" Em X3D, o estacionamento pode fazer parte do agendamento entre chiplets."," On X3D, parking may be part of scheduling across chiplets.");
                Cabecalho(L("Ajuste","Setting"),L("Tomada","Plugged in")+(dados.Alimentacao=="Online"?L(" · atual"," · current"):""),
                    L("Bateria","Battery")+(dados.Alimentacao=="Offline"?L(" · atual"," · current"):""));
                foreach(var k in dados.Chaves.Where(c=>c.Destacar(dados.Classes))){
                    var p=dados.Ativo;
                    Linha(k.Titulo(dados.Classes,pc.Fabricante),k.Valor(p.Valor(k.Chave,false)),k.Valor(p.Valor(k.Chave,true)),k.Alias+"\n"+k.Nome+"\n"+k.Chave);
                }
                if(linhas.Children.Count==0)info.Text=L("O plano não expôs os ajustes principais.","The plan did not expose the main settings.");
            }

            void Planos()
            {
                info.Text=L("Planos no mesmo grupo têm valores iguais na tomada e bateria. ","Plans in a group match on AC and battery. ")+notaRetorno;
                Cabecalho(L("Plano e identificador","Plan and ID"),L("Valores lidos","Values read"),L("Equivalência","Matching settings"));
                foreach(var p in dados.Planos){
                    int i=Array.FindIndex(dados.Equivalentes,g=>g.Contains(p.Id));
                    bool ativo=p==dados.Ativo;
                    string nome=Nome(p)+"   ·   "+Id(p)+(ativo?L("   ·   ativo","   ·   active"):"");
                    string grupo=!p.Completo?L("Leitura parcial","Partial data"):i<0?"—":L("Grupo ","Group ")+(i+1)+"  × "+dados.Equivalentes[i].Length;
                    Linha(nome,p.ValoresLidos.ToString(),grupo,p.Id.ToString(),ativo || i>=0);
                }
            }

            void Comparar()
            {
                if(outros.SelectedIndex<0){
                    info.Text=L("Nenhum outro plano disponível neste computador.","No other plan is available on this PC.");
                    return;
                }
                PlanoLido a=dados.Ativo,b=opcoes[outros.SelectedIndex];
                bool exemplo=b.Id==Guid.Empty;
                fonte.Visibility=exemplo?Visibility.Collapsed:Visibility.Visible;
                bool dc=!exemplo && fonte.SelectedIndex==1;
                Cabecalho(L("Ajuste","Setting"),L("Ativo","Active")+" · "+Id(a),exemplo?L("Referência · tomada","Reference · AC"):L("Comparado","Compared")+" · "+Id(b));
                int diferentes=0,validos=0,ausentes=0;
                foreach(var k in dados.Chaves){
                    if(!b.Dados.ContainsKey(k.Chave) && (exemplo || !a.Dados.ContainsKey(k.Chave)))continue;
                    uint? x=a.Valor(k.Chave,dc),y=b.Valor(k.Chave,dc);
                    bool disponivel=x.HasValue && y.HasValue;
                    bool mudou=disponivel && x!=y;
                    if(disponivel)validos++;else ausentes++;
                    if(mudou)diferentes++;
                    if(mudancas.IsChecked==true && !mudou)continue;
                    Linha(k.Titulo(dados.Classes,pc.Fabricante),k.Valor(x),k.Valor(y),
                        (k.Alias??k.Nome)+"\n"+k.Chave+"\n"+x+"  /  "+y,mudou);
                }
                info.Text=diferentes+(diferentes==1?L(" diferença em "," difference across "):L(" diferenças em "," differences across "))+validos+L(" ajustes comparáveis."," comparable settings.")+
                    (ausentes>0?" "+ausentes+L(" sem leitura nos dois planos."," unavailable in one or both plans."):"")+
                    (exemplo?L(" Exemplo para tomada. Nenhum plano foi criado ou aplicado."," AC example. No plan was created or applied."):
                       L(" A lista completa inclui índices brutos e classes que podem não existir nesta CPU.",
                         " The full list includes raw indices and classes this CPU may lack."));
                if(validos>0 && diferentes==0 && mudancas.IsChecked==true)
                    Linha(L("Os valores comparáveis coincidem nesta alimentação.","All comparable values match for this power source."),"","","");
            }
        }
    }
}
