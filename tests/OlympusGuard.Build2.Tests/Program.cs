using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.Sqlite;
using OlympusGuard.App;
using OlympusGuard.App.Build2;

internal static class Program
{
    static int count;
    static void Check(bool condition,string label)
    {
        if(!condition)throw new Exception("FAIL: "+label);
        Console.WriteLine("PASS: "+label);count++;
    }
    [STAThread]
    static int Main()
    {
        var root=Path.Combine(Path.GetTempPath(),"OlympusGuard-Build2-fixture-"+Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root);
            var downloads=Directory.CreateDirectory(Path.Combine(root,"Downloads")).FullName;
            var documents=Directory.CreateDirectory(Path.Combine(root,"Documents")).FullName;
            var sub=Directory.CreateDirectory(Path.Combine(documents,"Sub")).FullName;
            var a=Path.Combine(downloads,"a.txt");var b=Path.Combine(sub,"b.bin");
            File.WriteAllText(a,"hello",new System.Text.UTF8Encoding(false));File.WriteAllBytes(b,new byte[]{0,1,2});
            var result=ReadOnlyServices.InventoryAsync(new[]{downloads,documents,downloads},true,CancellationToken.None).GetAwaiter().GetResult();
            Check(result.Files.Count==2 && result.Hashed==2 && result.TotalBytes==8 && result.Issues.Count==0,"B2-01 recursive inventory, dedup roots, count, bytes");
            Check(result.Files.Single(f=>f.Name=="a.txt").Sha256=="2cf24dba5fb0a30e26e83b2ac5b9e29e1b161e5c1fa7425e73043362938b9824","B2-02 known SHA-256 hello");
            Check(result.Files.Single(f=>f.Name=="b.bin").Sha256==Convert.ToHexString(SHA256.HashData(new byte[]{0,1,2})).ToLowerInvariant(),"B2-03 binary SHA-256");
            Check(File.ReadAllText(a)=="hello" && File.ReadAllBytes(b).SequenceEqual(new byte[]{0,1,2}),"B2-04 input files unchanged");
            var temp=ReadOnlyServices.InventoryAsync(new[]{downloads,documents},false,CancellationToken.None).GetAwaiter().GetResult();
            Check(temp.TotalBytes==8 && temp.Files.Count==2 && temp.Hashed==0 && File.Exists(a)&&File.Exists(b),"B2-05 temp size only, no deletion");
            using(var cts=new CancellationTokenSource()){cts.Cancel();try{ReadOnlyServices.InventoryAsync(new[]{downloads},true,cts.Token).GetAwaiter().GetResult();throw new Exception("FAIL: no cancellation");}catch(OperationCanceledException){Check(true,"B2-06 cancellation");}}
            var missing=ReadOnlyServices.InventoryAsync(new[]{Path.Combine(root,"absent")},true,CancellationToken.None).GetAwaiter().GetResult();
            Check(missing.Files.Count==0 && missing.Issues.Count==1,"B2-07 inaccessible/missing root reported");
            var db=Path.Combine(root,"fixture.db");
            using(var cn=new SqliteConnection("Data Source="+db+";Pooling=False")){cn.Open();using var cmd=cn.CreateCommand();cmd.CommandText="CREATE TABLE quarantine(id INTEGER PRIMARY KEY,original_path TEXT,stored_path TEXT);";cmd.ExecuteNonQuery();}
            var oldHash=SHA256.HashData(File.ReadAllBytes(db));
            Check(ReadOnlyServices.Quarantine(db).Count==0,"B2-08 empty quarantine");
            Check(oldHash.SequenceEqual(SHA256.HashData(File.ReadAllBytes(db))),"B2-09 database unchanged");
            using(var cn=new SqliteConnection("Data Source="+db+";Pooling=False")){cn.Open();using var cmd=cn.CreateCommand();cmd.CommandText="INSERT INTO quarantine VALUES(1,'fixture-a','fixture-b');";cmd.ExecuteNonQuery();}
            Check(ReadOnlyServices.Quarantine(db).Single().OriginalPath=="fixture-a","B2-10 real read-only list");
            Check(ReadOnlyServices.SystemInfo().Contains("Windows:") && ReadOnlyServices.SystemInfo().Contains(".NET:"),"B2-11 actual system query");
            var app=new Application();
            var main=new MainWindow();Navigation.Attach(main);Navigation.Attach(main);
            bool Enabled(string name)=>((Button)main.FindName(name)).IsEnabled;
            Check(Enabled("QuickButton")&&Enabled("QuarantineButton")&&Enabled("ToolsButton"),"B2-12 authorized navigation enabled");
            Check(!Enabled("FullButton")&&!Enabled("GamesButton")&&Enabled("CentralButton")&&Enabled("SettingsButton"),"B2-13 existing navigation contract");
            var quick=new QuickWindow();var quarantine=new QuarantineWindow();var tools=new ToolsWindow();
            Check(quick.StartButton.IsEnabled&&!quick.CancelButton.IsEnabled&&!quarantine.RestoreButton.IsEnabled&&tools.TempButton.IsEnabled&&tools.InfoButton.IsEnabled&&tools.UpdateButton.IsEnabled,"B2-14 module controls constructed");
            // No Show/ShowDialog: this does not certify rendering or clicks.
            var update=ReadOnlyServices.UpdatesAsync(CancellationToken.None).GetAwaiter().GetResult();
            Console.WriteLine("READ-ONLY UPDATE QUERY STATUS: "+(update.Success?"SUCCESS":"PARTIAL/UNAVAILABLE"));
            Console.WriteLine(update.Text);
            Check(!string.IsNullOrWhiteSpace(update.Text),"B2-15 update query reports actual success or explicit unavailability");
            Console.WriteLine($"TOTAL PASS: {count}/15");return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);Console.WriteLine($"TOTAL PASS BEFORE FAILURE: {count}/15");return 1;}
        finally{try{if(Directory.Exists(root))Directory.Delete(root,true);}catch(Exception ex){Console.Error.WriteLine("Fixture cleanup: "+ex.Message);}}
    }
}
