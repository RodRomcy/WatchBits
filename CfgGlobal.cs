using System;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace WatchBits
{
    internal sealed class AjusteCfg
    {
        internal readonly string Antes,Depois;
        internal AjusteCfg(string antes)
        {
            if(antes!="NOTSET" && antes!="ON" && antes!="OFF")throw new ArgumentException("CFG");
            Antes=antes;
            Depois=antes=="OFF"?"NOTSET":"OFF";
        }

        static string L(string pt,string en){return Visual.EN?en:pt;}
        internal string Rotulo
        {
            get{return Depois=="OFF"?L("Desativar CFG global…","Disable global CFG…"):
                L("Ativar CFG global (padrão)…","Enable global CFG (default)…");}
        }
        internal string Mensagem
        {
            get{
                string efeito=Depois=="OFF"?
                    L("Desativar o CFG global reduz a proteção contra exploração de falhas nos aplicativos compatíveis de todos os usuários.",
                      "Disabling global CFG reduces protection against exploits in supported apps for all users."):
                    L("Remover a desativação global e voltar ao padrão do Windows, ativo para aplicativos compatíveis.",
                      "Remove the global override and restore the Windows default, on for supported apps.");
                return efeito+"\n\n"+Visual.T(Protecoes.Cfg(Antes).Estado)+" ("+Antes+")   →   "+
                    Visual.T(Protecoes.Cfg(Depois).Estado)+" ("+Depois+")\n\n"+
                    L("As regras por aplicativo serão preservadas. Reinicie os aplicativos afetados após a mudança.\n\nConfirmar a alteração neste PC?",
                      "Per-app rules will be preserved. Restart affected apps after the change.\n\nConfirm the change on this PC?");
            }
        }
        internal static string Bloqueio
        {
            get{return L("A proteção contra exploits é gerenciada por política. Consulte o administrador.",
                "Exploit protection is managed by policy. Contact the administrator.");}
        }
        internal static bool Gerenciado()
        {
            const string gpo=@"SOFTWARE\Policies\Microsoft\Windows Defender ExploitGuard\Exploit Protection";
            const string mdm=@"SOFTWARE\Microsoft\PolicyManager\current\device\ExploitGuard";
            foreach(var caminho in new[]{gpo,mdm})
                using(var chave=Registry.LocalMachine.OpenSubKey(caminho))
                    if(chave!=null && !string.IsNullOrWhiteSpace(chave.GetValue("ExploitProtectionSettings",null,
                        RegistryValueOptions.DoNotExpandEnvironmentNames) as string))return true;
            return false;
        }
        internal string Comando
        {
            get{
                // Apenas valores validados no construtor. Não incluir caminhos ou nomes de programas.
                const string ler="(Get-ProcessMitigation -System).CFG.Enable.ToString()";
                string definir=Depois=="OFF"?"Set-ProcessMitigation -System -Disable CFG":
                    "Set-ProcessMitigation -System -Remove -Disable CFG";
                return "if("+ler+" -ne '"+Antes+"'){[Console]::Write('CHANGED');exit 0}\n"+
                    definir+" -ErrorAction Stop | Out-Null\n[Console]::Write("+ler+")";
            }
        }
        internal void Verificar(string retorno)
        {
            if(retorno=="CHANGED")throw new InvalidOperationException(L(
                "O CFG mudou desde a última consulta. Nada foi aplicado. Confira o estado atualizado.",
                "CFG has changed since the last check. No change was made. Review the updated status."));
            if(retorno!=Depois)throw new InvalidOperationException(L(
                "O Windows não confirmou o estado solicitado para o CFG. Confira a política do sistema.",
                "Windows did not confirm the requested CFG state. Check the system policy."));
        }
    }

    internal sealed partial class Painel
    {
        void ComandoCfg(Area area)
        {
            if(area.CfgSistema==null)return;
            try{
                if(AjusteCfg.Gerenciado()){Texto("Nota").Text+=" "+AjusteCfg.Bloqueio;return;}
            }catch(Exception){
                Texto("Nota").Text+=Visual.EN?" Could not check management policy.":" Não foi possível consultar a política de gerenciamento.";
                return;
            }
            var ajuste=new AjusteCfg(area.CfgSistema);
            var botao=Comando(ajuste.Rotulo,async delegate{await MudarCfg(ajuste);});
            botao.ToolTip=ajuste.Mensagem;
        }

        async Task MudarCfg(AjusteCfg ajuste)
        {
            if(mudando || ocupado || carregando || dados==null || dados.Areas[3].CfgSistema!=ajuste.Antes)return;
            if(!Sistema.Admin){
                if(Automatico){
                    Avisar(new InvalidOperationException(Visual.EN?"Stop automatic power plan switching before elevating.":
                        "Encerre a troca automática de planos antes de abrir como administrador."));
                    return;
                }
                if(Perguntar("Permissão de administrador","Abrir o WatchBits como administrador? Selecione a ação novamente na janela elevada."))Elevar("Tab3");
                return;
            }
            if(!Perguntar("Control Flow Guard",ajuste.Mensagem))return;
            mudando=true;
            Tela.IsEnabled=false;
            Habilitar();
            Texto("Rodape").Text=Visual.EN?"Updating global CFG…":"Atualizando o CFG global…";
            Exception falha=null;
            try{
                var anterior=dados;
                try{await Task.Run(()=>Consulta.AlterarCfg(ajuste));}
                catch(Exception ex){falha=ex;}
                await Atualizar();
                if(falha==null)ajuste.Verificar(dados==anterior?null:dados.Areas[3].CfgSistema);
            }catch(Exception ex){falha=ex;}
            finally{
                mudando=false;
                Tela.IsEnabled=true;
                Habilitar();
                Rodape();
            }
            if(falha!=null)Avisar(falha);
            else Confirmar("Alteração confirmada pelo Windows.");
        }
    }
}
