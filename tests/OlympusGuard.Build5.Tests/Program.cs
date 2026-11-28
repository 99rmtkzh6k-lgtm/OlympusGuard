using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.Sqlite;
using OlympusGuard.App;
using OlympusGuard.App.Build5;
using OlympusGuard.App.Services;
using B2=OlympusGuard.App.Build2;
using B3=OlympusGuard.App.Build3;
using B4=OlympusGuard.App.Build4;
using B5=OlympusGuard.App.Build5;

internal static class Program
{
    static int count;
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);count++;}
    static byte[] Hash(string file)=>SHA256.HashData(File.ReadAllBytes(file));
    [STAThread] static int Main()
    {
        var root=Path.Combine(Path.GetTempPath(),"OlympusGuard-B5-"+Guid.NewGuid().ToString("N"));
        try{
            Directory.CreateDirectory(root);
            var db=Path.Combine(root,"fixture.db");
            using(var cn=new SqliteConnection("Data Source="+db+";Pooling=False")){
                cn.Open();using var cmd=cn.CreateCommand();cmd.CommandText="CREATE TABLE history(id INTEGER PRIMARY KEY,created_at TEXT,action TEXT);CREATE TABLE quarantine(id INTEGER PRIMARY KEY,original_path TEXT,stored_path TEXT);";cmd.ExecuteNonQuery();}
            B3.HistoryStore.Add(db,B3.HistoryStore.QuickFolders,3,120,new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero));
            var original=Hash(db);
            var check=BackupService.Check(db);
            Check(check.Ok&&check.Quick.SequenceEqual(new[]{"ok"})&&check.Full.SequenceEqual(new[]{"ok"}),"B5-01 quick_check and integrity_check");
            Check(original.SequenceEqual(Hash(db)),"B5-02 integrity read leaves original unchanged");
            var stamp=new DateTime(2026,11,27,21,1,2);
            var name=BackupService.FileName(stamp);
            Check(name=="olympusguard-backup-2026-11-27-210102.db","B5-03 exact timestamp name");
            var target=Path.Combine(root,name);
            Check(BackupService.Create(db,target).Ok&&File.Exists(target),"B5-04 local backup created and verified");
            Check(original.SequenceEqual(Hash(db)),"B5-05 source SHA unchanged");
            var copied=B3.HistoryStore.Read(target);
            Check(copied.Count==1&&copied[0].Count==3&&copied[0].TotalBytes==120&&B2.ReadOnlyServices.Quarantine(target).Count==0,"B5-06 backup contents and tables");
            var backupHash=Hash(target);
            try{BackupService.Create(db,target);throw new Exception("Overwrite allowed");}catch(IOException){Check(backupHash.SequenceEqual(Hash(target)),"B5-07 existing backup untouched");}
            try{BackupService.Create(db,@"\\example.invalid\never-contact\"+name);throw new Exception("UNC allowed");}catch(IOException){Check(true,"B5-08 UNC rejected");}
            try{BackupService.Create(db,Path.Combine(root,"other.db"));throw new Exception("Bad name allowed");}catch(IOException){Check(!File.Exists(Path.Combine(root,"other.db")),"B5-09 bad filename rejected");}
            try{BackupService.Create(target,target);throw new Exception("Same path allowed");}catch(IOException){Check(backupHash.SequenceEqual(Hash(target)),"B5-10 source destination collision rejected");}
            var missing=Path.Combine(root,"missing.db");
            try{BackupService.Check(missing);throw new Exception("Missing DB accepted");}catch(SqliteException){Check(!File.Exists(missing),"B5-11 missing DB not created");}
            var corrupt=Path.Combine(root,"corrupt.db");File.WriteAllText(corrupt,"not sqlite");
            try{var bad=BackupService.Check(corrupt);Check(!bad.Ok,"B5-12 corrupt DB rejected");}catch(SqliteException){Check(true,"B5-12 corrupt DB rejected");}
            // Verify online backup includes committed WAL content.
            var wal=Path.Combine(root,"wal.db");
            using(var cn=new SqliteConnection("Data Source="+wal+";Pooling=False")){
                cn.Open();using var cmd=cn.CreateCommand();cmd.CommandText="PRAGMA journal_mode=WAL;CREATE TABLE history(id INTEGER PRIMARY KEY,created_at TEXT,action TEXT);";cmd.ExecuteNonQuery();
                B3.HistoryStore.Add(wal,B3.HistoryStore.FullFolders,7,900,new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero));
                var wtarget=Path.Combine(root,BackupService.FileName(stamp.AddSeconds(1)));
                Check(BackupService.Create(wal,wtarget).Ok&&B3.HistoryStore.Read(wtarget).Single().Count==7,"B5-13 committed WAL snapshot preserved");}
            var cfg=new UserConfig{MusicEnabled=false,MusicVolume=0.25,MetricIntervalSeconds=7,DefenderIntervalSeconds=37};
            var configPath=Path.Combine(root,"config.json");
            File.WriteAllText(configPath,JsonSerializer.Serialize(cfg));var cfgHash=Hash(configPath);int writes=0;
            void Persist(UserConfig value){writes++;File.WriteAllText(configPath,JsonSerializer.Serialize(value));}
            Check(!SettingsReset.Apply(false,cfg,Persist)&&writes==0&&cfgHash.SequenceEqual(Hash(configPath))&&!cfg.MusicEnabled&&cfg.MusicVolume==0.25,"B5-14 No confirmation leaves config untouched");
            Check(SettingsReset.Apply(true,cfg,Persist)&&writes==1&&cfg.MusicEnabled&&cfg.MusicVolume==0.12,"B5-15 Yes resets music preferences");
            var saved=JsonSerializer.Deserialize<UserConfig>(File.ReadAllText(configPath))!;
            Check(saved.MusicEnabled&&saved.MusicVolume==0.12&&saved.MetricIntervalSeconds==7&&saved.DefenderIntervalSeconds==37&&saved.Language==cfg.Language,"B5-16 only authorized config fields changed");
            var failed=new UserConfig{MusicEnabled=false,MusicVolume=0.25};
            try{SettingsReset.Apply(true,failed,_=>throw new IOException("fixture write failed"));throw new Exception("Write error ignored");}catch(IOException){Check(!failed.MusicEnabled&&failed.MusicVolume==0.25,"B5-17 failed persist leaves live config intact");}
            Check(original.SequenceEqual(Hash(db)),"B5-18 reset does not alter source database");
            var app=new Application();var main=new MainWindow();B2.Navigation.Attach(main);B3.Navigation.Attach(main);B4.Navigation.Attach(main);B5.Navigation.Attach(main);B5.Navigation.Attach(main);
            var menu=(Panel)((Button)main.FindName("SettingsButton")).Parent;
            Check(menu.Children.OfType<Button>().Count(b=>Equals(b.Content,"Backup Local"))==1&&menu.Children.OfType<Button>().Count(b=>Equals(b.Content,"Relatórios"))==1&&menu.Children.OfType<Button>().Count(b=>Equals(b.Content,"Histórico"))==1,"B5-19 navigation preserved and backup added once");
            var window=new BackupWindow(db,_=>false);
            Check(window.BackupButton.IsEnabled&&window.CheckButton.IsEnabled&&window.ResetButton.IsEnabled,"B5-20 backup controls constructed");
            Console.WriteLine($"TOTAL PASS: {count}/20");return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);Console.WriteLine($"TOTAL PASS BEFORE FAILURE: {count}/20");return 1;}
        // Disposable synthetic fixtures only; no user data is removed.
        finally{try{if(Directory.Exists(root))Directory.Delete(root,true);}catch(Exception ex){Console.Error.WriteLine("Fixture cleanup: "+ex.Message);}}
    }
}
