using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace WatchBits
{
    // DXCore identifica a integração no chip sem depender de nomes ou do tamanho da VRAM.
    internal static class Video
    {
        [ComImport, Guid("78ee5945-c36e-4b13-a669-005dd11c0f06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Fabrica
        {
            void CreateAdapterList(uint n, ref Guid atributo, ref Guid classe, [MarshalAs(UnmanagedType.Interface)] out Lista lista);
        }
        [ComImport, Guid("526c7776-40e9-459b-b711-f32ad76dfc28"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Lista
        {
            void GetAdapter(uint indice, ref Guid classe, [MarshalAs(UnmanagedType.Interface)] out Placa placa);
            [PreserveSig] uint GetAdapterCount();
        }
        [ComImport, Guid("f0db4c7f-fe5a-42a2-bd62-f2a6cf6fc83e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Placa
        {
            [PreserveSig] byte IsValid();
            [PreserveSig] byte IsAttributeSupported(ref Guid id);
            [PreserveSig] byte IsPropertySupported(uint id);
            void GetProperty(uint id, UIntPtr tamanho, IntPtr buffer);
            void GetPropertySize(uint id, out UIntPtr tamanho);
        }

        [DllImport("dxcore.dll",ExactSpelling=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int DXCoreCreateAdapterFactory(ref Guid id, [MarshalAs(UnmanagedType.Interface)] out Fabrica fabrica);
        static byte[] Campo(Placa p, uint id)
        {
            UIntPtr n;
            p.GetPropertySize(id,out n);
            if(n.ToUInt64()>8192 || n.ToUInt64()==0) throw new InvalidOperationException();
            byte[] buf=new byte[(int)n.ToUInt32()];
            var h=GCHandle.Alloc(buf,GCHandleType.Pinned);
            try {p.GetProperty(id,n,h.AddrOfPinnedObject());}
            finally {h.Free();}
            return buf;
        }
        internal static Dictionary<string,bool> Classificar(Dictionary<string,uint?> hags)
        {
            var portatil=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
            Fabrica f=null;
            Lista l=null;
            try
            {
                Guid tipo=typeof(Fabrica).GUID,lista=typeof(Lista).GUID,placa=typeof(Placa).GUID;
                Guid grafico=new Guid("8c47866b-7583-450d-f0f0-6bada895af4b");
                Marshal.ThrowExceptionForHR(DXCoreCreateAdapterFactory(ref tipo,out f));
                f.CreateAdapterList(1,ref grafico,ref lista,out l);
                for(uint i=0;i<l.GetAdapterCount();i++)
                {
                    Placa p=null;
                    try
                    {
                        l.GetAdapter(i,ref placa,out p);
                        if(p.IsValid()==0 || p.IsPropertySupported(12)==0 || Campo(p,11)[0]==0) continue;
                        string nome=Encoding.UTF8.GetString(Campo(p,2)).TrimEnd('\0').Trim();
                        portatil[nome]=Campo(p,12)[0]!=0;
                        try{
                            hags[nome]=hags.ContainsKey(nome)?null:Hardware30.Agendamento(BitConverter.ToInt64(Campo(p,0),0));
                        }catch{hags[nome]=null;}
                    }
                    catch(COMException) {}
                    finally { if(p!=null) Marshal.ReleaseComObject(p); }
                }
            }
            catch(Exception) { }
            finally
            {
                if(l!=null) Marshal.ReleaseComObject(l);
                if(f!=null) Marshal.ReleaseComObject(f);
            }
            return portatil;
        }
    }
}
