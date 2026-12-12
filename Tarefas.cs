using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace WatchBits
{
    internal sealed partial class Arranque
    {
        static void Soltar(object o)
        {
            if(o!=null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o);
        }

        static dynamic Agendador()
        {
            dynamic servico=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
            servico.Connect();
            return servico;
        }

        void Tarefas()
        {
            dynamic servico=Agendador();
            dynamic raiz=null;
            try { raiz=servico.GetFolder(@"\"); Percorrer((object)raiz); }
            finally { Soltar(raiz); Soltar(servico); }
        }

        void Percorrer(object objeto)
        {
            dynamic pasta=objeto, tarefas=null, sub=null;
            try
            {
                tarefas=pasta.GetTasks(1);
                int n=tarefas.Count;
                for(int i=1;i<=n;i++)
                {
                    dynamic t=null;
                    try { t=tarefas[i]; AdicionarTarefa((string)t.Path,(string)t.Xml,(bool)t.Enabled); }
                    catch(Exception ex) { Falhas.Add("Tarefa em "+pasta.Path+" (0x"+ex.HResult.ToString("X8")+")"); }
                    finally { Soltar(t); }
                }
            }
            catch(Exception ex) { Falhas.Add("Tarefas inacessíveis ("+ex.HResult.ToString("X8")+")"); }
            finally { Soltar(tarefas); }
            try
            {
                sub=pasta.GetFolders(0);
                int n=sub.Count;
                for(int i=1;i<=n;i++)
                {
                    dynamic filha=null;
                    try { filha=sub[i]; Percorrer((object)filha); }
                    catch { Falhas.Add("Subpasta de tarefas"); }
                    finally { Soltar(filha); }
                }
            }
            catch { Falhas.Add("Pasta do Agendador"); }
            finally { Soltar(sub); }
        }

        internal void AdicionarTarefa(string caminho,string xml,bool ligada)
        {
            var raiz=XElement.Parse(xml);
            XNamespace ns=raiz.Name.Namespace;
            var gatilhos=raiz.Elements(ns+"Triggers").Elements().ToList();
            var rotulos=new List<string>();
            bool inicio=false, algum=false;
            foreach(var g in gatilhos)
            {
                string nome=g.Name.LocalName;
                bool ativo=!string.Equals((string)g.Element(ns+"Enabled"),"false",StringComparison.OrdinalIgnoreCase);
                string rotulo=nome=="BootTrigger"?"Boot":nome=="LogonTrigger"?"Logon":nome=="SessionStateChangeTrigger"?"Sessão":null;
                if(rotulo!=null)
                {
                    inicio=true;
                    algum |= ativo;
                    rotulos.Add(rotulo+(ativo?"":" (inativo)"));
                }
            }
            string acao=string.Join(" · ",raiz.Elements(ns+"Actions").Elements(ns+"Exec").Elements(ns+"Command").Select(n=>n.Value));
            bool sistema=caminho.StartsWith(@"\Microsoft\",StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(acao) || Protegido(caminho+" "+acao);
            string origem=inicio ? string.Join(" + ",rotulos.Distinct()) : gatilhos.Count==0?"Sob demanda":"Outros gatilhos";
            var item=new Entrada {
                Chave=caminho, Nome=caminho.Substring(caminho.LastIndexOf('\\')+1), Categoria="Tarefas",
                Ativa=ligada, Estado=ligada?"Habilitada":"Desabilitada", Origem=origem,
                Detalhe=caminho+"   ·   "+(acao==""?"Ação do sistema":acao)
            };
            if(sistema || !inicio || !algum)
                item.Motivo="Gerencie esta tarefa no Agendador do Windows.";
            else item.Alterar=modo=>AlterarTarefa(caminho,xml,ligada,modo=="Ativar");
            Itens.Add(item);
        }

        static void AlterarTarefa(string caminho,string xml,bool antes,bool depois)
        {
            dynamic servico=Agendador(), pasta=null, t=null;
            try
            {
                int posicao=caminho.LastIndexOf('\\');
                pasta=servico.GetFolder(posicao==0 ? @"\" : caminho.Substring(0,posicao));
                t=pasta.GetTask(caminho.Substring(posicao+1));
                Conferir((bool)t.Enabled==antes && (string)t.Xml==xml);
                t.Enabled=depois;
                Conferir((bool)t.Enabled==depois);
            }
            finally { Soltar(t); Soltar(pasta); Soltar(servico); }
        }
    }
}
