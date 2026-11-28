using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace OlympusGuard.App.Build3;

public sealed record HistoryEntry(string Date,string Folders,long Count,long TotalBytes);
public static class HistoryStore
{
    public const string QuickFolders="Downloads + Documentos";
    public const string FullFolders="Downloads + Documentos + Desktop + Imagens";
    private sealed record Summary(string Folders,long Count,long TotalBytes);
    private static bool Valid(string folders)=>folders is QuickFolders or FullFolders;
    public static void Add(string database,string folders,long count,long totalBytes,DateTimeOffset date)
    {
        if(!Valid(folders)||count<0||totalBytes<0)throw new ArgumentException("Resumo inválido.");
        using var cn=new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource=database,Mode=SqliteOpenMode.ReadWrite,Pooling=false,DefaultTimeout=3 }.ToString());
        cn.Open();using var cmd=cn.CreateCommand();
        cmd.CommandText="INSERT INTO history(created_at,action) VALUES($date,$summary)";
        cmd.Parameters.AddWithValue("$date",date.ToUniversalTime().ToString("O",CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$summary",JsonSerializer.Serialize(new Summary(folders,count,totalBytes)));
        cmd.ExecuteNonQuery();
    }
    public static IReadOnlyList<HistoryEntry> Read(string database)
    {
        using var cn=new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource=database,Mode=SqliteOpenMode.ReadOnly,Pooling=false,DefaultTimeout=3 }.ToString());
        cn.Open();using var cmd=cn.CreateCommand();
        cmd.CommandText="SELECT created_at,action FROM history ORDER BY created_at DESC,id DESC";
        using var reader=cmd.ExecuteReader();var rows=new List<HistoryEntry>();
        while(reader.Read())
        {
            if(reader.IsDBNull(0)||reader.IsDBNull(1))continue;
            try
            {
                var s=JsonSerializer.Deserialize<Summary>(reader.GetString(1));
                if(s!=null&&Valid(s.Folders)&&s.Count>=0&&s.TotalBytes>=0&&
                    DateTimeOffset.TryParse(reader.GetString(0),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var date))
                    rows.Add(new(date.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'",CultureInfo.InvariantCulture),s.Folders,s.Count,s.TotalBytes));
            }
            catch(JsonException){} // Existing non-scan records are not changed or shown.
        }
        return rows;
    }
}
