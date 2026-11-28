using System.IO;
using System.Runtime.InteropServices;
namespace OlympusGuard.App.Services;
public sealed class SystemMetrics
{
 [StructLayout(LayoutKind.Sequential)] struct FileTime { public uint Low,High; public readonly ulong Value=>((ulong)High<<32)|Low; }
 [DllImport("kernel32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] static extern bool GetSystemTimes(out FileTime idle,out FileTime kernel,out FileTime user);
 [StructLayout(LayoutKind.Sequential)] struct MemoryStatus { public uint Length,Load; public ulong TotalPhys,AvailPhys,TotalPageFile,AvailPageFile,TotalVirtual,AvailVirtual,AvailExtendedVirtual; }
 [DllImport("kernel32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
 (ulong idle,ulong total)? previous;
 public double? Cpu()
 {
  if(!GetSystemTimes(out var i,out var k,out var u)){previous=null;return null;} var now=(idle:i.Value,total:k.Value+u.Value); var old=previous;previous=now;
  if(old is null||now.total<=old.Value.total||now.idle<old.Value.idle)return null;
  var delta=now.total-old.Value.total; var idle=now.idle-old.Value.idle; return idle>delta?null:100.0*(1.0-(double)idle/delta);
 }
 public static double? Ram()
 { var m=new MemoryStatus{Length=(uint)Marshal.SizeOf<MemoryStatus>()}; return GlobalMemoryStatusEx(ref m)&&m.TotalPhys>0&&m.AvailPhys<=m.TotalPhys?100.0*(1-(double)m.AvailPhys/m.TotalPhys):null; }
 static double? DiskUsage(long total,long free)=>total>0&&free>=0&&free<=total?100.0*(1-(double)free/total):null;
 public static double? Disk()
 { try {var root=Path.GetPathRoot(Environment.SystemDirectory);if(root is null)return null;var d=new DriveInfo(root);return d.IsReady&&d.TotalSize>0?DiskUsage(d.TotalSize,d.TotalFreeSpace):null;}catch{return null;} }
}
