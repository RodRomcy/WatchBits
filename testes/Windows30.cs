using System;
using System.IO;
using WatchBits;

internal static class TestesWindows
{
    static bool Falha(Action a)
    {
        try{a();return false;}
        catch(InvalidOperationException){return true;}
        catch(IOException){return true;}
    }
    static PlanoLido Plano(uint tomada)
    {
        var plano=new PlanoLido{Id=Guid.NewGuid(),Completo=true};
        plano.Dados["teste"]=new uint?[]{tomada,30};
        return plano;
    }

    internal static void Rodar(Action<bool,string> verificar)
    {
        string pasta=Path.Combine(Path.GetTempPath(),"WB30-"+Guid.NewGuid().ToString("N"));
        string atual="-",restricao="";
        var ajuste=new AjusteWindows{
            Pasta=pasta,Id="Teste",Valores=new[]{"0","1"},Rotulos=new[]{"Off","On"},
            Ler=()=>atual,Escrever=v=>atual=v,Aceita=v=>v=="-" || v=="0" || v=="1",Impedimento=()=>restricao
        };
        try{
            ajuste.Consultar();
            verificar(ajuste.Original=="-" && !ajuste.TemCopia && !Directory.Exists(pasta),"Consulta sem criar backup");
            ajuste.Aplicar("1",false);
            verificar(atual=="1" && ajuste.TemCopia && ajuste.Original=="-","Backup preserva ausência");
            ajuste.Aplicar("0",false);
            verificar(atual=="0" && ajuste.Original=="-","Segunda troca mantém valor inicial");
            ajuste.Aplicar(ajuste.Original,true);
            verificar(atual=="-" && !ajuste.TemCopia,"Desfaz valor antes ausente");
            atual="1";
            verificar(Falha(()=>ajuste.Aplicar("0",false)) && atual=="1","Impede troca com leitura velha");
            ajuste.Consultar();
            restricao="política";
            verificar(Falha(()=>ajuste.Aplicar("0",false)) && atual=="1","Política superveniente");
            restricao="";
            ajuste.Escrever=v=>{atual=v;if(v=="0")throw new IOException();};
            verificar(Falha(()=>ajuste.Aplicar("0",false)) && atual=="1","Falha parcial reverte valor");
            ajuste.Consultar();
            File.WriteAllText(Path.Combine(pasta,"Teste.original"),"invalid");
            ajuste.Consultar();
            verificar(ajuste.Restricao!="" && Falha(()=>ajuste.Aplicar("invalid",true)),"Não restaura dados inválidos");
        }finally{
            File.Delete(Path.Combine(pasta,"Teste.original"));
            if(Directory.Exists(pasta))Directory.Delete(pasta);
        }

        var a=Plano(1);var b=Plano(2);
        var ativo=a.Id;
        int backups=0;
        var troca=new TrocaApps{
            Ativo=()=>ativo,Ativar=id=>ativo=id,Consultar=()=>new LeituraEnergia{Planos=new[]{a,b}},
            Salvar=(p,id,retorno)=>{backups++;return "teste";}
        };
        const string jogo=@"C:\Jogos\jogo.exe";
        troca.Regras[jogo]=b;
        troca.Iniciar(a);
        verificar(!troca.Observar(jogo,true) && troca.Observar(jogo.ToUpperInvariant(),true) && ativo==b.Id,"Troca após foco estável");
        verificar(troca.Observar(jogo,false) && ativo==a.Id,"Bateria restaura plano");
        troca.Observar(jogo,true);troca.Observar(jogo,true);
        troca.Observar(@"D:\Jogos\jogo.exe",true);troca.Observar(@"D:\Jogos\jogo.exe",true);
        verificar(ativo==a.Id && backups==1,"Distingue executáveis homônimos e salva uma vez");
        troca.Observar(jogo,true);troca.Observar(jogo,true);troca.Parar();
        verificar(ativo==a.Id && !troca.Rodando,"Fechar volta ao inicial");
        troca.Iniciar(a);var externo=Guid.NewGuid();ativo=externo;
        verificar(Falha(()=>troca.Observar(jogo,true)) && !troca.Rodando && ativo==externo,"Intervenção externa preservada");
        verificar(Hardware30.Topologia("Ryzen X3D",new[]{96,32}).Contains("96 + 32"),"Cache L3 assimétrico");
        verificar(Hardware30.Topologia("Ryzen X3D",new[]{96}).Contains("96 MiB"),"Cache L3 único");
        verificar(DiagnosticoGpu.Link(4,16)=="PCIe 4.0 ×16","Link PCIe");
    }
}
