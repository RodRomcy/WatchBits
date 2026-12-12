using System;
using System.Linq;
using System.Collections.Generic;
using Vigia;

class Cenarios
{
    static int total;
    static void Verificar(bool ok, string descricao)
    {
        if (!ok) throw new InvalidOperationException(descricao);
        total++;
    }

    static string Sinal(Area a, string filtro)
    {
        return a.Medidas.Single(m => m.Item.Contains(filtro)).Sinal;
    }

    public static void Main()
    {
        var sem = new Dictionary<string,object>();
        Verificar(Protecoes.Defender(sem, "Nenhum listado").Sinal == "Incerto", "Propriedades ausentes no Defender");
        Verificar(Protecoes.Vbs(sem).Sinal == "Incerto", "VBS não retornado");
        var v = new Dictionary<string,object> {
            {"AMRunningMode","Passive mode"}, {"AMServiceEnabled",true},
            {"AntivirusEnabled",true}, {"RealTimeProtectionEnabled",false}
        };
        Verificar(Protecoes.Defender(v, "Produto registrado").Sinal == "Normal", "Modo passivo com outro antivírus");
        v["AMRunningMode"] = "Normal";
        Verificar(Protecoes.Defender(v, "").Sinal == "Rever", "Tempo real desligado com motor ativo");
        v["RealTimeProtectionEnabled"] = true;
        Verificar(Protecoes.Defender(v, "").Sinal == "Ativo", "Antivírus ativo");
        v["VirtualizationBasedSecurityStatus"] = (uint)1;
        v["SecurityServicesConfigured"] = new uint[] {1,2};
        v["SecurityServicesRunning"] = new uint[] {0};
        var vbs = Protecoes.Vbs(v);
        Verificar(vbs.Sinal == "Rever" && Sinal(vbs,"HVCI") == "Rever", "VBS e HVCI configurados, porém parados");
        v["SecurityServicesRunning"] = new ushort[] {2,7};
        v["VirtualizationBasedSecurityStatus"] = 2;
        vbs = Protecoes.Vbs(v);
        Verificar(vbs.Sinal == "Ativo" && Sinal(vbs,"HVCI") == "Ativo" && Sinal(vbs,"Credential") == "Rever", "Serviços VBS distintos");
        Verificar(Protecoes.Cfg("notset\r\n").Sinal == "Ativo" && Protecoes.Cfg("Off").Sinal == "Inativo", "Política padrão e explícita");
        Verificar(Protecoes.Cfg(null).Sinal == "Incerto", "Erro de leitura do CFG");

        var antigo = Processador.Avaliar("GenuineIntel", new Nucleo {Basico=1});
        Verificar(antigo.Sinal == "Incerto" && Sinal(antigo,"Downfall") == "Incerto", "Retorno de apenas quatro bytes");
        var semCpu = Processador.Avaliar("AuthenticAMD", new Nucleo());
        Verificar(semCpu.Medidas.All(m=>m.Sinal == "Incerto"), "Consulta da CPU indisponível");
        var intel = Processador.Avaliar("GenuineIntel", new Nucleo {Basico=0x7D8F93F9, Extra=0x0BDABE57, Kva=0x3020});
        Verificar(Sinal(intel,"BHB")=="Rever" && Sinal(intel,"SSBD")=="Rever" && Sinal(intel,"RFDS")=="Ativo", "Leitura Intel com proteção parcial");
        var amd = new Nucleo { Basico = 0x1701, Extra = 0x003E0700, Kva = 0x20 };
        var protegido = Processador.Avaliar("AuthenticAMD", amd);
        Verificar(protegido.Sinal == "Ativo" && Sinal(protegido,"SRSO")=="Ativo" && Sinal(protegido,"Retbleed")=="Ativo", "Cenário AMD com SRSO e Retbleed mitigados");
        amd.Extra = 0x00360700;
        Verificar(Sinal(Processador.Avaliar("AuthenticAMD",amd),"SRSO")=="Rever", "Cenário AMD com SRSO desligado");
        amd.Extra = 0x00340700;
        Verificar(Sinal(Processador.Avaliar("AuthenticAMD",amd),"SRSO")=="Incerto", "Valor de SRSO sem indicador de validade");
        Verificar(Processador.Avaliar("Desconhecido",amd).Sinal=="Incerto", "Fabricante desconhecido");
        var aprovado = new byte[12];
        aprovado[0] = 6;
        var pausa = Arranque.Aprovar(aprovado,false);
        Verificar(Arranque.Situacao(pausa)==false && BitConverter.ToInt64(pausa,4)>0 && Arranque.Aprovar(pausa,true).SequenceEqual(aprovado), "Reativação preservando a família do registro");
        Verificar(Arranque.Situacao(new byte[]{2})==null && Arranque.Situacao(new byte[12])==null,"Formato de aprovação desconhecido");
        Verificar(Arranque.Situacao(Arranque.Aprovar(null,false))==false,"Entrada sem preferência explícita");
        var amostra = new Arranque();
        string xml = @"<Task xmlns='http://schemas.microsoft.com/windows/2004/02/mit/task'><Triggers><BootTrigger/><LogonTrigger/></Triggers><Actions><Exec><Command>C:\Exemplo.exe</Command></Exec></Actions></Task>";
        amostra.AdicionarTarefa(@"\Exemplo",xml,true);
        amostra.AdicionarTarefa(@"\Microsoft\Exemplo",xml,true);
        Verificar(amostra.Itens.Count==2 && amostra.Itens[0].Origem=="Boot + Logon" && amostra.Itens[0].Alterar!=null && amostra.Itens[1].Alterar==null,"Tarefas com vários gatilhos e reserva de tarefas do sistema");
        var video=new[]{
            new Dictionary<string,string>{{"Name","GPU A"},{"ConfigManagerErrorCode","0"},{"Status","OK"}},
            new Dictionary<string,string>{{"Name","GPU B"},{"ConfigManagerErrorCode","0"},{"Status","OK"}},
            new Dictionary<string,string>{{"Name","GPU C"},{"ConfigManagerErrorCode","22"},{"Status","OK"}}
        };
        var tipos=new Dictionary<string,bool>{{"GPU A",true},{"GPU B",false}};
        Verificar(Inventario.SelecionarPlacas(video,tipos).SequenceEqual(new[]{"GPU A  ·  integrada","GPU B  ·  dedicada"}),"Duas GPUs habilitadas, uma desabilitada");
        Verificar(Inventario.SelecionarPlacas(video,new Dictionary<string,bool>()).SequenceEqual(new[]{"GPU A","GPU B"}),"GPU sem classificação");
        Verificar(Inventario.Tipo("11","4")=="SSD SATA" && Inventario.Tipo("11","3")=="HDD SATA","Mídias SATA");
        Verificar(Inventario.Tipo("17","4")=="SSD NVMe","Mídia NVMe");
        Verificar(Inventario.Tipo("8","")=="RAID" && Inventario.Tipo("17","0")=="NVMe" && Inventario.Tipo("","")=="","Mídia desconhecida");
        Visual.EN=true;
        Verificar(Visual.T("GPU A  ·  integrada")=="GPU A  ·  integrated","Tipo de vídeo em inglês");
        Verificar(!Visual.T("O Windows informa o estado destas mitigações para a CPU Intel. Uma mitigação inativa pode refletir a política padrão do Windows.").Contains("inativa"),"Tradução completa de CPU");
        Verificar(Visual.T(Protecoes.Cfg("NOTSET").Nota).EndsWith("Each app can have its own settings."),"Nota do CFG em inglês");
        Console.WriteLine("{0} cenários verificados.",total);
    }
}
