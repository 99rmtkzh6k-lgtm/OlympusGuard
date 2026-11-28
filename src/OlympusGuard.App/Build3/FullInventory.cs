using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using OlympusGuard.App.Build2;

namespace OlympusGuard.App.Build3;

public sealed record ScanProgress(int Files,long KnownBytes,int Hashed,int Issues);
public static class FullInventory
{
    private const FileAttributes SkipAttributes = FileAttributes.ReparsePoint | FileAttributes.Offline |
        (FileAttributes)0x00040000 | (FileAttributes)0x00400000; // recall-on-open/data-access
    public static string[] Roots() => new[]{
        ReadOnlyServices.KnownFolder("374DE290-123F-4565-9164-39C4925E467B"),
        ReadOnlyServices.KnownFolder("FDD39AD0-238F-46AF-ADB4-6C85480369C7"),
        ReadOnlyServices.KnownFolder("B4BFCC3A-DB2C-424C-B029-7FE99A87C641"),
        ReadOnlyServices.KnownFolder("33E28130-4E1E-4676-835A-98395C3BC3BB")
    };
    private static bool Recoverable(Exception ex)=>ex is IOException or UnauthorizedAccessException
        or System.Security.SecurityException or ArgumentException or NotSupportedException;
    private static bool LocalRoot(string path)
    {
        if (path.StartsWith(@"\\",StringComparison.Ordinal)) return false;
        var root=Path.GetPathRoot(path);
        return root!=null && new DriveInfo(root).DriveType is DriveType.Fixed or DriveType.Removable or DriveType.Ram;
    }
    public static async Task<Inventory> ScanAsync(IEnumerable<string> roots,IProgress<ScanProgress>? progress,CancellationToken ct)
    {
        var rows=new List<FileRow>();var issues=new List<string>();
        var seenDirs=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenFiles=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending=new Stack<string>();
        long total=0;int hashed=0;
        var timer=Stopwatch.StartNew();
        void Report(bool force=false)
        {
            if(force||timer.ElapsedMilliseconds>=120)
            {
                progress?.Report(new(rows.Count,total,hashed,issues.Count));
                timer.Restart();
            }
        }
        void Add(FileRow row)
        {
            rows.Add(row);total=checked(total+(row.Bytes??0));if(row.Sha256.Length==64)hashed++;
            Report();
        }
        foreach(var root in roots)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var full=Path.GetFullPath(root);
                if(!LocalRoot(full)){issues.Add(full+": raiz não local ignorada");continue;}
                pending.Push(Path.TrimEndingDirectorySeparator(full));
            }
            catch(Exception ex) when(Recoverable(ex)){issues.Add("Raiz indisponível: "+ex.Message);}
        }
        Report(true);
        while(pending.TryPop(out var dir))
        {
            ct.ThrowIfCancellationRequested();
            if(!seenDirs.Add(dir))continue;
            string[] entries;
            try
            {
                if((File.GetAttributes(dir)&SkipAttributes)!=0){issues.Add(dir+": pasta redirecionada/offline ignorada");Report();continue;}
                entries=Directory.GetFileSystemEntries(dir);
            }
            catch(Exception ex) when(Recoverable(ex)){issues.Add(dir+": "+ex.Message);Report();continue;}
            foreach(var path in entries)
            {
                ct.ThrowIfCancellationRequested();long? size=null;
                try
                {
                    var attrs=File.GetAttributes(path);
                    if((attrs&FileAttributes.Directory)!=0){pending.Push(path);continue;}
                    if(!seenFiles.Add(path))continue;
                    if((attrs&SkipAttributes)!=0){Add(new(Path.GetFileName(path),path,null,"","Redirecionado/offline — não lido"));continue;}
                    var before=new FileInfo(path);size=before.Length;var stamp=before.LastWriteTimeUtc;
                    await using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,
                        65536,FileOptions.Asynchronous|FileOptions.SequentialScan);
                    var len=stream.Length;
                    using var h=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    var buffer=new byte[65536];
                    int n;
                    while((n=await stream.ReadAsync(buffer.AsMemory(),ct))>0)
                    {
                        h.AppendData(buffer,0,n);ct.ThrowIfCancellationRequested();Report();
                    }
                    var digest=Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant();
                    var after=new FileInfo(path);
                    if(len!=size||after.Length!=size||after.LastWriteTimeUtc!=stamp)
                    {Add(new(before.Name,path,size,"","Arquivo mudou durante leitura"));continue;}
                    Add(new(before.Name,path,size,digest,"SHA-256 calculado"));
                }
                catch(Exception ex) when(Recoverable(ex))
                {
                    seenFiles.Add(path);
                    Add(new(Path.GetFileName(path),path,size,"","Não lido: "+ex.Message));
                }
            }
        }
        ct.ThrowIfCancellationRequested();Report(true);
        return new(rows,issues);
    }
}
