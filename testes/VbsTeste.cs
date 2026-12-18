using System;
using System.IO;
using System.Collections.Generic;
using WatchBits;

internal sealed class VbsTeste : IRegistroVbs
{
    internal const long Boot=639327799825000000;
    internal const string Antigo="v1|-1|1|639327799825000000";
    internal readonly Dictionary<string,object> Guard=new Dictionary<string,object>{
        {"VirtualizationBasedSecurityStatus",2u},{"SecurityServicesRunning",new uint[]{2,7}},
        {"SecurityServicesConfigured",new uint[]{2}}};
    readonly Dictionary<string,object> reg=new Dictionary<string,object>();
    internal object Vbs=1,Hvci=1,Backup;
    internal long Inicio=Boot;
    int tentativas,falhar;
    bool ignorarBackup,negarCi;
    public object Ler(string caminho,string campo)
    {
        if(caminho==ControleVbs.Local && campo==ControleVbs.Nome)return Vbs;
        if(caminho==ControleVbs.Ci && campo=="Enabled")return Hvci;
        if(caminho==ControleVbs.Backup && campo=="EstadoOriginal")return Backup;
        object v;
        return reg.TryGetValue(caminho+"|"+campo,out v)?v:null;
    }
    public void VerificarAcesso(string caminho)
    {
        if(caminho==ControleVbs.Ci && negarCi)throw new UnauthorizedAccessException();
    }
    public void Trocar(string caminho,string campo,object antes,object depois)
    {
        if(!object.Equals(Ler(caminho,campo),antes))throw new InvalidOperationException();
        if(++tentativas==falhar)throw new IOException("Falha simulada");
        if(caminho==ControleVbs.Local && campo==ControleVbs.Nome)Vbs=depois;
        else if(caminho==ControleVbs.Ci && campo=="Enabled")Hvci=depois;
        else if(caminho==ControleVbs.Backup && campo=="EstadoOriginal"){
            if(!ignorarBackup)Backup=depois;
        }else throw new Exception("Gravação fora do escopo");
    }
    internal ControleVbs Ler(){return ControleVbs.Ler(this,Guard,Inicio);}
    internal void Reiniciar()
    {
        Inicio+=TimeSpan.TicksPerHour;
        Guard["VirtualizationBasedSecurityStatus"]=0u;
        Guard["SecurityServicesRunning"]=new uint[]{0};
        Guard["SecurityServicesConfigured"]=new uint[]{0};
    }
    void Executar(AcaoVbs acao){Ler().Executar(acao,this,Ler);}
    static bool Falha(Action a)
    {
        try{a();return false;}
        catch(InvalidDataException){return true;}
        catch(InvalidOperationException){return true;}
        catch(IOException){return true;}
        catch(UnauthorizedAccessException){return true;}
    }

