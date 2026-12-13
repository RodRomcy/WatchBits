using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;

namespace WatchBits
{
    internal static class Ferramentas
    {
        const string SmartHash="B5DB94E5082C042BE44994B7A4FA8F7B5C8E713B2AB1C9A560D8F7A7995EA27D";
        internal static byte[] Binario(string nome)
        {
            using(var recurso=Assembly.GetExecutingAssembly().GetManifestResourceStream("Ferramentas.zip"))
            using(var zip=new ZipArchive(recurso,ZipArchiveMode.Read))
            using(var origem=zip.GetEntry(nome).Open())
            using(var dados=new MemoryStream()){
                origem.CopyTo(dados);
                return dados.ToArray();
            }
        }
        internal static void Licencas(string caminho)
        {
            if(!string.Equals(Path.GetExtension(caminho),".zip",StringComparison.OrdinalIgnoreCase))
                throw new IOException(Visual.EN?"Choose a new ZIP file.":"Escolha um novo arquivo ZIP.");
            using(var recurso=Assembly.GetExecutingAssembly().GetManifestResourceStream("Licencas.zip"))
            using(var destino=new FileStream(caminho,FileMode.CreateNew,FileAccess.Write,FileShare.None))recurso.CopyTo(destino);
        }

        // A cópia temporária é privada. O diretório do pendrive nunca é pesquisado.
        internal static T ComSmart<T>(Func<string,T> ler)
        {
            var pasta=Path.Combine(Path.GetTempPath(),"WatchBits-smart-"+Guid.NewGuid().ToString("N"));
            var regras=new DirectorySecurity();
            regras.SetAccessRuleProtection(true,false);
            using(var conta=WindowsIdentity.GetCurrent()){
                SecurityIdentifier dono=Sistema.Admin?new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid,null):conta.User;
                regras.AddAccessRule(new FileSystemAccessRule(dono,FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));
            }
            string caminho=Path.Combine(pasta,"smartctl.exe");
            Directory.CreateDirectory(pasta,regras);
            try{
                if((File.GetAttributes(pasta)&FileAttributes.ReparsePoint)!=0)throw new IOException("TEMP");
                var bytes=Binario("smartctl.exe");
                using(var grava=new FileStream(caminho,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    grava.Write(bytes,0,bytes.Length);
                try{
                    using(var arq=new FileStream(caminho,FileMode.Open,FileAccess.Read,FileShare.Read))
                    using(var sha=SHA256.Create()){
                        if(BitConverter.ToString(sha.ComputeHash(arq)).Replace("-","")!=SmartHash)
                            throw new InvalidDataException("smartctl.exe · SHA-256");
                        return ler(caminho);
                    }
                }finally{
                    for(int tentativa=0;;tentativa++){
                        try{File.Delete(caminho);break;}
                        catch(IOException){if(tentativa>=5)throw;System.Threading.Thread.Sleep(100);}
                    }
                }
            }finally{Directory.Delete(pasta,false);}
        }
    }
}
