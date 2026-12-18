using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        bool tarefaGamer;
        string comparacao;
        bool mostrarResultado;
        static string J(string pt,string en){return Visual.EN?en:pt;}

        void MostrarGamer()
        {
            var pc=dados.Equipamento;
            var conteudo=new StackPanel{Margin=new Thickness(0,0,7,0)};
            var rolagem=new ScrollViewer{Content=conteudo,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            secoes.Gamer.Content=rolagem;
            var ajustes=AjusteWindows.Lista(pc);
            MostrarPerfilGamer(conteudo,ajustes);
            string telas=pc.Telas.Length==0?"":string.Join("    /    ",pc.Telas)+"    ·    ";
            var sessao=CartaoGamer(conteudo,J("Tela e gráficos","Display and graphics"),telas+NomePlano(pc.Plano),
                J("Confira a taxa de atualização do monitor e a GPU selecionada para o jogo.",
                  "Check the display refresh rate and the GPU selected for the game."));
            BotaoGamer(sessao,J("Ajustar MPO   →","MPO settings   →"),delegate{
                secoes.MostrarMpo();
            });
            AtalhoGamer(sessao,J("Modo de Jogo","Game Mode"),"ms-settings:gaming-gamemode");
            AtalhoGamer(sessao,J("Gráficos","Graphics"),"ms-settings:display-advancedgraphics");
            AtalhoGamer(sessao,J("Telas","Displays"),"ms-settings:display-advanced");
            AtalhoGamer(sessao,J("Capturas","Captures"),"ms-settings:gaming-gamedvr");
            AtalhoGamer(sessao,J("Energia","Power"),System.IO.Path.Combine(Environment.SystemDirectory,"powercfg.cpl"));
            var hvci=dados.Areas[1].Medidas.FirstOrDefault(m=>m.Item.Contains("HVCI"));
            var seguranca=CartaoGamer(conteudo,J("Proteções do sistema","System protection"),
                "VBS  ·  "+T(dados.Areas[1].Estado)+(hvci==null?"":"     HVCI  ·  "+T(hvci.Valor))+
                "     "+T(dados.Areas[2].Nome)+"  ·  "+T(dados.Areas[2].Estado)+"     CFG  ·  "+T(dados.Areas[3].Estado),
                AvisoVbs(dados.Areas[1],true));
            BotaoGamer(seguranca,J("Revisar CPU   →","Review CPU   →"),delegate{
                if(emPerfis)PainelCpu(false);
                Obter<RadioButton>("VerProtecoes").IsChecked=true;
                Aba(2).IsChecked=true;
            });
            BotaoGamer(seguranca,J("Revisar CFG   →","Review CFG   →"),delegate{
                if(emPerfis)PainelCpu(false);
                Obter<RadioButton>("VerProtecoes").IsChecked=true;
                Aba(3).IsChecked=true;
            });
            var controle=dados.Areas[1].Controle;
            if(controle!=null && controle.Permite(controle.Teste))
                BotaoGamer(seguranca,RotuloVbs(controle),()=>MudarVbs(controle,controle.Teste));
            else BotaoGamer(seguranca,J("Revisar VBS   →","Review VBS   →"),delegate{
                if(emPerfis)PainelCpu(false);
                Obter<RadioButton>("VerProtecoes").IsChecked=true;
                Aba(1).IsChecked=true;
            });
            AtalhoGamer(seguranca,J("Isolamento do núcleo","Core isolation"),"windowsdefender://coreisolation");
            AtalhoGamer(seguranca,J("CFG por aplicativo","Per-app CFG"),"windowsdefender://exploitprotection");
            var comparar=CartaoGamer(conteudo,J("Comparar desempenho","Compare performance"),comparacao,
                J("Use a mesma cena e duração. Selecione três CSVs do PresentMon de pelo menos 30 s por etapa. Prefira FPS maior e P99 menor.",
                  "Use the same scene and duration. Select three PresentMon CSVs of at least 30 s per stage. Higher FPS and lower P99 are better."));
            BotaoGamer(comparar,J("Comparar antes e depois…","Compare before and after…"),CompararGamer).IsEnabled=!tarefaGamer;
            AtalhoGamer(comparar,"PresentMon","https://github.com/GameTechDev/PresentMon/releases");
            if(mostrarResultado)rolagem.ScrollToEnd();
        }
        WrapPanel CartaoGamer(StackPanel grupo,string titulo,string resumo,string ajuda)
        {
            var caixa=new StackPanel();
            grupo.Children.Add(new Border{Child=caixa,CornerRadius=new CornerRadius(10),BorderBrush=Tinta("#DBE3EE"),
                Background=Tinta("#FFFFFF"),BorderThickness=new Thickness(1),Padding=new Thickness(16,10,12,8),Margin=new Thickness(0,0,0,8)});
            caixa.Children.Add(new TextBlock{Text=titulo,FontSize=16,FontWeight=FontWeights.SemiBold,Foreground=Tinta("#162439")});
            if(!string.IsNullOrWhiteSpace(resumo))
                caixa.Children.Add(new TextBlock{Text=resumo,TextWrapping=TextWrapping.Wrap,Foreground=Tinta("#007F9E"),
                    FontSize=13,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,3,0,0)});
            caixa.Children.Add(new TextBlock{Text=ajuda,TextWrapping=TextWrapping.Wrap,Foreground=Tinta("#52657B"),FontSize=13,Margin=new Thickness(0,3,0,4)});
            var botoes=new WrapPanel();
            caixa.Children.Add(botoes);
            return botoes;
        }
        Button BotaoGamer(WrapPanel grupo,string nome,Action acao)
        {
            var b=new Button{Content=nome,Style=(Style)Tela.FindResource("Compacto"),Margin=new Thickness(0,4,8,1)};
            b.Click+=delegate{acao();};
            grupo.Children.Add(b);
            return b;
        }
        void AtalhoGamer(WrapPanel grupo,string nome,string alvo)
        {
            BotaoGamer(grupo,nome+"   ↗",delegate{Abrir(alvo);});
        }
        void CompararGamer()
        {
            var csv=new OpenFileDialog{Multiselect=true,Filter="PresentMon (*.csv)|*.csv",Title=J("Antes · Referência","Before · Baseline")};
            if(csv.ShowDialog(Tela)!=true)return;
            var antes=csv.FileNames;
            csv.FileName="";
            csv.Title=J("Depois · Teste","After · Test");
            if(csv.ShowDialog(Tela)!=true)return;
            CompararCsv(new JavaScriptSerializer().Serialize(new{Antes=antes,Depois=csv.FileNames}));
        }
        async void CompararCsv(string csv)
        {
            if(tarefaGamer)return;
            tarefaGamer=true;
            mostrarResultado=true;
            comparacao=J("Analisando capturas…","Reading captures…");
            MostrarGamer();
            try {
                string saida=await CompararCapturas(csv);
                var r=new JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(saida);
                comparacao=string.Format("{0}   ·   {1} × 2    |    FPS   {2} → {3}  ({4}%)    |    P99   {5} → {6} ms  ({7}%)\n{8}",
                    r["Jogo"],r["CapturasPorGrupo"],r["FpsAntes"],r["FpsDepois"],r["FpsVariacaoPct"],
                    r["P99AntesMs"],r["P99DepoisMs"],r["P99VariacaoPct"],r["Resultado"]);
            } catch(Exception ex){
                mostrarResultado=false;
                comparacao=null;
                if(Tela.IsVisible)Avisar(ex);
            } finally {
                tarefaGamer=false;
                if(Tela.IsVisible && EmSecoes && secoes.Atual=="Gamer")MostrarGamer();
                mostrarResultado=false;
            }
        }
    }
}
