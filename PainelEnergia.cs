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
        void MostrarEnergia(bool atalho)
        {
            if(editorAberto==null)editorAberto=new PainelEnergia(this);
            editorAberto.Sincronizar(atalho);
        }

        sealed partial class PainelEnergia
        {
            internal Window janela {get{return dono.Tela;}}
            Resultado pc {get{return dono.dados;}}
            readonly FrameworkElement painel;
            readonly DispatcherTimer pulso=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
            readonly ComboBox outros,fonte;
            readonly CheckBox mudancas;
            readonly StackPanel linhas;
            readonly TextBlock info;
            readonly List<PlanoLido> opcoes=new List<PlanoLido>();
            LeituraEnergia dados;
            bool montando,ocupado;
            string rodapeDados;

            static string L(string pt,string en){return LeituraEnergia.L(pt,en);}
            TItem Item<TItem>(string nome) where TItem:FrameworkElement {return (TItem)painel.FindName(nome);}
            void Escrever(string id,string valor){Item<TextBlock>(id).Text=valor;}
            RadioButton Aba(string nome){return Item<RadioButton>(nome);}
            Button Botao(string nome){return Item<Button>(nome);}

            internal PainelEnergia(Painel principal)
            {
                dono=principal;
                using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("PainelEnergia.xaml"))
                    painel=(FrameworkElement)XamlReader.Load(s);
                dono.secoes.Energia.Content=painel;
                Botao("Power").Click+=delegate{dono.Abrir(Path.Combine(Environment.SystemDirectory,"powercfg.cpl"));};
                Botao("Native").Click+=delegate{dono.Abrir("ms-settings:powersleep");};
                outros=Item<ComboBox>("Other");
                fonte=Item<ComboBox>("PowerSource");
                mudancas=Item<CheckBox>("Changes");
                linhas=Item<StackPanel>("Rows");
                info=Item<TextBlock>("Info");
                ConfigurarEditor(principal);
                PrepararApps();
                foreach(var nome in new[]{"Main","Modes","Compare","Plans","Profiles","AppRules"})Aba(nome).Checked+=delegate{Mostrar();};
                mudancas.Click+=delegate{Mostrar();};
                outros.SelectionChanged+=delegate{Mostrar();};
                fonte.SelectionChanged+=delegate{Mostrar();};
                pulso.Tick+=delegate{
                    try{MostrarCpu(Energia.Amostra());}
                    catch{MostrarCpu(new ClasseCpu[0]);}
                };
                painel.IsVisibleChanged+=delegate{pulso.IsEnabled=painel.IsVisible;};
                janela.Closed+=delegate{pulso.Stop();};
            }
            internal void Sincronizar(bool atalho)
            {
                montando=true;
                Escrever("Live",L("Ao vivo  ·  2 s","Live  ·  2 s"));
                Botao("Power").Content=L("Opções de energia   ↗","Power options   ↗");
                Botao("Native").Content=L("Energia do Windows   ↗","Windows power   ↗");
                Aba("Main").Content=L("Plano ativo","Active plan");
                Aba("Modes").Content=L("Modo de energia","Power Mode");
                Aba("Compare").Content=L("Comparar","Compare");
                Aba("Profiles").Content=L("Perfis e ajustes","Profiles & tweaks");
                Aba("AppRules").Content=L("Por aplicativo","By app");
                Aba("AppRules").ToolTip=L("Trocar o plano temporariamente pelo aplicativo em primeiro plano.","Temporarily switch plans based on the foreground app.");
                Botao("SelectApp").Content=L("Adicionar .exe…","Add .exe…");
                Botao("ResetEdit").Content=L("Recomeçar","Reset draft");
                Botao("ActivatePlan").Content=L("Ativar…","Activate…");
                Botao("RestorePlan").Content=L("Restaurar…","Restore…");
                mudancas.Content=L("Só diferenças","Differences only");
                int origem=fonte.SelectedIndex;
                fonte.ItemsSource=new[]{L("Tomada","Plugged in"),L("Bateria","Battery")};
                fonte.SelectedIndex=origem;
                if(atalho && Sessao.Rodando)Aba("AppRules").IsChecked=true;
                Preencher(pc.EnergiaCpu??Energia.Nova());
                HabilitarEditor(!ocupado,false);
            }
            internal void PlanoGamer(bool restaurar)
            {
                if(Sessao.Rodando){Aba("AppRules").IsChecked=true;return;}
                if(restaurar){Aba("Plans").IsChecked=true;return;}
                if(!DescartarEdicao())return;
                if(edicao.TemBalanced)edicao.EscolherBase(edicao.Bases.First(x=>x.Id==EdicaoPlano.Equilibrado));
                edicao.Carregar(1);
                manual=false;
                Aba("Profiles").IsChecked=true;
                Sincronizar(false);
            }
            internal async Task AtualizarModo()
            {
                dono.mudando=true;
                dono.Habilitar();
                try{
                    await Task.Run(()=>Energia.LerModos(dados));
                    dono.secoes.Estado();
                    Mostrar();
                }finally{dono.mudando=false;dono.Habilitar();}
            }
            void MostrarCpu(ClasseCpu[] classes)
            {
                Escrever("Cpu",LeituraEnergia.Processadores(classes,pc.Fabricante));
                Item<TextBlock>("Cpu").ToolTip=Item<TextBlock>("Cpu").Text;
            }
            async Task Atualizar()
            {
                if(ocupado || !DescartarEdicao())return;
                ocupado=true;
                HabilitarEditor(false);
                try{
                    var leitura=await Energia.LerAsync(Task.FromResult(pc.Equipamento));
                    if(!janela.IsVisible)return;
                    pc.EnergiaCpu=leitura;
                    Preencher(leitura);
                    if(leitura.Ativo!=null)pc.Equipamento.Plano=leitura.Ativo.Nome;
                    dono.IndicarPlano();
                    if(dono.EmSecoes)dono.MostrarPagina();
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
                bool manter=dados==r && edicao!=null;
                dados=r;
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
                    L("Consulta às ","Snapshot at ")+(string.IsNullOrEmpty(r.Instante)?"—":DateTimeOffset.Parse(r.Instante).ToString("HH:mm:ss"))+
                    L("   ·   F5 atualiza os dados. Volte ao plano anterior em Planos.","   ·   F5 refreshes data. Restore the previous plan under Plans.");
                Escrever("Footer",rodapeDados);
                PrepararEditor(manter);
                montando=false;
                Mostrar();
            }

            Grid Colunas(string a,string b,string c,bool cabecalho,bool realce)
            {
                var grid=new Grid{Margin=new Thickness(10,5,cabecalho?10+SystemParameters.VerticalScrollBarWidth:10,5)};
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
                Botao("Native").Visibility=Aba("Modes").IsChecked==true?Visibility.Visible:Visibility.Collapsed;
                Item<Grid>("AppBar").Visibility=apps?Visibility.Visible:Visibility.Collapsed;
                Escrever("Footer",Sessao.Rodando?L("Troca automática ativa. Para editar, pare a sessão em Por aplicativo.","App switching is active. Stop the session under By app to edit."):rodapeDados);
                if(apps)RegrasApps();
                else if(Aba("Modes").IsChecked==true){
                    info.Text=L("Modo de energia do Windows. Restaure pela mesma conta. A preferência pode diferir do modo efetivo.",
                                "Windows Power Mode. Restore from the same account. Preferences can differ from the effective mode.");
                    dono.secoes.LinhasAjustes(linhas,true);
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
