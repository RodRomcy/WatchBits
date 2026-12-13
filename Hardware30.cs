using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace WatchBits
{
    public sealed class DiagnosticoGpu
    {
        public uint? GeracaoAtual {get;set;}
        public uint? LarguraAtual {get;set;}
        public uint? GeracaoMaxima {get;set;}
        public uint? LarguraMaxima {get;set;}
        public ulong? JanelaBarMiB {get;set;}
        public bool? Integrada {get;set;}
        public bool? HagsSuportado {get;set;}
        public bool? HagsAtivo {get;set;}

        static string L(string a,string b){return Visual.EN?b:a;}
        internal static string Link(uint? geracao,uint? largura)
        {
            if(!geracao.HasValue && !largura.HasValue)return L("Sem dados","Unavailable");
            return "PCIe "+(geracao>0 && geracao<=7?geracao+".0":"?")+" ×"+(largura>0?largura.ToString():"?");
        }
        internal string Rebar()
        {
            if(Integrada==true)return L("Integrada · não avaliado","Integrated · not assessed");
            string nota=JanelaBarMiB>256?L("BAR ampliado · indício de ReBAR","Large BAR · ReBAR likely"):L("ReBAR não confirmado","ReBAR unconfirmed");
            return (JanelaBarMiB.HasValue?JanelaBarMiB+" MiB · ":"")+nota;
        }
        internal string Hags()
        {
            if(HagsSuportado==false)return L("Sem suporte","Unsupported");
            if(!HagsAtivo.HasValue)return L("Sem dados","Unavailable");
            return HagsAtivo.Value?L("Ativo","On"):L("Inativo","Off");
        }
        internal string Resumo()
        {
            return Link(GeracaoAtual,LarguraAtual)+L("  ·  máximo ","  ·  max ")+Link(GeracaoMaxima,LarguraMaxima)+"  ·  "+Rebar()+"  ·  HAGS "+Hags();
        }
    }

    internal static class Hardware30
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Chave {internal Guid grupo;internal uint id;}
        [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode,EntryPoint="CM_Locate_DevNodeW",ExactSpelling=true)]
        static extern uint Localizar(out uint no,string nome,uint flags);
        [DllImport("cfgmgr32.dll",EntryPoint="CM_Get_DevNode_PropertyW",ExactSpelling=true)]
        static extern uint Propriedade(uint no,ref Chave chave,out uint tipo,out uint valor,ref uint tamanho,uint flags);
        static uint? Pci(uint no,uint id)
        {
            var chave=new Chave{grupo=new Guid("3ab22e31-8264-4b4e-9af5-a8d2d8e33e62"),id=id};
            uint tipo,v,n=4;
            return Propriedade(no,ref chave,out tipo,out v,ref n,0)==0 && tipo==7 && n==4 && v>0?(uint?)v:null;
        }
        [DllImport("cfgmgr32.dll")]static extern uint CM_Get_First_Log_Conf(out IntPtr conf,uint no,uint flags);
        [DllImport("cfgmgr32.dll")]static extern uint CM_Get_Next_Res_Des(out IntPtr novo,IntPtr atual,uint tipo,out uint id,uint flags);
        [DllImport("cfgmgr32.dll")]static extern uint CM_Get_Res_Des_Data_Size(out uint n,IntPtr res,uint flags);
        [DllImport("cfgmgr32.dll")]static extern uint CM_Get_Res_Des_Data(IntPtr res,[Out] byte[] dados,uint n,uint flags);
        [DllImport("cfgmgr32.dll")]static extern uint CM_Free_Res_Des_Handle(IntPtr res);
        [DllImport("cfgmgr32.dll")]static extern uint CM_Free_Log_Conf_Handle(IntPtr conf);

        // Uma janela grande é uma evidência, sem concluir o estado do recurso no firmware.
        static ulong? Janela(uint no)
        {
            IntPtr conf,res=IntPtr.Zero;
            if(CM_Get_First_Log_Conf(out conf,no,2)!=0)return null; // ALLOC_LOG_CONF
            ulong maior=0;
            try{
                for(int i=0;i<128;i++){
                    IntPtr prox;
                    uint tipo,n;
                    if(CM_Get_Next_Res_Des(out prox,res==IntPtr.Zero?conf:res,0,out tipo,0)!=0)break;
                    if(res!=IntPtr.Zero)CM_Free_Res_Des_Handle(res);
                    res=prox;
                    if(tipo!=1 && tipo!=7)continue; // MEM_DES ou MEM_LARGE_DES
                    if(CM_Get_Res_Des_Data_Size(out n,res,0)!=0 || n<24 || n>65536)continue;
                    var buf=new byte[n];
                    if(CM_Get_Res_Des_Data(res,buf,n,0)!=0)continue;
                    ulong a=BitConverter.ToUInt64(buf,8),b=BitConverter.ToUInt64(buf,16);
                    if(a!=0 && b>=a && b!=ulong.MaxValue)maior=Math.Max(maior,b-a+1);
                }
            }finally{
                if(res!=IntPtr.Zero)CM_Free_Res_Des_Handle(res);
                CM_Free_Log_Conf_Handle(conf);
            }
            return maior>=1048576?(ulong?)(maior>>20):null;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Abrir {internal long luid;internal uint handle;}
        [StructLayout(LayoutKind.Sequential)]
        struct Consulta {internal uint handle,tipo;internal IntPtr dados;internal uint n;}
        [DllImport("gdi32.dll")]static extern int D3DKMTOpenAdapterFromLuid(ref Abrir pedido);
        [DllImport("gdi32.dll")]static extern int D3DKMTQueryAdapterInfo(ref Consulta info);
        [DllImport("gdi32.dll")]static extern int D3DKMTCloseAdapter(ref uint handle);
        internal static uint? Agendamento(long luid)
        {
            var a=new Abrir{luid=luid};
            if(D3DKMTOpenAdapterFromLuid(ref a)!=0)return null;
            IntPtr buf=IntPtr.Zero;
            try{
                buf=Marshal.AllocHGlobal(4);
                var q=new Consulta{handle=a.handle,tipo=70,dados=buf,n=4}; // KMTQAITYPE_WDDM_2_7_CAPS
                return D3DKMTQueryAdapterInfo(ref q)==0?(uint?)unchecked((uint)Marshal.ReadInt32(buf)):null;
            }finally{
                if(buf!=IntPtr.Zero)Marshal.FreeHGlobal(buf);
                D3DKMTCloseAdapter(ref a.handle);
            }
        }
        internal static DiagnosticoGpu Gpu(string pnp,bool? integrada,uint? caps)
        {
            var gpu=new DiagnosticoGpu{Integrada=integrada};
            if(caps.HasValue){
                gpu.HagsSuportado=(caps.Value&1)!=0;
                if(gpu.HagsSuportado==true)gpu.HagsAtivo=(caps.Value&2)!=0;
            }
            try{
                uint no;
                if(!string.IsNullOrEmpty(pnp) && pnp.StartsWith(@"PCI\",StringComparison.OrdinalIgnoreCase) && Localizar(out no,pnp,0)==0){
                    gpu.GeracaoAtual=Pci(no,9);gpu.LarguraAtual=Pci(no,10);
                    gpu.GeracaoMaxima=Pci(no,11);gpu.LarguraMaxima=Pci(no,12);
                    if(integrada!=true)gpu.JanelaBarMiB=Janela(no);
                }
            }catch{}
            return gpu;
        }

        [DllImport("kernel32.dll")]
        static extern bool GetLogicalProcessorInformationEx(int relacao,[Out] byte[] buf,ref uint tamanho);
        internal static int[] CachesL3()
        {
            var tamanhos=new List<int>();
            try{
                uint n=0;
                GetLogicalProcessorInformationEx(2,null,ref n);
                if(n<16 || n>16777216)return new int[0];
                byte[] buf=new byte[n];
                if(!GetLogicalProcessorInformationEx(2,buf,ref n) || n>buf.Length)return new int[0];
                for(int i=0;i<n;){
                    if(n-i<16)return new int[0];
                    int tam=BitConverter.ToInt32(buf,i+4);
                    if(tam<16 || tam>n-i)return new int[0];
                    if(BitConverter.ToUInt32(buf,i)==2 && buf[i+8]==3)tamanhos.Add((int)(BitConverter.ToUInt32(buf,i+12)>>20));
                    i+=tam;
                }
            }catch{return new int[0];}
            return tamanhos.Where(x=>x>0).OrderByDescending(x=>x).ToArray();
        }
        internal static string Topologia(string cpu,int[] mb)
        {
            bool x3d=(cpu??"").IndexOf("X3D",StringComparison.OrdinalIgnoreCase)>=0;
            if(mb==null || mb.Length==0)return x3d?"X3D · "+Visual.T("Sem dados"):Visual.T("Sem dados");
            string resumo="L3 · "+string.Join(" + ",mb)+" MiB";
            if(!x3d)return resumo;
            string tipo=mb.Length==1?LeituraEnergia.L("um grupo L3","single L3 group"):
                mb.Distinct().Count()>1?LeituraEnergia.L("L3 assimétrico","asymmetric L3"):LeituraEnergia.L("grupos L3 iguais","equal L3 groups");
            return "X3D · "+tipo+" · "+resumo;
        }
    }
}
