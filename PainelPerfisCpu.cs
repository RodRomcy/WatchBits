using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        bool emPerfis,restaurandoCpu,hyperCpu;
        readonly HashSet<string> selecaoCpu=new HashSet<string>();
        string idCopiaCpu,ultimoBackupCpu,erroLeituraCpu;
        bool reinicioCpu;
        EstadoCpu atualCpu,alvoCpu,copiaCpu;
        static string LC(string pt,string en){return Visual.EN?en:pt;}

        void ConfigurarPerfis()
        {
            Botao("VoltarCpu").Click+=delegate{PainelCpu(false);};
            Botao("ExportarCpu").Click+=delegate{RelatorioCpu();};
            Botao("BackupCpu").Click+=delegate{SalvarCpu(false);};
            Botao("AplicarCpu").Click+=delegate{SalvarCpu(true);};
            Botao("RestaurarCpu").Click+=delegate{
                restaurandoCpu=!restaurandoCpu;idCopiaCpu=null;MostrarPerfis();
            };
        }

        void PainelCpu(bool abrir)
        {
            emPerfis=abrir;
            Obter<Grid>("ListaProtecoes").Visibility=Obter<Border>("DetalheProtecao").Visibility=abrir?Visibility.Collapsed:Visibility.Visible;
            Obter<Grid>("PerfisCpu").Visibility=abrir?Visibility.Visible:Visibility.Collapsed;
            if(abrir && dados!=null)MostrarPerfis();
            if(!abrir){
                restaurandoCpu=false;selecaoCpu.Clear();idCopiaCpu=null;
                Detalhar(2);
            }
        }
        void MostrarPerfis()
        {
            string fabricante=dados.Fabricante;
            var disponiveis=PerfilCpu.Disponiveis(fabricante);
            Texto("TituloCpu").Text=LC("Perfis de CPU","CPU profiles");
            Botao("VoltarCpu").Content=LC("←  Mitigações","←  Mitigations");
            Botao("ExportarCpu").Content=LC("Relatório TXT","TXT report");
            Botao("BackupCpu").Content=LC("Criar backup","Create backup");
            Botao("RestaurarCpu").Content=restaurandoCpu?LC("Ver perfis","Show profiles"):LC("Restaurar…","Restore…");
            Botao("RestaurarCpu").Visibility=Botao("BackupCpu").Visibility=Sistema.Admin?Visibility.Visible:Visibility.Collapsed;
            Texto("ModeloCpu").Text=restaurandoCpu?LC("Backups deste PC","Backups on this PC"):dados.Processador;
            Texto("ModeloCpu").ToolTip=Texto("ModeloCpu").Text;
            var lista=Obter<StackPanel>("EscolhasCpu");
            lista.Children.Clear();
            erroLeituraCpu=null;atualCpu=null;copiaCpu=null;
            try{
                atualCpu=EstadoCpu.Ler();
                hyperCpu=EstadoCpu.TemHyperV();
                if(restaurandoCpu){
                    var ids=CopiasCpu.Listar();
                    if(ids.Length==0)lista.Children.Add(RotuloCpu(LC("Nenhum backup completo neste PC.","No complete backups on this PC.")));
                    foreach(string id in ids){
                        var opcao=new RadioButton{Content=CopiasCpu.DataVisivel(id),GroupName="BackupCpu",Tag=id,
                            Foreground=Tinta("#162439"),IsChecked=id==idCopiaCpu,Padding=new Thickness(6,5,6,5),VerticalContentAlignment=VerticalAlignment.Center};
                        opcao.Checked+=delegate{idCopiaCpu=id;SelecionarBackup();};
                        lista.Children.Add(opcao);
                    }
                    if(idCopiaCpu!=null)SelecionarBackup();
                }
            }catch(Exception ex){erroLeituraCpu=ex.Message;}
            if(!restaurandoCpu){
                selecaoCpu.RemoveWhere(id=>!disponiveis.Any(p=>p.Id==id));
                if(disponiveis.Length==0)lista.Children.Add(RotuloCpu(LC("Processador sem perfil compatível.","No compatible CPU profile.")));
                bool alerta=false;
                foreach(var p in disponiveis){
                    if(p.Reduz && !alerta){
                        lista.Children.Add(new TextBlock{Text=LC("Reduzem a proteção","Reduced protection"),Foreground=Cor("Inativo"),
                            Margin=new Thickness(2,10,0,4),FontWeight=FontWeights.SemiBold,FontSize=12});
                        alerta=true;
                    }
                    var titulo=RotuloCpu(p.Nome);
                    titulo.Foreground=p.Reduz?Cor("Inativo"):Tinta("#162439");
                    var opcao=new CheckBox{Tag=p.Id,Content=titulo,ToolTip=p.Id,IsChecked=selecaoCpu.Contains(p.Id),
                        Padding=new Thickness(6,5,4,5),VerticalContentAlignment=VerticalAlignment.Center};
                    System.Windows.Automation.AutomationProperties.SetName(opcao,p.Nome);
                    opcao.Click+=delegate{
                        if(opcao.IsChecked==true){
                            if(p.Id=="padrao")selecaoCpu.Clear();else selecaoCpu.Remove("padrao");
                            selecaoCpu.Add(p.Id);
                        }else selecaoCpu.Remove(p.Id);
                        foreach(var c in lista.Children.OfType<CheckBox>())c.IsChecked=selecaoCpu.Contains((string)c.Tag);
                        AtualizarPreviaCpu();
                    };
                    lista.Children.Add(opcao);
                }
            }
            Botao("BackupCpu").IsEnabled=atualCpu!=null && erroLeituraCpu==null;
            var ativos=Obter<StackPanel>("AtivosCpu");
            ativos.Children.Clear();
            ativos.Children.Add(new TextBlock{Text=LC("Em vigor nesta inicialização","In effect this boot"),Foreground=Tinta("#007F9E"),
                Margin=new Thickness(0,7,0,7),FontWeight=FontWeights.SemiBold});
            var area=dados.Areas[2];
            if(area.Medidas.Count==0)ativos.Children.Add(RotuloCpu(T(area.Nota)));
            foreach(var m in area.Medidas)ativos.Children.Add(Linha(m));
            AtualizarPreviaCpu();
        }
        static TextBlock RotuloCpu(string texto)
        {
            return new TextBlock{Text=texto,TextWrapping=TextWrapping.Wrap,FontSize=13,Foreground=Tinta("#52657B")};
        }

        void SelecionarBackup()
        {
            copiaCpu=null;
            try{copiaCpu=CopiasCpu.Ler(idCopiaCpu);erroLeituraCpu=null;}
            catch(Exception ex){erroLeituraCpu=ex.Message;}
            AtualizarPreviaCpu();
        }

        void AtualizarPreviaCpu()
        {
            var escolhas=PerfilCpu.Disponiveis(dados.Fabricante).Where(p=>selecaoCpu.Contains(p.Id)).ToArray();
            bool reduz=!restaurandoCpu && escolhas.Any(p=>p.Reduz);
            alvoCpu=restaurandoCpu?copiaCpu:atualCpu==null || escolhas.Length==0?null:
                PerfilCpu.Prever(dados.Fabricante,atualCpu,hyperCpu,selecaoCpu);
            bool diferente=atualCpu!=null && alvoCpu!=null && !atualCpu.Mesmo(alvoCpu);
            Texto("ConfiguradoCpu").Text=LC("Configurado  ·  ","Configured  ·  ")+PerfilCpu.Descrever(dados.Fabricante,atualCpu);
            var tabela=Obter<StackPanel>("PreviaCpu");
            tabela.Children.Clear();
            var nomes=new[]{LC("Preferência","Setting"),LC("Substituição","Override"),LC("Máscara","Mask"),LC("Versão de VM","VM version")};
            var antes=atualCpu==null?new[]{"—","—","—"}:atualCpu.Campos();
            var depois=alvoCpu==null?new[]{"—","—","—"}:alvoCpu.Campos();
            for(int i=0;i<4;i++){
                var linha=new Grid{Margin=new Thickness(0,2,0,2)};
                var colunas=i==0?new[]{nomes[0],LC("Atual","Current"),LC("Prévia","Preview")}:
                    new[]{nomes[i],antes[i-1],depois[i-1]};
                for(int j=0;j<3;j++){
                    linha.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(j==0?1.25:1,GridUnitType.Star)});
                    var texto=RotuloCpu(colunas[j]);
                    if(j>0)texto.TextAlignment=TextAlignment.Right;
                    if(i==0)texto.FontWeight=FontWeights.SemiBold;
                    else if(j==2 && alvoCpu!=null && colunas[1]!=colunas[2]){
                        texto.FontWeight=FontWeights.SemiBold;
                        texto.Foreground=reduz?Cor("Inativo"):Tinta("#007F9E");
                    }
                    Grid.SetColumn(texto,j);linha.Children.Add(texto);
                }
                tabela.Children.Add(linha);
            }
            string dica=restaurandoCpu?LC("Escolha um backup para conferir os valores.","Choose a backup to review its settings."):
                LC("Selecione um ou mais perfis para comparar. O padrão é exclusivo.","Select profiles to compare. Windows defaults is exclusive.");
            if(alvoCpu!=null)dica=restaurandoCpu?CopiasCpu.DataVisivel(idCopiaCpu):string.Join(" + ",escolhas.Select(p=>p.Nome));
            Texto("ResumoCpu").Text=dica;
            string aviso=LC("Revise os valores antes de aplicar.","Review the settings before applying.");
            if(!Sistema.Admin)aviso=LC("Para gravar ou restaurar, abra como administrador.","Run as administrator to apply or restore.");
            if(ultimoBackupCpu!=null && alvoCpu==null)aviso=LC("Backup salvo  ·  ","Backup saved  ·  ")+CopiasCpu.DataVisivel(ultimoBackupCpu);
            if(reinicioCpu && alvoCpu==null)aviso=LC("Configuração salva. Reinicie e confira as mitigações.","Settings saved. Restart and check the mitigations.");
            if(alvoCpu!=null && !diferente)aviso=LC("Já corresponde à configuração salva.","Already matches the saved configuration.");
            if(reduz)aviso=LC("A seleção reduz a proteção de todo o PC.","The selection reduces protection across the PC.");
            if(erroLeituraCpu!=null)aviso=erroLeituraCpu;
            Texto("AvisoCpu").Text=aviso;
            Texto("AvisoCpu").Foreground=erroLeituraCpu!=null || reduz?Cor("Inativo"):Tinta("#52657B");
            var botao=Botao("AplicarCpu");
            botao.Content=restaurandoCpu?LC("Revisar restauração…","Review restore…"):LC("Revisar e aplicar…","Review and apply…");
            botao.IsEnabled=Sistema.Admin && diferente && erroLeituraCpu==null && PerfilCpu.Disponiveis(dados.Fabricante).Length>0;
        }

        void SalvarCpu(bool aplicar)
        {
            if(!Sistema.Admin || mudando || atualCpu==null || erroLeituraCpu!=null)return;
            if(aplicar && (!Botao("AplicarCpu").IsEnabled || alvoCpu==null))return;
            string mensagem=LC("Criar um backup local das preferências atuais?","Back up the current settings on this PC?");
            if(aplicar){
                mensagem=Texto("ResumoCpu").Text+"\n\n"+string.Join("  /  ",atualCpu.Campos())+"   →   "+string.Join("  /  ",alvoCpu.Campos())+
                    "\n"+LC("Substituição, máscara e versão de VM","Override, mask and VM version")+"\n\n"+
                    LC("Isso substitui as preferências de mitigação da CPU para todo o computador. Um backup será criado antes da alteração. É preciso reiniciar manualmente.",
                       "This replaces CPU mitigation settings for the entire PC. A backup will be created first. A manual restart is required.");
                if(restaurandoCpu || selecaoCpu.Any(x=>x.StartsWith("desligar-")))
                    mensagem+="\n\n"+LC("Atenção! Essa alteração pode reduzir a proteção da CPU.","Warning! This change may reduce CPU protection.");
                mensagem+="\n\n"+LC("Confirmar a alteração?","Confirm the change?");
            }
            if(!Perguntar(Texto("TituloCpu").Text,mensagem))return;
            try{
                if(restaurandoCpu && aplicar && !alvoCpu.Mesmo(CopiasCpu.Ler(idCopiaCpu)))throw new IOException(LC("O backup mudou.","The backup changed."));
                if(!atualCpu.Mesmo(EstadoCpu.Ler()) || hyperCpu!=EstadoCpu.TemHyperV())throw new IOException(LC("A configuração mudou. Revise novamente.","Settings changed. Review again."));
                ultimoBackupCpu=aplicar?EstadoCpu.Aplicar(atualCpu,alvoCpu):CopiasCpu.Salvar(atualCpu);
                if(aplicar){reinicioCpu=true;selecaoCpu.Clear();restaurandoCpu=false;idCopiaCpu=null;}
            }catch(Exception ex){Avisar(ex);}
            MostrarPerfis();
        }

        void RelatorioCpu()
        {
            var salvar=new SaveFileDialog{FileName="WatchBits-CPU-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt",Filter="TXT|*.txt"};
            if(salvar.ShowDialog(Tela)!=true)return;
            try{
                var texto=new StringBuilder().AppendLine("WatchBits  ·  "+Texto("TituloCpu").Text).AppendLine(dados.Instante)
                    .AppendLine(dados.Processador).AppendLine(Texto("ConfiguradoCpu").Text);
                if(atualCpu!=null)texto.AppendLine("Override / Mask / VM    "+string.Join(" / ",atualCpu.Campos()));
                if(erroLeituraCpu!=null)texto.AppendLine(erroLeituraCpu);
                if(alvoCpu!=null)texto.AppendLine(LC("Prévia","Preview")+"    "+Texto("ResumoCpu").Text+"    "+string.Join(" / ",alvoCpu.Campos()));
                texto.AppendLine().AppendLine(T(dados.Areas[2].Nome));
                foreach(var m in dados.Areas[2].Medidas)texto.AppendLine(T(m.Item)+"    "+T(m.Valor));
                texto.AppendLine(T(dados.Areas[2].Nota)).AppendLine(dados.Areas[2].Fonte);
                File.WriteAllText(salvar.FileName,texto.ToString(),Encoding.UTF8);
            }catch(Exception ex){Avisar(ex);}
        }
    }
}
