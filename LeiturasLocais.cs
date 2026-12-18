using System;
using System.Linq;
using System.Threading.Tasks;

namespace WatchBits
{
    internal sealed class LeituraLocal
    {
        internal LeituraMonitor Monitor;
        internal SensorPc[] Itens;
        internal string Instante;
    }

    internal sealed class ColetaLocal : IDisposable
    {
        readonly MonitorIntegrado integrado=new MonitorIntegrado();
        readonly object controle=new object();
        readonly Func<LeituraMonitor> monitor;
        readonly Func<SensorPc[]> outros;
        Task<LeituraLocal> ciclo;
        Task<SensorPc[]> consultaWindows;
        bool fechado;

        internal ColetaLocal(Func<LeituraMonitor> lerMonitor=null,Func<SensorPc[]> lerOutros=null)
        {
            monitor=lerMonitor??integrado.Consultar;
            outros=lerOutros??SensorPc.Ler;
        }

        internal Task<LeituraLocal> Ler()
        {
            lock(controle){
                if(fechado)return Task.FromResult<LeituraLocal>(null);
                // F5 e o temporizador compartilham a mesma solicitação em andamento.
                if(ciclo==null || ciclo.IsCompleted)ciclo=Consultar();
                return ciclo;
            }
        }

        async Task<LeituraLocal> Consultar()
        {
            var lhm=Task.Run(()=>{try{return monitor();}catch{return new LeituraMonitor();}});
            // Um provedor WMI travado não deve acumular novas tarefas nem congelar o painel.
            var externos=new SensorPc[0];
            if(consultaWindows==null || consultaWindows.IsCompleted){
                consultaWindows=Task.Run(()=>{try{return outros();}catch{return new SensorPc[0];}});
                if(await Task.WhenAny(consultaWindows,Task.Delay(3500)).ConfigureAwait(false)==consultaWindows)
                    externos=consultaWindows.Result;
            }
            var leitura=await lhm.ConfigureAwait(false);
            return new LeituraLocal{Monitor=leitura,Itens=SensorPc.Mesclar(leitura,externos),
                Instante=DateTimeOffset.Now.ToString("o")};
        }

        public void Dispose()
        {
            lock(controle)fechado=true;
            integrado.Dispose();
        }
    }

    public sealed partial class Equipamento
    {
        public string AmostraLocal {get;set;}
        internal void AplicarLocais(LeituraLocal leitura)
        {
            if(leitura==null)return;
            SensoresLocais=leitura.Itens;
            AmostraLocal=leitura.Instante;
            MonitorIntegrado=leitura.Monitor.Ativo;
            PawnIO=leitura.Monitor.PawnIO;
            Sensores=SensoresLocais.Concat(Sensores.Where(s=>s.Origem=="HWiNFO")).ToArray();
        }
    }
}
