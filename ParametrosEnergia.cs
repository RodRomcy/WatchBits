using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace WatchBits
{
    internal sealed class ParametroEnergia
    {
        internal string Chave,Alias,Nome;
        internal int Ordem=int.MaxValue,Classe=-1;
        string pt,en,formato;
        internal string Formato {get{return formato;}}
        static readonly Dictionary<Guid,ParametroEnergia> mapa=new Dictionary<Guid,ParametroEnergia>();
        static void Definir(string guid,string alias,int classe,string pt,string en,string formato)
        {
            mapa.Add(new Guid(guid),new ParametroEnergia{Alias=alias,Classe=classe,pt=pt,en=en,formato=formato,Ordem=mapa.Count});
        }
        static ParametroEnergia()
        {
            Definir("36687f9e-e3a5-4dbf-b1dc-15eb381c6863","PERFEPP",0,"Preferência de energia · EPP","Energy preference · EPP","pct");
            Definir("36687f9e-e3a5-4dbf-b1dc-15eb381c6864","PERFEPP1",1,"Preferência de energia · EPP","Energy preference · EPP","pct");
            Definir("36687f9e-e3a5-4dbf-b1dc-15eb381c6865","PERFEPP2",2,"Preferência de energia · EPP","Energy preference · EPP","pct");
            Definir("893dee8e-2bef-41e0-89c6-b55d0929964c","PROCTHROTTLEMIN",0,"Estado mínimo da CPU","Minimum CPU state","pct");
            Definir("893dee8e-2bef-41e0-89c6-b55d0929964d","PROCTHROTTLEMIN1",1,"Estado mínimo da CPU","Minimum CPU state","pct");
            Definir("893dee8e-2bef-41e0-89c6-b55d0929964e","PROCTHROTTLEMIN2",2,"Estado mínimo da CPU","Minimum CPU state","pct");
            Definir("bc5038f7-23e0-4960-96da-33abaf5935ec","PROCTHROTTLEMAX",0,"Estado máximo da CPU","Maximum CPU state","pct");
            Definir("bc5038f7-23e0-4960-96da-33abaf5935ed","PROCTHROTTLEMAX1",1,"Estado máximo da CPU","Maximum CPU state","pct");
            Definir("bc5038f7-23e0-4960-96da-33abaf5935ee","PROCTHROTTLEMAX2",2,"Estado máximo da CPU","Maximum CPU state","pct");
            Definir("0cc5b647-c1df-4637-891a-dec35c318583","CPMINCORES",0,"Mínimo de núcleos não estacionados","Minimum unparked cores","pct");
            Definir("0cc5b647-c1df-4637-891a-dec35c318584","CPMINCORES1",1,"Mínimo de núcleos não estacionados","Minimum unparked cores","pct");
            Definir("447235c7-6a8d-4cc0-8e24-9eaf70b96e2b","CPPERF",0,"Estado dos núcleos estacionados","Parked core state","index");
            Definir("447235c7-6a8d-4cc0-8e24-9eaf70b96e2c","CPPERF1",1,"Estado dos núcleos estacionados","Parked core state","index");
            Definir("f735a673-2066-4f80-a0c5-ddee0cf1bf5d","CPHEADROOM",-1,"Margem de estacionamento","Parking headroom","pct");
            Definir("7f2f5cfa-f10c-4823-b5e1-e93ae85f46b5","HETEROPOLICY",-1,"Política heterogênea","Heterogeneous policy","index");
            Definir("ea062031-0e34-4ff1-9b6d-eb1059334028","CPMAXCORES",0,"Máximo de núcleos não estacionados","Maximum unparked cores","pct");
            Definir("ea062031-0e34-4ff1-9b6d-eb1059334029","CPMAXCORES1",1,"Máximo de núcleos não estacionados","Maximum unparked cores","pct");
            Definir("be337238-0d82-4146-a960-4f3749d470c7","PERFBOOSTMODE",-1,"Modo de boost","Boost mode","boost");
            Definir("8baa4a8a-14c6-4451-8e8b-14bdbd197537","PERFAUTONOMOUS",-1,"Controle autônomo da CPU","Autonomous CPU control","switch");
            Definir("93b8b6dc-0698-4d1c-9ee4-0644e900c85d","SCHEDPOLICY",-1,"Agendamento de threads longas","Long thread scheduling","sched");
            Definir("bae08b81-2d5e-4688-ad6a-13243356654b","SHORTSCHEDPOLICY",-1,"Agendamento de threads curtas","Short thread scheduling","sched");
            Definir("5d76a2ca-e8c0-402f-a133-2158492d58ad","IDLEDISABLE",-1,"Estados ociosos da CPU","CPU idle states","idle");
            Definir("4b92d758-5a24-4851-a470-815d78aee119","IDLEDEMOTE",-1,"Limiar para um estado ocioso mais leve","Processor idle demote threshold","pct");
            Definir("7b224883-b3cc-4d79-819f-8374152cbe7c","IDLEPROMOTE",-1,"Limiar para um estado ocioso mais profundo","Processor idle promote threshold","pct");
            Definir("ee12f906-d277-404b-b6da-e5fa1a576df5","ASPM",-1,"Economia do PCIe · ASPM","PCIe link power saving · ASPM","aspm");
            Definir("48e6b7a6-50f5-4782-a5d4-53bb8f07e226","USBSELECTIVE",-1,"Suspensão seletiva USB","USB selective suspend","switch");
            Definir("6738e2c4-e8a5-4a42-b16a-e040e769756e","DISKIDLE",-1,"Desligar disco após","Turn off disk after","seconds");
            Definir("45bcc044-d885-43e2-8605-ee0ec6e96b59","PERFBOOSTPOL",-1,"Política de boost","Boost policy","pct");
            Definir("465e1f50-b610-473a-ab58-00d1077dc418","PERFINCPOL",0,"Política de aumento da CPU","CPU increase policy","perf");
            Definir("465e1f50-b610-473a-ab58-00d1077dc419","PERFINCPOL1",1,"Política de aumento da CPU","CPU increase policy","perf");
            Definir("40fbefc7-2e9d-4d25-a185-0cfd8574bac6","PERFDECPOL",0,"Política de redução da CPU","CPU decrease policy","perf");
            Definir("40fbefc7-2e9d-4d25-a185-0cfd8574bac7","PERFDECPOL1",1,"Política de redução da CPU","CPU decrease policy","perf");
            Definir("c7be0679-2817-4d69-9d02-519a537ed0c6","CPINCREASEPOL",-1,"Política de liberação de núcleos","Core unpark policy","parking");
            Definir("71021b41-c749-4d21-be74-a00f335d582b","CPDECREASEPOL",-1,"Política de estacionamento","Core parking policy","parking");
            Definir("2430ab6f-a520-44a2-9601-f7f23b5134b1","CPCONCURRENCY",-1,"Estacionamento · concorrência","Core parking · concurrency","pct");
            Definir("4bdaf4e9-d103-46d7-a5f0-6280121616ef","CPDISTRIBUTION",-1,"Estacionamento · distribuição","Core parking · distribution","pct");
            Definir("943c8cb6-6f93-4227-ad87-e9a3feec08d1","CPOVERUTIL",-1,"Estacionamento · sobrecarga","Core parking · overutilization","pct");
            Definir("06cadf0e-64ed-448a-8927-ce7bf90eb35d","PERFINCTHRESHOLD",0,"Limiar de aumento da CPU","CPU increase threshold","pct");
            Definir("06cadf0e-64ed-448a-8927-ce7bf90eb35e","PERFINCTHRESHOLD1",1,"Limiar de aumento da CPU","CPU increase threshold","pct");
            Definir("12a0ab44-fe28-4fa9-b3bd-4b64f44960a6","PERFDECTHRESHOLD",0,"Limiar de redução da CPU","CPU decrease threshold","pct");
            Definir("12a0ab44-fe28-4fa9-b3bd-4b64f44960a7","PERFDECTHRESHOLD1",1,"Limiar de redução da CPU","CPU decrease threshold","pct");
            Definir("4d2b0152-7d5c-498b-88e2-34345392a2c5","PERFCHECK",-1,"Intervalo de verificação de desempenho da CPU","Processor performance time check interval","ms");
            Definir("984cf492-3bed-4488-a8f9-4286c97bf5aa","PERFINCTIME",0,"Intervalos para aumentar desempenho","Performance increase intervals","raw");
            Definir("984cf492-3bed-4488-a8f9-4286c97bf5ab","PERFINCTIME1",1,"Intervalos para aumentar desempenho","Performance increase intervals","raw");
            Definir("d8edeb9b-95cf-4f95-a73c-b061973693c8","PERFDECTIME",0,"Intervalos para reduzir desempenho","Performance decrease intervals","raw");
            Definir("d8edeb9b-95cf-4f95-a73c-b061973693c9","PERFDECTIME1",1,"Intervalos para reduzir desempenho","Performance decrease intervals","raw");
            Definir("2ddd5a84-5a71-437e-912a-db0b8c788732","CPINCREASETIME",-1,"Intervalos para liberar núcleos","Core unpark intervals","raw");
            Definir("dfd10d17-d5eb-45dd-877a-9a34ddd15c82","CPDECREASETIME",-1,"Intervalos para estacionar núcleos","Core park intervals","raw");
        }
        internal static ParametroEnergia Criar(string chave,Guid id,string nome)
        {
            ParametroEnergia def;
            var item=mapa.TryGetValue(id,out def)?(ParametroEnergia)def.MemberwiseClone():new ParametroEnergia();
            item.Chave=chave;
            item.Nome=string.IsNullOrWhiteSpace(nome)?id.ToString():nome;
            return item;
        }
        internal bool Destacar(ClasseCpu[] classes)
        {
            if(Alias=="SCHEDPOLICY" || Alias=="SHORTSCHEDPOLICY")return classes.Length>1;
            return Alias!=null && (Classe<=0 || classes.Any(c=>c.Classe==Classe));
        }
        internal string Titulo(ClasseCpu[] classes,string fabricante)
        {
            if(Alias==null)return Nome;
            string titulo=Visual.EN?en:pt;
            if(Classe>=0 && (classes.Length>1 || Classe>0))
                titulo+="  ·  "+LeituraEnergia.Rotulo(Classe,classes,fabricante);
            return titulo;
        }
        internal string Valor(uint? indice)
        {
            if(!indice.HasValue)return Visual.EN?"Unavailable":"Sem dados";
            uint v=indice.Value;
            string opcoes=null;
            switch(formato){
                case "pct":return v+"%";
                case "ms":return v+" ms";
                case "perf":opcoes="Ideal|Single|Rocket|IdealAggressive";break;
                case "parking":opcoes=Visual.EN?"Ideal|One core|All cores|One eighth":"Ideal|Um núcleo|Todos os núcleos|Um oitavo";break;
                case "seconds":return v==0?(Visual.EN?"Never":"Nunca"):(v%60==0?v/60+" min":v+" s");
                case "idle":opcoes=Visual.EN?"Allowed|Disabled":"Permitidos|Desativados";break;
                case "switch":opcoes=Visual.EN?"Off|On":"Desligado|Ligado";break;
                case "boost":opcoes=Visual.EN?
                    "Disabled|Enabled|Aggressive|Efficient enabled|Efficient aggressive|Aggressive at guaranteed|Efficient aggressive at guaranteed":
                    "Desativado|Ativado|Agressivo|Eficiente|Eficiente agressivo|Agressivo no nível garantido|Eficiente agressivo no nível garantido";break;
                case "sched":opcoes=Visual.EN?
                    "All|Performance only|Prefer performance|Efficient only|Prefer efficient|Automatic":
                    "Todos|Só desempenho|Preferir desempenho|Só eficiência|Preferir eficiência|Automático";break;
                case "aspm":opcoes=Visual.EN?"Off|Moderate|Maximum":"Desligada|Moderada|Máxima";break;
            }
            if(opcoes!=null){
                var itens=opcoes.Split('|');
                if(v<itens.Length)return itens[v];
            }
            return v.ToString();
        }
    }

    public sealed partial class LeituraEnergia
    {
        internal static string L(string pt,string en){return Visual.EN?en:pt;}
        internal static string Rotulo(int id,ClasseCpu[] classes,string fabricante)
        {
            string rotulo=L("Classe ","Class ")+id;
            if(fabricante=="GenuineIntel" && classes.Length==2 && classes[0].Classe==0 && classes[1].Classe==1 && (id==0 || id==1))
                rotulo+=" · "+(id==0?"E":"P");
            return rotulo;
        }
        internal string Fonte()
        {
            return Alimentacao=="Online"?L("Tomada","Plugged in"):Alimentacao=="Offline"?L("Bateria","Battery"):L("Fonte desconhecida","Unknown source");
        }
        internal string Modo()
        {
            var modos=L("Economia máxima|Economia|Equilibrado|Alto desempenho|Desempenho máximo|Jogo|Realidade mista",
                        "Battery saver|Better battery|Balanced|High performance|Max performance|Game mode|Mixed reality").Split('|');
            int indice=ModoEfetivo??-1;
            return indice>=0 && indice<modos.Length?modos[indice]:L("Sem dados","Unavailable");
        }
        internal static string Processadores(ClasseCpu[] classes,string fabricante)
        {
            if(classes.Length==0)return L("Topologia indisponível","Topology unavailable");
            return string.Join("     •     ",classes.Select(c=>Rotulo(c.Classe,classes,fabricante)+"    "+c.Nucleos+
                L(" núcleos    "," cores    ")+c.Estacionados+"/"+c.Logicos+L(" lógicos estacionados"," logical CPUs parked")));
        }
        static string Status(string v)
        {
            switch(v){
                case "Default":return L("Sem valor explícito","Not set");
                case "Unknown":return L("Sem dados","Unavailable");
                case "Admin":return L("Requer administrador","Requires admin");
                case "Present":return L("Tabela presente","Table present");
                case "Absent":return L("Tabela ausente","Table absent");
                case "Off":return L("Desligado","Off");
                case "On":return L("Ligado","On");
                default:return v;
            }
        }
        // Referências em AC, usadas na comparação e como ponto de partida para uma edição.
        internal PlanoLido Referencia(string fabricante)
        {
            if(fabricante!="GenuineIntel" || Classes.Length==0 || Classes[0].Classe!=0)return null;
            bool hibrida=Classes.Length==2 && Classes[1].Classe==1;
            if(!hibrida && Classes.Length!=1)return null;
            var indices=new Dictionary<string,uint>{
                {"PERFEPP",25},{"PROCTHROTTLEMIN",5},{"PROCTHROTTLEMAX",100},{"CPMAXCORES",100},
                {"PERFBOOSTMODE",2},{"PERFAUTONOMOUS",1},{"IDLEDISABLE",0},{"ASPM",0},{"USBSELECTIVE",1}
            };
            if(hibrida){
                indices.Add("PERFEPP1",10);
                indices.Add("PROCTHROTTLEMIN1",5);
                indices.Add("PROCTHROTTLEMAX1",100);
                indices.Add("CPMINCORES1",100);
                indices.Add("CPMAXCORES1",100);
                indices.Add("SCHEDPOLICY",5);
                indices.Add("SHORTSCHEDPOLICY",5);
            }else indices.Add("CPMINCORES",100);
            var p=new PlanoLido{Nome=L("Referência · ","Reference · ")+(hibrida?"Gaming (Intel E/P)":"HTPC (Intel)")};
            foreach(var k in Chaves){
                uint v;
                if(k.Alias!=null && indices.TryGetValue(k.Alias,out v))p.Dados[k.Chave]=new uint?[]{v,null};
            }
            return p.Dados.Count>0?p:null;
        }

        internal IEnumerable<string[]> DetalhesWindows(Equipamento pc,string fabricante)
        {
            yield return new[]{L("Modo de energia · tomada","Power mode · AC"),ModoWindows.Nome(ModoAC),L("Preferência","Preference"),"PowerGetUserConfiguredACPowerMode"};
            yield return new[]{L("Modo de energia · bateria","Power mode · battery"),ModoWindows.Nome(ModoDC),L("Preferência","Preference"),"PowerGetUserConfiguredDCPowerMode"};
            foreach(var par in AjustesWindows){
                string nome=par.Key,valor=Status(par.Value),origem=L("Registro do usuário","User registry");
                switch(par.Key){
                    case "AutoGameModeEnabled":nome=L("Modo de Jogo","Game Mode");break;
                    case "AppCaptureEnabled":nome=L("Captura de jogos","Game capture");break;
                    case "HistoricalCaptureEnabled":nome=L("Gravação em segundo plano","Background recording");break;
                    case "EnableTransparency":nome=L("Transparência","Transparency");break;
                    case "Win32PrioritySeparation":
                        origem=L("Prioridade da CPU · registro","CPU priority · registry");
                        if(par.Value=="0x26")valor=L("Programas","Programs")+" · 0x26";
                        if(par.Value=="0x18")valor=L("Serviços em segundo plano","Background services")+" · 0x18";
                        break;
                    case "WriteCacheEnabled":
                        nome=L("Cache de gravação do disco do Windows","Windows drive write cache");
                        origem=L("Driver de armazenamento","Storage driver");break;
                    case "EdgeMachine":case "EdgeUser":
                        nome=L("Edge em segundo plano","Edge in background");
                        origem=par.Key=="EdgeMachine"?L("Política do PC","Machine policy"):L("Política do usuário","User policy");break;
                    case "HwSchMode":
                        nome=L("Agendamento da GPU · HAGS","GPU scheduling · HAGS");
                        origem=L("Registro do PC","Machine registry");
                        if(par.Value=="0x02")valor=Status("On");
                        if(par.Value=="0x01")valor=Status("Off");
                        break;
                    case "HPET":case "WPBT":origem="ACPI · UEFI/BIOS";break;
                    case "disabledynamictick":case "useplatformtick":case "useplatformclock":
                        origem=L("BCD · inicialização","BCD · boot");
                        if(par.Key=="disabledynamictick"){
                            nome="Dynamic Tick";
                            if(par.Value=="On")valor=Status("Off");
                            if(par.Value=="Off")valor=Status("On");
                        }else nome=par.Key=="useplatformclock"?L("Forçar relógio da plataforma","Force platform clock"):L("Forçar tick da plataforma","Force platform tick");
                        break;
                }
                yield return new[]{nome,valor,origem,par.Key};
            }
            const string bios="UEFI / BIOS";
            string manual=L("Conferir na UEFI","Check UEFI");
            yield return new[]{"XMP / EXPO",pc==null || string.IsNullOrEmpty(pc.PerfilRam)?Status("Unknown"):Visual.T(pc.PerfilRam),bios,""};
            yield return new[]{"SMT / Hyper-Threading",Classes.Any(c=>c.Logicos>c.Nucleos)?L("Detectado","Detected"):L("Não confirmado","Unconfirmed"),L("Topologia da CPU","CPU topology"),""};
            yield return new[]{"CPU C-States",manual,bios,""};
            if(fabricante=="GenuineIntel"){
                yield return new[]{"Speed Shift / SpeedStep / Turbo Boost",manual,bios,""};
                yield return new[]{"PL1 / PL2 / Tau",manual,bios,""};
                if(Classes.Length>1)yield return new[]{"Intel Thread Director",manual,bios,""};
            }else if(fabricante=="AuthenticAMD"){
                yield return new[]{"CPPC / Preferred Cores",manual,bios,""};
                yield return new[]{"Precision Boost Overdrive",manual,bios,""};
            }
        }

        internal string Texto(string fabricante,Equipamento pc)
        {
            var sb=new StringBuilder();
            sb.AppendLine().AppendLine(L("ENERGIA E CPU","POWER & CPU")+"    "+Instante);
            sb.AppendLine(Fonte()+"    "+L("Modo efetivo","Effective mode")+"    "+Modo());
            sb.AppendLine(Processadores(Classes,fabricante));
            if(Parcial)sb.AppendLine(L("Leitura parcial dos planos.","Partial power plan data."));
            if(Ativo!=null){
                sb.AppendLine(Ativo.Nome+"   "+Ativo.Id+"    "+L("Tomada / Bateria","AC / DC"));
                foreach(var c in Chaves.Where(x=>x.Destacar(Classes)))
                    sb.AppendLine(c.Titulo(Classes,fabricante).PadRight(42)+"    "+c.Valor(Ativo.Valor(c.Chave,false))+" / "+c.Valor(Ativo.Valor(c.Chave,true)));
            }
            foreach(var grupo in Equivalentes)
                sb.AppendLine(L("Valores iguais em tomada e bateria","Matching AC and DC settings")+"    "+string.Join(", ",grupo.Select(id=>Planos.First(p=>p.Id==id).Nome+" ["+id+"]")));
            sb.AppendLine(L("Configuração registrada no Windows","Recorded Windows settings"));
            foreach(var item in DetalhesWindows(pc,fabricante))sb.AppendLine(item[0].PadRight(38)+"   "+item[1]+"    "+item[2]);
            return sb.ToString();
        }
    }
}
