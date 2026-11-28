using System.Globalization;
using System.IO;
using System.Text;
using OlympusGuard.App.Build3;

namespace OlympusGuard.App.Build4;

public sealed record ReportSummary(int Scans,decimal Files,decimal Bytes,string? LastDate);
public static class Reports
{
    public static IReadOnlyList<HistoryEntry> Read(string database)=>HistoryStore.Read(database);
    private static DateTime ParseDate(string date)=>DateTime.ParseExact(date,"yyyy-MM-dd HH:mm:ss 'UTC'",CultureInfo.InvariantCulture,DateTimeStyles.None);
    private static void Validate(HistoryEntry row)
    {
        if(row.Folders is not (HistoryStore.QuickFolders or HistoryStore.FullFolders)||row.Count<0||row.TotalBytes<0)
            throw new ArgumentException("Resumo inválido.");
        _=ParseDate(row.Date);
    }
    public static ReportSummary Summarize(IReadOnlyList<HistoryEntry> rows)
    {
        foreach(var row in rows)Validate(row);
        return new(rows.Count,rows.Sum(r=>(decimal)r.Count),rows.Sum(r=>(decimal)r.TotalBytes),
            rows.Count==0?null:rows.OrderByDescending(r=>ParseDate(r.Date)).First().Date);
    }
    public static string Csv(IReadOnlyList<HistoryEntry> rows)
    {
        var sb=new StringBuilder("data,pastas,quantidade,total_bytes\r\n");
        foreach(var row in rows)
        {
            Validate(row);
            sb.Append(row.Date).Append(',').Append('"').Append(row.Folders).Append('"').Append(',')
              .Append(row.Count.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(row.TotalBytes.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
        }
        return sb.ToString();
    }
    public static void ExportNewLocalFile(string path,IReadOnlyList<HistoryEntry> rows)
    {
        // Validate all data before creating a file. No replacement of existing files.
        var csv=Csv(rows);
        if(!Path.IsPathFullyQualified(path)||path.StartsWith(@"\\",StringComparison.Ordinal))
            throw new IOException("Escolha um arquivo em unidade local.");
        var full=Path.GetFullPath(path);
        var root=Path.GetPathRoot(full)??throw new IOException("Unidade inválida.");
        if(new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Removable or DriveType.Ram))
            throw new IOException("Destino não local.");
        if(!string.Equals(Path.GetExtension(full),".csv",StringComparison.OrdinalIgnoreCase)||
            full.AsSpan(root.Length).Contains(':'))
            throw new IOException("Escolha um arquivo CSV comum.");
        var dir=new DirectoryInfo(Path.GetDirectoryName(full)??throw new IOException("Pasta inválida."));
        const FileAttributes skip=FileAttributes.ReparsePoint|FileAttributes.Offline|
            (FileAttributes)0x00040000|(FileAttributes)0x00400000;
        for(DirectoryInfo? current=dir;current!=null;current=current.Parent)
            if((current.Attributes&skip)!=0)throw new IOException("Destino redirecionado ou offline não permitido.");
        using var stream=new FileStream(full,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        using var writer=new StreamWriter(stream,new UTF8Encoding(true));
        writer.Write(csv);
    }
}
