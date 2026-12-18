using System;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Linq;
using WatchBits;

static class HwiTestes
{
    static void Num(byte[] b,int pos,int n){BitConverter.GetBytes(n).CopyTo(b,pos);}
    static void Texto(byte[] b,int pos,string s){Encoding.ASCII.GetBytes(s).CopyTo(b,pos);}
    static byte[] Mapa(int versao,long data)
    {
        int te=versao==2?392:264,tv=versao==2?460:316;
        int inicio=48+te*2;
        byte[] b=new byte[inicio+tv*7];
        Texto(b,0,versao==2?"HWiS":"SiWH");
        Num(b,4,versao);Num(b,8,1);BitConverter.GetBytes(data).CopyTo(b,12);
        Num(b,20,48);Num(b,24,te);Num(b,28,2);
        Num(b,32,inicio);Num(b,36,tv);Num(b,40,7);Num(b,44,2000);
        Texto(b,56,"CPU [#0]: Intel Core");Texto(b,56+te,"Motherboard (Super I/O)");
        Action<int,int,int,string,string,double,double> add=(n,t,idx,nome,u,v,max)=>{
            int p=inicio+tv*n;
            Num(b,p,t);Num(b,p+4,idx);Texto(b,p+12,nome);Texto(b,p+268,u);
            BitConverter.GetBytes(v).CopyTo(b,p+284);
            BitConverter.GetBytes(max).CopyTo(b,p+300);
        };
        add(0,1,0,"CPU Package","F",104,122);
        add(1,3,1,"CPU Fan","RPM",0,1310);
        add(2,1,1,"VRM","C",44.2,43);
        add(3,1,0,"Core Distance to TJMAX","C",69,70);
        add(4,3,1,"Chassis Fan","%",60,85);
        add(5,1,0,"CPU Die","C",double.NaN,80);
        add(6,3,3,"Bad Index","RPM",800,900);
        return b;
    }
    internal static void Rodar(Action<bool,string> check)
    {
        long agora=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        foreach(int v in new[]{1,2}){
            var b=Mapa(v,agora);
            var r=HwiLeitura.Decodificar(b,agora);
            check(r.Estado=="Live" && r.Itens.Count==3,"Filtrar tipos, distâncias, índices e NaN");
            check(r.Itens[0].Grupo=="Cpu" && r.Itens[0].Valor==40 && r.Itens[0].Maximo==50,"Pacote CPU Fahrenheit");
            check(r.Itens[1].Unidade=="RPM" && r.Itens[1].Valor==0 && r.Itens[1].Maximo==1310,"Ventoinha parada com máxima");
            check(r.Itens[2].Valor==44.2 && !r.Itens[2].Maximo.HasValue,"Ignorar pico incoerente");
            var pc=new Equipamento{Sensores=new[]{new SensorPc{Nome="GPU",Origem="NVML"}}};
            pc.AplicarHwi(r);pc.AplicarHwi(r);
            check(pc.Sensores.Length==4 && pc.AmostraHWiNFO!=null,"Atualizar sem duplicar");
            pc.AplicarHwi(HwiLeitura.Decodificar(b,agora+20));
            check(pc.EstadoHWiNFO=="Stale" && pc.Sensores.Single().Origem=="NVML" && pc.AmostraHWiNFO==null,"Descartar somente leitura expirada");
            string local=@"Local\WB-Teste-"+Guid.NewGuid().ToString("N");
            using(var mem=MemoryMappedFile.CreateNew(local,v==1?b.Length:28786688))
            using(var a=mem.CreateViewAccessor()){
                a.WriteArray(0,b,0,b.Length);
                check(HwiLeitura.LerMapa(local).Itens.Count==3,"Leitura de mapa local inclusive com reserva maior que 16 MiB");
                a.Write(32,16*1024*1024);
                check(HwiLeitura.LerMapa(local).Estado=="Invalid","Limitar os dados usados mesmo com mapa grande");
                a.Write(32,BitConverter.ToInt32(b,32));
                Texto(b,0,"DEAD");a.WriteArray(0,b,0,b.Length);
                check(HwiLeitura.LerMapa(local).Estado=="Stopped","Encerramento com seção presente");
            }
            Texto(b,0,"HWiS");Num(b,40,int.MaxValue);
            check(HwiLeitura.Decodificar(b,agora).Estado=="Invalid","Tamanho de seção inválido");
            Num(b,40,1);Num(b,32,-1);
            check(HwiLeitura.Decodificar(b,agora).Estado=="Invalid","Endereço inválido");
        }
        check(HwiLeitura.Decodificar(new byte[43],agora).Estado=="Invalid","Cabeçalho truncado");
        var memoria=Mapa(2,agora);
        int pos=48+2*392+2*460+12;
        Texto(memoria,56+392,"GPU [#0]: NVIDIA\0");
        Texto(memoria,pos,"GPU Temperature\0");
        var video=HwiLeitura.Decodificar(memoria,agora);
        var resumo=ResumoTermico.Ler(video.Itens);
        check(resumo.Cpu.Valor==40 && resumo.Gpu.Valor==44.2 && resumo.Fan==null,"GPU no mapa HWiNFO sem confundir a ventoinha da placa");
        Texto(memoria,pos,"GPU Hot Spot Temperature\0");
        check(ResumoTermico.Ler(HwiLeitura.Decodificar(memoria,agora).Itens).Gpu==null,"Hot spot não representa o núcleo");
        var amostra=new[]{
            new SensorPc{Nome="CPU",Grupo="ACPI",Valor=99,Unidade="°C"},
            new SensorPc{Nome="CPU Package",Grupo="Cpu",Valor=double.NaN,Unidade="°C"},
            new SensorPc{Nome="CPU  ·  CPU (Tctl/Tdie)",Grupo="Cpu",Valor=65,Unidade="°C"},
            new SensorPc{Nome="CPU  ·  Core #2",Grupo="Cpu",Valor=73,Unidade="°C"},
            new SensorPc{Nome="CPU  ·  Core #1",Grupo="Cpu",Valor=60,Unidade="°C"},
            new SensorPc{Nome="GPU 1  ·  GPU Core",Grupo="GpuAmd",Valor=70,Unidade="°C"},
            new SensorPc{Nome="GPU 2",Grupo="GpuNvidia",Origem="NVML",Valor=75,Unidade="°C"},
            new SensorPc{Nome="GPU 2  ·  GPU Memory Junction",Grupo="GpuNvidia",Valor=99,Unidade="°C"},
            new SensorPc{Nome="CPU Fan",Unidade="%",Valor=30},
            new SensorPc{Nome="Fan #1",Unidade="RPM",Valor=700},
            new SensorPc{Nome="CPU_OPT",Unidade="RPM",Valor=1000},
            new SensorPc{Nome="CPU Pump",Unidade="RPM",Valor=1200}
        };
        resumo=ResumoTermico.Ler(amostra);
        check(resumo.Cpu.Valor==65 && resumo.Gpu.Valor==75 && resumo.Placas.Length==2 && resumo.Fan==null,"Pacote, GPU mais quente e canais sem atribuição");
        check(ResumoTermico.Ler(amostra.Skip(3)).Cpu.Valor==73,"Núcleo mais quente sem pacote");
        check(ResumoTermico.Ler(amostra.Take(2)).Cpu==null,"Excluir ACPI e valores inválidos");
        var combinado=new Equipamento{Sensores=amostra};
        combinado.AplicarHwi(video);
        resumo=ResumoTermico.Ler(combinado.Sensores);
        check(resumo.Cpu.Valor==40 && resumo.Gpu.Valor==44.2,"Preferir HWiNFO ao vivo");
        combinado.AplicarHwi(new HwiLeitura("Stopped"));
        check(ResumoTermico.Ler(combinado.Sensores).Gpu.Valor==75,"Voltar à amostra local após encerramento");
        int chamadas=0;
        using(var liberar=new ManualResetEventSlim())
        using(var coleta=new ColetaLocal(()=>{
            Interlocked.Increment(ref chamadas);
            liberar.Wait(3000);
            return new LeituraMonitor{Ativo=true,Itens={new SensorPc{Nome="CPU Package",Origem="LibreHardwareMonitor",Grupo="Cpu",Unidade="°C",Valor=50+chamadas}}};
        },()=>new[]{amostra[6]})){
            var primeira=coleta.Ler();
            var paralela=coleta.Ler();
            liberar.Set();
            check(primeira==paralela && primeira.Result.Itens.Length==2 && chamadas==1,"Compartilhar leitura entre F5 e temporizador");
            combinado.AplicarLocais(primeira.Result);
            check(ResumoTermico.Ler(combinado.Sensores).Cpu.Valor==51 && combinado.AmostraLocal!=null,"Aplicar primeira leitura local");
            combinado.AplicarHwi(video);
            combinado.AplicarLocais(coleta.Ler().Result);
            check(ResumoTermico.Ler(combinado.Sensores).Cpu.Valor==40 && combinado.Sensores.Length==video.Itens.Count+2,
                "Atualizar fontes locais sem remover HWiNFO nem duplicar canais");
            combinado.AplicarHwi(new HwiLeitura("Stopped"));
            check(ResumoTermico.Ler(combinado.Sensores).Cpu.Valor==52 && chamadas==2,"Retomar o valor local mais recente");
            coleta.Dispose();
            check(coleta.Ler().Result==null && chamadas==2,"Não reiniciar após fechar");
        }
        using(var coleta=new ColetaLocal(()=>{throw new IOException();},()=>new[]{amostra[6]})){
            combinado.AplicarLocais(coleta.Ler().Result);
            check(combinado.Sensores.Single().Origem=="NVML" && !combinado.MonitorIntegrado,"Falha local não conserva temperaturas antigas");
        }
        foreach(string nome in new[]{"CPU","CPU_FAN","CPU Fan #1","Processor Fan","Ventoinha da CPU"}){
            var fan=new SensorPc{Nome="Placa  ·  "+nome,Unidade="RPM",Valor=0};
            check(ResumoTermico.Ler(amostra.Concat(new[]{fan})).Fan==fan,"Aceitar zero RPM de "+nome);
        }
        var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"WatchBits-Teste-"+Guid.NewGuid().ToString("N")));
        var arquivo=Path.Combine(dir.FullName,"HWiNFO64.exe");
        string ini=Path.ChangeExtension(arquivo,".ini"),backup=ini+".watchbits.bak";
        try{
            check(HwiPortatil.Localizar(dir.FullName)==null,"Sem HWiNFO na pasta");
            HwiPortatil.PrepararIni(arquivo);
            string perfil=File.ReadAllText(ini);
            check(new[]{"SensorsOnly=1","ShowWelcomeAndProgress=0","MinimalizeSensors=1","AutoUpdate=0","AutoUpdateBetaDisable=1","SensorsSM=1"}.All(perfil.Contains),"Preferências portáteis");
            HwiPortatil.PrepararIni(arquivo);
            check(!File.Exists(backup) && File.ReadAllText(ini)==perfil,"Configuração sem alterações");
            string original="[Settings]\r\nTheme=2\r\nAutoUpdate=1\r\nSensorsSM=0\r\n";
            File.WriteAllText(ini,original);
            HwiPortatil.PrepararIni(arquivo);
            string final=File.ReadAllText(ini);
            check(File.ReadAllText(backup)==original && final.Contains("Theme=2") && final.Contains("AutoUpdate=0") && final.Contains("SensorsSM=0"),"Preservar preferências e decisão de compartilhamento");
            File.Copy(typeof(HwiTestes).Assembly.Location,arquivo);
            check(HwiPortatil.Localizar(dir.FullName)==arquivo && !HwiPortatil.Oficial(arquivo),"Recusar outro EXE renomeado");
            File.WriteAllText(ini,perfil);
            int inicios=0;
            ProcessStartInfo pedido=null;
            Func<ProcessStartInfo,Process> simular=p=>{inicios++;pedido=p;return null;};
            foreach(string estado in new[]{"Running","Live","Denied","SharingOff","Busy","Invalid"}){
                using(var h=new HwiPortatil()){
                    h.IniciarEm(dir.FullName,()=>estado,c=>true,simular).Wait();
                    check(inicios==0 && File.ReadAllText(ini)==perfil,"Não duplicar ou alterar o HWiNFO · "+estado);
                }
            }
            using(var h=new HwiPortatil()){
                h.IniciarEm(dir.FullName,()=>"Absent",HwiPortatil.Oficial,simular).Wait();
                check(inicios==0 && h.Aviso=="Untrusted","Não iniciar um executável não verificado");
            }
            using(var h=new HwiPortatil()){
                int consultas=0;
                h.IniciarEm(dir.FullName,()=>++consultas==1?"Absent":"Running",c=>true,simular).Wait();
                check(consultas==2 && inicios==0,"Outra instância apareceu durante a validação");
            }
            using(var h=new HwiPortatil()){
                h.IniciarEm(dir.FullName,()=>"Absent",c=>true,simular).Wait();
                h.IniciarEm(dir.FullName,()=>"Absent",c=>true,simular).Wait();
                check(inicios==1 && pedido.FileName==arquivo && pedido.WorkingDirectory==dir.FullName &&
                    pedido.WindowStyle==ProcessWindowStyle.Minimized && !pedido.UseShellExecute &&
                    File.ReadAllText(ini)==perfil,"Preparar início minimizado somente uma vez e manter o INI correto");
            }
            using(var h=new HwiPortatil()){
                h.IniciarEm(dir.FullName,()=>"Stopped",c=>true,p=>{throw new System.ComponentModel.Win32Exception(740);}).Wait();
                check(h.Aviso=="Elevation","Avisar elevação exigida pelo HWiNFO");
            }
        }finally{
            foreach(var temp in new[]{arquivo,ini,backup})File.Delete(temp);
            dir.Delete(false);
        }
    }
}
