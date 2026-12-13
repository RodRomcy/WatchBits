using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using WatchBits;

internal sealed class TestesPlanos
{
    readonly PlanoLido original=new PlanoLido{Id=Guid.NewGuid(),Nome="Original",Completo=true};
    readonly List<PlanoLido> planos=new List<PlanoLido>();
    readonly LeituraEnergia r=new LeituraEnergia{Classes=new[]{new ClasseCpu{Classe=0},new ClasseCpu{Classe=1}}};
    readonly OperacaoPlano op=new OperacaoPlano();
    readonly EdicaoPlano ed;
    Guid ativo;
    int backups,gravacoes,descartes;
    Guid baseCopiada;
    CopiaPlano backup;
    void Campo(string guid,uint ac,uint dc)
    {
        var id=new Guid(guid);
        var c=ParametroEnergia.Criar(Guid.Empty+"/"+id,id,"");
        r.Chaves.Add(c);
        original.Dados[c.Chave]=new uint?[]{ac,dc};
    }
    static uint[] Valores(ParametroEnergia c){return Enumerable.Range(0,101).Select(v=>(uint)v).ToArray();}
    TestesPlanos()
    {
        Campo("36687f9e-e3a5-4dbf-b1dc-15eb381c6863",5,42);
        Campo("36687f9e-e3a5-4dbf-b1dc-15eb381c6864",5,53);
        Campo("893dee8e-2bef-41e0-89c6-b55d0929964c",100,5);
        Campo("bc5038f7-23e0-4960-96da-33abaf5935ec",100,90);
        Campo("0cc5b647-c1df-4637-891a-dec35c318584",0,0);
        Campo("ea062031-0e34-4ff1-9b6d-eb1059334029",100,100);
        planos.Add(original);
        ativo=original.Id;
        r.Ativo=original;
        r.Planos=planos.ToArray();
        ed=new EdicaoPlano(r,"GenuineIntel","Intel",Valores);
        ed.Carregar(1);
        op.Consultar=()=>new LeituraEnergia{Ativo=planos.First(x=>x.Id==ativo),Planos=planos.ToArray()};
        op.Ativo=()=>ativo;
        op.Duplicar=id=>{
            baseCopiada=id;
            var copia=new PlanoLido{Id=Guid.NewGuid(),Completo=true};
            foreach(var x in planos.Single(p=>p.Id==id).Dados)copia.Dados[x.Key]=(uint?[])x.Value.Clone();
            planos.Add(copia);
            return copia.Id;
        };
        op.Nomear=(id,n)=>planos.Single(p=>p.Id==id).Nome=n;
        op.Gravar=(id,m)=>{
            if(id==original.Id || id==ativo)throw new Exception("Escrita no original ou ativo");
            gravacoes++;
            planos.Single(p=>p.Id==id).Dados[m.Campo.Chave][m.Bateria?1:0]=m.Depois;
        };
        op.Ativar=id=>{if(backups==0)throw new Exception("Ativou sem backup");ativo=id;};
        op.Descartar=id=>{
            if(id==ativo || id==original.Id)throw new Exception("Descarte indevido");
            planos.RemoveAll(p=>p.Id==id);
            descartes++;
        };
        op.Salvar=(a,id,retorno)=>{
            var js=new JavaScriptSerializer();
            var dados=new CopiaPlano{Original=a.Id,Destino=id,Nome=a.Nome,ValoresACDC=a.Dados,Retorno=retorno};
            backup=js.Deserialize<CopiaPlano>(js.Serialize(dados));
            if(!backup.Corresponde(a))throw new Exception("Backup inválido");
            backups++;
            return "simulado.json";
        };
        op.Registrar=arquivo=>arquivo;
    }
    void Aplicar(){op.Executar(original,ed.Proposta(),ed,false);}
    bool Falhou()
    {
        try{Aplicar();return false;}
        catch(InvalidOperationException){return true;}
        catch(IOException){return true;}
    }
    static void TestarIntervalos(Action<bool,string> verificar)
    {
        var sim=new TestesPlanos();
        sim.Campo("4d2b0152-7d5c-498b-88e2-34345392a2c5",15,30);
        sim.Campo("4b92d758-5a24-4851-a470-815d78aee119",40,35);
        sim.Campo("7b224883-b3cc-4d79-819f-8374152cbe7c",60,55);
        var intervalo=sim.r.Chaves.Single(c=>c.Alias=="PERFCHECK");
        var leve=sim.r.Chaves.Single(c=>c.Alias=="IDLEDEMOTE");
        var profundo=sim.r.Chaves.Single(c=>c.Alias=="IDLEPROMOTE");
        verificar(intervalo.Valor(15)=="15 ms" && leve.Valor(40)=="40%" && profundo.Valor(60)=="60%","Unidades dos ajustes de CPU");
        foreach(var fabricante in new[]{"GenuineIntel","AuthenticAMD"}){
            var edicao=new EdicaoPlano(sim.r,fabricante,"CPU",c=>c==intervalo?Enumerable.Range(1,5000).Select(x=>(uint)x).ToArray():Valores(c));
            edicao.Escolher(intervalo,false,1);
            edicao.Escolher(intervalo,true,5000);
            edicao.Escolher(leve,false,0);
            edicao.Escolher(profundo,true,100);
            var plano=edicao.Proposta();
            verificar(plano.Valor(intervalo.Chave,false)==1 && plano.Valor(intervalo.Chave,true)==5000 &&
                plano.Valor(leve.Chave,false)==0 && plano.Valor(leve.Chave,true)==35 &&
                plano.Valor(profundo.Chave,false)==60 && plano.Valor(profundo.Chave,true)==100 &&
                sim.original.Valor(intervalo.Chave,false)==15,"Rascunho independente por alimentação em "+fabricante);
            int erros=0;
            foreach(uint fora in new uint[]{0,5001})
                try{edicao.Escolher(intervalo,false,fora);}catch(ArgumentOutOfRangeException){erros++;}
            try{edicao.Escolher(leve,true,101);}catch(ArgumentOutOfRangeException){erros++;}
            verificar(erros==3 && edicao.Valor(intervalo,false)==1 && edicao.Valor(leve,true)==35,"Limites dos ajustes em "+fabricante);
        }
    }
    internal static void Rodar(Action<bool,string> verificar)
    {
        TestarIntervalos(verificar);
        var t=new TestesPlanos();
        verificar(t.ed.Base==t.original && !t.ed.TemBalanced,"Sem Balanced usa o ativo");
        var basePc=new PlanoLido{Id=EdicaoPlano.Equilibrado,Nome="Plan équilibré",Completo=true};
        foreach(var x in t.original.Dados)basePc.Dados[x.Key]=(uint?[])x.Value.Clone();
        basePc.Dados[t.r.Chaves[0].Chave]=new uint?[]{41,66};
        basePc.Dados[t.r.Chaves[1].Chave]=new uint?[]{37,77};
        t.planos.Add(basePc);
        t.r.Planos=t.planos.ToArray();
        var rascunho=new EdicaoPlano(t.r,"GenuineIntel","Intel",Valores);
        verificar(rascunho.Base==basePc && rascunho.TemBalanced && rascunho.Mudancas.Count==2,"Balanced por GUID e não pelo idioma");
        verificar(rascunho.Valor(t.r.Chaves[0],false)==41 && rascunho.Valor(t.r.Chaves[0],true)==42,"Base AC sem alterar DC");
        rascunho.EscolherBase(t.original);
        verificar(rascunho.Mudancas.Count==0,"Escolha explícita do plano ativo");
        rascunho.Carregar(8);
        verificar(rascunho.Base==basePc && rascunho.Mudancas.Count==2,"Padrão do Windows usa o Balanced local");
        for(int i=1;i<=7;i++){
            rascunho.Carregar(i);
            verificar(rascunho.Mudancas.All(m=>!m.Bateria),"Perfil só altera tomada "+i);
        }
        var propostaBase=rascunho.Proposta();
        t.op.Executar(t.original,propostaBase,rascunho,false);
        verificar(t.baseCopiada==basePc.Id && t.backup.Original==t.original.Id,"Cópia da base, restauração do ativo");
        verificar(t.op.Consultar().Ativo.MesmoConteudo(propostaBase) && t.op.Consultar().Ativo.Dados.All(p=>p.Value[1]==t.original.Dados[p.Key][1]),"Bateria original também na cópia nativa simulada");
        verificar(basePc.Dados[t.r.Chaves[0].Chave][1]==66 && t.original.Dados[t.r.Chaves[0].Chave][0]==5,"Preserva base e original");
        var amd30=new EdicaoPlano(t.r,"AuthenticAMD","AMD Ryzen 9 X3D",Valores);
        for(int i=1;i<=7;i++){
            amd30.Carregar(i);
            verificar(amd30.Mudancas.All(m=>!m.Campo.Alias.StartsWith("CP") && !m.Bateria),"Estacionamento AMD e bateria "+i);
        }
        t=new TestesPlanos();
        verificar(t.ed.Mudancas.Count==4 && t.ed.Mudancas.All(m=>!m.Bateria),"Gaming E/P na tomada");
        t.ed.Carregar(4);
        verificar(t.ed.Valor(t.r.Chaves[0],false)==10 && t.ed.Valor(t.r.Chaves[1],false)==0 &&
            t.ed.Valor(t.r.Chaves[1],true)==53,"Baixa latência preserva bateria");
        t.ed.Carregar(1);
        var proposta=t.ed.Proposta();
        t.Aplicar();
        verificar(t.planos.Count==2 && t.gravacoes==4 && t.backups==1 && t.ativo!=t.original.Id,"Aplicação na cópia");
        verificar(t.op.Consultar().Ativo.MesmoConteudo(proposta) && t.backup.Corresponde(t.original),"Plano e backup íntegros");
        t.op.Executar(t.op.Consultar().Ativo,t.original,null,true);
        verificar(t.ativo==t.original.Id && t.descartes==0 && t.backups==2,"Restauração sem excluir planos");
        verificar(t.Falhou() && t.planos.Count==2,"Evita duplicar plano idêntico");
        t=new TestesPlanos();
        t.ed.Escolher(t.r.Chaves[2],true,95);
        verificar(t.ed.Validar()!="" && t.Falhou() && t.gravacoes==0,"Mínimo acima do máximo na bateria");
        t.ed.Escolher(t.r.Chaves[2],true,35);
        t.Aplicar();
        verificar(t.op.Consultar().Ativo.Valor(t.r.Chaves[2].Chave,true)==35 && t.original.Valor(t.r.Chaves[2].Chave,true)==5,"Bateria somente na cópia");
        t=new TestesPlanos();
        var amd=new EdicaoPlano(t.r,"AuthenticAMD","Ryzen X3D",Valores);
        amd.Carregar(1);
        verificar(amd.Mudancas.Count>0 && amd.Campos.Keys.All(c=>!c.Alias.StartsWith("CP")),"X3D preserva estacionamento");
        t.r.Classes=new[]{new ClasseCpu{Classe=0}};
        var simples=new EdicaoPlano(t.r,"GenuineIntel","Intel",Valores);
        simples.Carregar(4);
        verificar(simples.Campos.Keys.All(c=>c.Classe==0) && simples.Mudancas.All(m=>!m.Bateria),"HTPC com uma classe");
        t=new TestesPlanos();
        t.op.Gravar=(id,m)=>{throw new IOException("Escrita recusada");};
        verificar(t.Falhou() && t.descartes==1 && t.ativo==t.original.Id && t.backups==0,"Falha antes da ativação");
        t=new TestesPlanos();
        t.op.Salvar=(a,b,c)=>{throw new IOException("Sem espaço");};
        verificar(t.Falhou() && t.descartes==1 && t.ativo==t.original.Id,"Sem backup não ativa");
        t=new TestesPlanos();
        t.op.Ativar=id=>{t.ativo=id;if(id!=t.original.Id)throw new IOException("Ativação parcial");};
        verificar(t.Falhou() && t.ativo==t.original.Id && t.descartes==1,"Reversão após falha de ativação");
        t=new TestesPlanos();
        t.op.Registrar=arquivo=>{throw new IOException("Sem permissão para gravar histórico");};
        verificar(t.Falhou() && t.ativo==t.original.Id && t.descartes==1,"Reverte falha no registro do retorno");
        t=new TestesPlanos();
        t.op.Salvar=(a,b,c)=>{
            t.planos.Single(p=>p.Id==b).Dados[t.r.Chaves[0].Chave][1]=22;
            return "simulado.json";
        };
        verificar(t.Falhou() && t.ativo==t.original.Id && t.descartes==1,"Detecta mudança durante o backup");
        t=new TestesPlanos();
        t.op.Ativo=()=>Guid.NewGuid();
        verificar(t.Falhou() && t.planos.Count==1,"Plano ativo mudou");
        t=new TestesPlanos();
        t.op.Gravar=(id,m)=>{};
        verificar(t.Falhou() && t.descartes==1 && t.backups==0,"Confere valores após gravar");
        t=new TestesPlanos();
        t.original.Completo=false;
        verificar(new EdicaoPlano(t.r,"GenuineIntel","Intel",Valores).Campos.Count==0,"Plano incompleto não é editável");
    }
}
