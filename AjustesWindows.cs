using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace WatchBits
{
    internal static class ModoWindows
    {
        static readonly Guid[] ids={new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a"),Guid.Empty,
                                    new Guid("ded574b5-45a0-4f42-8737-46345c09c238")};
        [DllImport("powrprof.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerGetUserConfiguredACPowerMode(out Guid modo);
        [DllImport("powrprof.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerGetUserConfiguredDCPowerMode(out Guid modo);
        [DllImport("powrprof.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerSetUserConfiguredACPowerMode(ref Guid modo);
        [DllImport("powrprof.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint PowerSetUserConfiguredDCPowerMode(ref Guid modo);
        internal static int? Ler(bool dc)
        {
            try{
                Guid id;
                uint erro=dc?PowerGetUserConfiguredDCPowerMode(out id):PowerGetUserConfiguredACPowerMode(out id);
                int indice=Array.IndexOf(ids,id);
                if(erro==0 && indice>=0)return indice;
            }catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
            return null;
        }
        internal static void Aplicar(bool dc,int indice)
        {
            var id=ids[indice];
            uint erro=dc?PowerSetUserConfiguredDCPowerMode(ref id):PowerSetUserConfiguredACPowerMode(ref id);
            if(erro!=0)throw new Win32Exception((int)erro);
        }
        internal static string Nome(int? indice)
        {
            if(!indice.HasValue)return Visual.T("Sem dados");
            return LeituraEnergia.L("Maior eficiência|Equilibrado|Melhor desempenho",
                "Best efficiency|Balanced|Best performance").Split('|')[indice.Value];
        }
    }

    internal sealed class AjusteWindows
    {
        internal string Id,Nome,Nota,Reinicio,Restricao,Atual,Original;
        internal string[] Valores,Rotulos;
        internal int Sugestao;
        internal bool Maquina,TemCopia;
        internal Func<string> Ler;
        internal Action<string> Escrever;
        internal Func<string,bool> Aceita;
        internal Func<string> Impedimento;
        internal string Pasta=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WatchBits","Tweaks");
        string Arquivo {get{return Path.Combine(Pasta,Id+".original");}}
        static string L(string pt,string en){return LeituraEnergia.L(pt,en);}
        internal string Texto(string valor)
        {
            if(valor==null)return L("Indisponível","Unavailable");
            if(valor=="-" || valor=="-|-")return L("Padrão do Windows","Windows default");
            int i=Array.IndexOf(Valores,valor);
            if(i>=0)return Rotulos[i];
            if(Id=="DVR")return valor.Split('|').Contains("0")?L("Parcial · desativado","Partial · off"):L("Parcial · ligado","Partial · on");
            if(Id=="HAGS" && valor=="0")return L("Padrão do driver","Driver default");
            if(Id=="MPO")return L("Personalizado","Custom")+" ("+valor+")";
            int n;
            return int.TryParse(valor,out n)?"0x"+n.ToString("X2"):valor;
        }
        internal void Consultar()
        {
            Restricao="";TemCopia=false;Atual=Original=null;
            try{
                Atual=Ler();
                if(Atual==null || !Aceita(Atual)){
                    Restricao=L("Sem leitura compatível","Unsupported reading");return;
                }
                TemCopia=File.Exists(Arquivo);
                Original=TemCopia?File.ReadAllText(Arquivo):Atual;
                if(!Aceita(Original))throw new InvalidDataException(L("Backup inválido","Invalid backup"));
                Restricao=Impedimento();
                if(Maquina && !Sistema.Admin && Restricao=="")Restricao=L("Requer administrador","Requires admin");
            }catch(Exception ex){Restricao=ex.Message;}
        }
        internal string Validar(string valor,bool restaurar)
        {
            if(!string.IsNullOrEmpty(Restricao) || !string.IsNullOrEmpty(Impedimento()) || (Maquina && !Sistema.Admin) ||
               !Aceita(valor) || (restaurar?!TemCopia || valor!=Original:!Valores.Contains(valor)))
                throw new InvalidOperationException(L("Ajuste indisponível.","Setting unavailable."));
            string antes=Ler();
            if(antes!=Atual || TemCopia!=File.Exists(Arquivo) || (TemCopia && File.ReadAllText(Arquivo)!=Original))
                throw new InvalidOperationException(L("Valor alterado externamente. Atualize com F5.","External change detected. Refresh with F5."));
            return antes;
        }
        internal void Aplicar(string valor,bool restaurar)
        {
            string antes=Validar(valor,restaurar);
            if(!TemCopia){
                Directory.CreateDirectory(Pasta);
                using(var f=new FileStream(Arquivo,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var w=new StreamWriter(f,new UTF8Encoding(false))){w.Write(antes);w.Flush();f.Flush(true);}
                if(File.ReadAllText(Arquivo)!=antes)throw new IOException(L("Backup inválido","Invalid backup"));
            }
            try{
                Escrever(valor);
                if(Ler()!=valor)throw new IOException(L("O Windows não confirmou a gravação.","Windows did not confirm the change."));
            }catch(Exception ex){
                try{
                    if(Ler()!=antes)Escrever(antes);
                    if(Ler()!=antes)throw new IOException();
                }catch{throw new IOException(ex.Message+L(" Confira o valor original. A reversão falhou."," Rollback failed. Check the original value."));}
                throw;
            }
            if(restaurar)File.Delete(Arquivo);
            Consultar();
        }
        static string Dword(RegistryKey raiz,string caminho,string nome)
        {
            using(var k=raiz.OpenSubKey(caminho)){
                object valor=k==null?null:k.GetValue(nome,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                if(valor==null && (k==null || !k.GetValueNames().Contains(nome,StringComparer.OrdinalIgnoreCase)))return "-";
                if(!(valor is int))throw new InvalidDataException(L("Tipo de registro incompatível","Unsupported registry type"));
                return ((int)valor).ToString(CultureInfo.InvariantCulture);
            }
        }
        static void Definir(RegistryKey raiz,string caminho,string nome,string valor)
        {
            using(var k=valor=="-"?raiz.OpenSubKey(caminho,true):raiz.CreateSubKey(caminho)){
                if(valor=="-"){if(k!=null)k.DeleteValue(nome,false);}
                else k.SetValue(nome,int.Parse(valor,CultureInfo.InvariantCulture),RegistryValueKind.DWord);
            }
        }
        static string Livre(){return "";}
        static AjusteWindows Registro(string id,string nome,string caminho,string campo,string nota,string reinicio,int sugestao,bool maquina=false)
        {
            var raiz=maquina?Registry.LocalMachine:Registry.CurrentUser;
            return new AjusteWindows{
                Id=id,Nome=nome,Nota=nota,Reinicio=reinicio,Maquina=maquina,Sugestao=sugestao,
                Valores=new[]{"0","1"},Rotulos=new[]{L("Desligado","Off"),L("Ligado","On")},
                Ler=()=>Dword(raiz,caminho,campo),Escrever=v=>Definir(raiz,caminho,campo,v),
                Aceita=v=>v=="-" || v=="0" || v=="1",Impedimento=Livre
            };
        }
        static AjusteWindows Modo(bool dc)
        {
            return new AjusteWindows{
                Id=dc?"PowerDC":"PowerAC",Nome=dc?L("Modo · bateria","Power mode · battery"):L("Modo · tomada","Power mode · AC"),
                Nota=L("A preferência pode diferir do modo efetivo.","Preference may differ from effective mode."),
                Reinicio=L("Imediato","Immediate"),Sugestao=dc?0:1,
                Valores=new[]{"0","1","2"},Rotulos=new[]{ModoWindows.Nome(0),ModoWindows.Nome(1),ModoWindows.Nome(2)},
                Ler=()=>{int? i=ModoWindows.Ler(dc);return i.HasValue?i.ToString():null;},
                Escrever=v=>ModoWindows.Aplicar(dc,int.Parse(v)),Aceita=v=>v=="0" || v=="1" || v=="2",
                Impedimento=()=>dc && System.Windows.Forms.SystemInformation.PowerStatus.BatteryChargeStatus==
                    System.Windows.Forms.BatteryChargeStatus.NoSystemBattery?L("Sem bateria","No battery"):""
            };
        }

        internal static AjusteWindows Mpo()
        {
            // A ausência de OverlayTestMode devolve a decisão ao DWM. Não indica uso por um aplicativo.
            var a=Registro("MPO","Multi-Plane Overlay (MPO)",@"SOFTWARE\Microsoft\Windows\Dwm","OverlayTestMode",
                L("Preferência global do Windows, sem medir o uso pela GPU. Desativar pode ajudar a investigar cintilação, mas também aumentar o consumo de energia.",
                  "Global Windows preference. Actual GPU use is not measured. Disabling MPO can help diagnose flicker but may increase power use."),
                L("Reiniciar o PC","Restart PC"),-1,true);
            a.Valores=new[]{"-","5"};
            a.Rotulos=new[]{L("Padrão do Windows","Windows default"),L("Desativado","Disabled")};
            a.Aceita=v=>v=="-" || v=="5";
            return a;
        }

        internal static List<AjusteWindows> Lista(Equipamento pc)
        {
            const string user=@"Software\Microsoft\",win=user+@"Windows\CurrentVersion\",dvr=win+"GameDVR",
                sistema=@"SYSTEM\CurrentControlSet\Control\",edge=@"SOFTWARE\Policies\Microsoft\Edge";
            string reiniciar=L("Reiniciar o PC","Restart PC"),jogo=L("Reabrir o jogo","Relaunch game");
            var lista=new List<AjusteWindows>{Modo(false),Modo(true)};
            lista.Add(Registro("GameMode",L("Modo de Jogo","Game Mode"),user+"GameBar","AutoGameModeEnabled",
                L("Preferência da conta atual.","Current account preference."),jogo,1));
            var hags=Registro("HAGS",L("Agendamento da GPU · HAGS","GPU scheduling · HAGS"),sistema+"GraphicsDrivers","HwSchMode",
                L("Preferência global. Confira o estado efetivo por GPU em Hardware.","Global preference. See actual per-GPU state under Hardware."),reiniciar,-1,true);
            hags.Valores=new[]{"1","2"};
            hags.Aceita=v=>v=="-" || v=="0" || v=="1" || v=="2";
            hags.Impedimento=()=>pc.DriversVideo.Any(d=>d.Hardware!=null && d.Hardware.HagsSuportado==true)?"":L("Suporte não confirmado","Support unconfirmed");
            lista.Add(hags);
            lista.Add(Mpo());
            var prioridade=Registro("Prioridade",L("Agendamento da CPU","Processor scheduling"),sistema+"PriorityControl","Win32PrioritySeparation",
                L("Prioridade entre programas e serviços. Win32PrioritySeparation.","Programs vs. services. Win32PrioritySeparation."),reiniciar,0,true);
            prioridade.Valores=new[]{"38","24"};
            prioridade.Rotulos=new[]{L("Programas","Programs"),L("Serviços em segundo plano","Background services")};
            prioridade.Aceita=v=>{int n;return v=="-" || (int.TryParse(v,out n) && n>=0 && n<=63);};
            lista.Add(prioridade);
            var captura=Registro("DVR",L("Capturas · Game DVR","Captures · Game DVR"),dvr,"AppCaptureEnabled",
                L("Controla captura e gravação pela Game Bar.","Controls capture and recording through Game Bar."),jogo,-1);
            const string config=@"System\GameConfigStore";
            captura.Valores=new[]{"0|0","1|1"};
            captura.Ler=()=>Dword(Registry.CurrentUser,dvr,"AppCaptureEnabled")+"|"+Dword(Registry.CurrentUser,config,"GameDVR_Enabled");
            captura.Escrever=v=>{
                var par=v.Split('|');
                Definir(Registry.CurrentUser,dvr,"AppCaptureEnabled",par[0]);
                Definir(Registry.CurrentUser,config,"GameDVR_Enabled",par[1]);
            };
            captura.Aceita=v=>v!=null && v.Split('|').Length==2 && v.Split('|').All(x=>x=="-" || x=="0" || x=="1");
            var replays=Registro("Replays",L("Gravação em segundo plano","Background recording"),dvr,"HistoricalCaptureEnabled",
                L("Desligar impede salvar os últimos momentos.","Turning off prevents saving recent gameplay."),jogo,0);
            captura.Impedimento=replays.Impedimento=()=>Dword(Registry.LocalMachine,@"SOFTWARE\Policies\Microsoft\Windows\GameDVR","AllowGameDVR")=="0"?
                L("Bloqueado por política","Blocked by policy"):"";
            lista.Add(captura);lista.Add(replays);
            var navegador=Registro("Edge",L("Edge em segundo plano","Edge background activity"),edge,"BackgroundModeEnabled",
                L("Política da conta. O Edge pode exibir “gerenciado”.","User policy. Edge may display “managed”."),L("Reabrir Edge","Restart Edge"),0);
            navegador.Impedimento=()=>{
                if(Dword(Registry.LocalMachine,edge,"BackgroundModeEnabled")!="-" ||
                   (!navegador.TemCopia && Dword(Registry.CurrentUser,edge,"BackgroundModeEnabled")!="-"))
                    return L("Política existente","Existing policy");
                if(!navegador.TemCopia && !new[]{Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.ProgramFiles,
                    Environment.SpecialFolder.LocalApplicationData}.Any(d=>File.Exists(Path.Combine(Environment.GetFolderPath(d),@"Microsoft\Edge\Application\msedge.exe"))))
                    return L("Edge não detectado","Edge not found");
                return "";
            };
            lista.Add(navegador);
            lista.Add(Registro("Transparencia",L("Transparência","Transparency"),win+@"Themes\Personalize","EnableTransparency",
                L("Preferência visual da conta.","Visual preference for this account."),L("Entrar novamente","Sign in again"),-1));
            foreach(var a in lista)a.Consultar();
            return lista;
        }
    }
}
