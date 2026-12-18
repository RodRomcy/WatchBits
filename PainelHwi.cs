using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        bool lendoHwi;
        void PrepararSensores()
        {
            var relogio=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
            relogio.Tick+=async delegate{
                if(lendoHwi || dados==null || ocupado || mudando || Tela.WindowState==WindowState.Minimized)return;
                var pc=dados.Equipamento;
                lendoHwi=true;
                try{
                    // Sem mapa, enumerar processos apenas ao exibir o diagnóstico de conexão.
                    string anterior=EmSecoes && secoes!=null && secoes.Atual=="Sensors"?null:pc.EstadoHWiNFO;
                    var leitura=await Task.Run(()=>HwiLeitura.Ler(anterior));
                    if(!Tela.IsVisible || dados==null || dados.Equipamento!=pc)return;
                    pc.AplicarHwi(leitura);
                    Indicadores(pc);
                    if(EmSecoes && secoes!=null && secoes.Atual=="Sensors")secoes.DesenharHwi(pc);
                }finally{lendoHwi=false;}
            };
            Tela.Loaded+=delegate{relogio.Start();};
            Tela.Closed+=delegate{relogio.Stop();};
        }

        sealed partial class SecoesPainel
        {
            StackPanel painelHwi;
            string MensagemHwi(string estado)
            {
                switch(estado){
                    case "Preparing":return L("Verificando a cópia portátil…","Checking portable copy…");
                    case "Failed":return L("Falha ao iniciar. Confira as permissões da pasta e do arquivo INI.","Launch failed. Check folder and INI file permissions.");
                    case "Elevation":return L("O HWiNFO requer administrador. Use o botão no rodapé.","HWiNFO requires administrator rights. Use the button below.");
                    case "Untrusted":return L("Inicialização bloqueada. Verifique a assinatura da REALiX e a versão (7 ou superior).","Launch blocked. Check the REALiX signature and version (7 or later).");
                    case "SharingOff":return L("Abra Sensores e ative Shared Memory Support nas configurações gerais do HWiNFO.","Open Sensors and enable Shared Memory Support in HWiNFO General Settings.");
                    case "Stale":return L("Leitura parada. Confira os sensores e o compartilhamento no HWiNFO.","Readings stopped. Check sensors and sharing in HWiNFO.");
                    case "Denied":return L("Sem acesso à memória compartilhada do HWiNFO.","Access to HWiNFO shared memory denied.");
                    case "Busy":return L("Aguardando nova leitura…","Waiting for next reading…");
                    case "Invalid":return L("Formato de leitura incompatível ou incompleto.","Unsupported or incomplete readings.");
                    case "Stopped":return L("Monitoramento encerrado.","Monitoring stopped.");
                    case "NoMatch":return L("Conectado. Nenhuma temperatura ou rotação compatível.","Connected. No supported temperatures or fan readings.");
                    default:return L("Opcional. Abra o HWiNFO com Shared Memory Support ou coloque o EXE portátil ao lado do WatchBits e reabra o painel.",
                        "Optional. Start HWiNFO with Shared Memory Support or place its portable EXE next to WatchBits and restart the dashboard.");
                }
            }
            static string NomeSensor(SensorPc s)
            {
                return s.Nome.Split(new[]{"  ·  "},StringSplitOptions.None).Last();
            }
            internal void DesenharHwi(Equipamento pc)
            {
                Texto("Status",L("Somente leitura   ·   ","Read only   ·   ")+pc.Sensores.Length+L(" sensores"," sensors"));
                painelHwi.Children.Clear();
                var sensores=pc.Sensores.Where(x=>x.Origem=="HWiNFO").ToArray();
                var estado=pc.EstadoHWiNFO;
                if((estado==null || estado=="Absent") && pai.hwi.Aviso!=null)estado=pai.hwi.Aviso;
                bool vivo=estado=="Live" && sensores.Length>0;
                DateTimeOffset hora;
                string mensagem=vivo && DateTimeOffset.TryParse(pc.AmostraHWiNFO,out hora)?
                    L("Ao vivo  ·  ","Live  ·  ")+hora.ToLocalTime().ToString("HH:mm:ss")+L("     Atual / máxima da sessão","     Current / session maximum"):
                    MensagemHwi(estado);
                var barra=new DockPanel();
                var marca=Rotulo("HWiNFO",true,"#1347AA");
                marca.Margin=new Thickness(0,0,15,0);
                barra.Children.Add(marca);
                barra.Children.Add(Rotulo(mensagem,false,vivo?"#066846":estado=="Absent" || estado==null?"#52657B":"#905300"));
                painelHwi.Children.Add(new Border{CornerRadius=new CornerRadius(6),Background=Tinta("#EFF4FD"),
                    Margin=new Thickness(0,0,2,4),Padding=new Thickness(10,7,10,7),Child=barra});
                if(!vivo)return;
                foreach(string classe in new[]{"Cpu","Gpu","Fan","Motherboard"}){
                    var itens=sensores.Where(s=>s.Grupo==classe).ToArray();
                    if(itens.Length==0)continue;
                    var grade=new Grid{Margin=new Thickness(10,3,6,4)};
                    grade.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(110)});
                    grade.ColumnDefinitions.Add(new ColumnDefinition());
                    Em(grade,0,Rotulo(classe=="Cpu"?"CPU":classe=="Gpu"?"GPU":classe=="Fan"?L("Ventoinhas","Fans"):L("Placa-mãe","Motherboard"),true));
                    var valores=new WrapPanel();
                    foreach(var s in itens){
                        string nome=classe=="Gpu"?s.Nome:NomeSensor(s);
                        // Os núcleos individuais continuam disponíveis nos relatórios.
                        if(classe=="Cpu" && nome.StartsWith("Core ",StringComparison.OrdinalIgnoreCase)
                            && nome.Length>5 && (char.IsDigit(nome[5]) || nome[5]=='#')
                            && itens.Any(x=>NomeSensor(x).IndexOf("Package",StringComparison.OrdinalIgnoreCase)>=0 ||
                                NomeSensor(x).IndexOf("Tctl",StringComparison.OrdinalIgnoreCase)>=0))continue;
                        var texto=Rotulo(nome+"   "+s.Valor.ToString("0.#")+(s.Maximo.HasValue?" / "+s.Maximo.Value.ToString("0.#"):"")+" "+s.Unidade,true,"#007F9E");
                        texto.Margin=new Thickness(0,1,19,3);
                        texto.ToolTip="HWiNFO  ·  "+s.Nome;
                        valores.Children.Add(texto);
                    }
                    Em(grade,1,valores);
                    painelHwi.Children.Add(grade);
                }
            }
        }
    }
}
