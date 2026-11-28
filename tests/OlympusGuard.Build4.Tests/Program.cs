using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.Sqlite;
using OlympusGuard.App;
using OlympusGuard.App.Build3;
using OlympusGuard.App.Build4;
using B2=OlympusGuard.App.Build2;
using B3=OlympusGuard.App.Build3;
using B4=OlympusGuard.App.Build4;

internal static class Program
{
    static int count;
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);count++;}
    [STAThread] static int Main()
    {
        var root=Path.Combine(Path.GetTempPath(),"OlympusGuard-B4-"+Guid.NewGuid().ToString("N"));
        try{
            Directory.CreateDirectory(root);
            var db=Path.Combine(root,"fixture.db");
            using(var cn=new SqliteConnection("Data Source="+db+";Pooling=False")){
                cn.Open();using var cmd=cn.CreateCommand();cmd.CommandText="CREATE TABLE history(id INTEGER PRIMARY KEY,created_at TEXT,action TEXT);";cmd.ExecuteNonQuery();}
            var empty=Reports.Summarize(Reports.Read(db));
            Check(empty.Scans==0&&empty.Files==0&&empty.Bytes==0&&empty.LastDate==null,"B4-01 empty report");
            Check(Reports.Csv(Array.Empty<HistoryEntry>())=="data,pastas,quantidade,total_bytes\r\n","B4-02 empty CSV header");
            var t=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
            HistoryStore.Add(db,HistoryStore.QuickFolders,3,120,t);
            HistoryStore.Add(db,HistoryStore.FullFolders,5,240,t.AddDays(1));
            using(var cn=new SqliteConnection("Data Source="+db+";Pooling=False")){
                cn.Open();using var cmd=cn.CreateCommand();cmd.CommandText="INSERT INTO history(created_at,action) VALUES('2026-01-03','not a scan');";cmd.ExecuteNonQuery();}
            var hash=SHA256.HashData(File.ReadAllBytes(db));
            var rows=Reports.Read(db);var s=Reports.Summarize(rows);
            Check(s.Scans==2&&s.Files==8&&s.Bytes==360,"B4-03 real totals and non-scan record ignored");
            Check(s.LastDate=="2026-01-02 00:00:00 UTC","B4-04 latest scan date");
            Check(Reports.Summarize(rows.Reverse().ToArray()).LastDate==s.LastDate,"B4-05 latest independent of input order");
            var csv=Reports.Csv(rows);
            Check(csv=="data,pastas,quantidade,total_bytes\r\n2026-01-02 00:00:00 UTC,\"Downloads + Documentos + Desktop + Imagens\",5,240\r\n2026-01-01 00:00:00 UTC,\"Downloads + Documentos\",3,120\r\n","B4-06 exact four-column CSV");
            Check(!csv.Contains(root)&&!csv.Contains("not a scan"),"B4-07 no private fixture paths or other actions");
            try{Reports.Csv(new[]{new HistoryEntry("2026-01-01 00:00:00 UTC","=malicious",1,1)});throw new Exception("Invalid CSV accepted");}catch(ArgumentException){Check(true,"B4-08 arbitrary or formula folder rejected");}
            try{Reports.Csv(new[]{new HistoryEntry("=1+1",HistoryStore.QuickFolders,1,1)});throw new Exception("Invalid date accepted");}catch(FormatException){Check(true,"B4-09 invalid date rejected");}
            var file=Path.Combine(root,"report.csv");Reports.ExportNewLocalFile(file,rows);
            Check(File.ReadAllText(file)==csv,"B4-10 chosen CSV contains exactly report");
            var fileHash=SHA256.HashData(File.ReadAllBytes(file));
            try{Reports.ExportNewLocalFile(file,rows);throw new Exception("Overwrite accepted");}catch(IOException){Check(fileHash.SequenceEqual(SHA256.HashData(File.ReadAllBytes(file))),"B4-11 existing CSV preserved");}
            try{Reports.ExportNewLocalFile(@"\\example.invalid\never-contact\report.csv",rows);throw new Exception("UNC accepted");}catch(IOException){Check(true,"B4-12 UNC rejected before access");}
            Check(hash.SequenceEqual(SHA256.HashData(File.ReadAllBytes(db))),"B4-13 reporting and CSV do not change database");
            Check(MusicPresets.Next(0.12)==0.25&&MusicPresets.Next(0.25)==0.12&&MusicPresets.Next(0)==0.25&&MusicPresets.High<=0.25,"B4-14 bounded music volume presets");
            var app=new Application();var main=new MainWindow();B2.Navigation.Attach(main);B3.Navigation.Attach(main);B4.Navigation.Attach(main);B4.Navigation.Attach(main);
            var settings=(Button)main.FindName("SettingsButton");var panel=(Panel)settings.Parent;
            Check(panel.Children.OfType<Button>().Count(b=>Equals(b.Content,"Relatórios"))==1&&panel.Children.OfType<Button>().Count(b=>Equals(b.Content,"Histórico"))==1&&((Button)main.FindName("FullButton")).IsEnabled&&!((Button)main.FindName("GamesButton")).IsEnabled,"B4-15 navigation preserved and reports added once");
            var sp=(StackPanel)((ScrollViewer)main.FindName("SettingsPanel")).Content;
            Check(sp.Children.OfType<Button>().Count()==2&&sp.Children.OfType<Button>().Any(b=>b.Name=="Build4MusicToggle")&&sp.Children.OfType<Button>().Any(b=>b.Name=="Build4VolumeToggle")&&((Slider)main.FindName("VolumeSlider")).Visibility==Visibility.Collapsed,"B4-16 exactly two settings buttons");
            var report=new ReportsWindow(db);report.Refresh();
            Check(report.ExportButton.IsEnabled&&report.SummaryText.Text.Contains("Total de varreduras: 2"),"B4-17 report controls display actual totals");
            var absent=new ReportsWindow(Path.Combine(root,"absent.db"));absent.Refresh();
            Check(!absent.ExportButton.IsEnabled&&!File.Exists(Path.Combine(root,"absent.db")),"B4-18 unavailable database disables export without creating DB");
            Console.WriteLine($"TOTAL PASS: {count}/18");return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);Console.WriteLine($"TOTAL PASS BEFORE FAILURE: {count}/18");return 1;}
        finally{try{if(Directory.Exists(root))Directory.Delete(root,true);}catch(Exception ex){Console.Error.WriteLine("Fixture cleanup: "+ex.Message);}}
    }
}
