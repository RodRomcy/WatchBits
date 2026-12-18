using System;
using System.Linq;
using System.Collections.Generic;
using WatchBits;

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

    static Dictionary<string,string> Modulo(string nome,int gb=16,string tipo="26",string banco="",string formato="8")
    {
        return new Dictionary<string,string>{
            {"DeviceLocator",nome},{"BankLabel",banco},{"FormFactor",formato},
            {"Capacity",((long)gb*1073741824L).ToString()},{"SMBIOSMemoryType",tipo},{"ConfiguredClockSpeed","3600"}
        };
    }
    static Equipamento LerRam(params Dictionary<string,string>[] pentes)
    {
        return Inventario.ResumirRam(pentes.ToList());
    }
    static byte[] TabelaFirmware(params byte[][] grupos)
    {
        var b=new List<byte>(new byte[8]);
        for(byte id=1;id<=4;id++){
            byte[] slot=new byte[34];
            slot[0]=17;slot[1]=32;slot[2]=id;
            if(id<=2)slot[13]=64;  // 16 GiB. Os outros slots estão vazios.
            b.AddRange(slot);
        }
        byte h=10;
        foreach(var grupo in grupos){
            b.AddRange(new byte[]{37,(byte)(7+3*grupo.Length),h++,0,2,4,(byte)grupo.Length});
            foreach(var id in grupo)b.AddRange(new byte[]{1,id,0});
            b.AddRange(new byte[]{0,0});
        }
        b.AddRange(new byte[]{127,4,255,255,0,0});
        byte[] raw=b.ToArray();
        BitConverter.GetBytes(raw.Length-8).CopyTo(raw,4);
        return raw;
    }
    static void TestarRam()
    {
        Visual.EN=false;
        var a=LerRam(Modulo("DDR4-A2"),Modulo("DDR4-B2"));
        Verificar(a.QuantidadeCanaisRam==2 && a.ResumoRam().Contains("Dual Channel (provável)") && a.ResumoRam().Contains("32 GB DDR4"),"A2 e B2 da Gigabyte");
        Verificar(LerRam(Modulo("DIMM_A1"),Modulo("DIMM_A2")).QuantidadeCanaisRam==1,"Dois módulos no mesmo canal");
        Verificar(LerRam(Modulo("DIMM0",8,"24","","12")).CanaisRam.Contains("Single Channel"),"Um SO-DIMM DDR3");
        Verificar(LerRam(Modulo("A1"),Modulo("A2"),Modulo("B1"),Modulo("B2")).QuantidadeCanaisRam==2,"Quatro módulos em dois canais");
        Verificar(LerRam(Modulo("P0 CHANNEL A"),Modulo("P0 CHANNEL B")).QuantidadeCanaisRam==2,"Rótulos de canal completos");
        Verificar(LerRam(Modulo("DIMM0",16,"26","Channel A"),Modulo("DIMM1",16,"26","Channel B")).QuantidadeCanaisRam==2,"Canais no campo de banco");
        Verificar(LerRam(Modulo("Controller0-ChannelA-DIMM0"),Modulo("Controller1-ChannelA-DIMM0")).QuantidadeCanaisRam==2,"Canais locais em controladores distintos");
        Verificar(!LerRam(Modulo("P0 CHANNEL A"),Modulo("P1 CHANNEL B")).QuantidadeCanaisRam.HasValue,"Soquetes de processador distintos");
        var misto=LerRam(Modulo("A1",8),Modulo("B1",16));
        Verificar(misto.CanaisRam.Contains("assimétricos") && misto.Memoria.Contains("8 + 16 GB"),"Totais diferentes por canal");
        Verificar(LerRam(Modulo("A1",8),Modulo("A2",8),Modulo("B1",16)).CanaisRam.Contains("Dual"),"Totais iguais com três módulos");
        Verificar(LerRam(Modulo("A1"),Modulo("B1"),Modulo("C1"),Modulo("D1")).QuantidadeCanaisRam==4,"Quatro canais informados");
        Verificar(!LerRam(Modulo("DIMM0",16,"26","BANK 0"),Modulo("DIMM1",16,"26","BANK 1")).QuantidadeCanaisRam.HasValue,"Bancos genéricos");
        Verificar(!LerRam(Modulo("A1"),Modulo("A1")).QuantidadeCanaisRam.HasValue,"Slots repetidos");
        Verificar(!LerRam(Modulo("A2",8,"26","Channel B"),Modulo("B2")).QuantidadeCanaisRam.HasValue,"Campos conflitantes");
        Verificar(!LerRam(Modulo("A1"),Modulo("desconhecido")).QuantidadeCanaisRam.HasValue,"Rótulo incompleto");
        Verificar(!LerRam(Modulo("A1",8,"35","","21")).QuantidadeCanaisRam.HasValue,"LPDDR5 soldada não revela o canal");
        Verificar(!LerRam(Modulo("A1",8,"26","","21")).QuantidadeCanaisRam.HasValue,"Dispositivo soldado");
        Verificar(!LerRam(Modulo("A1",8,"0")).ResumoRam().Contains("DDR4") && LerRam().ResumoRam()=="Sem dados","Sem geração predefinida");
        Verificar(LerRam(Modulo("A1",8,"24")).TipoRam=="DDR3" && LerRam(Modulo("A1",8,"34")).TipoRam=="DDR5","Geração depende do equipamento");
        var um=Modulo("DIMM1");var dois=Modulo("DIMM2");
        um["InterleavePosition"]="1";dois["InterleavePosition"]="2";
        um["InterleaveDataDepth"]="2";dois["InterleaveDataDepth"]="2";
        Verificar(!LerRam(um,dois).QuantidadeCanaisRam.HasValue,"Intercalação sozinha não define os canais");
        var conjunto=new List<Dictionary<string,string>>{um,dois};
        var raw=TabelaFirmware(new byte[]{1,3},new byte[]{2},new byte[]{4});
        var real=Inventario.ResumirRam(conjunto,raw);
        Verificar(real.QuantidadeCanaisRam==2 && real.CanaisRam=="Dual Channel (SMBIOS)","Mapa de canais, inclusive canal vazio");
        Verificar(Inventario.ResumirRam(conjunto,TabelaFirmware(new byte[]{1,2})).QuantidadeCanaisRam==1,"Duas memórias em um canal do firmware");
        Verificar(!Inventario.ResumirRam(conjunto,TabelaFirmware(new byte[]{1},new byte[]{1,2})).QuantidadeCanaisRam.HasValue,"Handle repetido");
        Verificar(!Inventario.ResumirRam(conjunto,TabelaFirmware(new byte[]{1},new byte[]{8})).QuantidadeCanaisRam.HasValue,"Handle inexistente");
        Verificar(!Inventario.ResumirRam(conjunto,TabelaFirmware(new byte[]{2})).QuantidadeCanaisRam.HasValue,"Mapa parcial");
        Verificar(!Inventario.ResumirRam(conjunto,raw.Take(24).ToArray()).QuantidadeCanaisRam.HasValue,"Tabela truncada");
        raw[9]=0;
        Verificar(!Inventario.ResumirRam(conjunto,raw).QuantidadeCanaisRam.HasValue,"Registro com comprimento inválido");
        Visual.EN=true;
        Verificar(a.ResumoRam().Contains("Dual Channel (likely)") && a.DetalhesRam().Contains("Estimated from slot labels"),"Tradução da memória");
        var rel=new Resultado{Areas=new Area[0],Equipamento=a};
        Verificar(rel.Json().Contains("\"QuantidadeCanaisRam\":2") && rel.Texto().Contains("32 GB DDR4") && !rel.Texto().Contains("provável"),"Canais no JSON e no TXT");
        Visual.EN=false;
    }

    static void TestarSaude()
    {
        var s=new SaudeUnidade{SSD=true};
        Verificar(!s.VidaEstimadaPct.HasValue && !s.SmartOk.HasValue && !s.Resumo().Contains("100%"),"Disco sem telemetria");
        var buf=new byte[560];
        Buffer.BlockCopy(new[]{48,48,3,2,2,0,40,512},0,buf,0,32);
        Verificar(!s.LerNvme(buf,buf.Length),"Página NVMe vazia");
        buf[49]=66; buf[50]=1; buf[53]=3; buf[176]=123;
        Verificar(!s.LerNvme(buf,559),"Resposta incompleta");
        buf[24]=0;
        Verificar(!s.LerNvme(buf,560),"Deslocamento inválido");
        buf[24]=40;
        Verificar(s.LerNvme(buf,560) && s.SmartOk==true && s.TemperaturaC==49 && s.VidaEstimadaPct==97 && s.Horas==123,"Unidades e posição dos dados no NVMe");
        buf[48]=4;buf[53]=118;
        Verificar(s.LerNvme(buf,560) && s.Alerta && s.SmartOk==false && s.VidaEstimadaPct==0 && s.DesgastePct==118,"Desgaste além do limite e alerta");
        const string ok="{\"smartctl\":{\"exit_status\":0},\"smart_status\":{\"passed\":true},\"temperature\":{\"current\":37},\"power_on_time\":{\"hours\":269},\"nvme_smart_health_information_log\":{\"percentage_used\":8}}";
        var importado=new SaudeUnidade{SSD=true}.Importar(ok,0);
        Verificar(importado.SmartOk==true && importado.VidaEstimadaPct==92 && importado.TemperaturaC==37 && importado.Horas==269,"JSON smartctl");
        var hd=new SaudeUnidade().Importar(ok,0);
        Verificar(!hd.VidaEstimadaPct.HasValue,"Não atribuir vida de SSD a um HDD");
        var erro=new SaudeUnidade().Importar("{\"smartctl\":{\"exit_status\":8},\"smart_status\":{\"passed\":false}}",8);
        Verificar(erro.SmartOk==false && erro.Alerta,"Falha SMART relatada com código não zero");
        bool recusado=false;
        try{hd.Importar(ok,2);}catch(System.IO.IOException){recusado=true;}
        Verificar(recusado,"Erro de abertura não significa SMART válido");
        var pc=new Equipamento{DiscoWindows=0};
        Verificar(!pc.SmartDisponivel,"Sem acesso direto em volume composto");
        pc.Saude=importado;pc.Saude.Direto=true;
        Verificar(pc.SmartDisponivel,"Disco físico zero válido");
        pc.DiscoWindows=256;
        Verificar(!pc.SmartDisponivel,"Fora da faixa pdN");
        Verificar(SensorPc.Valido(0,true) && !SensorPc.Valido(-1,true) && !SensorPc.Valido(double.NaN,false),"Fan parado e leituras inválidas");
        pc.Sensores=new[]{new SensorPc{Nome="Fan 1",Unidade="RPM",Origem="Teste",Valor=950}};
        var r=new Resultado{Equipamento=pc,Areas=new Area[0]};
        Verificar(r.Json().Contains("\"VidaEstimadaPct\":92") && r.Texto().Contains("950 RPM"),"Sensores nos dois relatórios");
    }

    static void TestarIntegracao()
    {
        var sata=new SaudeUnidade{SSD=true}.Importar("{\"smartctl\":{\"exit_status\":0},\"endurance_used\":{\"current_percent\":17}}",0);
        Verificar(sata.VidaEstimadaPct==83,"Indicador padronizado de SSD SATA no smartctl 7.5");
        var nvme=new SaudeUnidade{SSD=true}.Importar("{\"smartctl\":{\"exit_status\":0},\"endurance_used\":{\"current_percent\":17},\"nvme_smart_health_information_log\":{\"percentage_used\":26}}",0);
        Verificar(nvme.DesgastePct==26,"Prioridade do contador NVMe");
        var monitor=new LeituraMonitor{Ativo=true};
        var rpm=new SensorPc{Nome="GPU Teste  ·  GPU Fan 1",Grupo="GpuNvidia",Origem="LibreHardwareMonitor",Valor=0,Unidade="RPM"};
        var alvo=new SensorPc{Nome="GPU 0  ·  GPU Teste  ·  Fan 1",Grupo="GpuNvidia",Origem="NVML",Valor=8,Unidade="%"};
        var cpu=new SensorPc{Nome="CPU  ·  CPU Package",Grupo="Cpu",Origem="LibreHardwareMonitor",Valor=48,Unidade="°C"};
        var zona=new SensorPc{Nome="TZ00",Grupo="ACPI",Origem="Windows",Valor=30,Unidade="°C"};
        monitor.Itens.Add(rpm);
        monitor.Itens.Add(cpu);
        var fusao=SensorPc.Mesclar(monitor,new[]{alvo,zona});
        Verificar(fusao.Length==3 && fusao.Contains(cpu) && fusao.Contains(rpm) && fusao.Contains(zona),"Preservar RPM zero, CPU e zona independente");
        Verificar(SensorPc.Mesclar(new LeituraMonitor(),new[]{alvo}).Single()==alvo,"Usar NVML quando faltar leitura da biblioteca");
        string extraido=null;
        try{
            Ferramentas.ComSmart<int>(caminho=>{
                extraido=caminho;
                Verificar(System.IO.File.Exists(caminho),"Executável integrado verificado e acessível");
                throw new OperationCanceledException();
            });
        }catch(OperationCanceledException){}
        Verificar(extraido!=null && !System.IO.File.Exists(extraido) && !System.IO.Directory.Exists(System.IO.Path.GetDirectoryName(extraido)),"Limpeza do smartctl em caso de erro");
        Verificar(Ferramentas.Binario("LibreHardwareMonitorLib.dll").Length>0,"Biblioteca incluída");
    }

    static void TestarVisaoGeral()
    {
        const long gib=1073741824L;
        var v=new VolumePc{Capacidade=50*gib,Livre=9*gib};
        Verificar(!v.PoucoEspaco && v.PercentualLivre==18,"Volume secundário acima de 10%");
        v.Windows=true;
        Verificar(v.PoucoEspaco,"Unidade do Windows abaixo de 10 GiB");
        v.Capacidade=100*gib;v.Livre=10*gib;
        Verificar(!v.PoucoEspaco,"Limites de espaço inclusivos");
        v.Windows=false;v.Livre--;
        Verificar(v.PoucoEspaco,"Comparação de espaço sem arredondamento");
        v.Livre=null;
        Verificar(v.PercentualLivre==null && !v.PoucoEspaco,"Leitura ausente não é disco cheio");
        v.Livre=101*gib;
        Verificar(v.PercentualLivre==null && !v.PoucoEspaco,"Capacidade inconsistente");

        var discos=new List<Dictionary<string,string>>{
            new Dictionary<string,string>{{"Number","0"},{"Size","2000"},{"FriendlyName","S"},{"UniqueId","A"},{"BusType","11"},{"IsOffline","False"},{"HealthStatus","0"}},
            new Dictionary<string,string>{{"Number","1"},{"Size","1000"},{"FriendlyName","N"},{"UniqueId","B"},{"BusType","17"},{"IsOffline","False"},{"HealthStatus","0"}}
        };
        var partes=new List<Dictionary<string,string>>{
            new Dictionary<string,string>{{"DiskNumber","0"},{"DriveLetter","E"}},
            new Dictionary<string,string>{{"DiskNumber","0"},{"DriveLetter","F"}},
            new Dictionary<string,string>{{"DiskNumber","1"},{"DriveLetter","C"}},
            new Dictionary<string,string>{{"DiskNumber","1"},{"DriveLetter",""}}
        };
        var fisicos=new List<Dictionary<string,string>>{
            new Dictionary<string,string>{{"DeviceId","0"},{"Size","2000"},{"FriendlyName","S"},{"UniqueId","A"},{"MediaType","4"},{"HealthStatus","0"}}
        };
        var volumes=new List<Dictionary<string,string>>{
            new Dictionary<string,string>{{"DriveLetter","F"},{"Size","1000"},{"SizeRemaining","50"},{"HealthStatus","0"}}
        };
        var lista=Inventario.Associar("C:",discos,partes,fisicos,volumes);
        Verificar(lista.Length==2 && lista[0].Numero==1 && lista[0].Windows,"Windows primeiro, mesmo no disco 1");
        Verificar(lista[1].Volumes.Length==2 && lista[1].Alerta && lista[1].Complementar,"Duas letras no SSD SATA");
        Verificar(new Equipamento{Discos=lista}.AlertaDiscos().EndsWith("F:"),"Alerta identifica a letra correta");
        lista[1].Consultado=true;
        Verificar(!lista[1].Complementar,"Uma consulta por coleta");
        fisicos[0]["UniqueId"]="Z";
        partes.Add(new Dictionary<string,string>{{"DiskNumber","1"},{"DriveLetter","F"}});
        lista=Inventario.Associar("C:",discos,partes,fisicos,volumes);
        Verificar(!lista[1].Complementar && lista[1].Saude.IdFisico==null,"Recusar unidade física divergente");
        Verificar(!lista.Any(d=>d.Alerta || d.Volumes.Any(x=>x.Letra=="F:")),"Volume de mapeamento ambíguo");
        discos[0]["IsOffline"]="True";
        lista=Inventario.Associar("C:",discos,partes,fisicos,volumes);
        Verificar(lista[1].Offline && !lista[1].Complementar && !lista[1].Alerta,"Disco offline");

        var parcial=new SaudeUnidade{SSD=true}.Importar("{\"smartctl\":{\"exit_status\":4},\"smart_status\":{\"passed\":true},\"endurance_used\":{\"current_percent\":3}}",4);
        Verificar(parcial.LeituraParcial && !parcial.Alerta && parcial.VidaEstimadaPct==97 && !parcial.Resumo().Contains("SMART OK"),"Leitura parcial com desgaste");
        var falha=parcial.Importar("{\"smartctl\":{\"exit_status\":12},\"smart_status\":{\"passed\":true}}",12);
        Verificar(falha.LeituraParcial && falha.Alerta && falha.SmartOk==false,"Alerta SMART prevalece sobre leitura parcial");
        var hoje=new DateTime(2026,12,13);
        Verificar(Painel.DataUtil("2026-12-14",hoje)==null && Painel.DataUtil("?",hoje)==null,"Data inválida ou futura");
        Verificar(!Painel.RevisarData(null,12,hoje) && Painel.RevisarData(Painel.DataUtil("2025-12-13",hoje),12,hoje),"Idade do driver de vídeo");
        Verificar(!Painel.RevisarData(hoje.AddMonths(-24).AddDays(1),24,hoje) && Painel.RevisarData(hoje.AddMonths(-24),24,hoje),"Idade da BIOS");
    }
    public static void Main()
    {
        TestarVisaoGeral();
        HwiTestes.Rodar(Verificar);
        TestarRam();
        TestarSaude();
        TestarIntegracao();
        TestesPlanos.Rodar(Verificar);
        PerfisCpuTeste.Rodar(Verificar);
        TestesWindows.Rodar(Verificar);
        VbsTeste.Rodar(Verificar);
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
        var falhaCpu=FalhaScript.Identificar(@"C:\Users\Exemplo\Temp\Teste.ps1
CategoryInfo : SecurityError
FullyQualifiedErrorId : UnauthorizedAccess",1);
        Verificar(falhaCpu!=null && falhaCpu.Codigo=="UnauthorizedAccess" && !falhaCpu.Motivo().Contains("Restricted"),
            "Acesso negado por si só não identifica a política");
        falhaCpu.LerPolitica("Effective=Restricted\r\nMachinePolicy=Undefined\r\nUserPolicy=Restricted\r\nLocalMachine=RemoteSigned\r\nLanguage=FullLanguage\r\n");
        Verificar(falhaCpu.Origem=="UserPolicy" && falhaCpu.Motivo().Contains("Restricted"),"Política de scripts de usuário");
        falhaCpu.LerPolitica("Effective=AllSigned\nMachinePolicy=AllSigned\nUserPolicy=Restricted\nProcess=Restricted\nLanguage=FullLanguage");
        Verificar(falhaCpu.Origem=="MachinePolicy" && falhaCpu.Motivo().Contains("AllSigned"),"Política de scripts de máquina");
        falhaCpu.LerPolitica("Effective=RemoteSigned\nMachinePolicy=Undefined\nUserPolicy=Undefined\nProcess=Undefined\nCurrentUser=Undefined\nLocalMachine=RemoteSigned");
        Verificar(falhaCpu.Origem=="LocalMachine" && !falhaCpu.Motivo().Contains("Restricted"),"Não atribuir falha a RemoteSigned");
        falhaCpu.LerPolitica("Effective=Restricted\nMachinePolicy=Undefined\nUserPolicy=Undefined\nProcess=Undefined\nCurrentUser=Undefined\nLocalMachine=Undefined");
        Verificar(falhaCpu.Origem==null && falhaCpu.Motivo().Contains("Restricted"),"Política efetiva sem origem explícita");
        falhaCpu.LerPolitica("Effective=AllSigned\nMachinePolicy=Restricted\nUserPolicy=AllSigned");
        Verificar(falhaCpu.Origem==null,"Não inferir origem com dados inconsistentes");
        falhaCpu.LerPolitica("Effective=Exemplo\nMachinePolicy=Exemplo\nUsername=Exemplo\nLanguage=ConstrainedLanguage");
        Verificar(falhaCpu.Relatorio().Contains("Language=ConstrainedLanguage") && !falhaCpu.Relatorio().Contains("Exemplo") &&
            !falhaCpu.Relatorio().Contains("Effective="),"Diagnóstico restrito a campos conhecidos, sem caminhos do cliente");
        Verificar(FalhaScript.Identificar("PSSecurityException: UnauthorizedAccess",1).Codigo=="PSSecurityException" &&
            FalhaScript.Identificar("XamlParseException",1)==null,"Separar erros do painel de uma recusa de script");
        Verificar(Protecoes.Cfg("notset\r\n").Sinal == "Ativo" && Protecoes.Cfg("Off").Sinal == "Inativo", "Política padrão e explícita");
        Verificar(Protecoes.Cfg(null).Sinal == "Incerto", "Erro de leitura do CFG");
        Verificar(Protecoes.Cfg("desconhecido").CfgSistema==null && Protecoes.Cfg("off\r\n").CfgSistema=="OFF",
            "Só oferecer o botão com política global reconhecida");
        bool invalidoCfg=false;
        try{new AjusteCfg("OUTRO");}catch(ArgumentException){invalidoCfg=true;}
        Verificar(invalidoCfg,"Recusar estado de CFG desconhecido");
        foreach(string antesCfg in new[]{"ON","OFF","NOTSET"}){
            var ajusteCfg=new AjusteCfg(antesCfg);
            string proximo=antesCfg=="OFF"?"NOTSET":"OFF";
            string comandoCfg=ajusteCfg.Comando;
            Verificar(ajusteCfg.Depois==proximo && comandoCfg.Contains("-ne '"+antesCfg+"'") &&
                comandoCfg.Contains(antesCfg=="OFF"?"Set-ProcessMitigation -System -Remove -Disable CFG":
                    "Set-ProcessMitigation -System -Disable CFG") && !comandoCfg.Contains("-Name") && !comandoCfg.Contains("-Reset"),
                "Somente o CFG do sistema em "+antesCfg);
            ajusteCfg.Verificar(proximo);
            int bloqueios=0;
            foreach(string valorCfg in new[]{"CHANGED",antesCfg,"",null}){
                try{ajusteCfg.Verificar(valorCfg);}catch(InvalidOperationException){bloqueios++;}
            }
            Verificar(bloqueios==4,"CFG alterado externamente ou não confirmado em "+antesCfg);
        }
        var cfg=Protecoes.CfgRelatorio(@"{""Sistema"":""NOTSET"",""Completa"":true,""Aplicativos"":[
            {""Nome"":""C:\\A\\teste.exe"",""Estado"":""ON""},{""Nome"":""D:\\Aplicações\\teste.exe"",""Estado"":""OFF""}]}");
        var appsCfg=cfg.Medidas.Where(m=>m.Aplicativo).ToArray();
        Verificar(cfg.Estado=="Ativo por padrão" && cfg.CfgDesativado==1 && appsCfg.Length==2,
            "Exceções do CFG separadas da política do sistema");
        Verificar(appsCfg[0].Item==@"D:\Aplicações\teste.exe" && appsCfg[0].Valor=="Desativado" &&
            appsCfg[1].Item==@"C:\A\teste.exe" && appsCfg[1].Valor=="Ativo","CFG distingue caminhos e prioriza exceções");
        var textoCfg=new Resultado{Areas=new[]{cfg},Equipamento=new Equipamento(),Processador="CPU"};
        Verificar(textoCfg.Texto().Contains(appsCfg[0].Item) && textoCfg.Json().Contains(@"D:\\Aplicações\\teste.exe"),
            "Relatórios do CFG preservam o caminho");
        cfg=Protecoes.CfgRelatorio(@"{""Sistema"":""ON"",""Completa"":true,""Aplicativos"":[]}");
        Verificar(cfg.Medidas.Last().Valor=="0" && cfg.Medidas.Last().Sinal=="Normal","CFG sem regras explícitas");
        cfg=Protecoes.CfgRelatorio(@"{""Sistema"":""OFF"",""Completa"":false,""Aplicativos"":[]}");
        Verificar(cfg.Sinal=="Inativo" && cfg.Medidas.Last().Sinal=="Incerto","Falha na consulta de aplicativos preserva CFG global");
        cfg=Protecoes.CfgRelatorio(@"{""Sistema"":null,""Completa"":true,""Aplicativos"":[{""Nome"":""teste.exe"",""Estado"":""OFF""}]}");
        Verificar(cfg.Sinal=="Incerto" && cfg.CfgDesativado==1 && cfg.Medidas.Last().Item=="teste.exe",
            "Falha no CFG global preserva regras por nome de aplicativo");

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
        Verificar(Inventario.Data("20250918000000.000000+000")=="2025-09-18","Data da BIOS sem mudança de fuso");
        Verificar(Inventario.Data("")=="" && Inventario.Data("20250231000000")=="","Data inválida");
        var pente=new Dictionary<string,string>{
            {"ConfiguredClockSpeed","3600"},{"Speed","2667"},{"Capacity","17179869184"},{"DeviceLocator","DDR4-A2"},
            {"PartNumber","MEM"},{"ConfiguredVoltage","1350"},{"SMBIOSMemoryType","26"}
        };
        var par=new Dictionary<string,string>(pente);
        par["DeviceLocator"]="DDR4-B2";
        var modulos=new List<Dictionary<string,string>>{pente,par};
        var memoria=Inventario.ResumirRam(modulos);
        Verificar(memoria.Memoria=="32 GB  ·  2 × 16 GB" && memoria.TipoRam=="DDR4" && memoria.Velocidade=="3600 MT/s","RAM instalada e taxa configurada");
        Verificar(memoria.PerfilRam=="Não confirmado" && memoria.Modulos[1].Contains("2667"),"Frequência e tensão não confirmam perfil");
        par["ConfiguredClockSpeed"]="0";
        Verificar(Inventario.ResumirRam(modulos).Velocidade=="Sem dados","Módulo sem taxa configurada");
        par["ConfiguredClockSpeed"]="3200";
        Verificar(Inventario.ResumirRam(modulos).Velocidade=="3200 / 3600 MT/s","Módulos com taxas diferentes");
        Verificar(Inventario.IdentificarPerfil("Extreme Memory Profile (X.M.P.)","Profile 1")=="XMP 1  ·  Ativo","XMP explícito");
        Verificar(Inventario.IdentificarPerfil("Memory Profile","EXPO II")=="EXPO II  ·  Ativo","EXPO explícito");
        Verificar(Inventario.IdentificarPerfil("AMD EXPO","Disabled")=="EXPO  ·  Desativado","EXPO desativado");
        Verificar(Inventario.IdentificarPerfil("XMP Support","Enabled")=="" && Inventario.IdentificarPerfil("Memory Profile","Auto")=="","Compatibilidade e escolha automática não confirmam o uso");
        Verificar(Inventario.ResolverPerfis(new[]{"EXPO  ·  Ativo","XMP  ·  Ativo"})=="Não confirmado","Respostas conflitantes do firmware");
        Verificar(VersoesVideo.Nvidia("32.0.16.2147")=="621.47","NVIDIA RTX 4070");
        Verificar(VersoesVideo.Nvidia("10.18.13.472")=="304.72","NVIDIA com zero omitido");
        Verificar(VersoesVideo.Nvidia("31.0.15.5001")=="550.01","NVIDIA com duas casas decimais");
        Verificar(VersoesVideo.Nvidia("32.0.16")=="" && VersoesVideo.Nvidia("32.0.16.10001")=="" && VersoesVideo.Nvidia("")=="","Versões incompletas");
        const string idAmd=@"PCI\VEN_1002&DEV_0001\EXEMPLO";
        const string winAmd="32.0.13031.3015";
        Func<string[],DriverVideo> simular=valores=>VersoesVideo.Identificar("AMD Radeon RX 7800 XT",idAmd,"AMD",winAmd,"2025-03-06",id=>id==idAmd?valores:null);
        var adrenalin=simular(new[]{winAmd,"25.3.1","AMD Software: Adrenalin Edition"});
        Verificar(adrenalin.Resumo()=="Adrenalin 25.3.1" && adrenalin.Detalhes().Contains(winAmd),"Radeon com pacote correspondente");
        Verificar(simular(new[]{"32.0.13031.3000","25.3.1","Adrenalin"}).Resumo()==winAmd,"Ignorar pacote de outra versão");
        Verificar(simular(new[]{winAmd,"25.10.39.02","Adrenalin"}).Resumo()==winAmd,"Versão interna não é versão do pacote");
        Verificar(simular(null).Resumo()==winAmd && simular(new[]{winAmd,"",""}).Resumo()==winAmd,"Instalação mínima sem metadados");
        Verificar(simular(new[]{winAmd,"25.Q3.1","PRO"}).Resumo()=="AMD PRO 25.Q3.1","AMD PRO");
        Verificar(simular(new[]{winAmd,"25.3.1",""}).Resumo()=="AMD 25.3.1","AMD sem nome da edição");
        var negado=VersoesVideo.Identificar("AMD Radeon",idAmd,"AMD",winAmd,"",id=>{throw new UnauthorizedAccessException();});
        Verificar(negado.Resumo()==winAmd,"Falha ao ler a chave mantém a versão do Windows");
        var integrada=VersoesVideo.Identificar("Intel UHD Graphics",@"PCI\VEN_8086&DEV_0002","Intel","32.0.101.6987","",null);
        Verificar(integrada.Resumo()=="32.0.101.6987","Intel sem conversão");
        var generico=VersoesVideo.Identificar("Microsoft Basic Display Adapter",@"PCI\VEN_10DE&DEV_0001","Microsoft","10.0.26100.1","",null);
        Verificar(generico.VersaoComercial=="","Driver genérico");
        var dupla=new Resultado{Areas=new Area[0],Equipamento=new Equipamento{
            Placas=new[]{integrada.Placa,adrenalin.Placa},DriversVideo=new[]{integrada,adrenalin}}};
        Verificar(dupla.Texto().Contains("Adrenalin 25.3.1") && dupla.Texto().Contains(winAmd) && dupla.Json().Contains("\"VersaoComercial\":\"25.3.1\""),"Relatórios com duas GPUs");
        Console.WriteLine("{0} cenários verificados.",total);
    }
}
