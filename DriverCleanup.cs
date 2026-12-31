using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Runtime.InteropServices;
using Microsoft.Win32;
namespace MacroDeck {
 public static class DriverCleanup {
  static readonly string[] Names={"keyboard","mouse"};
  static readonly string[] Classes={"{4d36e96b-e325-11ce-bfc1-08002be10318}","{4d36e96f-e325-11ce-bfc1-08002be10318}"};
  static readonly string[] Hashes={"2CB5EC142CFAC879BCE4A2F9549258DB972AEBBD24F4551B6B748B464EB7DBA9","0F12D47D01864CA5E1EB663A52B3D2C060521E57B68FF99D70E7F01506E400F9"};
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool MoveFileEx(string source,string destination,uint flags);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern uint QueryDosDevice(string name,StringBuilder target,uint length);
  // This runs elevated: never load interception.dll from the user-writable app folder. The device names of a loaded driver exist until Windows restarts.
  static bool DriverLoaded(){return new[]{"interception00","interception10"}.Any(name=>QueryDosDevice(name,new StringBuilder(1024),1024)!=0);}
  static string FilePath(int i){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"drivers",Names[i]+".sys");}
  static string ClassPath(int i){return @"SYSTEM\CurrentControlSet\Control\Class\"+Classes[i];}
  static string ServicePath(int i){return @"SYSTEM\CurrentControlSet\Services\"+Names[i];}
  public static bool PendingRemoval(){using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager")){var entries=key==null?null:key.GetValue("PendingFileRenameOperations") as string[];if(entries==null)return false;for(int i=0;i+1<entries.Length;i+=2)if(string.IsNullOrEmpty(entries[i+1])&&Enumerable.Range(0,2).Any(n=>entries[i].EndsWith(FilePath(n),StringComparison.OrdinalIgnoreCase)))return true;return false;}}
  public static bool HasRemnants(){for(int i=0;i<2;i++){if(File.Exists(FilePath(i)))return true;using(var service=Registry.LocalMachine.OpenSubKey(ServicePath(i)))if(service!=null)return true;using(var key=Registry.LocalMachine.OpenSubKey(ClassPath(i))){var filters=key==null?null:key.GetValue("UpperFilters") as string[];if(filters!=null&&filters.Contains(Names[i],StringComparer.OrdinalIgnoreCase))return true;}}return false;}
  public static bool MatchesHash(string actual,int index){return index>=0&&index<Hashes.Length&&string.Equals(actual,Hashes[index],StringComparison.OrdinalIgnoreCase);}
  static bool OwnedFile(int i){if(!File.Exists(FilePath(i)))return true;using(var sha=SHA256.Create())using(var file=File.OpenRead(FilePath(i)))return MatchesHash(BitConverter.ToString(sha.ComputeHash(file)).Replace("-",""),i);}
  static bool OwnedService(int i){using(var key=Registry.LocalMachine.OpenSubKey(ServicePath(i))){if(key==null)return true;string expected=i==0?"Keyboard Upper Filter Driver":"Mouse Upper Filter Driver";return string.Equals(Convert.ToString(key.GetValue("DisplayName")),expected,StringComparison.Ordinal)&&Convert.ToInt32(key.GetValue("Type",0))==1;}}
  public const int InstallerRejected=9001;
  const string InstallerHash="E137863A79DA797F08E7A137280FF2A123809044A888FD75CE9C973198915ABE";
  static string InstallerPath{get{return Path.Combine(Store.Folder,"driver","install-interception.exe");}}
  public static byte[] VerifiedInstaller(string path){byte[] bytes=File.ReadAllBytes(path);using(var sha=SHA256.Create())if(!string.Equals(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-",""),InstallerHash,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Security check failed: driver\\install-interception.exe is not the original Interception installer (SHA-256 mismatch). It was not started.");return bytes;}
  // The app folder is user-writable, so run the verified bytes from a new folder only administrators can change. This also stops DLL planting beside the installer.
  static int RunInstaller(string argument,StringBuilder log){
   byte[] bytes=VerifiedInstaller(InstallerPath);string folder=Path.Combine(Path.GetDirectoryName(Environment.SystemDirectory),"Temp","MacroDeck-"+Guid.NewGuid().ToString("N")),installer=Path.Combine(folder,"install-interception.exe");
   var admins=new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid,null);var system=new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null);var inherit=InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit;
   var folderSecurity=new DirectorySecurity();folderSecurity.SetOwner(admins);folderSecurity.SetAccessRuleProtection(true,false);folderSecurity.AddAccessRule(new FileSystemAccessRule(admins,FileSystemRights.FullControl,inherit,PropagationFlags.None,AccessControlType.Allow));folderSecurity.AddAccessRule(new FileSystemAccessRule(system,FileSystemRights.FullControl,inherit,PropagationFlags.None,AccessControlType.Allow));
   var fileSecurity=new FileSecurity();fileSecurity.SetOwner(admins);fileSecurity.SetAccessRuleProtection(true,false);fileSecurity.AddAccessRule(new FileSystemAccessRule(admins,FileSystemRights.FullControl,AccessControlType.Allow));fileSecurity.AddAccessRule(new FileSystemAccessRule(system,FileSystemRights.FullControl,AccessControlType.Allow));
   Directory.CreateDirectory(folder,folderSecurity);
   try{using(var file=File.Create(installer,4096,FileOptions.None,fileSecurity))file.Write(bytes,0,bytes.Length);
    using(var process=Process.Start(new ProcessStartInfo(installer,argument){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=folder})){var errors=process.StandardError.ReadToEndAsync();log.AppendLine(process.StandardOutput.ReadToEnd());process.WaitForExit();log.AppendLine(errors.Result);return process.ExitCode;}
   }finally{try{Directory.Delete(folder,true);}catch{}}
  }
  public static void Install(){var log=new StringBuilder();int result=1;try{result=RunInstaller("/install",log);}catch(InvalidDataException ex){result=InstallerRejected;log.AppendLine(ex.Message);}catch(Exception ex){log.AppendLine(ex.Message);}finally{try{File.WriteAllText(Path.Combine(Store.Folder,"driver-install.log"),log.ToString());}catch{}Environment.ExitCode=result;}}
  public static void Run(){var log=new StringBuilder();int result=1;try{
   // Validate ownership before the official uninstaller can touch these names.
   for(int i=0;i<2;i++)if(!OwnedFile(i)||!OwnedService(i))throw new Exception("Cleanup stopped: "+Names[i]+" does not match the bundled Interception driver. No files were removed.");
   if(File.Exists(InstallerPath))log.AppendLine("Official uninstaller exit code: "+RunInstaller("/uninstall",log));
   for(int i=0;i<2;i++){
    using(var key=Registry.LocalMachine.OpenSubKey(ClassPath(i),true)){var filters=key==null?null:key.GetValue("UpperFilters") as string[];if(filters!=null&&filters.Contains(Names[i],StringComparer.OrdinalIgnoreCase)){var remaining=filters.Where(f=>!string.Equals(f,Names[i],StringComparison.OrdinalIgnoreCase)).ToArray();if(remaining.Length==0)key.DeleteValue("UpperFilters",false);else key.SetValue("UpperFilters",remaining,RegistryValueKind.MultiString);}}
    if(!OwnedService(i))throw new Exception("Service identity changed during cleanup.");Registry.LocalMachine.DeleteSubKeyTree(ServicePath(i),false);
   }
   bool pending=false;
   for(int i=0;i<2;i++){if(!File.Exists(FilePath(i)))continue;if(!OwnedFile(i))throw new Exception("Driver file identity changed during cleanup.");try{File.Delete(FilePath(i));log.AppendLine("Removed "+Names[i]+".sys");}catch(IOException){if(!MoveFileEx(FilePath(i),null,4))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());pending=true;log.AppendLine("Scheduled "+Names[i]+".sys for deletion at restart.");}catch(UnauthorizedAccessException){if(!MoveFileEx(FilePath(i),null,4))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());pending=true;log.AppendLine("Scheduled "+Names[i]+".sys for deletion at restart.");}}
   bool loaded=DriverLoaded();
   result=pending||loaded?3010:HasRemnants()?1:0;log.AppendLine(result==0?"Verified: driver files and registrations removed.":result==3010?"Restart required to finish removal. Remaining files are scheduled for deletion.":"Cleanup incomplete; remaining files or registrations detected.");
  }catch(InvalidDataException ex){result=InstallerRejected;log.AppendLine(ex.Message+" No files were removed.");}catch(Exception ex){log.AppendLine(ex.Message);}finally{try{File.WriteAllText(Path.Combine(Store.Folder,"driver-uninstall.log"),log.ToString());}catch{}Environment.ExitCode=result;}}
 }
}
