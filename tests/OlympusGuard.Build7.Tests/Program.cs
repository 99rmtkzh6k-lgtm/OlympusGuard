using Microsoft.Data.Sqlite;
using OlympusGuard.App.Services;

internal static class Program
{
 static int count;
 static void Check(bool ok,string name)
 {
  if(!ok) throw new Exception(name);
  Console.WriteLine("PASS: "+name); count++;
 }
 static void Exec(SqliteConnection db,string sql)
 {
  using var cmd=db.CreateCommand(); cmd.CommandText=sql; cmd.ExecuteNonQuery();
 }
 static long Scalar(SqliteConnection db,string sql)
 {
  using var cmd=db.CreateCommand(); cmd.CommandText=sql; return Convert.ToInt64(cmd.ExecuteScalar());
 }
 static void Migrate(SqliteConnection db)
 {
  using var tx=db.BeginTransaction(); LocalData.MigrateAlerts(db,tx); tx.Commit();
 }
 static SqliteConnection Fixture()
 {
  var db=new SqliteConnection("Data Source=:memory:"); db.Open();
  Exec(db,"CREATE TABLE alerts(id INTEGER PRIMARY KEY, created_at TEXT, message TEXT)");
  return db;
 }
 static int Main()
 {
  try
  {
   using var old=Fixture();
   Exec(old,"INSERT INTO alerts VALUES(1,'2026-01-01','original')");
   Migrate(old);
   Check(Scalar(old,"SELECT count(*) FROM alerts WHERE id=1 AND created_at='2026-01-01' AND message='original' AND title='Aviso local' AND is_read=0")==1,"old row preserved and unread");
   Migrate(old);
   Check(Scalar(old,"SELECT count(*) FROM pragma_table_info('alerts')")==5,"idempotent migration");
   bool rejected=false;
   try { Exec(old,"UPDATE alerts SET is_read=2"); } catch(SqliteException){ rejected=true; }
   Check(rejected,"read flag constraint");
   using var fresh=Fixture();
   Migrate(fresh);
   Exec(fresh,"INSERT INTO alerts(id,created_at,message) VALUES(2,'today','new')");
   Check(Scalar(fresh,"SELECT count(*) FROM alerts WHERE title='Aviso local' AND is_read=0")==1,"new database defaults");
   using var rollback=Fixture();
   using(var tx=rollback.BeginTransaction())
   { LocalData.MigrateAlerts(rollback,tx); tx.Rollback(); }
   Check(Scalar(rollback,"SELECT count(*) FROM pragma_table_info('alerts')")==3,"transaction rollback");
   Migrate(rollback);
   Check(Scalar(rollback,"SELECT count(*) FROM pragma_table_info('alerts')")==5,"retry after rollback");
   Console.WriteLine($"TOTAL PASS: {count}/6"); return 0;
  }
  catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