    internal static void Rodar(Action<bool,string> verificar)
    {
        Visual.EN=false;
        foreach(object v in new object[]{null,0,1})
        foreach(object h in new object[]{null,0,1}){
            var r=new VbsTeste{Vbs=v,Hvci=h};
            string legado="v1|"+(v??-1)+"|"+(h??-1)+"|639327799825000000";
            verificar(r.Ler().Formatar()==legado && r.tentativas==0,"Backup compatível com a 3.6");
            if(object.Equals(v,0) && object.Equals(h,0)){
                verificar(!r.Ler().Permite(AcaoVbs.Testar),"Evitar teste sem mudança");
                r.Backup=legado;
            }else{
                r.Executar(AcaoVbs.Testar);
                verificar((string)r.Backup==legado && (int)r.Vbs==0 && (int)r.Hvci==0 &&
                    r.Ler().Aviso().Contains("Reinicie"),"Salvar antes de desativar e aguardar reinício");
            }
            verificar(Falha(()=>r.Executar(AcaoVbs.Testar)) && Falha(()=>r.Executar(AcaoVbs.Ativar)) &&
                Falha(()=>r.Executar(AcaoVbs.Padrao)) && (string)r.Backup==legado,"Nunca substituir uma cópia existente");
            r.Reiniciar();
            verificar(r.Ler().Aviso().Contains("confirmou") && r.Ler().Permite(AcaoVbs.Restaurar),"Estado confirmado após reinício");
            r.Executar(AcaoVbs.Restaurar);
            verificar(object.Equals(r.Vbs,v) && object.Equals(r.Hvci,h) && r.Backup==null,"Recuperar cada valor e a ausência");
        }

        var t=new VbsTeste{Vbs=0,Hvci=0,Backup=Antigo};
        t.Inicio+=TimeSpan.TicksPerHour;
        verificar(t.Ler().Aviso().Contains("ainda informa"),"Reiniciar sem desativação efetiva");
        t.Executar(AcaoVbs.Restaurar);
        verificar(t.Vbs==null && (int)t.Hvci==1 && t.Backup==null,"Restaurar cópia de origem PowerShell");
        foreach(var ruim in new object[]{123,"","v2|0|1|639327799825000000","v1|2|-1|639327799825000000",
            "v1|-1|1|0",Antigo+"\n","v1|-1|1|9999999999999999999"}){
            t=new VbsTeste{Backup=ruim};
            verificar(Falha(()=>t.Ler()) && t.tentativas==0,"Backup inválido preservado");
        }
        foreach(var campo in new[]{@"SOFTWARE\Policies\Microsoft\Windows\DeviceGuard|EnableVirtualizationBasedSecurity",
            @"SOFTWARE\Microsoft\PolicyManager\current\device\DeviceGuard|LsaCfgFlags",
            @"SOFTWARE\Microsoft\PolicyManager\current\device\VirtualizationBasedTechnology|HypervisorEnforcedCodeIntegrity",
            ControleVbs.Local+"|Mandatory",ControleVbs.Ci+"|Locked",ControleVbs.Local+@"\Scenarios\CredentialGuard|Enabled",
            @"SYSTEM\CurrentControlSet\Control\Lsa|LsaCfgFlags"}){
            t=new VbsTeste();
            var painel=t.Ler();
            t.reg[campo]=campo.StartsWith("SOFTWARE")?0:1;
            verificar(Falha(()=>painel.Executar(AcaoVbs.Testar,t,t.Ler)) && t.tentativas==0,"Respeitar bloqueio "+campo);
        }
        t=new VbsTeste();
        var anterior=t.Ler();
        t.Guard["SecurityServicesConfigured"]=new uint[]{2,7};
        verificar(Falha(()=>anterior.Executar(AcaoVbs.Testar,t,t.Ler)) && t.tentativas==0,"Invalidar leitura de serviços obsoleta");
        t.Guard["SecurityServicesRunning"]=new uint[]{1,2};
        verificar(Falha(()=>t.Executar(AcaoVbs.Testar)) && t.tentativas==0,"Credential Guard em execução");
        t.Guard["SecurityServicesRunning"]=null;
        verificar(Falha(()=>t.Ler()),"Sem leitura de serviços");
        t=new VbsTeste{Vbs="1"};
        verificar(Falha(()=>t.Ler()),"Recusar tipo incompatível");
        t=new VbsTeste{negarCi=true};
        verificar(Falha(()=>t.Executar(AcaoVbs.Testar)) && t.tentativas==0,"Conferir acesso às duas chaves primeiro");
        t=new VbsTeste{ignorarBackup=true};
        verificar(Falha(()=>t.Executar(AcaoVbs.Testar)) && t.tentativas==1 && (int)t.Hvci==1,"Verificar a cópia antes da primeira alteração");
        t=new VbsTeste{falhar=3};
        verificar(Falha(()=>t.Executar(AcaoVbs.Testar)) && (int)t.Hvci==1 && (int)t.Vbs==1 &&
            t.Backup!=null && t.tentativas==4,"Reverter alteração parcial e manter backup");
        t=new VbsTeste{Vbs=0,Hvci=0,Backup=Antigo,falhar=2};
        verificar(Falha(()=>t.Executar(AcaoVbs.Restaurar)) && t.Vbs==null && (int)t.Hvci==0 &&
            (string)t.Backup==Antigo,"Preservar backup em restauração interrompida");
        t.Executar(AcaoVbs.Restaurar);
        verificar(t.Vbs==null && (int)t.Hvci==1 && t.Backup==null,"Completar restauração sem regravar a primeira preferência");
        t=new VbsTeste{Vbs=1,Hvci=0,Backup=Antigo};
        verificar(Falha(()=>t.Executar(AcaoVbs.Restaurar)) && t.tentativas==0 && (string)t.Backup==Antigo,"Conflito externo preservado");
        t=new VbsTeste{Vbs=0,Hvci=null,Backup="v1|1|-1|639327799825000000",negarCi=true};
        t.Executar(AcaoVbs.Restaurar);
        verificar((int)t.Vbs==1 && t.Hvci==null && t.Backup==null,"Restaurar com preferência de HVCI já ausente");
        t=new VbsTeste{Vbs=0,Hvci=0,Backup=Antigo};
        var copiaExibida=t.Ler();
        t.Backup="v1|1|-1|639327799825000000";
        verificar(Falha(()=>copiaExibida.Executar(AcaoVbs.Restaurar,t,t.Ler)) && t.tentativas==0,"Não restaurar um backup substituído");
        t=new VbsTeste{Vbs=0,Hvci=0,Backup=Antigo};
        t.reg[ControleVbs.Local+"|Locked"]=1;
        verificar(Falha(()=>t.Executar(AcaoVbs.Restaurar)) && t.tentativas==0 && (string)t.Backup==Antigo,"Bloqueio após o teste preserva o backup");
        t=new VbsTeste{Vbs=null,Hvci=0};
        t.Executar(AcaoVbs.Ativar);
        verificar((int)t.Vbs==1 && (int)t.Hvci==0 && t.Backup==null,"Ativar VBS isoladamente");
        t.Executar(AcaoVbs.Padrao);
        verificar(t.Vbs==null && (int)t.Hvci==0 && t.Backup==null,"Preferência padrão de VBS isolada");
    }
}
