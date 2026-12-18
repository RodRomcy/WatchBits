using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;

namespace WatchBits
{
    // O perfil só propõe preferências conhecidas. Planos e proteções têm revisões independentes.
    internal sealed class ItemGamer
    {
        internal readonly AjusteWindows Ajuste;
        internal readonly bool Restaurar;
        internal readonly string Alvo;
        internal bool Opcional {get{return Ajuste.Id=="MPO" || Ajuste.Id=="HAGS";}}
        internal bool Disponivel {
            get{return Alvo!=null && string.IsNullOrEmpty(Ajuste.Restricao) &&
                (Restaurar?Ajuste.TemCopia:Alvo!=Ajuste.Atual);}
        }
        internal ItemGamer(AjusteWindows a,bool restaurar)
        {
            Ajuste=a;
            Restaurar=restaurar;
            switch(a.Id){
                case "GameMode":Alvo="1";break;
                case "DVR":Alvo="0|0";break;
                case "Replays":Alvo="0";break;
                case "PowerAC":Alvo="2";break;
                case "MPO":Alvo="5";break;
                case "HAGS":Alvo=null;break;
                default:throw new ArgumentException("Gamer");
            }
            if(restaurar)Alvo=a.TemCopia?a.Original:null;
        }
        internal string Previa()
        {
            var a=Ajuste;
            return a.Nome+"    "+a.Texto(a.Atual)+"   →   "+a.Texto(Alvo)+"    ·    "+a.Reinicio+
                (a.Maquina?LeituraEnergia.L("   ·   Todo o PC","   ·   Entire PC"):"");
        }
        internal static void Executar(ItemGamer[] itens,Action<string> concluido)
        {
            if(itens.Length==0 || itens.Select(i=>i.Ajuste.Id).Distinct().Count()!=itens.Length ||
                itens.Any(i=>!i.Disponivel || i.Restaurar!=itens[0].Restaurar))throw new InvalidOperationException("Gamer");
            // Detectar leituras vencidas em todo o conjunto antes de gravar o primeiro item.
            foreach(var i in itens)i.Ajuste.Validar(i.Alvo,i.Restaurar);
            foreach(var i in itens){
                i.Ajuste.Aplicar(i.Alvo,i.Restaurar);
                concluido(i.Ajuste.Nome);
            }
        }
    }

