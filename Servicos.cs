using System;
using System.Management;
using System.Linq;
using System.IO;

namespace WatchBits
{
    internal sealed partial class Arranque
    {
        internal static string Modo(string nome)
        {
            switch(nome) {
                case "Auto": return "Automático";
                case "Manual": return "Manual";
                case "Disabled": return "Desativado";
                default: return "Sistema";
            }
        }

        static bool DoWindows(string local)
        {
            string caminho = Environment.ExpandEnvironmentVariables(local).TrimStart(' ','"');
            return caminho.Length<3 || caminho[1]!=':' || caminho[2]!='\\' ||
                caminho.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+@"\",StringComparison.OrdinalIgnoreCase)
                || caminho.IndexOf(@"\Microsoft\",StringComparison.OrdinalIgnoreCase)>=0
                || caminho.IndexOf(@"\WindowsApps\",StringComparison.OrdinalIgnoreCase)>=0;
        }

        void Servicos()
        {
            using(var busca = new ManagementObjectSearcher(@"root\cimv2","SELECT Name, DisplayName, State, StartMode, PathName, DelayedAutoStart FROM Win32_Service"))
            using(var itens=busca.Get())
            foreach(ManagementObject s in itens)
            using(s)
            {
                string id=(string)s["Name"], nome=(string)s["DisplayName"], modo=(string)s["StartMode"];
                string programa=Convert.ToString(s["PathName"]);
                bool atraso=object.Equals(s["DelayedAutoStart"],true);
                string estado=Convert.ToString(s["State"]);
                string situacao=estado=="Running"?"Em execução":estado=="Stopped"?"Parado":estado;
                string caminho=s.Path.Path;
                var e = new Entrada {
                    Nome=nome, Chave=id, Categoria="Serviços", Origem=situacao, Admin=true,
                    Ativa=modo=="Auto", Estado=modo=="Auto" && atraso?"Automático (atraso)":Modo(modo),
                    Detalhe=id+"   ·   "+programa
                };
                if(DoWindows(programa) || Protegido(id+" "+nome+" "+programa) || Modo(modo)=="Sistema" || atraso)
                    e.Motivo="Para serviços do sistema, protegidos ou com início atrasado, use Serviços do Windows.";
                else e.Alterar=valor=>{
                    string novo=valor=="Automático"?"Automatic":valor=="Manual"?"Manual":valor=="Desativado"?"Disabled":null;
                    if(novo==null) throw new ArgumentException("Modo inválido.");
                    using(var atual=new ManagementObject(caminho))
                    {
                        atual.Get();
                        Conferir((string)atual["Name"]==id && (string)atual["StartMode"]==modo &&
                            Convert.ToString(atual["PathName"])==programa && !object.Equals(atual["DelayedAutoStart"],true));
                        uint codigo = Convert.ToUInt32(atual.InvokeMethod("ChangeStartMode",new object[]{novo}));
                        if(codigo!=0) throw new InvalidOperationException("O Windows recusou a mudança do serviço (código "+codigo+").");
                        atual.Get();
                        Conferir(Modo((string)atual["StartMode"])==valor);
                    }
                };
                Itens.Add(e);
            }
        }
    }
}
