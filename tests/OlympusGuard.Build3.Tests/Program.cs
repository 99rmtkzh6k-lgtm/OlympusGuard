using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.Sqlite;
using OlympusGuard.App;
using OlympusGuard.App.Build3;
using B2=OlympusGuard.App.Build2;

internal static class Program
{
    static int count;
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);count++;}
    sealed class InlineProgress(Action<ScanProgress> report):IProgress<ScanProgress>{public void Report(ScanProgress p)=>report(p);}
    [STAThread] static int Main()
    {
        var root=Path.Combine(Path.GetTempPath(),"OlympusGuard-B3-"+Guid.NewGuid().ToString("N"));
        try{
            Directory.CreateDirectory(root);
            var dirs=new[]{"Downloads","Documents","Desktop","Pictures"}.Select(n=>Directory.CreateDirectory(Path.Combine(root,n)).FullName).ToArray();
            var files=dirs.Select((d,i)=>Path.Combine(d,"private-fixture-"+i+".txt")).ToArray();
            for(int i=0;i<files.Length;i++)File.WriteAllBytes(files[i],new byte[]{(byte)i,1,2});
            var nested=Directory.CreateDirectory(Path.Combine(dirs[1],"nested")).FullName;
            var hello=Path.Combine(nested,"hello.txt");File.WriteAllText(hello,"hello",new System.Text.UTF8Encoding(false));
            var progress=new List<ScanProgress>();
            var r=FullInventory.ScanAsync(dirs.Append(dirs[0]),new InlineProgress(progress.Add),CancellationToken.None).GetAwaiter().GetResult();
            Check(r.Files.Count==5&&r.Hashed==5&&r.TotalBytes==17&&r.Issues.Count==0,"B3-01 four roots recursion dedup totals");
            Check(r.Files.Single(f=>f.Name=="hello.txt").Sha256=="2cf24dba5fb0a30e26e83b2ac5b9e29e1b161e5c1fa7425e73043362938b9824","B3-02 known SHA-256");
            Check(files.All(File.Exists)&&files.Select((f,i)=>File.ReadAllBytes(f).SequenceEqual(new byte[]{(byte)i,1,2})).All(x=>x)&&File.ReadAllText(hello)=="hello","B3-03 originals intact");
            Check(progress.Count>=2&&progress[0].Files==0&&progress[^1].Files==5&&progress[^1].KnownBytes==17&&progress[^1].Hashed==5,"B3-04 real progress counters");
            using(var c=new CancellationTokenSource()){
                try{FullInventory.ScanAsync(dirs,new InlineProgress(_=>c.Cancel()),c.Token).GetAwaiter().GetResult();throw new Exception("Cancellation not observed");}
                catch(OperationCanceledException){Check(true,"B3-05 cancellation during scan");}}
            var missing=FullInventory.ScanAsync(new[]{Path.Combine(root,"absent")},null,CancellationToken.None).GetAwaiter().GetResult();
            Check(missing.Files.Count==0&&missing.Issues.Count==1,"B3-06 missing root reported");
            var remote=FullInventory.ScanAsync(new[]{@"\\example.invalid\never-contact"},null,CancellationToken.None).GetAwaiter().GetResult();
            Check(remote.Files.Count==0&&remote.Issues.Count==1,"B3-07 UNC skipped before access");
            var db=Path.Combine(root,"fixture.db");
            using(var cn=new SqliteConnection("Data Source="+db+";Pooling=False")){
                cn.Open();using var cmd=cn.CreateCommand();cmd.CommandText="CREATE TABLE history(id INTEGER PRIMARY KEY,created_at TEXT,action TEXT); CREATE TABLE quarantine(id INTEGER PRIMARY KEY,original_path TEXT,stored_path TEXT);";cmd.ExecuteNonQuery();}
            string Schema(){using var cn=new SqliteConnection("Data Source="+db+";Mode=ReadOnly;Pooling=False");cn.Open();using var cmd=cn.CreateCommand();cmd.CommandText="SELECT group_concat(sql,';') FROM (SELECT sql FROM sqlite_master ORDER BY name)";return (string)cmd.ExecuteScalar()!;}
            var schema=Schema();
            var d=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
            HistoryStore.Add(db,HistoryStore.FullFolders,r.Files.Count,r.TotalBytes,d.AddDays(1));
            HistoryStore.Add(db,HistoryStore.QuickFolders,2,6,d);
            var hist=HistoryStore.Read(db);
            Check(hist.Count==2&&hist[0].Folders==HistoryStore.FullFolders&&hist[0].Count==5&&hist[0].TotalBytes==17&&hist[1].Folders==HistoryStore.QuickFolders,"B3-08 history ordered descending and totals");
            Check(Schema()==schema&&B2.ReadOnlyServices.Quarantine(db).Count==0,"B3-09 schema and other table intact");
            using(var cn=new SqliteConnection("Data Source="+db+";Mode=ReadOnly;Pooling=False")){cn.Open();using var cmd=cn.CreateCommand();cmd.CommandText="SELECT action FROM history ORDER BY id";using var reader=cmd.ExecuteReader();while(reader.Read()){var payload=reader.GetString(0);using var json=System.Text.Json.JsonDocument.Parse(payload);if(json.RootElement.EnumerateObject().Count()!=3||payload.Contains("private-fixture")||payload.Contains(root)||payload.Contains("hello.txt"))throw new Exception("Unexpected private history payload");}}
            Check(true,"B3-10 history only three summary fields plus date");
            try{HistoryStore.Add(db,root,1,1,d);throw new Exception("Invalid category accepted");}catch(ArgumentException){Check(true,"B3-11 arbitrary paths rejected");}
            var before=SHA256.HashData(File.ReadAllBytes(db));HistoryStore.Read(db);
            Check(before.SequenceEqual(SHA256.HashData(File.ReadAllBytes(db))),"B3-12 history reader does not modify database");
            var app=new Application();var main=new MainWindow();B2.Navigation.Attach(main);Navigation.Attach(main);Navigation.Attach(main);
            var full=(Button)main.FindName("FullButton");var panel=(Panel)full.Parent;
            Check(full.IsEnabled&&panel.Children.OfType<Button>().Count(b=>Equals(b.Content,"Histórico"))==1&&((Button)main.FindName("QuickButton")).IsEnabled&&!((Button)main.FindName("GamesButton")).IsEnabled,"B3-13 navigation and dedup");
            var fw=new FullWindow();var hw=new HistoryWindow(db);hw.Refresh();
            Check(fw.StartButton.IsEnabled&&!fw.CancelButton.IsEnabled&&fw.Results.IsReadOnly&&hw.Results.IsReadOnly&&((System.Collections.IEnumerable)hw.Results.ItemsSource).Cast<object>().Count()==2,"B3-14 full and history controls constructed");
            var quick=new B2.QuickWindow();Navigation.ObserveQuick(quick,db);Navigation.ObserveQuick(quick,db);
            quick.Results.ItemsSource=r.Files;quick.Results.ItemsSource=r.Files;
            Check(HistoryStore.Read(db).Count==3&&HistoryStore.Read(db).Any(x=>x.Folders==HistoryStore.QuickFolders&&x.Count==5&&x.TotalBytes==17),"B3-15 quick result records once");
            quick.Results.ItemsSource=null;
            Check(HistoryStore.Read(db).Count==3,"B3-16 reset/cancel produces no history");
            Console.WriteLine($"TOTAL PASS: {count}/16");return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);Console.WriteLine($"TOTAL PASS BEFORE FAILURE: {count}/16");return 1;}
        finally{try{if(Directory.Exists(root))Directory.Delete(root,true);}catch(Exception ex){Console.Error.WriteLine("Fixture cleanup: "+ex.Message);}}
    }
}