    internal sealed partial class Painel
    {
        bool restaurarGamer;
        readonly Dictionary<string,bool> escolhasGamer=new Dictionary<string,bool>();
        TextBlock TextoGamer(string texto,bool forte=false,string cor=null)
        {
            return new TextBlock{Text=texto,TextWrapping=TextWrapping.Wrap,FontSize=13,
                Foreground=Tinta(cor??(forte?"#162439":"#52657B")),VerticalAlignment=VerticalAlignment.Center,
                FontWeight=forte?FontWeights.SemiBold:FontWeights.Normal};
        }
        static Grid LinhaGamer(StackPanel painel,params FrameworkElement[] colunas)
        {
            var linha=new Grid{Margin=new Thickness(8,5,8,5)};
            double[] larguras={2.4,1.4,1.4,1.6};
            for(int i=0;i<colunas.Length;i++){
                linha.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(larguras[i],GridUnitType.Star)});
                Grid.SetColumn(colunas[i],i);
                colunas[i].Margin=new Thickness(0,0,8,0);
                linha.Children.Add(colunas[i]);
            }
            painel.Children.Add(new Border{Child=linha,BorderBrush=Tinta("#E5EAF2"),BorderThickness=new Thickness(0,0,0,1)});
            return linha;
        }
        void MostrarPerfilGamer(StackPanel conteudo,List<AjusteWindows> ajustes)
        {
            var painel=new StackPanel();
            conteudo.Children.Add(new Border{Child=painel,CornerRadius=new CornerRadius(10),BorderBrush=Tinta("#DBE3EE"),
                Background=Tinta("#FFFFFF"),BorderThickness=new Thickness(1),Padding=new Thickness(14,9,14,8),Margin=new Thickness(0,0,0,8)});
            var topo=new DockPanel{Margin=new Thickness(0,0,0,6)};
            painel.Children.Add(topo);
            var comandos=new WrapPanel();
            DockPanel.SetDock(comandos,Dock.Right);
            topo.Children.Add(comandos);
            var titulo=TextoGamer(restaurarGamer?J("Restaurar ajustes","Restore settings"):J("Perfil Gamer","Gaming preset"),true);
            titulo.FontSize=17;
            topo.Children.Add(titulo);
            BotaoGamer(comandos,restaurarGamer?J("Voltar ao perfil","Back to preset"):J("Restaurar…","Restore…"),delegate{
                restaurarGamer=!restaurarGamer;
                MostrarGamer();
            });
            var itens=new List<ItemGamer>();
            Func<ItemGamer[]> marcados=()=>itens.Where(i=>i.Disponivel && escolhasGamer[ChaveGamer(i)]).ToArray();
            var revisar=BotaoGamer(comandos,"",async delegate{await ReverGamer(marcados());});
            revisar.Foreground=Tinta("#1347AA");
            Action atualizar=delegate{
                int n=marcados().Length;
                revisar.Content=J("Revisar","Review")+" ("+n+")   →";
                revisar.IsEnabled=n>0;
            };
            var header=LinhaGamer(painel,TextoGamer(J("Ajuste","Setting"),true),TextoGamer(J("Atual","Current"),true),
                TextoGamer(restaurarGamer?J("Backup","Backup"):J("Proposta","Proposed"),true),TextoGamer(J("Observação","Note"),true));
            ((Border)header.Parent).Background=Tinta("#EFF4FD");
            foreach(string id in new[]{"GameMode","DVR","Replays","HAGS","MPO","PowerAC"}){
                var a=ajustes.First(x=>x.Id==id);
                if(id=="PowerAC" && Automatico)a.Restricao=J("Troca automática ativa","App switching active");
                var i=new ItemGamer(a,restaurarGamer);
                itens.Add(i);
                string chave=ChaveGamer(i);
                if(!escolhasGamer.ContainsKey(chave))escolhasGamer[chave]=!restaurarGamer && !i.Opcional && i.Disponivel;
                var nome=TextoGamer(a.Nome,true);
                var escolha=new CheckBox{Content=nome,ToolTip=a.Nota,IsEnabled=i.Disponivel,
                    VerticalContentAlignment=VerticalAlignment.Center,IsChecked=i.Disponivel && escolhasGamer[chave]};
                escolha.Click+=delegate{escolhasGamer[chave]=escolha.IsChecked==true;atualizar();};
                string alvo=i.Alvo==null?(restaurarGamer?"—":J("Manter","Keep")):a.Texto(i.Alvo);
                string nota=!string.IsNullOrEmpty(a.Restricao)?a.Restricao:
                    restaurarGamer && !a.TemCopia?J("Sem backup","No backup"):
                    i.Alvo==null?J("Rever no Windows","Review in Windows"):
                    !i.Disponivel?J("Já aplicado","Already set"):
                    id=="MPO"?J("Opcional · Reiniciar","Optional · Restart"):a.Reinicio;
                LinhaGamer(painel,escolha,TextoGamer(a.Texto(a.Atual)),TextoGamer(alvo,true,"#007F9E"),
                    TextoGamer(nota,false,string.IsNullOrEmpty(a.Restricao)?"#52657B":"#905300"));
            }
            atualizar();
            var botoes=new WrapPanel();
            bool balanced=dados.EnergiaCpu!=null && dados.EnergiaCpu.Planos.Any(p=>p.Id==EdicaoPlano.Equilibrado && p.Completo);
            string plano=restaurarGamer?J("Plano anterior","Previous plan"):balanced?"Balanced + Gaming":"Gaming";
            BotaoGamer(botoes,J("Revisar   →","Review   →"),delegate{
                AbrirPagina("Energy");
                editorAberto.PlanoGamer(restaurarGamer);
            });
            LinhaGamer(painel,TextoGamer(J("Plano de energia","Power plan"),true),TextoGamer(NomePlano(Automatico?troca.Atual.Nome:dados.Equipamento.Plano)),
                TextoGamer(plano,true,"#007F9E"),botoes);
            var ajuda=TextoGamer(restaurarGamer?
                J("Selecione os backups desta conta. Os valores originais também podem vir de ajustes feitos na aba Windows.",
                  "Select backups for this account. Originals may include changes made on the Windows tab."):
                J("Confirme apenas os itens marcados. Plano de energia e proteções têm revisão separada.",
                  "Only checked settings are included. Power plan and protections have separate reviews."));
            ajuda.Margin=new Thickness(8,7,4,1);
            painel.Children.Add(ajuda);
        }
        static string ChaveGamer(ItemGamer item){return (item.Restaurar?"restore/":"apply/")+item.Ajuste.Id;}
        async Task ReverGamer(ItemGamer[] itens)
        {
            if(mudando || ocupado || itens.Length==0)return;
            string resumo=string.Join("\n",itens.Select(i=>i.Previa()));
            if(itens.Any(i=>i.Ajuste.Id=="MPO"))resumo+="\n\n"+itens.First(i=>i.Ajuste.Id=="MPO").Ajuste.Nota;
            if(itens.Any(i=>i.Ajuste.Id=="PowerAC"))resumo+="\n\n"+J("O consumo de energia e a temperatura podem mudar.","Power use and temperature may change.");
            resumo+="\n\n"+(restaurarGamer?
                J("Restaurar os originais desta conta e remover as cópias verificadas?","Restore this account's originals and remove verified backups?"):
                J("Os originais ficam salvos nesta conta. Aplicar os itens acima?","Originals are saved for this account. Apply the settings above?"));
            if(!Perguntar(J("Perfil Gamer","Gaming preset"),resumo))return;
            mudando=true;
            Habilitar();
            var feitos=new List<string>();
            string erro=null;
            try{
                try{ItemGamer.Executar(itens,feitos.Add);}catch(Exception ex){erro=ex.Message;}
                dados.AtualizarPreferencias();
                if(dados.EnergiaCpu!=null && itens.Any(i=>i.Ajuste.Id=="PowerAC"))await Task.Run(()=>Energia.LerModos(dados.EnergiaCpu));
                foreach(var i in itens)escolhasGamer.Remove(ChaveGamer(i));
                MostrarPagina();
            }catch(Exception ex){erro=ex.Message;}
            finally{mudando=false;Habilitar();Rodape();}
            string resultado=J("Ajustes verificados","Verified settings")+"   ·   "+feitos.Count+" / "+itens.Length+"\n"+string.Join("\n",feitos);
            if(erro!=null)resultado+="\n\n"+J("Operação interrompida. Confira os itens e os backups.","Operation stopped. Check settings and backups.")+"\n"+erro;
            else resultado+="\n\n"+string.Join("   ·   ",itens.Select(i=>i.Ajuste.Reinicio).Distinct());
            MessageBox.Show(Tela,resultado,"WatchBits",MessageBoxButton.OK,erro==null?MessageBoxImage.Information:MessageBoxImage.Warning);
        }
    }
}
