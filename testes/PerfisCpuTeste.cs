using System;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using WatchBits;

internal static class PerfisCpuTeste
{
    static bool Falha(Action acao)
    {
        try{acao();return false;}
        catch(InvalidDataException){return true;}
        catch(InvalidOperationException){return true;}
        catch(IOException){return true;}
        catch(ArgumentException){return true;}
    }
    internal static void Rodar(Action<bool,string> verificar)
    {
        const string intel="GenuineIntel",amd="AuthenticAMD";
        var opcoesIntel=PerfilCpu.Disponiveis(intel);
        var opcoesAmd=PerfilCpu.Disponiveis(amd);
        verificar(opcoesIntel.Length==8 && opcoesAmd.Length==8 &&
            opcoesIntel.Concat(opcoesAmd).Select(p=>p.Id).Distinct().Count()==12,"Catálogo completo por fabricante");
        verificar(!opcoesIntel.Any(p=>p.Id.StartsWith("amd")) && !opcoesAmd.Any(p=>p.Id.StartsWith("intel")) &&
            PerfilCpu.Disponiveis("outro").Length==0,"Sem perfis incompatíveis");
        var padrao=new EstadoCpu(null,null,null);
        var exemplo=new EstadoCpu(72,3,"1.0");
        var combinado=PerfilCpu.Prever(intel,padrao,true,new[]{"intel-full-semht","intel-bhi"});
        verificar(combinado.Mesmo(PerfilCpu.Prever(intel,padrao,true,new[]{"intel-completo"})) && combinado.Vm=="1.0",
            "Combinação Intel com Hyper-V");
        verificar(PerfilCpu.Prever(amd,padrao,false,new[]{"amd-completo"}).Vm==null &&
            PerfilCpu.Prever(amd,exemplo,false,new[]{"amd-btc"}).Vm=="1.0","Preservar versão de VM fora do ajuste");
        verificar(PerfilCpu.Descrever(intel,exemplo)!=PerfilCpu.Descrever(amd,exemplo),"Perfis de mesmo valor em CPUs diferentes");
        verificar(PerfilCpu.Prever(amd,exemplo,true,new[]{"padrao"}).Mesmo(padrao),"Restaurar ausência dos valores");
        verificar(Falha(()=>PerfilCpu.Prever(intel,padrao,false,new[]{"padrao","ssbd"})) &&
            Falha(()=>PerfilCpu.Prever(amd,padrao,true,new[]{"intel-full"})) &&
            Falha(()=>PerfilCpu.Prever(intel,padrao,true,new string[0])),"Seleções inválidas");
        foreach(var e in new[]{padrao,exemplo,combinado,new EstadoCpu(uint.MaxValue,0,null),new EstadoCpu(null,3,"9.5")}){
            var m=CopiasCpu.Formatar(e,false);
            var v=CopiasCpu.Formatar(e,true);
            verificar(CopiasCpu.Interpretar(m,v).Mesmo(e),"Backup completo, parcial ou padrão");
        }
        const string legado="Windows Registry Editor Version 5.00\r\n\r\n";
        string memoria=legado+"[HKEY_LOCAL_MACHINE\\"+EstadoCpu.Memoria+"]\r\n\"FeatureSettingsOverride\"=dword:00000048\r\n\"FeatureSettingsOverrideMask\"=dword:00000003\r\n";
        string vm=legado+"[HKEY_LOCAL_MACHINE\\"+EstadoCpu.Virtualizacao+"]\r\n\"MinVmVersionForCpuBasedMitigations\"=\"1.0\"\r\n";
        verificar(CopiasCpu.Interpretar(memoria,vm).Mesmo(exemplo),"Ler par da versão 3.5.1");
        verificar(Falha(()=>CopiasCpu.Interpretar(memoria,null)) && Falha(()=>CopiasCpu.Interpretar(vm,memoria)) &&
            Falha(()=>CopiasCpu.Interpretar(memoria+"\"Outro\"=dword:00000001",vm)) &&
            Falha(()=>CopiasCpu.Interpretar(memoria+"\"FeatureSettingsOverride\"=dword:00000000",vm)) &&
            Falha(()=>CopiasCpu.Interpretar(memoria,vm.Replace("1.0","x"))) &&
            Falha(()=>CopiasCpu.Interpretar(memoria+new string(' ',4097),vm)),"Recusar dados adulterados ou par incompleto");
        verificar(Falha(()=>CopiasCpu.DataVisivel(@"..\20231201_102030")) && Falha(()=>CopiasCpu.DataVisivel("20230230_000000")),
            "Restringir nome de backup");
        var d=new DirectorySecurity();
        d.SetSecurityDescriptorSddlForm("O:BAD:P(A;OICI;FA;;;BA)(A;OICI;FA;;;SY)");
        verificar(CopiasCpu.Segura(d,true),"Diretório protegido de Administradores e SYSTEM");
        foreach(string s in new[]{"O:BAD:P(A;;FA;;;WD)","O:BUD:P(A;;FA;;;BA)","O:BAD:(A;;FA;;;SY)"}){
            var insegura=new DirectorySecurity();
            insegura.SetSecurityDescriptorSddlForm(s);
            verificar(!CopiasCpu.Segura(insegura,true),"Recusar pasta não confiável");
        }
        var atual=padrao;
        int gravou=0,copias=0;
        Action<EstadoCpu,EstadoCpu> gravar=(a,b)=>{gravou++;atual=b;};
        Func<EstadoCpu,string> salvar=a=>{copias++;return "simulado";};
        verificar(Falha(()=>EstadoCpu.Executar(padrao,exemplo,()=>atual,a=>{throw new IOException();},gravar)) && gravou==0,
            "Sem gravação quando o backup falha");
        verificar(Falha(()=>EstadoCpu.Executar(padrao,exemplo,()=>atual,a=>{atual=combinado;return "simulado";},gravar))
            && gravou==0 && atual.Mesmo(combinado),"Mudança simultânea preservada");
        atual=padrao;
        verificar(EstadoCpu.Executar(padrao,exemplo,()=>atual,salvar,gravar)=="simulado" && gravou==1 && copias==1 && atual.Mesmo(exemplo),
            "Aplicação simulada com backup");
        verificar(Falha(()=>EstadoCpu.Executar(exemplo,exemplo,()=>atual,salvar,gravar)) && gravou==1 && copias==1,"Evitar gravação redundante");
        int n=0;
        verificar(Falha(()=>EstadoCpu.Executar(exemplo,padrao,()=>atual,salvar,(a,b)=>{
            if(++n==1){atual=new EstadoCpu(null,3,"1.0");throw new IOException();}
            atual=b;
        })) && atual.Mesmo(exemplo) && n==2,"Reverter falha parcial");
        verificar(EstadoCpu.Executar(exemplo,padrao,()=>atual,salvar,gravar)=="simulado" && atual.Mesmo(padrao),
            "Restauração simulada do padrão");
        var aVbs=new Area("VBS","Windows");
        Protecoes.AdicionarLsa(aVbs,false);
        verificar(aVbs.Medidas.Single().Valor=="Não confirmado","Sem evento, não inferir LSA desligada");
        var confirmado=new Area("VBS","Windows");
        Protecoes.AdicionarLsa(confirmado,true);
        verificar(confirmado.Medidas.Single().Sinal=="Ativo" && confirmado.Fonte.Contains("Wininit"),"Proteção da LSA independente");
    }
}
