using System.Management;
namespace OlympusGuard.App.Services;
public enum ProtectionState { Unknown, NotConfirmed, Verified }
public static class DefenderStatus
{
 public static ProtectionState Read()
 {
  try {
   using var search=new ManagementObjectSearcher(new ManagementScope(@"\\.\root\Microsoft\Windows\Defender"),new ObjectQuery("SELECT AMServiceEnabled, AntivirusEnabled, RealTimeProtectionEnabled, AMRunningMode FROM MSFT_MpComputerStatus"),new EnumerationOptions{Timeout=TimeSpan.FromSeconds(5)});
   using var result=search.Get();
   foreach(ManagementObject row in result) using(row) {
    if(row["AMServiceEnabled"] is not bool service||row["AntivirusEnabled"] is not bool av||row["RealTimeProtectionEnabled"] is not bool rt||row["AMRunningMode"] is not string mode)return ProtectionState.Unknown;
    return service&&av&&rt&&string.Equals(mode,"Normal",StringComparison.OrdinalIgnoreCase)?ProtectionState.Verified:ProtectionState.NotConfirmed;
   }
  }catch(ManagementException){}catch(UnauthorizedAccessException){}catch(System.Runtime.InteropServices.COMException){}catch(InvalidOperationException){}
  return ProtectionState.Unknown;
 }
}
