using System;
using System.Linq;
using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace WatchBits
{
    public sealed partial class Equipamento
    {
        public long? MinutosLigado {get;set;}
        public bool? ReinicioWindowsUpdate {get;set;}
        public string EstadoPawnIO {get;set;}
        internal string Tempo(){
            if(!MinutosLigado.HasValue)return "";
            long m=MinutosLigado.Value;
            return (Visual.EN?"Uptime ":"Ligado há ")+(m>=1440?m/1440+" d "+m/60%24+" h":m>=60?m/60+" h "+m%60+" min":m+" min");
        }
        internal string Reinicio(){
            if(ReinicioWindowsUpdate==true)return Visual.EN?"Windows Update requires a restart":"Windows Update pede reinício";
            if(ReinicioWindowsUpdate==false)return Visual.EN?"No restart requested by Windows Update":"Sem pedido de reinício do Windows Update";
            return Visual.EN?"Windows Update restart status unknown":"Reinício do Windows Update não confirmado";
        }
        internal string Pawn(){
            if(EstadoPawnIO=="Running")return Visual.EN?"running":"em execução";
            if(EstadoPawnIO=="Stopped")return Visual.EN?"stopped":"parado";
            if(PawnIO==true)return Visual.EN?"detected":"detectado";
            if(PawnIO==false && EstadoPawnIO=="Absent")return Visual.EN?"not detected":"não detectado";
            return Visual.EN?"unknown":"sem leitura";
        }
    }

    internal static partial class Inventario
    {
        [DllImport("kernel32.dll")]internal static extern ulong GetTickCount64();
        static bool? PedeReinicio(){
            var tipo=Type.GetTypeFromProgID("Microsoft.Update.SystemInfo");
            if(tipo==null)return null;
            object consulta=Activator.CreateInstance(tipo);
            try{return (bool)((dynamic)consulta).RebootRequired;}
            finally{Marshal.ReleaseComObject(consulta);}
        }
        static string EstadoDriver(){
            using(var q=new ManagementObjectSearcher(Cim,"SELECT State FROM Win32_SystemDriver WHERE Name='PawnIO'")){
                q.Options.Timeout=TimeSpan.FromSeconds(2);
                using(var itens=q.Get())foreach(ManagementObject item in itens)using(item)return Convert.ToString(item["State"]);
            }
            return "Absent";
        }
    }

    internal sealed partial class Painel
    {
        internal static DateTime? DataUtil(string texto,DateTime hoje){
            DateTime data;
            if(!DateTime.TryParseExact(texto,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out data) ||
                data.Year<1980 || data>hoje.Date)return null;
            return data;
        }
        internal static bool RevisarData(DateTime? data,int meses,DateTime hoje){
            return data.HasValue && data.Value<=hoje.Date.AddMonths(-meses);
        }
        void DataNoTopo(string id,string titulo,DateTime? data,int meses,string dica)
        {
            var t=Texto(id);
            bool revisar=RevisarData(data,meses,DateTime.Today);
            t.Text=titulo+(data.HasValue?"  ·  "+data.Value.ToString("MM/yyyy",CultureInfo.InvariantCulture):"");
            t.Foreground=Tinta(revisar?"#905300":"#52657B");
            t.FontWeight=revisar?FontWeights.SemiBold:FontWeights.Normal;
            if(revisar)t.Text+="  !";
            t.ToolTip=dica;
        }
        void Cabecalho(Equipamento pc,string sistema)
        {
            var so=Texto("TituloSistema");
            so.Text=T("Sistema")+(pc.ReinicioWindowsUpdate==true?(Visual.EN?"  ·  Restart pending":"  ·  Reinício pendente"):
                pc.MinutosLigado.HasValue?"  ·  "+pc.Tempo():"");
            so.Foreground=Tinta(pc.ReinicioWindowsUpdate==true?"#905300":"#52657B");
            Botao("AbrirWindowsUpdate").ToolTip=sistema+"\n"+pc.Tempo()+"\n"+pc.Reinicio()+"\n"+
                (Visual.EN?"Open Windows Update  ↗":"Abrir Windows Update  ↗");
            var bios=DataUtil(pc.Bios.Split(new[]{"  ·  "},StringSplitOptions.None).Last(),DateTime.Today);
            var driver=pc.DriversVideo.Select(d=>DataUtil(d.Data,DateTime.Today)).Min();
            string nota=Visual.EN?"Age is a review prompt. Check the manufacturer's release list.":"A idade é um sinal para conferir a versão no fabricante.";
            var placa=Texto("Placa");
            placa.ToolTip+="\n"+(Visual.EN?"Review after 24 months. ":"Revisar a partir de 24 meses. ")+nota;
            DataNoTopo("TituloPlaca",T("Placa-mãe e BIOS"),bios,24,placa.ToolTip.ToString());
            var video=Texto("Driver");
            video.ToolTip=(pc.DriversVideo.Length>1?(Visual.EN?"Oldest known driver date in heading.\n":"O título mostra a data mais antiga conhecida.\n"):"")+
                video.ToolTip+"\n"+(Visual.EN?"Review after 12 months. ":"Revisar a partir de 12 meses. ")+nota;
            DataNoTopo("TituloDriver","Driver",driver,12,video.ToolTip.ToString());
            AlertasDisco(pc);
            Botao("AbrirDisco").ToolTip=DicaDiscos(pc);
        }
        void AlertasDisco(Equipamento pc)
        {
            string avisos=pc.AlertaDiscos();
            var status=Texto("AlertaDisco");
            status.Text=avisos;
            status.Foreground=Tinta("#B12532");
            status.Visibility=avisos==""?Visibility.Collapsed:Visibility.Visible;
            var alerta=pc.Discos.Any(d=>d.Windows && d.Alerta);
            Texto("Disco").Foreground=alerta?Tinta("#B12532"):Tinta("#162439");
        }

        static TextBlock DetalheDisco(DiscoPc disco)
        {
            bool alerta=!disco.Offline && disco.Volumes.Any(v=>v.PoucoEspaco || v.Estado==1 || v.Estado==2);
            var linha=new TextBlock{TextWrapping=TextWrapping.Wrap,FontSize=13,Foreground=Tinta("#52657B")};
            linha.Inlines.Add(new Run(disco.VolumesTexto()){
                Foreground=Tinta(alerta?"#B12532":"#52657B"),FontWeight=alerta?FontWeights.SemiBold:FontWeights.Normal});
            if(!disco.Offline){
                linha.Inlines.Add("    ·    ");
                linha.Inlines.Add(new Run(disco.Saude.Resumo()){
                    Foreground=Tinta(disco.Saude.Alerta?"#B12532":disco.Saude.LeituraParcial?"#905300":disco.Saude.SmartOk==true?"#066846":"#52657B")});
            }
            return linha;
        }

        // A dica e a aba Sensores compartilham a mesma consulta por disco até F5.
        async void ComplementarSata(Equipamento pc)
        {
            var alvos=pc.Discos.Where(d=>!d.Windows && d.Complementar).ToArray();
            if(alvos.Length==0)return;
            foreach(var d in alvos)d.Consultado=true;
            foreach(var d in alvos){
                if(dados==null || dados.Equipamento!=pc)return;
                try{
                    var lido=await SaudeUnidade.LerSmartAsync(()=>SaudeUnidade.ConsultarSata(d));
                    if(dados==null || dados.Equipamento!=pc)return;
                    if(lido!=null)d.Saude=lido;
                }catch(Exception){ /* Mantém a leitura nativa se o disco ou a política não permitirem SMART. */ }
            }
            if(dados==null || dados.Equipamento!=pc)return;
            AlertasDisco(pc);
            var dica=Botao("AbrirDisco").ToolTip as ToolTip;
            if(dica!=null)dica.Content=ConteudoDiscos(pc);
            if(tweaks!=null && tweaks.EmSensores && Visivel("Tweaks")==Visibility.Visible)tweaks.AtualizarDiscos();
        }

        StackPanel ConteudoDiscos(Equipamento pc)
        {
            var itens=new StackPanel();
            foreach(var d in pc.Discos){
                var bloco=new StackPanel();
                bloco.Children.Add(new TextBlock{Text=d.Linha1(),TextWrapping=TextWrapping.Wrap,FontWeight=FontWeights.SemiBold,
                    Foreground=Tinta("#162439"),FontSize=13});
                var detalhe=DetalheDisco(d);
                detalhe.Margin=new Thickness(0,3,0,0);
                bloco.Children.Add(detalhe);
                itens.Children.Add(new Border{Padding=new Thickness(3,7,3,7),BorderThickness=new Thickness(0,0,0,1),
                    BorderBrush=Tinta("#DBE3EE"),Child=bloco});
            }
            if(pc.Discos.Length==0)itens.Children.Add(new TextBlock{Text=Visual.EN?"Disk list unavailable":"Lista de discos indisponível"});
            itens.Children.Add(new TextBlock{Text=Visual.EN?"Click for sensors and drive details":"Clique para ver sensores e detalhes das unidades",
                Foreground=Tinta("#007F9E"),FontSize=12,Margin=new Thickness(3,8,0,2)});
            return itens;
        }
        ToolTip DicaDiscos(Equipamento pc)
        {
            var dica=new ToolTip{Content=ConteudoDiscos(pc),Padding=new Thickness(12,5,12,8),Background=Tinta("#FFFFFF"),Foreground=Tinta("#162439"),
                BorderBrush=Tinta("#CAD5E3"),MaxWidth=Math.Min(650,SystemParameters.WorkArea.Width*0.85)};
            dica.Opened+=delegate{ComplementarSata(pc);};
            return dica;
        }
    }
}
