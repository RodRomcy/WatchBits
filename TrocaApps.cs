using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace WatchBits
{
    // Regras temporárias. Não inicia o aplicativo nem instala serviço ou tarefa.
    internal sealed class TrocaApps
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr janela,out uint pid);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint acesso,bool herdar,uint pid);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr processo,uint flags,StringBuilder nome,ref int n);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
        internal static string PrimeiroPlano()
        {
            uint pid;
            GetWindowThreadProcessId(GetForegroundWindow(),out pid);
            if(pid==0)return "";
            var h=OpenProcess(0x1000,false,pid); // PROCESS_QUERY_LIMITED_INFORMATION
            if(h==IntPtr.Zero)return "";
            try{
                int tam=32768;
                var nome=new StringBuilder(tam);
                return QueryFullProcessImageName(h,0,nome,ref tam)?nome.ToString():"";
            }finally{CloseHandle(h);}
        }

        internal readonly Dictionary<string,PlanoLido> Regras=new Dictionary<string,PlanoLido>(StringComparer.OrdinalIgnoreCase);
        internal Func<LeituraEnergia> Consultar=Energia.ConsultarPlanos;
        internal Func<Guid> Ativo=Energia.PlanoAtivo;
        internal Action<Guid> Ativar=Energia.AtivarPlano;
        internal Func<PlanoLido,Guid,bool,string> Salvar=CopiaPlano.Guardar;
        internal PlanoLido Inicial,Atual;
        internal bool Rodando {get;private set;}
        internal string Backup;
        Guid pendente;
        static string L(string pt,string en){return LeituraEnergia.L(pt,en);}
        static void Exigir(LeituraEnergia r,PlanoLido p)
        {
            var lido=r.Planos.FirstOrDefault(x=>x.Id==p.Id);
            if(lido==null || !p.MesmoConteudo(lido))
                throw new InvalidOperationException(L("O plano mudou ou foi removido. Atualize os dados.","Plan changed or missing. Refresh data."));
        }
        internal void Iniciar(PlanoLido original)
        {
            if(Rodando || Regras.Count==0 || original==null)throw new InvalidOperationException();
            var r=Consultar();
            Exigir(r,original);
            foreach(var p in Regras.Values)Exigir(r,p);
            if(Ativo()!=original.Id)throw new InvalidOperationException(L("O plano ativo mudou. Use F5.","Active plan changed. Press F5."));
            Backup=Salvar(original,Guid.Empty,true);
            Inicial=Atual=original;
            pendente=Guid.Empty;
            Rodando=true;
        }
        void VerificarControle()
        {
            if(Ativo()!=Atual.Id){
                Rodando=false;
                throw new InvalidOperationException(L("A troca automática parou porque outro programa ou usuário mudou o plano.",
                    "Automatic switching stopped because another program or user changed the plan."));
            }
        }
        internal bool Observar(string caminho,bool tomada)
        {
            if(!Rodando)return false;
            VerificarControle();
            PlanoLido desejado;
            if(!tomada || !Regras.TryGetValue(caminho??"",out desejado))desejado=Inicial;
            if(Atual.Id==desejado.Id){pendente=Guid.Empty;return false;}
            if(tomada && pendente!=desejado.Id){pendente=desejado.Id;return false;}
            Exigir(Consultar(),desejado);
            VerificarControle();
            var antes=Atual;
            try{
                Ativar(desejado.Id);
                if(Ativo()!=desejado.Id)throw new InvalidOperationException(L("O Windows não confirmou a troca.","Windows did not confirm the switch."));
                Atual=desejado;
                pendente=Guid.Empty;
                return true;
            }catch{
                if(Ativo()==desejado.Id)Atual=desejado;
                else Atual=antes;
                throw;
            }
        }
        internal void Parar()
        {
            if(!Rodando)return;
            try{
                VerificarControle();
                if(Atual.Id!=Inicial.Id){
                    Exigir(Consultar(),Inicial);
                    VerificarControle();
                    Ativar(Inicial.Id);
                    if(Ativo()!=Inicial.Id)throw new InvalidOperationException(L("Confira o plano original.","Check original plan."));
                    Atual=Inicial;
                }
            }finally{Rodando=false;}
        }
    }
}
