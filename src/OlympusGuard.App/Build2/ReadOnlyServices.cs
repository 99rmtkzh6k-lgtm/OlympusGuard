using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace OlympusGuard.App.Build2;

public sealed record FileRow(string Name, string Path, long? Bytes, string Sha256, string Status);
public sealed record Inventory(IReadOnlyList<FileRow> Files, IReadOnlyList<string> Issues)
{
    public long TotalBytes => Files.Where(f => f.Bytes.HasValue).Sum(f => f.Bytes!.Value);
    public int Hashed => Files.Count(f => f.Sha256.Length == 64);
}
public sealed record QuarantineRow(long Id, string OriginalPath, string StoredPath);
public sealed record QueryResult(bool Success, string Text);

public static class ReadOnlyServices
{
    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);
    public static string KnownFolder(string id)
    {
        var guid = Guid.Parse(id);
        IntPtr ptr = IntPtr.Zero;
        try
        {
            var hr = SHGetKnownFolderPath(ref guid, 0x4000, IntPtr.Zero, out ptr); // DONT_VERIFY; never create
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            return Marshal.PtrToStringUni(ptr) ?? throw new IOException("Pasta conhecida indisponível");
        }
        finally { if (ptr != IntPtr.Zero) Marshal.FreeCoTaskMem(ptr); }
    }
    public static string[] UserRoots() => new[] {
        KnownFolder("374DE290-123F-4565-9164-39C4925E467B"), // Downloads
        KnownFolder("FDD39AD0-238F-46AF-ADB4-6C85480369C7")  // Documents
    };
    private static bool Recoverable(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException or NotSupportedException;
    public static async Task<Inventory> InventoryAsync(IEnumerable<string> roots, bool hash, CancellationToken ct)
    {
        var rows = new List<FileRow>();
        var issues = new List<string>();
        var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>(roots.Where(r => !string.IsNullOrWhiteSpace(r)).Select(Path.GetFullPath));
        while (pending.TryPop(out var dir))
        {
            ct.ThrowIfCancellationRequested();
            if (!dirs.Add(dir)) continue;
            string[] entries;
            try
            {
                var a = File.GetAttributes(dir);
                if ((a & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
                { issues.Add(dir + ": pasta de redirecionamento/offline ignorada"); continue; }
                entries = Directory.GetFileSystemEntries(dir);
            }
            catch (Exception ex) when (Recoverable(ex)) { issues.Add(dir + ": " + ex.Message); continue; }
            foreach (var path in entries)
            {
                ct.ThrowIfCancellationRequested();
                long? size = null;
                try
                {
                    var a = File.GetAttributes(path);
                    if ((a & FileAttributes.Directory) != 0) { pending.Push(path); continue; }
                    if (!files.Add(path)) continue;
                    if ((a & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
                    { rows.Add(new(Path.GetFileName(path), path, null, "", "Redirecionamento/offline — não lido")); continue; }
                    var before = new FileInfo(path);
                    size = before.Length;
                    if (!hash) { rows.Add(new(before.Name, path, size, "", "Somente tamanho")); continue; }
                    var last = before.LastWriteTimeUtc;
                    await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                        FileShare.ReadWrite | FileShare.Delete, 65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
                    var readSize = stream.Length;
                    var bytes = await SHA256.HashDataAsync(stream, ct);
                    var after = new FileInfo(path);
                    if (readSize != size || after.Length != size || after.LastWriteTimeUtc != last)
                    { rows.Add(new(before.Name, path, size, "", "Arquivo mudou durante leitura")); continue; }
                    rows.Add(new(before.Name, path, size, Convert.ToHexString(bytes).ToLowerInvariant(), "SHA-256 calculado"));
                }
                catch (Exception ex) when (Recoverable(ex))
                {
                    if (files.Add(path) || !rows.Any(r => StringComparer.OrdinalIgnoreCase.Equals(r.Path, path)))
                        rows.Add(new(Path.GetFileName(path), path, size, "", "Não lido: " + ex.Message));
                }
            }
        }
        return new(rows, issues);
    }
    public static IReadOnlyList<QuarantineRow> Quarantine(string database)
    {
        if (!File.Exists(database)) throw new FileNotFoundException("Banco local ainda não disponível.");
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = database, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT id, original_path, stored_path FROM quarantine ORDER BY id";
        using var reader = cmd.ExecuteReader();
        var rows = new List<QuarantineRow>();
        while (reader.Read()) rows.Add(new(reader.GetInt64(0), reader.IsDBNull(1) ? "" : reader.GetString(1),
            reader.IsDBNull(2) ? "" : reader.GetString(2)));
        return rows;
    }
    public static string SystemInfo() =>
        $"Windows: {RuntimeInformation.OSDescription}\nArquitetura do sistema: {RuntimeInformation.OSArchitecture}\n" +
        $"Arquitetura do processo: {RuntimeInformation.ProcessArchitecture}\n.NET: {RuntimeInformation.FrameworkDescription}\n" +
        $"Processadores lógicos disponíveis: {Environment.ProcessorCount}\n" +
        $"RAM física usada: {FormatPercent(Services.SystemMetrics.Ram())}\n" +
        $"Espaço ocupado no disco do Windows: {FormatPercent(Services.SystemMetrics.Disk())}\n" +
        $"Consulta local: {DateTime.Now:dd/MM/yyyy HH:mm:ss}";
    private static string FormatPercent(double? n) => n.HasValue ? $"{n.Value:0.0}%" : "Indisponível";
    public static async Task<QueryResult> UpdatesAsync(CancellationToken ct)
    {
        // Fixed command; no user input, update/install/remove cmdlets, or network search.
        const string script = """
        $ErrorActionPreference='Stop'
        [Console]::OutputEncoding=[System.Text.Encoding]::UTF8
        $ok=$true
        try {
          'MICROSOFT DEFENDER — estado e assinaturas locais'
          Get-MpComputerStatus | Select-Object AMRunningMode,AntivirusEnabled,RealTimeProtectionEnabled,AntivirusSignatureVersion,AntivirusSignatureLastUpdated,DefenderSignaturesOutOfDate | Format-List | Out-String
        } catch { "Defender indisponível: $($_.Exception.Message)"; $ok=$false }
        try {
          'WINDOWS UPDATE — catálogo local (offline); pode estar desatualizado'
          $session=New-Object -ComObject Microsoft.Update.Session
          $searcher=$session.CreateUpdateSearcher()
          $searcher.Online=$false
          $searcher.CanAutomaticallyUpgradeService=$false
          $r=$searcher.Search('IsInstalled=0 and IsHidden=0')
          "Código do resultado WUA: $($r.ResultCode)"
          if ([int]$r.ResultCode -ne 2) { $ok=$false; 'Consulta incompleta ou não confirmada.' }
          "Atualizações pendentes no catálogo local: $($r.Updates.Count)"
          foreach($u in $r.Updates) { $u.Title }
          'Nenhuma busca online, instalação ou download solicitado.'
        } catch { "Windows Update local indisponível: $($_.Exception.Message)"; $ok=$false }
        if(!$ok){exit 1}
        exit 0
        """;
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe")) {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
            RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var arg in new[] { "-NoProfile", "-NonInteractive", "-Command", script }) psi.ArgumentList.Add(arg);
        using var process = new Process { StartInfo = psi };
        try
        {
            if (!process.Start()) return new(false, "Consulta não iniciada.");
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(35));
            try { await process.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException)
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                ct.ThrowIfCancellationRequested();
                return new(false, "Consulta excedeu 35 segundos; resultado desconhecido.");
            }
            var text = (await output) + (await errors);
            return new(process.ExitCode == 0, string.IsNullOrWhiteSpace(text) ? "Consulta sem resposta." : text);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { return new(false, "Consulta indisponível: " + ex.Message); }
    }
}
