using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace WatchBits
{
    internal sealed class HwiPortatil : IDisposable
    {
        static readonly string[] Nomes={"HWiNFO64","HWiNFO32"};
        internal static bool Rodando()
        {
            foreach(var nome in Nomes){
                var lista=Process.GetProcessesByName(nome);
                try{if(lista.Length>0)return true;}
                finally{foreach(var p in lista)p.Dispose();}
            }
            return false;
        }
        internal static string Localizar(string pasta)
        {
            return Nomes.Select(nome=>Path.Combine(pasta,nome+".exe")).FirstOrDefault(File.Exists);
        }

        // Usar apenas a configuração da cópia portátil. Não tocar no Registro nem
        // nas preferências de uma instância que já estava aberta.
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
        static extern uint GetPrivateProfileString(string secao,string chave,string padrao,StringBuilder valor,int tam,string ini);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool WritePrivateProfileString(string secao,string chave,string valor,string ini);
        internal static void PrepararIni(string arquivo)
        {
            string ini=Path.ChangeExtension(arquivo,".ini");
            bool existe=File.Exists(ini);
            if(existe && (File.GetAttributes(ini)&FileAttributes.ReparsePoint)!=0)throw new IOException();
            string[] opcoes={"SensorsOnly=1","ShowWelcomeAndProgress=0","MinimalizeSensors=1",
                "AutoUpdate=0","AutoUpdateBetaDisable=1","SensorsSM=1"};
            if(!existe){
                using(var arq=new FileStream(ini,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var writer=new StreamWriter(arq,Encoding.ASCII))
                    writer.WriteLine("[Settings]\r\n"+string.Join("\r\n",opcoes));
                return;
            }
            bool copiado=false;
            foreach(var opcao in opcoes){
                string[] kv=opcao.Split('=');
                var valor=new StringBuilder(64);
                GetPrivateProfileString("Settings",kv[0],"",valor,valor.Capacity,ini);
                if(valor.ToString()==kv[1])continue;
                // Uma opção de compartilhamento previamente desligada exige ação no HWiNFO.
                if(kv[0]=="SensorsSM" && valor.Length!=0)continue;
                if(!copiado){
                    if(!File.Exists(ini+".watchbits.bak"))File.Copy(ini,ini+".watchbits.bak",false);
                    copiado=true;
                }
                if(!WritePrivateProfileString("Settings",kv[0],kv[1],ini))throw new IOException();
            }
        }

        // Validar a assinatura do próprio arquivo, com a cadeia em cache, sem baixar certificados.
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct ArquivoTrust { public uint cb; public string path; public IntPtr handle,known; }
        [StructLayout(LayoutKind.Sequential)]
        struct DadosTrust {
            public uint cb;
            public IntPtr policy,sip;
            public uint ui,revocation,choice;
            public IntPtr file;
            public uint action;
            public IntPtr state,url;
            public uint flags,context;
            public IntPtr signature;
        }
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("wintrust.dll",ExactSpelling=true)]
        static extern int WinVerifyTrust(IntPtr hwnd,ref Guid action,ref DadosTrust dados);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("wintrust.dll",ExactSpelling=true)]
        static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("wintrust.dll",ExactSpelling=true)]
        static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr data,uint index,bool counter,uint counterIndex);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("wintrust.dll",ExactSpelling=true)]
        static extern IntPtr WTHelperGetProvCertFromChain(IntPtr signer,uint index);
        internal static bool Oficial(string caminho)
        {
            var versao=FileVersionInfo.GetVersionInfo(caminho);
            if(versao.FileMajorPart<7 || !string.Equals(versao.OriginalFilename,Path.GetFileName(caminho),StringComparison.OrdinalIgnoreCase))return false;
            var id=new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
            var arq=new ArquivoTrust{cb=(uint)Marshal.SizeOf(typeof(ArquivoTrust)),path=caminho};
            var dados=new DadosTrust{cb=(uint)Marshal.SizeOf(typeof(DadosTrust)),ui=2,choice=1,action=1,flags=0x1010};
            dados.file=Marshal.AllocHGlobal((int)arq.cb);
            Marshal.StructureToPtr(arq,dados.file,false);
            try{
                if(WinVerifyTrust(new IntPtr(-1),ref id,ref dados)!=0)return false;
                var provider=WTHelperProvDataFromStateData(dados.state);
                if(provider==IntPtr.Zero)return false;
                var signer=WTHelperGetProvSignerFromChain(provider,0,false,0);
                if(signer==IntPtr.Zero)return false;
                var certificado=WTHelperGetProvCertFromChain(signer,0);
                if(certificado==IntPtr.Zero)return false;
                using(var cert=new X509Certificate2(Marshal.ReadIntPtr(certificado,IntPtr.Size))){
                    string nome=cert.GetNameInfo(X509NameType.SimpleName,false);
                    return nome=="REALiX, s.r.o." || nome=="REALiX s.r.o.";
                }
            }finally{
                if(dados.state!=IntPtr.Zero){dados.action=2;WinVerifyTrust(new IntPtr(-1),ref id,ref dados);}
                Marshal.DestroyStructure(dados.file,typeof(ArquivoTrust));
                Marshal.FreeHGlobal(dados.file);
            }
        }

        Process proprio;
        bool fechado,iniciado;
        string aviso;
        DateTime inicio;
        internal string Aviso
        {
            get{
                if(proprio==null)return aviso;
                try{if(proprio.HasExited)return "Exited";}catch{return "Failed";}
                return DateTime.UtcNow-inicio<TimeSpan.FromSeconds(15)?"Starting":null;
            }
        }
        static string Estado()
        {
            return Rodando()?"Running":HwiLeitura.Ler().Estado;
        }
        static bool PodeAbrir(string estado)
        {
            // Um mapa encerrado pode sobreviver ao processo original por alguns instantes.
            return estado=="Absent" || estado=="Stopped" || estado=="Stale";
        }
        internal Task Iniciar()
        {
            return IniciarEm(AppDomain.CurrentDomain.BaseDirectory,Estado,Oficial,Process.Start);
        }
        internal async Task IniciarEm(string pasta,Func<string> estado,Func<string,bool> oficial,
            Func<ProcessStartInfo,Process> iniciar)
        {
            if(iniciado || fechado)return;
            iniciado=true;
            try{
                string caminho=Localizar(pasta);
                if(caminho==null)return;
                if(!PodeAbrir(estado()))return;
                aviso="Preparing";
                if((File.GetAttributes(caminho)&FileAttributes.ReparsePoint)!=0){aviso="Untrusted";return;}
                using(var trava=new FileStream(caminho,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    if(!await Task.Run(()=>oficial(caminho))){aviso="Untrusted";return;}
                    if(fechado)return;
                    using(var exclusao=new Mutex(false,@"Local\WatchBits.HWiNFO.Start")){
                        bool obtido;
                        try{obtido=exclusao.WaitOne(0);}catch(AbandonedMutexException){obtido=true;}
                        if(!obtido){aviso=null;return;}
                        try{
                            if(!PodeAbrir(estado())){aviso=null;return;}
                            PrepararIni(caminho);
                            inicio=DateTime.UtcNow;
                            proprio=iniciar(new ProcessStartInfo(caminho){
                                WorkingDirectory=pasta,UseShellExecute=false,WindowStyle=ProcessWindowStyle.Minimized});
                            aviso=proprio==null?"Failed":null;
                        }finally{exclusao.ReleaseMutex();}
                    }
                }
            }catch(Win32Exception ex){aviso=ex.NativeErrorCode==740?"Elevation":"Failed";}
            catch(Exception){aviso="Failed";}
        }
        delegate bool Enumerar(IntPtr hwnd,IntPtr parametro);
        [DllImport("user32.dll")]static extern bool EnumWindows(Enumerar funcao,IntPtr parametro);
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr hwnd,StringBuilder texto,int limite);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool PostMessage(IntPtr hwnd,uint mensagem,IntPtr w,IntPtr l);

        public void Dispose()
        {
            fechado=true;
            if(proprio==null)return;
            // Apenas pedir fechamento à instância criada aqui. Nunca matar processos.
            try{
                if(!proprio.HasExited && !proprio.CloseMainWindow()){
                    // Ao minimizar para a bandeja, a janela pode ficar invisível ao Process.
                    EnumWindows(delegate(IntPtr janela,IntPtr parametro){
                        uint id;
                        GetWindowThreadProcessId(janela,out id);
                        if(id!=proprio.Id)return true;
                        var titulo=new StringBuilder(256);
                        GetWindowText(janela,titulo,titulo.Capacity);
                        if(titulo.ToString().StartsWith("HWiNFO",StringComparison.OrdinalIgnoreCase) && !proprio.HasExited)
                            PostMessage(janela,0x0010,IntPtr.Zero,IntPtr.Zero); // WM_CLOSE
                        return true;
                    },IntPtr.Zero);
                }
            }catch(Exception){}
            proprio.Dispose();
            proprio=null;
        }
    }
}
