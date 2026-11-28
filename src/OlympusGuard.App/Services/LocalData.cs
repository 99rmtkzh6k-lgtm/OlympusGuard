using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;
namespace OlympusGuard.App.Services;
public sealed class UserConfig
{
 public string Language {get;set;}="pt-BR";
 public bool MusicEnabled {get;set;}
 public double MusicVolume {get;set;}=0.12;
 public int MetricIntervalSeconds {get;set;}=2;
 public int DefenderIntervalSeconds {get;set;}=15;
}
public static class LocalData
{
 public static string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OlympusGuard");
 public static string DatabasePath => Path.Combine(DirectoryPath,"olympusguard.db");
 static string ConfigPath => Path.Combine(DirectoryPath,"config.json");
 static readonly JsonSerializerOptions Options = new(){PropertyNameCaseInsensitive=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase,WriteIndented=true};
 public static UserConfig LoadConfig()
 {
  var path=File.Exists(ConfigPath)?ConfigPath:Path.Combine(AppContext.BaseDirectory,"config.json");
  var c=JsonSerializer.Deserialize<UserConfig>(File.ReadAllText(path),Options)??throw new InvalidDataException("Configuração inválida");
  c.Language="pt-BR"; c.MusicVolume=Math.Clamp(c.MusicVolume,0,0.25); c.MetricIntervalSeconds=Math.Clamp(c.MetricIntervalSeconds,1,10); c.DefenderIntervalSeconds=Math.Clamp(c.DefenderIntervalSeconds,10,120); return c;
 }
 public static void SaveConfig(UserConfig c)
 {
  Directory.CreateDirectory(DirectoryPath); var temp=ConfigPath+".tmp"; File.WriteAllText(temp,JsonSerializer.Serialize(c,Options)); File.Move(temp,ConfigPath,true);
 }
 public static Dictionary<string,string> LoadLanguage()=>JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"lang","pt-BR.json")))??throw new InvalidDataException("Idioma inválido");
 public static void InitializeDatabase()
 {
  Directory.CreateDirectory(DirectoryPath);
  using var db=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=DatabasePath,Mode=SqliteOpenMode.ReadWriteCreate}.ToString()); db.Open();
  using var tx=db.BeginTransaction(); using var cmd=db.CreateCommand(); cmd.Transaction=tx;
  cmd.CommandText="""
  CREATE TABLE IF NOT EXISTS scans(id INTEGER PRIMARY KEY, started_at TEXT, status TEXT);
  CREATE TABLE IF NOT EXISTS alerts(id INTEGER PRIMARY KEY, created_at TEXT, message TEXT);
  CREATE TABLE IF NOT EXISTS quarantine(id INTEGER PRIMARY KEY, original_path TEXT, stored_path TEXT);
  CREATE TABLE IF NOT EXISTS settings(key TEXT PRIMARY KEY, value TEXT);
  CREATE TABLE IF NOT EXISTS history(id INTEGER PRIMARY KEY, created_at TEXT, action TEXT);
  CREATE TABLE IF NOT EXISTS parental(id INTEGER PRIMARY KEY, rule TEXT);
  CREATE TABLE IF NOT EXISTS ratings(id INTEGER PRIMARY KEY, stars INTEGER CHECK(stars BETWEEN 1 AND 5));
  """; cmd.ExecuteNonQuery(); MigrateAlerts(db,tx); tx.Commit();
 }
 public static void MigrateAlerts(SqliteConnection db, SqliteTransaction tx)
 {
  bool HasColumn(string name)
  {
   using var query=db.CreateCommand(); query.Transaction=tx;
   query.CommandText="PRAGMA table_info(alerts)";
   using var reader=query.ExecuteReader();
   while(reader.Read()) if(string.Equals(reader.GetString(1),name,StringComparison.OrdinalIgnoreCase)) return true;
   return false;
  }
  using var alter=db.CreateCommand(); alter.Transaction=tx;
  if(!HasColumn("title"))
  {
   alter.CommandText="ALTER TABLE alerts ADD COLUMN title TEXT NOT NULL DEFAULT 'Aviso local'";
   alter.ExecuteNonQuery();
  }
  if(!HasColumn("is_read"))
  {
   alter.CommandText="ALTER TABLE alerts ADD COLUMN is_read INTEGER NOT NULL DEFAULT 0 CHECK(is_read IN (0,1))";
   alter.ExecuteNonQuery();
  }
 }
}
