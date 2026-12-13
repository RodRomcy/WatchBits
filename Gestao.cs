using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using System.Reflection;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        private bool EmInicio { get { return Obter<RadioButton>("VerInicio").IsChecked == true; } }
        private string Classe { get { return Obter<RadioButton>("Serv").IsChecked==true ? "Serviços" : Obter<RadioButton>("Agend").IsChecked==true ? "Tarefas" : "Aplicativos"; } }
        private DataGrid Tabela { get { return Obter<DataGrid>("Tabela"); } }
        private ComboBox Filtro { get { return Obter<ComboBox>("Filtro"); } }
        private ComboBox Modo { get { return Obter<ComboBox>("NovoModo"); } }
        private TextBox Busca { get { return Obter<TextBox>("Busca"); } }
        private bool mudando, carregando;
        private int geracao;
        private Arranque inventario;
        private Entrada[] visiveis=new Entrada[0];
        private string instanteLista;
        private int? processosLista;
        private readonly DispatcherTimer relogio = new DispatcherTimer();
        private readonly Func<string,Arranque> lerLista;
        private readonly Func<string,string,bool> confirmar;

        private void Configurar()
        {
            Botao("Elevar").IsEnabled=!Sistema.Admin;
            if(Sistema.Admin) Botao("Elevar").Content="Administrador";
            Botao("Elevar").Click += delegate { Elevar(); };
            Botao("AbrirEnergia").Click += delegate { AbrirEnergia(); };
            Botao("Tweaks").Click += delegate { WindowsTweaks(); };
            Botao("WinUtil").Click += async delegate {await AbrirWinUtil();};
            Botao("Gamer").Click += async delegate {
                var botao=Botao("Gamer");
                botao.IsEnabled=false;
                botao.Content=Visual.EN?"Opening…":"Abrindo…";
                try {
                    // Atualize telas e energia sem esperar por uma nova varredura completa do PC.
                    var sessao=await Inventario.SessaoGamer();
                    if(!Tela.IsVisible)return;
                    var leituraGamer=new Resultado { Areas=dados==null?null:dados.Areas, Equipamento=sessao };
                    botao.Content="Gamer   ↗";
                    bool irCpu;
                    try { irCpu=await AbrirScript(false,leituraGamer); }
                    catch(Exception ex) {
                        if(!Tela.IsVisible)return;
                        irCpu=MostrarGamerBasico(leituraGamer,ex.Message);
                    }
                    if(Tela.IsVisible){
                        if(irCpu){
                            Obter<RadioButton>("VerProtecoes").IsChecked=true;
                            Aba(2).IsChecked=true;
                            Tela.Activate();
                        }
                        if(!ocupado && !mudando && !carregando)await Atualizar();
                    }
                }
                catch(Exception ex) { if(Tela.IsVisible)Avisar(ex); }
                finally { botao.Content="Gamer   ↗"; botao.IsEnabled=true; }
            };
            Botao("Contador").Click += delegate { Abrir(Path.Combine(Environment.SystemDirectory,"Taskmgr.exe")); };
            relogio.Interval=TimeSpan.FromSeconds(3);
            relogio.Tick += delegate { Contar(); };
            Tela.Loaded += delegate { Contar(); relogio.Start(); };
            Tela.Closed += delegate { relogio.Stop(); };
            foreach(string pagina in new[]{"VerInicio","VerProtecoes"})
                Obter<RadioButton>(pagina).Checked+=async delegate {
                    Obter<Grid>("Protecao").Visibility=EmInicio?Visibility.Collapsed:Visibility.Visible;
                    Obter<Border>("Inicio").Visibility=EmInicio?Visibility.Visible:Visibility.Collapsed;
                    if(EmInicio) await CarregarLista(false);
                    else { geracao++; carregando=false; Habilitar(); Rodape(); }
                };
            foreach(string origem in new[]{"Apps","Serv","Agend"})
                Obter<RadioButton>(origem).Checked+=async delegate { if(EmInicio) await CarregarLista(true); };
            Busca.TextChanged+=delegate { Filtrar(); };
            Filtro.SelectionChanged+=delegate { Filtrar(); };
            Obter<CheckBox>("Editaveis").Checked+=delegate { Filtrar(); };
            Obter<CheckBox>("Editaveis").Unchecked+=delegate { Filtrar(); };
            Tabela.SelectionChanged+=delegate { Selecionar(); };
            Tabela.SizeChanged+=delegate {
                double area=Math.Max(700,Tabela.ActualWidth-SystemParameters.VerticalScrollBarWidth-4);
                double[] proporcao={0.39,0.235,0.205,0.17};
                for(int col=0;col<proporcao.Length;col++)
                    Tabela.Columns[col].Width=new DataGridLength(Math.Floor(area*proporcao[col]));
            };
            Botao("Aplicar").Click+=async delegate { await Aplicar(); };
            Botao("Nativo").Click+=delegate { AbrirWindows(); };
            Botao("Autoruns").Click+=delegate { Abrir("https://learn.microsoft.com/"+(Visual.EN?"en-us":"pt-br")+"/sysinternals/downloads/autoruns"); };
            Botao("Salvar").ToolTip=Botao("Copiar").ToolTip="Na inicialização, o relatório inclui as linhas filtradas da lista atual.";
        }

        private void Contar()
        {
            int? n=Sistema.Contar();
            Botao("Contador").Content=n.HasValue ? n+(Visual.EN?" processes   ↗":" processos   ↗") : T("Gerenciador de Tarefas   ↗");
        }

        static string ResumoCpuGamer(Resultado leitura)
        {
            if(leitura==null || leitura.Areas==null || leitura.Areas.Length<4)return "";
            return T(leitura.Areas[2].Nome)+"  ·  "+T(leitura.Areas[2].Estado)+"      /      CFG  ·  "+T(leitura.Areas[3].Estado);
        }

        // Atalhos nativos continuam disponíveis quando o PC não permite iniciar scripts.
        bool MostrarGamerBasico(Resultado leitura,string motivo)
        {
            var area=SystemParameters.WorkArea;
            var conteudo=new StackPanel { Margin=new Thickness(22) };
            var janela=new Window {
                Owner=Tela, Icon=Tela.Icon, Title="WatchBits  ·  Windows Gamer",
                FontFamily=Tela.FontFamily, FontSize=14, Foreground=Tela.Foreground, Background=Tela.Background,
                Width=Math.Min(660,area.Width), MaxHeight=area.Height, SizeToContent=SizeToContent.Height,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,
                Content=new ScrollViewer { Content=conteudo, VerticalScrollBarVisibility=ScrollBarVisibility.Auto }
            };
            Visual.Recursos(janela);
            conteudo.Children.Add(new TextBlock { Text="Windows Gamer", FontSize=23, FontWeight=FontWeights.SemiBold });
            var info=new TextBlock { TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,8,0,16) };
            info.Text=Visual.EN?"Basic mode. You can still check status and open Windows settings.":"Modo básico. Você ainda pode consultar o estado e abrir as configurações do Windows.";
            conteudo.Children.Add(info);
            var h=leitura==null?null:leitura.Equipamento;
            if(h!=null){
                conteudo.Children.Add(new TextBlock { Text=NomePlano(h.Plano)+"   "+string.Join("  /  ",h.Telas), TextWrapping=TextWrapping.Wrap });
            }
            if(leitura!=null && leitura.Areas!=null && leitura.Areas.Length>=4)
                conteudo.Children.Add(new TextBlock { Text="VBS  ·  "+T(leitura.Areas[1].Estado)+"      /      "+ResumoCpuGamer(leitura), TextWrapping=TextWrapping.Wrap });
            var atalhos=new WrapPanel { Margin=new Thickness(0,16,0,8) };
            conteudo.Children.Add(atalhos);
            Action<string,string,Action> adicionar=(pt,en,acao)=>{
                var botao=new Button { Content=Visual.EN?en:pt, Style=(Style)Tela.FindResource("Compacto"), Margin=new Thickness(0,0,8,8) };
                botao.Click+=delegate{acao();};
                atalhos.Children.Add(botao);
            };
            adicionar("Modo de Jogo","Game Mode",()=>Abrir("ms-settings:gaming-gamemode"));
            adicionar("Gráficos","Graphics",()=>Abrir("ms-settings:display-advancedgraphics"));
            adicionar("Telas","Displays",()=>Abrir("ms-settings:display-advanced"));
            adicionar("Capturas","Captures",()=>Abrir("ms-settings:gaming-gamedvr"));
            adicionar("Energia","Power",()=>Abrir(Path.Combine(Environment.SystemDirectory,"powercfg.cpl")));
            adicionar("Isolamento do núcleo","Core isolation",()=>Abrir("windowsdefender://coreisolation"));
            adicionar("CFG por aplicativo","Per-app CFG",()=>Abrir("windowsdefender://exploitprotection"));
            adicionar("Revisar mitigações de CPU →","Review CPU mitigations →",()=>janela.DialogResult=true);
            conteudo.Children.Add(new Expander {
                Header=Visual.EN?"Why is the full panel unavailable?":"Por que o painel completo não abriu?",
                Content=new TextBlock { Text=motivo, TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,8,0,0) }
            });
            return janela.ShowDialog()==true;
        }

        internal static async Task<bool> AbrirScript(bool cpu,Resultado leitura=null)
        {
            var exe=Assembly.GetExecutingAssembly();
            string nome=cpu ? "WatchBits-CPU.ps1" : "Windows-Gamer.ps1";
            // Um pendrive pode ser somente leitura ou ainda conter scripts de outra versão.
            string caminho=Path.Combine(Path.GetTempPath(),"WatchBits-"+Guid.NewGuid().ToString("N")+"-"+nome);
            byte[] codigo;
            using(var referencia=exe.GetManifestResourceStream(nome))
            using(var memoria=new MemoryStream())
            {
                if(referencia==null)throw new FileNotFoundException(nome);
                referencia.CopyTo(memoria);
                codigo=memoria.ToArray();
            }
            bool criado=false;
            try
            {
                using(var arquivo=new FileStream(caminho,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    criado=true;
                    arquivo.Write(codigo,0,codigo.Length);
                }
                using(var arq=new FileStream(caminho,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    if(arq.Length!=codigo.Length || !new BinaryReader(arq).ReadBytes(codigo.Length).SequenceEqual(codigo))
                        throw new IOException(Visual.EN?"Could not verify the temporary copy of "+nome:"Não foi possível validar a cópia temporária de "+nome);
                    var inicio=new ProcessStartInfo {
                        FileName=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                        Arguments="-NoLogo -NoProfile -NonInteractive -STA -File \""+caminho+"\""+(cpu?" -Painel":""),
                        WorkingDirectory=Environment.SystemDirectory, UseShellExecute=false, CreateNoWindow=true,
                        RedirectStandardError=true
                    };
                    inicio.EnvironmentVariables["WATCHBITS_UI_LANG"]=Visual.EN?"en":"pt";
                    inicio.EnvironmentVariables["WATCHBITS_UI_THEME"]=Visual.Dark?"dark":"light";
                    if(!cpu){
                        inicio.EnvironmentVariables["WATCHBITS_GAMER_ORIGEM"]="WatchBits";
                        inicio.EnvironmentVariables["WATCHBITS_GAMER_CPU"]=ResumoCpuGamer(leitura);
                        var h=leitura==null?null:leitura.Equipamento;
                        inicio.EnvironmentVariables["WATCHBITS_GAMER_TELAS"]=h==null?"":string.Join("     /     ",h.Telas);
                        inicio.EnvironmentVariables["WATCHBITS_GAMER_ENERGIA"]=h==null?"":NomePlano(h.Plano);
                    }
                    using(var processo=Process.Start(inicio))
                    {
                        string erro=await processo.StandardError.ReadToEndAsync();
                        await Task.Run(()=>processo.WaitForExit());
                        if(!cpu && processo.ExitCode==24)return true;
                        if(processo.ExitCode!=0){
                            if(erro.Contains("PSSecurityException") || erro.Contains("UnauthorizedAccess"))
                                throw new IOException(Visual.EN?"Windows PowerShell blocked the script. Check permissions and the execution policy on this PC.":"O Windows PowerShell bloqueou o script. Confira as permissões e a política de execução deste PC.");
                            throw new IOException((Visual.EN?"Windows PowerShell could not open the panel.\n":"O Windows PowerShell não conseguiu abrir o painel.\n")+erro.Trim());
                        }
                        return false;
                    }
                }
            }
            finally {
                if(criado)try{File.Delete(caminho);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }

        private void Rodape()
        {
            Texto("Rodape").Text=carregando || ocupado ? T("Consultando o Windows…") :
                EmInicio ? T("Lista atualizada em ")+instanteLista :
                dados!=null ? T("Última consulta em ")+dados.Instante : T("Consulta indisponível.");
        }

        private void Habilitar()
        {
            bool livre=!mudando && !ocupado && !carregando;
            Botao("Atualizar").IsEnabled=livre;
            Botao("Salvar").IsEnabled=Botao("Copiar").IsEnabled=livre && (EmInicio ? inventario!=null : dados!=null);
            Obter<ProgressBar>("Progresso").Visibility=livre ? Visibility.Collapsed : Visibility.Visible;
            Obter<WrapPanel>("Comandos").IsEnabled=livre;
            Obter<Border>("Inicio").IsEnabled=!mudando;
            Obter<RadioButton>("VerProtecoes").IsEnabled=Obter<RadioButton>("VerInicio").IsEnabled=!mudando;
            Botao("Elevar").IsEnabled=!Sistema.Admin && !mudando;
        }

        private async Task Recarregar()
        {
            Contar();
            if(EmInicio) await CarregarLista(false);
            else await Atualizar();
        }

        private void Abrir(string alvo)
        {
            try { Process.Start(new ProcessStartInfo(alvo){UseShellExecute=true, WorkingDirectory=Environment.SystemDirectory}); }
            catch(Exception ex) { Avisar(ex); }
        }

        private void Elevar(){Elevar(null);}
        private void Elevar(string destino)
        {
            if(Sistema.Admin) return;
            try {
                string pagina=destino??(EmInicio ? (Classe=="Serviços"?"Serv":Classe=="Tarefas"?"Agend":"Apps") : "Tab"+atual);
                var p=Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--pagina "+pagina)
                    { UseShellExecute=true, Verb="runas", WorkingDirectory=Environment.SystemDirectory });
                if(p!=null) { p.Dispose(); Tela.Close(); }
            }
            catch(Win32Exception ex) { if(ex.NativeErrorCode!=1223) Avisar(ex); }
            catch(Exception ex) { Avisar(ex); }
        }

        internal void AbrirPagina(string id)
        {
            if(id=="Tweaks"){if(dados!=null)WindowsTweaks();else abrirTweaks=true;return;}
            if(id=="Serv" || id=="Agend" || id=="Apps")
            {
                Obter<RadioButton>(id).IsChecked=true;
                Obter<RadioButton>("VerInicio").IsChecked=true;
            }
            else if(id=="Tab1" || id=="Tab2" || id=="Tab3") Obter<RadioButton>(id).IsChecked=true;
        }

        private void AbrirWindows()
        {
            if(Classe=="Aplicativos") Abrir("ms-settings:startupapps");
            else Abrir(Path.Combine(Environment.SystemDirectory,Classe=="Serviços"?"services.msc":"taskschd.msc"));
        }

        private Button Comando(string rotulo,Action acao)
        {
            var b=new Button{Content=T(rotulo),Style=(Style)Tela.FindResource("Compacto"),Margin=new Thickness(0,0,8,8)};
            b.Click+=delegate{acao();};
            Obter<WrapPanel>("Comandos").Children.Add(b);
            return b;
        }

        internal void Acoes(int indice)
        {
            Obter<WrapPanel>("Comandos").Children.Clear();
            if(indice==2)
            {
                var perfis=Comando("Gerenciar perfis de CPU   ↗", async delegate {
                    try {
                        Tela.IsEnabled=false;
                        await AbrirScript(true);
                        if(Tela.IsVisible) await Atualizar();
                    }
                    catch(Exception ex){ Avisar(ex); }
                    finally { Tela.IsEnabled=true; }
                });
                perfis.ToolTip=T("Perfis, prévia, backups, restauração e verificação oficial");
                if(!Sistema.Admin) Comando("Abrir como administrador",Elevar);
            }
            if(indice==0) Comando("Abrir Microsoft Defender   ↗",()=>Abrir("windowsdefender://threat"));
            if(indice==3) Comando("Proteção contra exploits   ↗",()=>Abrir("windowsdefender://exploitprotection"));
            if(indice!=1) return;
            Comando("Isolamento do núcleo   ↗",()=>Abrir("windowsdefender://coreisolation"));
            if(dados==null) return;
            try
            {
                int? antes=Sistema.LerVbs();
                string bloqueio=Sistema.RestricaoVbs();
                if(bloqueio!=null) { Texto("Nota").Text+=" "+T(bloqueio); return; }
                if(antes!=1) Comando("Ativar VBS",()=>MudarVbs(antes,1));
                if(antes!=0) Comando("Desativar VBS",()=>MudarVbs(antes,0));
                if(antes!=null) Comando("Usar padrão",()=>MudarVbs(antes,null)).ToolTip=T("Remover a preferência local de VBS");
                var linha=new Medida{Item="Configuração local do VBS",Valor=Sistema.EstadoVbs(antes),Sinal="Normal"};
                Obter<StackPanel>("Linhas").Children.Insert(0,Linha(linha));
            }
            catch { Texto("Nota").Text+=T(" Configuração local indisponível."); }
        }

        private bool Perguntar(string titulo,string texto)
        {
            titulo=T(titulo);
            texto=string.Join("\n",texto.Split('\n').Select(T));
            if(confirmar!=null) return confirmar(titulo,texto);
            return MessageBox.Show(Tela,texto,titulo,MessageBoxButton.YesNo,MessageBoxImage.Question,
                MessageBoxResult.No)==MessageBoxResult.Yes;
        }

        private void MudarVbs(int? antes,int? depois)
        {
            if(!Sistema.Admin)
            {
                if(Perguntar("Permissão de administrador","Abrir o WatchBits como administrador? Selecione a ação novamente na janela elevada.")) Elevar();
                return;
            }
            string msg=depois==0 ? "Desativar o VBS reduz o isolamento das proteções dependentes." :
                depois==1 ? "Solicitar a ativação do VBS neste computador." : "Remover a preferência local e deixar a decisão para o Windows.";
            if(!Perguntar("Configuração do VBS",msg+"\n\n"+T(Sistema.EstadoVbs(antes))+"  →  "+T(Sistema.EstadoVbs(depois))+
                "\n\nAplica-se após reiniciar. A integridade da memória, o Credential Guard e políticas do sistema podem manter o VBS ativo. Esses controles serão preservados.\n\nConfirmar a mudança local?")) return;
            try {
                Sistema.AplicarVbs(antes,depois);
                dados.ConfiguracaoVbs=Sistema.EstadoVbs(depois);
                Detalhar(1);
                Texto("Nota").Text=T("Preferência salva. Reinicie o PC quando for conveniente e verifique o estado do VBS novamente.");
                MessageBox.Show(Tela,Texto("Nota").Text,"WatchBits",MessageBoxButton.OK,MessageBoxImage.Information);
            }
            catch(Exception ex) { Avisar(ex); }
        }

        string[] opcoesFiltro, opcoesModo;
        void NomeLista(string classe)
        {
            Botao("Nativo").Content=T(classe=="Serviços"?"Abrir Serviços   ↗":classe=="Tarefas"?"Abrir Agendador   ↗":"Apps de inicialização   ↗");
            Tabela.Columns[1].Header=T(classe=="Serviços"?"Agora":classe=="Tarefas"?"Gatilho":"Origem");
            Tabela.Columns[2].Header=T(classe=="Serviços"?"Tipo de início":"Inicialização");
        }
        void Categorias(string classe,int indice)
        {
                opcoesFiltro=classe=="Serviços"?new[]{"Todos os serviços","Automáticos","Manuais","Desativados","Em execução"}:
                    classe=="Tarefas"?new[]{"Boot, logon e sessão","Todas as tarefas","Boot","Logon","Sessão","Desabilitadas"}:
                    new[]{"Todos os aplicativos","Habilitados","Desabilitados","Registro","Pasta Inicializar"};
            Filtro.ItemsSource=opcoesFiltro.Select(T).ToArray();
            Filtro.SelectedIndex=indice;
        }

        internal async Task CarregarLista(bool limpar,string manter=null)
        {
            int minha=++geracao;
            string classe=Classe;
            string id=manter ?? (limpar ? null : Tabela.SelectedItem==null ? null : ((Entrada)Tabela.SelectedItem).Chave);
            carregando=true;
            inventario=null;
            visiveis=new Entrada[0];
            Tabela.ItemsSource=null;
            Texto("Contagem").Text=(Visual.EN?"Checking ":"Consultando ")+T(classe).ToLower()+"…";
            Habilitar();
            Rodape();
            NomeLista(classe);
            if(limpar || Filtro.ItemsSource==null)
            {
                Busca.Clear();
                Obter<CheckBox>("Editaveis").IsChecked=false;
                Categorias(classe,0);
            }
            Selecionar();
            try
            {
                var lista=await Task.Run(()=>lerLista(classe));
                if(geracao!=minha) return;
                inventario=lista;
                instanteLista=DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                processosLista=Sistema.Contar();
                Contar();
                Filtrar();
                if(id!=null)
                {
                    var anterior=visiveis.FirstOrDefault(i=>i.Chave==id);
                    if(anterior!=null) { Tabela.SelectedItem=anterior; Tabela.ScrollIntoView(anterior); }
                }
            }
            catch(Exception ex) { if(geracao==minha) { Texto("Contagem").Text=(Visual.EN?"Could not check ":"Falha ao consultar ")+T(classe); Avisar(ex); } }
            finally { if(geracao==minha) { carregando=false; Habilitar(); Rodape(); } }
        }

        private static bool InicioTarefa(Entrada e)
        {
            return e.Origem.Contains("Boot") || e.Origem.Contains("Logon") || e.Origem.Contains("Sessão");
        }

        private void Filtrar()
        {
            string busca=Busca.Text.Trim();
            Texto("DicaBusca").Visibility=busca.Length==0 ? Visibility.Visible : Visibility.Collapsed;
            if(inventario==null) return;
            IEnumerable<Entrada> q=inventario.Itens;
            if(Obter<CheckBox>("Editaveis").IsChecked==true) q=q.Where(e=>e.Alterar!=null);
            if(busca!="") q=q.Where(e=>(e.Nome+" "+e.Detalhe+" "+e.Origem+" "+e.OrigemTela).IndexOf(busca,StringComparison.CurrentCultureIgnoreCase)>=0);
            string f=Filtro.SelectedIndex<0?null:opcoesFiltro[Filtro.SelectedIndex];
            switch(f)
            {
                case "Automáticos": case "Habilitados": q=q.Where(e=>e.Ativa==true); break;
                case "Manuais": q=q.Where(e=>e.Estado=="Manual"); break;
                case "Desativados": q=q.Where(e=>e.Estado=="Desativado"); break;
                case "Em execução": q=q.Where(e=>e.Origem==f); break;
                case "Desabilitadas": case "Desabilitados": q=q.Where(e=>e.Ativa==false); break;
                case "Registro": q=q.Where(e=>!e.Origem.StartsWith("Inicializar")); break;
                case "Pasta Inicializar": q=q.Where(e=>e.Origem.StartsWith("Inicializar")); break;
                case "Boot, logon e sessão": q=q.Where(InicioTarefa); break;
                case "Boot": case "Logon": case "Sessão": q=q.Where(e=>e.Origem.Contains(f)); break;
            }
            visiveis=q.OrderByDescending(e=>e.Ativa==true).ThenBy(e=>e.Nome,StringComparer.CurrentCultureIgnoreCase).ToArray();
            Tabela.ItemsSource=visiveis;
            int ligados=visiveis.Count(e=>e.Ativa==true);
            string tipo=Classe=="Serviços"?" automático":Classe=="Tarefas"?" habilitada":" habilitado";
            string quantidade=visiveis.Length+(Visual.EN?" of ":" de ")+inventario.Itens.Count+(Visual.EN?" listed    ·    ":" na lista    ·    ")+ligados+
                 (Visual.EN?(Classe=="Serviços"?" automatic":" enabled"):tipo+(ligados==1?"":"s"));
            if(inventario.Falhas.Count>0) quantidade+=Visual.EN?"    ·    Partial results ("+inventario.Falhas.Count+" errors)":"    ·    Leitura parcial ("+inventario.Falhas.Count+" falhas)";
            Texto("Contagem").Text=quantidade;
            Texto("Contagem").ToolTip=inventario.Falhas.Count==0?null:string.Join("\n",inventario.Falhas.Take(8));
            Selecionar();
        }

        private void Selecionar()
        {
            var e=Tabela.SelectedItem as Entrada;
            Button aplicar=Botao("Aplicar");
            bool editar=e!=null && e.Alterar!=null;
            bool elevar=editar && e.Admin && !Sistema.Admin;
            Modo.Visibility=editar && e.Servico && !elevar?Visibility.Visible:Visibility.Collapsed;
            if(Modo.Visibility==Visibility.Visible)
            {
                opcoesModo=new[]{"Automático","Manual","Desativado"}.Where(t=>t!=e.Estado).ToArray();
                Modo.ItemsSource=opcoesModo.Select(T).ToArray();
                Modo.SelectedIndex=0;
            }
            Texto("Item").Text=e!=null ? e.Nome+"   ·   "+e.EstadoTela : T("Selecione uma linha para ver os detalhes");
            Texto("Local").Text=e!=null?e.Detalhe:Classe=="Tarefas"?T("O filtro inicial inclui tarefas de boot, logon e mudança de sessão."):
                Classe=="Serviços"?T("Alterar o tipo de início preserva os processos em execução."):T("Entradas do Registro e das pastas Inicializar. Veja também Apps de inicialização.");
            Texto("Local").ToolTip=e==null?null:e.Detalhe+"\n"+T(e.Motivo);
            Texto("Item").ToolTip=e==null?null:e.Nome;
            aplicar.IsEnabled=e!=null;
            aplicar.ToolTip=e==null ? null : T(e.Motivo);
            aplicar.Content=T(e==null?"Ajustar":!editar?"Abrir no Windows   ↗":elevar?"Abrir como administrador":e.Servico?"Aplicar":e.Ativa==true?"Desabilitar":"Habilitar");
        }

        private async Task Aplicar()
        {
            var e=Tabela.SelectedItem as Entrada;
            if(e==null || mudando || carregando || ocupado) return;
            if(e.Alterar==null) { AbrirWindows(); return; }
            if(e.Admin && !Sistema.Admin) { Elevar(); return; }
            string alvo=e.Servico?(Modo.SelectedIndex<0?null:opcoesModo[Modo.SelectedIndex]):e.Ativa==true?"Desativar":"Ativar";
            if(alvo==null) return;
            string efeito=e.Servico?"Muda o tipo de início. Os serviços em execução continuam ativos.":
                e.Categoria=="Tarefas"?"A alteração vale para todos os gatilhos desta tarefa.":"A alteração passa a valer no próximo logon.";
            if(!Perguntar("Confirmar ajuste",e.Nome+"\n"+e.OrigemTela+"   ·   "+e.EstadoTela+"  →  "+T(alvo)+
                "\n\n"+e.Detalhe+"\n\n"+efeito+"\n\nAplicar somente a este item?")) return;
            mudando=true;
            Habilitar();
            bool ok=false;
            try { await Task.Run(()=>e.Alterar(alvo)); ok=true; }
            catch(Exception ex)
            {
                if(ex is UnauthorizedAccessException || ex.HResult==unchecked((int)0x80070005))
                    Avisar(new UnauthorizedAccessException("Acesso negado. Verifique as permissões do item ou abra o painel como administrador."));
                else Avisar(ex);
            }
            try { await CarregarLista(false,e.Chave); }
            finally
            {
                mudando=false;
                Habilitar();
            }
            if(ok) Confirmar("Alteração confirmada pelo Windows.");
        }

        private string RelatorioLista(bool json)
        {
            var itens=visiveis.Select(e=>new {e.Nome,Origem=e.OrigemTela,Estado=e.EstadoTela}).ToArray();
            if(json) return new JavaScriptSerializer().Serialize(new{
                Instante=instanteLista, Processos=processosLista, Grupo=T(Classe),
                Filtro=Filtro.SelectedItem, Exibidos=itens.Length, Total=inventario.Itens.Count,
                Falhas=inventario.Falhas.Count, Itens=itens
            });
            var s=new StringBuilder();
            s.AppendLine("WatchBits    /    "+T("Inicialização").ToUpperInvariant()+"    /    "+T(Classe).ToUpperInvariant());
            s.AppendLine(instanteLista+"   ·   "+processosLista+" "+T("Processos").ToLower());
            s.AppendLine(Texto("Contagem").Text).AppendLine();
            foreach(var linha in itens) s.AppendLine(linha.Nome+"   |   "+linha.Origem+"   |   "+linha.Estado);
            return s.ToString();
        }
    }
}
