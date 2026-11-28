using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace OlympusGuard.App.Build5;

public sealed record IntegrityResult(IReadOnlyList<string> Quick,IReadOnlyList<string> Full)
{
    public bool Ok=>Quick.Count==1&&Quick[0]=="ok"&&Full.Count==1&&Full[0]=="ok";
}
public static class BackupService
{
    public static string FileName(DateTime local)=>"olympusguard-backup-"+local.ToString("yyyy-MM-dd-HHmmss",CultureInfo.InvariantCulture)+".db";
    private static SqliteConnection Open(string path,SqliteOpenMode mode)
    {
        var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,Mode=mode,Pooling=false,DefaultTimeout=5}.ToString());
        try{c.Open();return c;}catch{c.Dispose();throw;}
    }
    private static string[] Query(SqliteConnection cn,string sql)
    {
        using var cmd=cn.CreateCommand();cmd.CommandText=sql;
        using var reader=cmd.ExecuteReader();var result=new List<string>();
        while(reader.Read())result.Add(reader.GetString(0));
        return result.ToArray();
    }
    public static IntegrityResult Check(string source)
    {
        using var cn=Open(source,SqliteOpenMode.ReadOnly);
        return new(Query(cn,"PRAGMA quick_check;"),Query(cn,"PRAGMA integrity_check;"));
    }
    private static string LocalDestination(string path)
    {
        if(!Path.IsPathFullyQualified(path)||path.StartsWith(@"\\",StringComparison.Ordinal))
            throw new IOException("Escolha uma unidade local.");
        var full=Path.GetFullPath(path);
        var root=Path.GetPathRoot(full)??throw new IOException("Unidade inválida.");
        if(new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Removable or DriveType.Ram)||
            full.AsSpan(root.Length).Contains(':'))
            throw new IOException("Destino não local ou inválido.");
        var name=Path.GetFileName(full);
        const string pattern=@"^olympusguard-backup-(\d{4}-\d{2}-\d{2}-\d{6})\.db$";
        var m=Regex.Match(name,pattern,RegexOptions.CultureInvariant);
        if(!m.Success||!DateTime.TryParseExact(m.Groups[1].Value,"yyyy-MM-dd-HHmmss",CultureInfo.InvariantCulture,DateTimeStyles.None,out _))
            throw new IOException("Use o nome de backup com data e hora proposto.");
        const FileAttributes skip=FileAttributes.ReparsePoint|FileAttributes.Offline|(FileAttributes)0x00040000|(FileAttributes)0x00400000;
        for(DirectoryInfo? dir=new(Path.GetDirectoryName(full)!);dir!=null;dir=dir.Parent)
            if((dir.Attributes&skip)!=0)throw new IOException("Pasta redirecionada ou offline não permitida.");
        return full;
    }
    public static IntegrityResult Create(string source,string destination)
    {
        var target=LocalDestination(destination);
        if(string.Equals(Path.GetFullPath(source),target,StringComparison.OrdinalIgnoreCase))
            throw new IOException("Origem e destino iguais.");
        using var original=Open(source,SqliteOpenMode.ReadOnly);
        // Reserve a new filename; never replace any existing file.
        using(var reservation=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None)){}
        using(var copy=Open(target,SqliteOpenMode.ReadWrite))
            original.BackupDatabase(copy);
        // If any step fails, retain the new incomplete file and report failure; never delete.
        var result=Check(target);
        if(!result.Ok)throw new IOException("Backup criado, mas não aprovado na verificação de integridade.");
        return result;
    }
}
