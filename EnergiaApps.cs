using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        // A sessão pertence à janela principal. Fechar o editor não encerra as regras.
        readonly TrocaApps troca=new TrocaApps();
        readonly DispatcherTimer observarApps=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        PainelEnergia editorAberto;

        void PrepararSessao()
        {
            observarApps.Tick+=delegate{
                try{
                    bool tomada=System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Online;
                    if(troca.Observar(TrocaApps.PrimeiroPlano(),tomada)){
                        IndicarPlano();
                        if(editorAberto!=null)editorAberto.IndicarPlanoAtual();
                    }
                }catch(Exception erro){
                    FinalizarSessao();
                    if(editorAberto!=null)editorAberto.FimAutomatico();
                    else MostrarPagina();
                    MessageBox.Show(editorAberto==null?Tela:editorAberto.janela,erro.Message,"WatchBits",MessageBoxButton.OK,MessageBoxImage.Warning);
                }
            };
            Tela.Closed+=delegate{
                observarApps.Stop();
                if(!Automatico)return;
                try{troca.Parar();}
                catch(Exception erro){
                    MessageBox.Show(erro.Message+"\n"+(Visual.EN?"Check the original plan · ":"Confira o plano inicial · ")+troca.Inicial.Nome,
                        "WatchBits",MessageBoxButton.OK,MessageBoxImage.Warning);
                }
            };
        }

        void IndicarPlano()
        {
            if(dados==null)return;
            string nome=Automatico?troca.Atual.Nome:dados.Equipamento.Plano;
            Texto("Plano").Text=NomePlano(nome);
            Botao("AbrirEnergia").ToolTip=Automatico?
                (Visual.EN?"App switching is active. Click to stop or review rules.":"Troca por aplicativo ativa. Clique para parar ou revisar as regras."):
                (Visual.EN?"Plans, profiles and app switching":"Planos, perfis e troca por aplicativo");
            Texto("Plano").ToolTip=nome;
        }
        void FinalizarSessao()
        {
            observarApps.Stop();
            try{troca.Parar();}
            catch(Exception ex){
                MessageBox.Show(editorAberto==null?Tela:editorAberto.janela,
                    ex.Message+"\n"+(Visual.EN?"Check the original plan · ":"Confira o plano inicial · ")+troca.Inicial.Nome,
                    "WatchBits",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
            try{
                var atual=Energia.PlanoAtivo();
                var p=dados.EnergiaCpu.Planos.FirstOrDefault(x=>x.Id==atual);
                dados.Equipamento.Plano=p==null?"Sem dados":p.Nome;
            }catch{dados.Equipamento.Plano="Sem dados";}
            IndicarPlano();
            Habilitar();
            Rodape();
        }

        sealed partial class PainelEnergia
        {
            readonly Painel dono;
            readonly List<PlanoLido> destinos=new List<PlanoLido>();
            ComboBox planoApp;
            TrocaApps Sessao {get{return dono.troca;}}
            void PrepararApps(){
                Aba("AppRules").Content=L("Por aplicativo","By app");
                Aba("AppRules").ToolTip=L("Trocar o plano temporariamente pelo aplicativo em primeiro plano.","Temporarily switch plans based on the foreground app.");
                planoApp=Item<ComboBox>("AppPlan");
                Botao("SelectApp").Content=L("Adicionar .exe…","Add .exe…");
                Botao("SelectApp").Click+=delegate{
                    if(Sessao.Rodando || planoApp.SelectedIndex<0)return;
                    var destino=destinos[planoApp.SelectedIndex];
                    var escolha=new OpenFileDialog{Filter=L("Aplicativo","Application")+" (*.exe)|*.exe",CheckFileExists=true,Multiselect=false};
                    if(escolha.ShowDialog(janela)!=true || !string.Equals(Path.GetExtension(escolha.FileName),".exe",StringComparison.OrdinalIgnoreCase))return;
                    Sessao.Regras[escolha.FileName]=destino;
                    Mostrar();
                };
                Botao("StartStop").Click+=async delegate{
                    if(ocupado || aplicando)return;
                    if(Sessao.Rodando){
                        dono.FinalizarSessao();
                        HabilitarEditor(true);
                        Mostrar();
                        await Atualizar();
                        return;
                    }
                    if(dados==null || dados.Ativo==null || !DescartarEdicao())return;
                    string aviso=L("Usar as regras enquanto o WatchBits estiver aberto? Fechar apenas Energia e CPU mantém a sessão ativa.\n\nPlano de retorno · ",
                        "Use the rules while WatchBits is running? Closing Power & CPU alone keeps this session active.\n\nReturn plan · ")+Nome(dados.Ativo);
                    if(MessageBox.Show(janela,aviso,L("Troca automática","Automatic switching"),MessageBoxButton.YesNo,
                        MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                    try{
                        if(manual){
                            montando=true;
                            try{PrepararEditor();}finally{montando=false;}
                        }
                        Sessao.Iniciar(dados.Ativo);
                        dono.observarApps.Start();
                        dono.Habilitar();
                        dono.Rodape();
                        dono.IndicarPlano();
                        HabilitarEditor(true);
                        Mostrar();
                    }catch(Exception ex){Aviso(ex.Message);}
                };
                if(Sessao.Rodando)Aba("AppRules").IsChecked=true;
            }
            internal void IndicarPlanoAtual(){
                if(Sessao.Rodando){
                    Escrever("Plan",Nome(Sessao.Atual));
                    Item<TextBlock>("Plan").ToolTip=Sessao.Atual.Nome+"\n"+Sessao.Atual.Id;
                }
            }
            internal async void FimAutomatico(){
                HabilitarEditor(!ocupado);
                Mostrar();
                if(!ocupado)await Atualizar();
            }
            void RegrasApps(){
                bool ativa=Sessao.Rodando;
                var anterior=planoApp.SelectedIndex>=0?destinos[planoApp.SelectedIndex].Id:Guid.Empty;
                destinos.Clear();
                if(dados.Ativo!=null)destinos.AddRange(dados.Planos.Where(x=>x.Completo && x.Id!=dados.Ativo.Id));
                planoApp.ItemsSource=destinos.Select(p=>Nome(p)+"   ·   "+Id(p)).ToArray();
                planoApp.SelectedIndex=destinos.Count==0?-1:Math.Max(0,destinos.FindIndex(p=>p.Id==anterior));
                planoApp.IsEnabled=Botao("SelectApp").IsEnabled=!ativa && destinos.Count>0;
                Botao("StartStop").Content=ativa?L("Parar e voltar","Stop and restore"):L("Iniciar sessão","Start session");
                Botao("StartStop").IsEnabled=ativa || (Sessao.Regras.Count>0 && dados.Ativo!=null && dados.Ativo.Completo);
                info.Text=ativa?
                    L("Sessão ativa enquanto o WatchBits estiver aberto. Ao sair do aplicativo ou usar bateria, volta para ",
                      "Session active while WatchBits is running. Leaving the app or using battery restores ")+Nome(Sessao.Inicial)+".":
                    L("Na tomada, o aplicativo em primeiro plano muda o plano de todo o PC. Ao mudar para um aplicativo sem regra ou usar bateria, volta o plano inicial.",
                      "On AC, the foreground app changes the plan for the entire PC. Switching to an app without a rule or using battery restores the initial plan.");
                Cabecalho(L("Aplicativo","Application"),L("Plano temporário","Temporary plan"),L("Regra","Rule"));
                if(Sessao.Regras.Count==0){
                    linhas.Children.Add(new TextBlock{Text=destinos.Count==0?
                        L("Crie um plano adicional em Perfis e ajustes ou confira os planos disponíveis em Planos.","Create another plan under Profiles & tweaks or check available plans under Plans."):
                        L("Nenhuma regra. Use Adicionar .exe para associar um aplicativo ao plano selecionado.","No rules. Choose Add .exe to link an app to the selected plan."),
                        TextWrapping=TextWrapping.Wrap,Margin=new Thickness(10,16,10,10),Foreground=Tinta("#52657B")});
                }
                foreach(var regra in Sessao.Regras.ToArray()){
                    string caminho=regra.Key;
                    var linha=Colunas(Path.GetFileName(caminho),Nome(regra.Value)+" · "+Id(regra.Value),"",false,false);
                    linha.ToolTip=caminho;
                    var remover=new Button{Content=L("Remover","Remove"),Style=(Style)janela.FindResource("Compacto"),IsEnabled=!ativa,HorizontalAlignment=HorizontalAlignment.Left};
                    remover.Click+=delegate{Sessao.Regras.Remove(caminho);Mostrar();};
                    Grid.SetColumn(remover,2);
                    linha.Children.Add(remover);
                    linhas.Children.Add(linha);
                }
                Escrever("Footer",L("O WatchBits não inicia aplicativos. As regras ficam na memória até você fechar o WatchBits.",
                    "WatchBits never launches the apps. Rules stay in memory until you close WatchBits."));
            }
        }
    }
}
