using System.Text;
namespace MatrixStudio.Core;

// All application-generated user files live in typed folders. Installation
// binaries and shipped language resources are not runtime-generated data.
public sealed class StorageFolders
{
    static readonly string[] Names=["presets","playlists","projects"];
    static readonly string[] Extensions=[".tms-preset",".tms-playlist",".tms-project"];
    public string Root {get;}
    public string Settings=>Path.Combine(Root,"settings");
    public string WindowFile=>Path.Combine(Settings,"window.json");
    public StorageFolders(string root){Root=Path.GetFullPath(root);}
    public string ExportFolder(int kind)=>Path.Combine(Root,Names[kind]);
    public void EnsureWritable()
    {
        foreach(string dir in Names.Select(n=>Path.Combine(Root,n)).Append(Settings))
        {
            Directory.CreateDirectory(dir);
            using var probe=new FileStream(Path.Combine(dir,$".write-{Guid.NewGuid():N}.tmp"),FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose);
        }
    }
    // Copy legacy user files, never overwrite a newer destination or delete the original.
    public void MigrateLegacy(string oldRoot)
    {
        if(!Directory.Exists(oldRoot)||string.Equals(Path.GetFullPath(oldRoot),Root,StringComparison.OrdinalIgnoreCase))return;
        for(int i=0;i<Names.Length;i++)
        {
            string from=Path.Combine(oldRoot,Names[i]);
            if(!Directory.Exists(from))continue;
            foreach(string file in Directory.EnumerateFiles(from,"*"+Extensions[i],SearchOption.TopDirectoryOnly))
                CopyMissing(file,Path.Combine(ExportFolder(i),Path.GetFileName(file)));
        }
        CopyMissing(Path.Combine(oldRoot,"settings","window.json"),WindowFile);
    }
    static void CopyMissing(string source,string destination)
    {
        if(!File.Exists(source)||File.Exists(destination))return;
        string temp=Path.Combine(Path.GetDirectoryName(destination)!,$".migrate-{Guid.NewGuid():N}.tmp");
        try{
            File.Copy(source,temp,false);
            try{File.Move(temp,destination,false);}catch(IOException) when(File.Exists(destination)){}
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public bool IsExportPath(int kind,string path)
    {
        var full=Path.GetFullPath(path);
        return string.Equals(Path.GetDirectoryName(full),ExportFolder(kind),StringComparison.OrdinalIgnoreCase)
            &&string.Equals(Path.GetExtension(full),Extensions[kind],StringComparison.OrdinalIgnoreCase);
    }
    public static void WriteAtomic(string path,string content)
    {
        var dir=Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(dir);
        string temp=Path.Combine(dir,$".write-{Guid.NewGuid():N}.tmp");
        try{File.WriteAllText(temp,content,new UTF8Encoding(false,true));File.Move(temp,path,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
