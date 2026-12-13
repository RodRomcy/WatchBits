using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace WatchBits
{
    // O JSON identifica o plano original. A restauração não escreve valores vindos de arquivo.
    internal sealed class CopiaPlano
    {
        public Guid Original {get;set;}
        public Guid Destino {get;set;}
        public string Nome {get;set;}
        public string Data {get;set;}
        public Dictionary<string,uint?[]> ValoresACDC {get;set;}
        public bool Retorno {get;set;}

        internal static string Pasta {
            get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WatchBits","Energia");}
        }
        internal bool Corresponde(PlanoLido p)
        {
            return p!=null && p.Id==Original && p.Completo && ValoresACDC!=null && p.Dados.Count==ValoresACDC.Count &&
                p.Dados.All(x=>ValoresACDC.ContainsKey(x.Key) && ValoresACDC[x.Key]!=null && x.Value.SequenceEqual(ValoresACDC[x.Key]));
        }
        static void Exportar(Guid id,string arquivo)
        {
            var inicio=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"powercfg.exe"),
                "/export \""+arquivo+"\" "+id){
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory
            };
            using(var p=Process.Start(inicio)){
                if(!p.WaitForExit(10000)){p.Kill();throw new TimeoutException("powercfg /export");}
                if(p.ExitCode!=0 || !File.Exists(arquivo) || new FileInfo(arquivo).Length==0)
                    throw new IOException(LeituraEnergia.L("Falha ao exportar o plano .pow.","Could not export the .pow file."));
            }
        }

        internal static string Guardar(PlanoLido a,Guid destino,bool retorno)
        {
            Directory.CreateDirectory(Pasta);
            string nome=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+"-"+destino.ToString("N");
            string baseLocal=Path.Combine(Pasta,nome);
            var copia=new CopiaPlano{Original=a.Id,Destino=destino,Nome=a.Nome,Data=DateTimeOffset.Now.ToString("o"),
                ValoresACDC=a.Dados,Retorno=retorno};
            if(Sistema.Admin)Exportar(a.Id,baseLocal+".pow");
            string arquivo=baseLocal+".json";
            var serial=new JavaScriptSerializer();
            using(var f=new FileStream(arquivo,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var w=new StreamWriter(f,new UTF8Encoding(false))){
                w.Write(serial.Serialize(copia));w.Flush();f.Flush(true);
            }
            if(!serial.Deserialize<CopiaPlano>(File.ReadAllText(arquivo)).Corresponde(a))
                throw new IOException(LeituraEnergia.L("Falha ao verificar o backup.","Backup verification failed."));
            return arquivo;
        }
        internal static CopiaPlano Anterior(Guid ativo)
        {
            if(!Directory.Exists(Pasta))return null;
            string nome=Directory.GetFiles(Pasta,"*-"+ativo.ToString("N")+".ativo.json").OrderByDescending(x=>x,StringComparer.Ordinal).FirstOrDefault();
            if(nome==null)return null;
            if(new FileInfo(nome).Length>2097152)throw new InvalidDataException(Path.GetFileName(nome));
            var item=new JavaScriptSerializer().Deserialize<CopiaPlano>(File.ReadAllText(nome));
            if(item==null || item.Destino!=ativo || item.Original==Guid.Empty || item.Original==ativo)
                throw new InvalidDataException(Path.GetFileName(nome));
            return item.Retorno?null:item;
        }
    }

    // A camada de testes substitui as operações nativas sem acessar os planos do computador.
    internal sealed class OperacaoPlano
    {
        internal Func<LeituraEnergia> Consultar=Energia.ConsultarPlanos;
        internal Func<Guid> Ativo=Energia.PlanoAtivo;
        internal Func<Guid,Guid> Duplicar=Energia.Duplicar;
        internal Action<Guid,string> Nomear=Energia.Nomear;
        internal Action<Guid,AjustePlano> Gravar=Energia.GravarValor;
        internal Action<Guid> Ativar=Energia.AtivarPlano;
        internal Action<Guid> Descartar=Energia.DescartarCopia;
        internal Func<PlanoLido,Guid,bool,string> Salvar=CopiaPlano.Guardar;
        internal Func<string,string> Registrar=delegate(string arquivo){
            var concluido=Path.ChangeExtension(arquivo,"ativo.json");
            File.Move(arquivo,concluido);
            return concluido;
        };

        static string L(string pt,string en){return LeituraEnergia.L(pt,en);}
        static void Igual(PlanoLido esperado,PlanoLido atual)
        {
            if(atual==null || esperado.Id!=atual.Id || !esperado.MesmoConteudo(atual))
                throw new InvalidOperationException(L("O plano mudou ou a leitura está incompleta. Atualize com F5.","The plan changed or the reading is incomplete. Refresh with F5."));
        }
        void ExigirAtivo(Guid original)
        {
            if(Ativo()!=original)throw new InvalidOperationException(L("O plano ativo mudou. Atualize com F5.","Active plan changed. Refresh with F5."));
        }
        static void ConferirDestino(LeituraEnergia leitura,Guid id,PlanoLido proposta)
        {
            var destino=leitura.Planos.FirstOrDefault(p=>p.Id==id);
            if(destino==null || !proposta.MesmoConteudo(destino))
                throw new InvalidOperationException(L("A leitura do plano de destino diverge da prévia.","The destination plan differs from the preview."));
        }

        // A interface só passa uma edição ou um plano existente, após revisão e confirmação.
        internal string Executar(PlanoLido original,PlanoLido alvo,EdicaoPlano edicao,bool retorno)
        {
            if(original==null || alvo==null || original.Id==Guid.Empty || original.Id==alvo.Id || !original.Completo || !alvo.Completo)
                throw new InvalidOperationException(L("Seleção de planos inválida.","Invalid plan selection."));
            var inicio=Consultar();
            Igual(original,inicio.Ativo);
            bool novo=edicao!=null;
            Guid id=alvo.Id;
            bool criada=false,tentouAtivar=false;
            try{
                if(novo){
                    Igual(original,edicao.Leitura.Ativo);
                    Igual(edicao.Base,inicio.Planos.FirstOrDefault(p=>p.Id==edicao.Base.Id));
                    Igual(alvo,edicao.Proposta());
                    if(id!=Guid.Empty || retorno || inicio.Planos.Any(p=>p.MesmoConteudo(alvo)))
                        throw new InvalidOperationException(L("Já existe um plano equivalente. Atualize e confira Planos.","A matching plan exists. Refresh and check Plans."));
                    ExigirAtivo(original.Id);
                    id=Duplicar(edicao.Base.Id);
                    if(id==Guid.Empty || inicio.Planos.Any(p=>p.Id==id))throw new InvalidOperationException("PowerDuplicateScheme");
                    criada=true;
                    ExigirAtivo(original.Id);
                    Nomear(id,alvo.Nome);
                    foreach(var ajuste in edicao.Gravacoes(alvo)){
                        ExigirAtivo(original.Id);
                        Gravar(id,ajuste);
                    }
                }else Igual(alvo,inicio.Planos.FirstOrDefault(p=>p.Id==id));

                var antes=Consultar();
                Igual(original,antes.Ativo);
                ConferirDestino(antes,id,alvo);
                string backup=Salvar(original,id,retorno);
                var confirmar=Consultar();
                Igual(original,confirmar.Ativo);
                ConferirDestino(confirmar,id,alvo);
                ExigirAtivo(original.Id);
                tentouAtivar=true;
                Ativar(id);
                var fim=Consultar();
                ConferirDestino(fim,id,alvo);
                if(fim.Ativo==null || fim.Ativo.Id!=id)throw new InvalidOperationException("PowerSetActiveScheme");
                ExigirAtivo(id);
                return retorno?backup:Registrar(backup);
            }
            catch(Exception ex){
                // Não tocar em outro plano que o usuário tenha ativado enquanto isso.
                try{
                    if(tentouAtivar && Ativo()==id){
                        Ativar(original.Id);
                        ExigirAtivo(original.Id);
                    }
                    if(criada && Ativo()==original.Id)Descartar(id);
                }catch(Exception falha){
                    throw new InvalidOperationException(ex.Message+"\n"+L("Recuperação incompleta. Confira o plano original em Opções de energia. ",
                        "Recovery incomplete. Check the original plan in Power Options. ")+original.Nome+"  ["+original.Id+"]\n"+falha.Message);
                }
                throw;
            }
        }
    }
}
