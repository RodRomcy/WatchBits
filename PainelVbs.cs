using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace WatchBits
{
    internal sealed partial class Painel
    {
        static string RotuloVbs(ControleVbs c)
        {
            return T(c.Copia==null?"Desativar VBS e HVCI…":"Restaurar VBS e HVCI…");
        }
        static string AvisoVbs(Area area,bool gamer)
        {
            if(area.Controle==null)return T(area.ErroControle??"O Windows não confirmou o estado das proteções.");
            string aviso=area.Controle.Aviso();
            if(aviso.Length>0 || !gamer)return aviso;
            return J("Alterar proteções afeta todo o PC. Registre os valores atuais antes de testar.",
                "Protection changes affect the entire PC. Record the current settings before testing.");
        }
        static string Preferencia(int? v){return T(v==1?"Habilitado":v==0?"Desabilitado":"Padrão do Windows");}
        void ComandosVbs(Area area)
        {
            string aviso=AvisoVbs(area,false);
            if(aviso.Length>0)Texto("Nota").Text+="\n"+aviso;
            var c=area.Controle;
            var linhas=Obter<StackPanel>("Linhas").Children;
            if(c==null){
                linhas.Insert(0,Linha(new Medida{Item="Configuração local do VBS",Valor=dados.ConfiguracaoVbs??"Indisponível"}));
                linhas.Insert(1,Linha(new Medida{Item="Configuração local do HVCI",Valor=dados.ConfiguracaoHvci??"Indisponível"}));
                if(dados.BackupVbs==true)linhas.Insert(2,Linha(new Medida{Item="Backup de VBS e HVCI",Valor="Sim",Sinal="Rever"}));
                return;
            }
            linhas.Insert(0,Linha(new Medida{Item="Configuração local do VBS",Valor=Preferencia(c.Vbs)}));
            linhas.Insert(1,Linha(new Medida{Item="Configuração local do HVCI",Valor=Preferencia(c.Hvci)}));
            if(c.Copia!=null)
                linhas.Insert(2,Linha(new Medida{Item="Backup de VBS e HVCI",
                    Valor="VBS · "+Preferencia(c.AnteriorVbs)+"    HVCI · "+Preferencia(c.AnteriorHvci)}));
            if(c.Permite(c.Teste))
                Comando(RotuloVbs(c),()=>MudarVbs(c,c.Teste)).ToolTip=J(
                    "Teste reversível de VBS e Integridade da Memória. A proteção da LSA é preservada.",
                    "Reversible VBS and Memory integrity test. LSA protection is preserved.");
            if(c.Permite(AcaoVbs.Ativar))Comando("Ativar VBS",()=>MudarVbs(c,AcaoVbs.Ativar));
            if(c.Permite(AcaoVbs.Padrao))Comando("Usar padrão",()=>MudarVbs(c,AcaoVbs.Padrao)).ToolTip=T("Remover a preferência local de VBS");
        }

        internal static string PreviaVbs(ControleVbs c,AcaoVbs acao)
        {
            bool restaurar=acao==AcaoVbs.Restaurar;
            string msg;
            if(restaurar || acao==AcaoVbs.Testar){
                msg=restaurar?
                    J("Restaurar as duas preferências do backup e encerrar o teste?",
                      "Restore both preferences from the backup and end the test?"):
                    J("Salvar as duas preferências e solicitar a desativação neste PC? Isso reduz a proteção do kernel e pode impedir a abertura de jogos com anticheat.",
                      "Save both preferences and request that Windows turn them off on this PC? This reduces kernel protection and may prevent games with anti-cheat from starting.");
                msg+="\n\nVBS     "+Preferencia(c.Vbs)+"   →   "+Preferencia(restaurar?c.AnteriorVbs:0)+
                    "\n"+T("Integridade da memória (HVCI)")+"     "+Preferencia(c.Hvci)+"   →   "+Preferencia(restaurar?c.AnteriorHvci:0)+
                    "\n\n"+J("A proteção da LSA, o Credential Guard e o CFG serão preservados.",
                              "LSA protection, Credential Guard and CFG will be preserved.");
            }else{
                bool ativar=acao==AcaoVbs.Ativar;
                msg=T(ativar?"Solicitar a ativação do VBS neste computador.":"Remover a preferência local e deixar a decisão para o Windows.")+
                    "\n\nVBS     "+Preferencia(c.Vbs)+"   →   "+Preferencia(ativar?(int?)1:null)+
                    "\n\n"+J("A preferência de integridade da memória será preservada.","The memory integrity setting will be preserved.");
            }
            return msg+" "+J("Reinicie manualmente e confira o estado no painel.","Restart manually and check the status in the dashboard.");
        }

        async void MudarVbs(ControleVbs c,AcaoVbs acao)
        {
            if(mudando || ocupado || carregando || dados==null || dados.Areas[1].Controle!=c || !c.Permite(acao))return;
            if(!Sistema.Admin){
                if(Automatico){
                    Avisar(new InvalidOperationException(J("Encerre a troca automática de planos antes de abrir como administrador.",
                        "Stop automatic power plan switching before elevating.")));
                    return;
                }
                if(Perguntar("Permissão de administrador","Abrir o WatchBits como administrador? Selecione a ação novamente na janela elevada."))Elevar();
                return;
            }
            if(!Perguntar("VBS · HVCI",PreviaVbs(c,acao)))return;
            mudando=true;
            Tela.IsEnabled=false;
            Habilitar();
            Texto("Rodape").Text=J("Verificando as preferências de VBS e HVCI…","Checking VBS and HVCI settings…");
            Exception falha=null;
            try{
                try{await Task.Run(()=>c.Aplicar(acao));}
                catch(Exception ex){falha=ex;}
                // Atualizar só o Device Guard. A coleta completa também consultaria CFG pelo PowerShell.
                var area=await Consulta.Limitar("Segurança baseada em virtualização",Protecoes.FonteVbs,Consulta.Vbs);
                dados.AtualizarVbs(area);
                Exibir(dados);
            }catch(Exception ex){falha=ex;}
            finally{
                mudando=false;
                Tela.IsEnabled=true;
                Habilitar();
                Rodape();
            }
            if(falha!=null)Avisar(falha);
            else MessageBox.Show(Tela,J("Preferências verificadas. Reinicie o PC e confira o estado de VBS e HVCI.",
                "Settings verified. Restart the PC and check the status of VBS and HVCI."),"WatchBits",MessageBoxButton.OK,MessageBoxImage.Information);
        }
    }
}
